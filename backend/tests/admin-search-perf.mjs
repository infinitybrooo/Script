// Medición repetible de la búsqueda del panel (P-09, M2): de la pulsación al repintado, con datos sintéticos generados aquí.
// Uso: npm run test:admin-perf -- CARPETA   (escribe perf-checks.txt y perf.json). Umbral: 100 ms (mediana y p95).
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { chromium } from 'playwright-core';
import { adminData, installAdmin, origin } from './fixtures/admin-ui.mjs';

if (!process.argv[2]) throw new Error('Uso: npm run test:admin-perf -- CARPETA');
const output = resolve(process.argv[2]);
mkdirSync(output, { recursive: true });
const THRESHOLD = 100, KEYS = 20, LIMIT = { users: 1000, projects: 200, production: 200, events: 1000 };

function bigData() {
  const data = adminData();
  const roles = ['editor', 'reader', 'admin'];
  data.users = Array.from({ length: 1000 }, (_, i) => ({ sub: 'u' + i, display_name: 'Persona ' + i + ' de ensayo', email: 'u' + i + '@example.test',
    active: i % 7 !== 0, role: roles[i % 3], verified_at: 1797500000 }));
  data.projects = Array.from({ length: 200 }, (_, i) => ({ id: 'p' + i, name: 'Proyecto ' + i, provider: 'GoogleDrive', storage_state: 'ready',
    drive_folder_id: 'c' + i, drive_folder_name: 'Proyecto ' + i, folders: [{ path: 'Temporada 1' }] }));
  data.permissions = Array.from({ length: 200 }, (_, i) => ({ project_id: 'p' + i, user_sub: 'u' + i, role: 'editor' }));
  data.events = Array.from({ length: 1000 }, (_, i) => ({ id: 'e' + i, action: 'project.registered', actor_sub: 'u' + (i % 1000),
    target_sub: 'p' + (i % 200), at: 1797500000 + i }));
  data.chapters = Array.from({ length: 1000 }, (_, i) => {
    const workflow = { version: 1, stage: 'draft', editors: [] };
    const chapter = { projectId: 'p' + (i % 200), documentId: 'cap' + i, title: 'Capítulo ' + i, season: 1, episode: String(i % 50 + 1).padStart(2, '0') };
    return { chapter, basis: { workflow, revision: 1, hash: 'h' + i, capabilities: { admin: true } }, requests: [] };
  });
  return data;
}

const percentile = (sorted, p) => sorted[Math.min(sorted.length - 1, Math.ceil(p * sorted.length) - 1)];
const lines = [], results = {};
let failed = false;
const browser = await chromium.launch({ channel: 'msedge', headless: true });
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, serviceWorkers: 'block', locale: 'es-MX' });
  page.setDefaultTimeout(15000);
  const errors = [];
  await installAdmin(page, { data: bigData(), errors });
  await page.goto(origin + '/admin');
  // Cronómetro: keydown (capturado antes que la aplicación) hasta el primer repintado posterior al evento input.
  await page.evaluate(() => {
    window.__ms = [];
    let t0 = 0;
    document.addEventListener('keydown', event => { t0 = event.timeStamp; }, true);
    document.addEventListener('input', event => {
      if (event.target.id !== 'filter') return;
      const start = t0;
      requestAnimationFrame(() => setTimeout(() => window.__ms.push(performance.now() - start), 0));
    });
  });
  for (const section of ['users', 'projects', 'production', 'events']) {
    await page.click('[data-section="' + section + '"]');
    await page.locator('#status').getByText('Datos actualizados', { exact: true }).waitFor();
    await page.waitForFunction(count => document.querySelectorAll('#records button').length >= count, LIMIT[section]);
    await page.evaluate(() => { window.__ms.length = 0; });
    await page.focus('#filter');
    // 20 pulsaciones reales: escribir 10 letras y borrarlas, con una pausa para que cada una se repinte aparte.
    const word = 'persona 99'.slice(0, 10);
    for (const key of word) { await page.keyboard.press(key === ' ' ? 'Space' : key); await page.waitForTimeout(150); }
    for (let i = 0; i < 10; i++) { await page.keyboard.press('Backspace'); await page.waitForTimeout(150); }
    const ms = (await page.evaluate(() => window.__ms)).sort((a, b) => a - b);
    const median = percentile(ms, 0.5), p95 = percentile(ms, 0.95);
    results[section] = { pulsaciones: ms.length, medianaMs: +median.toFixed(1), p95Ms: +p95.toFixed(1) };
    const ok = ms.length === KEYS && median <= THRESHOLD && p95 <= THRESHOLD;
    if (!ok) failed = true;
    lines.push((ok ? 'PASS ' : 'FAILED ') + section + ' · ' + ms.length + ' pulsaciones · mediana ' + median.toFixed(1) + ' ms · p95 ' + p95.toFixed(1) + ' ms · umbral ' + THRESHOLD + ' ms');
    await page.fill('#filter', '');
  }
  for (const error of new Set(errors)) { failed = true; lines.push('FAILED ' + error); }
} catch (error) {
  failed = true;
  lines.push('FAILED ' + error.message.split('\n')[0]);
} finally {
  console.log(lines.join('\n'));
  writeFileSync(join(output, 'perf-checks.txt'), lines.join('\n') + '\n');
  writeFileSync(join(output, 'perf.json'), JSON.stringify(results, null, 2) + '\n');
  await browser.close();
  if (failed) process.exitCode = 1;
}
