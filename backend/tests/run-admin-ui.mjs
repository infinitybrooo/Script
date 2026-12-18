import assert from 'node:assert/strict';
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { chromium } from 'playwright-core';
import { installAdmin, origin } from './fixtures/admin-ui.mjs';

if (!process.argv[2]) throw new Error('Uso: npm run test:admin-ui -- CARPETA');
const output = resolve(process.argv[2]);
mkdirSync(output, { recursive: true });
const checks = [];
function report(result, message) {
  if (result === 'FAILED') process.exitCode = 1;
  const line = result + ' ' + message.replace(/\s+/g, ' ');
  console.log(line);
  checks.push(line);
}

const sections = {
  overview: 'Administración del estudio',
  users: 'Luz Díaz',
  projects: 'Órbita',
  production: 'Órbita',
  permissions: 'Luz Díaz',
  invitations: 'sol@example.test',
  events: 'Proyecto registrado',
};

async function keyboard(page) {
  for (const selector of ['#logout', ...Object.keys(sections).map(key => '[data-section="' + key + '"]'), '#refresh']) {
    await page.keyboard.press('Tab');
    assert.equal(await page.locator(selector + ':focus').count(), 1, selector);
  }
  await page.keyboard.press('Shift+Tab');
  assert.equal(await page.locator('[data-section=events]:focus').count(), 1);
}

async function visit(page, key, empty, capture) {
  const nav = '[data-section="' + key + '"]';
  if (key !== 'overview') await page.click(nav);
  await page.waitForSelector(nav + '[aria-current="page"]');
  await page.locator('#status').getByText('Datos actualizados', { exact: true }).waitFor();
  if (key === 'overview') {
    assert.deepEqual(await page.locator('.overview-grid strong').allTextContents(), empty ? ['0', '0', '0', '0'] : ['2', '1', '1', '1']);
  } else if (empty) {
    await page.locator('#records').getByText('Sin registros', { exact: true }).waitFor();
    await page.getByText('Todavía no hay registros en esta sección.').waitFor();
  } else {
    await page.locator('#records button').filter({ hasText: sections[key] }).click();
  }
  if (!empty || key === 'overview') assert.equal(await page.textContent('#page-title'), sections[key]);
  if (!empty && key === 'production') {
    await page.waitForSelector('[name=draft]:enabled');
    assert.match(await page.textContent('[name=chapter] option[value=cap1]'), /Pendientes: 1/);
    await page.selectOption('[name=chapter]', 'cap1');
    const approve = page.getByRole('button', { name: 'Aprobar solicitud' });
    await approve.waitFor();
    await capture(key);
    await approve.scrollIntoViewIfNeeded();
    await capture('solicitud');
  } else {
    await capture(key);
  }
}

async function observe(page, fixture, key) {
  const { requests, dialogs } = fixture;
  if (key === 'users') {
    await page.fill('#filter', 'sin-coincidencias');
    const editable = await page.locator('#content input[name=name]:enabled').count() > 0;
    report('KNOWN', 'P-03 ' + await page.innerText('#records') + ' · ficha anterior editable=' + editable);
  }
  if (key === 'production') {
    const before = await page.locator('[name=editor] option:checked').allTextContents();
    await page.selectOption('[name=editor]', ['ana']);
    await page.getByRole('button', { name: 'Aprobar solicitud' }).click();
    await page.getByText('No hay solicitudes pendientes.').waitFor();
    const sent = requests.find(r => r.path.endsWith('/approve'));
    report('KNOWN', 'P-01 ' + before.join(', ') + ' → Ana sin guardar · ' + dialogs.join(' ') + ' · ' + JSON.stringify(sent));
  }
  if (key === 'invitations') {
    dialogs.length = 0;
    await page.click('#create');
    await page.fill('[name=email]', sections.invitations);
    await page.selectOption('[name=role]', 'editor');
    await page.locator('#content button[type=submit]').click();
    await page.getByText('Invitación autorizada.', { exact: false }).waitFor();
    const sent = requests.find(r => r.method === 'POST' && r.path.endsWith('/invitations'));
    report('KNOWN', 'P-05 lector → editor · confirmaciones=' + JSON.stringify(dialogs) + ' · ' + JSON.stringify(sent));
  }
}

async function run(browser, viewport, empty) {
  const label = viewport.width + 'x' + viewport.height + (empty ? '-vacio' : '-datos');
  const page = await browser.newPage({ viewport, serviceWorkers: 'block', timezoneId: 'America/Mexico_City', locale: 'es-MX' });
  page.setDefaultTimeout(5000);
  let current = label;
  const errors = [];
  try {
    const missing = process.env.ADMIN_UI_MISSING;
    const fixture = await installAdmin(page, { empty, errors, faults: missing ? { [missing]: { status: 404 } } : {} });
    const response = await page.goto(origin + '/admin');
    assert.match(response.headers()['content-security-policy'], /default-src 'none'/);
    const capture = async name => {
      await page.evaluate(async () => {
        await document.fonts.ready;
        for (const weight of [400, 600]) {
          const faces = await document.fonts.load(weight + ' 16px "Instrument Sans"');
          if (!faces.length) throw new Error('Falta Instrument Sans ' + weight);
        }
      });
      await page.screenshot({ path: join(output, label + '-' + name + '.png'), animations: 'disabled' });
    };
    for (const key of Object.keys(sections)) {
      current = label + ' ' + key;
      if (errors.length) break;
      await visit(page, key, empty, capture);
      assert.deepEqual(errors, []);
      report('PASS', current);
      if (key === 'overview' && !empty) {
        current = label + ' Tab';
        await keyboard(page);
        report('PASS', current);
      }
      if (!empty && viewport.width === 1440 && ['users', 'production', 'invitations'].includes(key)) {
        try {
          await observe(page, fixture, key);
        } catch (error) {
          report('KNOWN', key + ' · no se reprodujo el recorrido: ' + error.message);
        }
      }
    }
  } catch (error) {
    report('FAILED', current + ' ' + error.message);
  } finally {
    await page.close();
    for (const error of new Set(errors)) report('FAILED', label + ' ' + error);
  }
}

let browser;
try {
  browser = await chromium.launch({ channel: 'msedge' });
  console.log('Edge ' + browser.version());
  for (const viewport of [{ width: 1440, height: 900 }, { width: 390, height: 844 }]) {
    for (const empty of [false, true]) await run(browser, viewport, empty);
  }
} catch (error) {
  report('FAILED', error.message);
} finally {
  writeFileSync(join(output, 'checks.txt'), checks.join('\n') + '\n');
  await browser?.close();
}
