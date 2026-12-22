import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { chromium } from 'playwright-core';
import { installAdmin, origin } from './fixtures/admin-ui.mjs';

if (!process.argv[2]) throw new Error('Uso: npm run test:admin-ui -- CARPETA');
const output = resolve(process.argv[2]);
mkdirSync(output, { recursive: true });
const checks = [];
// Peticiones a la API en orden, sin los archivos estáticos ni los UUID aleatorios, para compararlas entre versiones.
const baseline = process.env.ADMIN_UI_BASELINE && resolve(process.env.ADMIN_UI_BASELINE);
function requestLog(name, requests, baselineName = name) {
  const text = requests.filter(r => !r.path.startsWith('/admin')).map(r =>
    r.method + ' ' + r.path + ' ' + JSON.stringify(r.body ?? null).replace(/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/g, '<uuid>')).join('\n') + '\n';
  const file = 'requests-' + name.replace(/[^\w-]+/g, '_') + '.log';
  const baseFile = 'requests-' + baselineName.replace(/[^\w-]+/g, '_') + '.log';
  writeFileSync(join(output, file), text);
  if (baseline) {
    let before = '';
    try { before = readFileSync(join(baseline, baseFile), 'utf8'); } catch { /* sin línea base */ }
    if (before === text) report('PASS', 'mismas peticiones y orden que la línea base · ' + file);
    else report('FAILED', 'peticiones distintas de la línea base · ' + file);
  }
}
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
  production: 'El faro',
  permissions: 'Luz Díaz',
  invitations: 'sol@example.test',
  events: 'Proyecto registrado',
};

async function openMenu(page) {
  if (await page.isVisible('#back-to-list')) await page.click('#back-to-list');
  if (await page.isVisible('#menu') && !await page.isVisible('#navigation')) await page.click('#menu');
}
async function keyboard(page) {
  if (page.viewportSize().width <= 790) {
    await page.keyboard.press('Tab');
    assert.equal(await page.locator('#menu:focus').count(), 1);
    await page.keyboard.press('Enter');
    for (const key of Object.keys(sections)) {
      assert.equal(await page.locator('[data-section="' + key + '"]:focus').count(), 1, key);
      await page.keyboard.press('Tab');
    }
    assert.equal(await page.locator('#account-menu:focus').count(), 1);
    await page.keyboard.press('Escape');
    await page.keyboard.press('Tab');
    assert.equal(await page.locator('#refresh:focus').count(), 1);
    await page.keyboard.press('Shift+Tab');
    assert.equal(await page.locator('#menu:focus').count(), 1);
    return;
  }
  for (const selector of ['#account-menu', ...Object.keys(sections).map(key => '[data-section="' + key + '"]'), '#refresh']) {
    await page.keyboard.press('Tab');
    assert.equal(await page.locator(selector + ':focus').count(), 1, selector);
  }
  await page.keyboard.press('Shift+Tab');
  assert.equal(await page.locator('[data-section=events]:focus').count(), 1);
}

async function visit(page, key, empty, capture) {
  const nav = '[data-section="' + key + '"]';
  if (key !== 'overview') {
    await openMenu(page);
    await page.click(nav);
    // Si la ficha anterior tenía cambios sin guardar, se descartan en el aviso (P-06).
    await page.locator('section.dialog').waitFor({ timeout: 300 }).then(() => page.locator('section.dialog .dialog-actions button').first().click()).catch(() => {});
  }
  await page.waitForSelector(nav + '[aria-current="page"]', { state: 'attached' });
  await page.locator('#status').getByText(/Datos actualizados a las \d\d:\d\d/).waitFor({ state: 'attached' });
  if (key === 'overview') {
    assert.deepEqual(await page.locator('.overview-grid strong').allTextContents(), empty ? ['0', '0', '0', '0'] : ['2', '1', '1', '1']);
  } else if (empty) {
    await page.getByRole('heading', { name: /Todavía no hay/ }).waitFor();
    assert.equal(await page.locator('#records button,.chapter').count(), 0);
  } else if (key === 'production') {
    await page.locator('.production-title').getByText('Órbita').waitFor();
    await page.locator('[name=draft]:enabled').waitFor({ state: 'attached' });
    assert.match(await page.textContent('.chapter[value=cap1]'), /1 solicitud/);
    await page.click('.chapter[value=cap1]');
  } else {
    await page.locator('#records button').filter({ hasText: sections[key] }).click();
  }
  if (!empty || key === 'overview') assert.equal(await page.textContent('#page-title'), sections[key]);
  if (!empty && key === 'production') {
    const approve = page.getByRole('button', { name: 'Aprobar solicitud' });
    await approve.waitFor();
    await capture(key);
    await approve.scrollIntoViewIfNeeded();
    await capture('solicitud');
    await approve.click();
    await page.locator('section.dialog').waitFor();
    await page.waitForTimeout(350);
    await capture('dialogo');
    await page.keyboard.press('Escape');
    await page.locator('section.dialog').waitFor({ state: 'detached' });
  } else {
    await capture(key);
  }
}

async function observe(page, fixture, key) {
  const { requests, dialogs } = fixture;
  if (key === 'users') await check('P-03 la ficha excluida por la búsqueda no es accionable y vuelve con lo escrito', async () => {
    const controls = '#content :is(input, select, textarea, button):enabled';
    await page.fill('#content input[name=name]', 'Nombre editado');
    await page.fill('#filter', 'sin-coincidencias');
    assert.equal(await page.innerText('#records'), 'Sin resultados');
    assert.match(await page.locator('#content .excluded-note').innerText(), /no coincide con la búsqueda/);
    assert.equal(await page.locator(controls).count(), 0);
    await page.fill('#filter', '');
    assert.equal(await page.locator('#content .excluded-note').count(), 0);
    assert.equal(await page.inputValue('#content input[name=name]'), 'Nombre editado');
    assert.ok(await page.locator(controls).count() > 0);
  });
  if (key === 'production') await production(page, fixture);
  if (key === 'invitations') await invitations(page, fixture);
  if (key === 'permissions') await permissions(page, fixture);
}

async function check(name, test) {
  try {
    await test();
    report('PASS', name);
  } catch (error) {
    report('FAILED', name + ' · ' + error.message.split('\n')[0]);
  }
}

// Envía el formulario con la respuesta indicada al diálogo y devuelve el diálogo y las peticiones nuevas.
async function attempt(page, { requests, dialogs, answer }, accept, click, path) {
  const first = requests.length;
  dialogs.length = 0;
  answer.accept = accept;
  await click();
  const prompts = [];
  const dialog = page.locator('section.dialog');
  while (await dialog.count()) {
    assert.equal(await dialog.getAttribute('aria-modal'), 'true');
    assert.equal(await dialog.locator('button:focus').innerText(), 'Cancelar');
    prompts.push(await dialog.innerText());
    const id = await dialog.getAttribute('aria-labelledby');
    await dialog.locator('.dialog-actions button').nth(accept ? 0 : 1).click();
    await page.locator('#' + id).waitFor({ state: 'detached' });
    if (!accept) assert.equal(await page.locator('form button:focus').count(), 1);
  }
  assert.deepEqual(dialogs, [], 'No debe usarse window.confirm');
  await page.waitForTimeout(accept ? 400 : 250);
  return { dialog: prompts.join(' | '), sent: requests.slice(first).filter(r => r.method !== 'GET' && (!path || r.path.endsWith(path))) };
}

// Responde al diálogo propio de producción: acepta, cancela o pulsa Esc, y devuelve su texto y las peticiones nuevas.
async function attemptDialog(page, { requests, dialogs }, mode, click, { reason } = {}) {
  const first = requests.length;
  dialogs.length = 0;
  await click();
  const dialog = page.locator('section.dialog');
  await dialog.waitFor();
  const text = await dialog.innerText();
  assert.equal(await dialog.getAttribute('aria-modal'), 'true');
  assert.deepEqual(dialogs, [], 'no debe usarse window.confirm');
  if (reason !== undefined) await dialog.getByLabel('Motivo del rechazo').fill(reason);
  if (mode === 'accept') await dialog.locator('.dialog-actions button').first().click();
  else if (mode === 'cancel') await dialog.getByRole('button', { name: 'Cancelar' }).click();
  else await page.keyboard.press('Escape');
  await dialog.waitFor({ state: 'detached' });
  await page.waitForTimeout(mode === 'accept' ? 400 : 150);
  return { dialog: text, sent: requests.slice(first).filter(r => r.method !== 'GET') };
}

const body = sent => {
  const { requestId, ...rest } = sent.body;
  assert.match(requestId ?? 'sin', /^[0-9a-f-]{36}$|^sin$/);
  return rest;
};
// Marca solo las casillas indicadas (por ID de cuenta) y deja sin marcar el resto.
const pickEditors = async (page, values) => {
  for (const box of await page.locator('[name=editor]').all()) await box.setChecked(values.includes(await box.inputValue()));
};
const checkedEditors = page => page.locator('.editor-item:has(input:checked) .editor-name').allTextContents();
const filterChip = (page, name) => page.locator('[aria-label="Filtrar etapa"] [role=radio]').filter({ hasText: name });
const resetChapterKeepFilter = async page => {
  await page.click('.chapter[value=cap1]');
  await page.getByRole('button', { name: 'Aprobar solicitud' }).waitFor();
};
const resetChapter = async page => {
  await page.click('.chapter[value=cap1]');
  await page.locator('[name=editor]').first().waitFor();
};

async function production(page, fixture) {
  const [{ basis, requests }] = fixture.data.chapters;
  const approve = () => page.getByRole('button', { name: 'Aprobar solicitud' }).click();
  const save = () => page.getByRole('button', { name: 'Guardar etapa y editores' }).click();
  await check('P-01 aprobar cancelando no envía y conserva la selección', async () => {
    await pickEditors(page, ['ana']);
    const cancel = await attemptDialog(page, fixture, 'cancel', approve);
    assert.deepEqual(cancel.sent, []);
    assert.deepEqual(await checkedEditors(page), ['Ana Peña']);
    await page.waitForFunction(() => document.activeElement?.textContent === 'Aprobar solicitud');
    assert.match(cancel.dialog, /Revisión/);
    assert.match(cancel.dialog, /Órbita/);
    assert.match(cancel.dialog, /Con edición quedan los editores ya guardados\s+Luz Díaz · edición/);
    assert.match(cancel.dialog, /no se guardarán/);
  });
  await check('P-01 aprobar envía los editores guardados y no la marca sin aplicar', async () => {
    const accepted = await attemptDialog(page, fixture, 'accept', approve);
    assert.equal(accepted.sent.length, 1);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 1, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'review', editors: ['luz'], request: 'sol1' });
    assert.deepEqual(basis.workflow, { version: 2, stage: 'review', editors: ['luz'] });
    assert.equal(requests[0].status, 'approved');
  });
  await check('P-02 tras aprobar se actualizan etapa y pendientes del selector y se conserva el contexto', async () => {
    await page.waitForFunction(() => /Revisión$/.test(document.querySelector('.chapter[value=cap1]')?.textContent ?? ''));
    assert.equal(await page.getAttribute('.chapter[aria-current]', 'value'), 'cap1');
    assert.equal(await page.inputValue('[name=stageFilter]'), '');
    assert.equal(await page.textContent('#page-title'), 'El faro');
    await page.waitForFunction(() => document.activeElement?.name === 'chapter');
  });
  await check('P-01 editor ausente y homónimos se distinguen y se conservan al aprobar', async () => {
    basis.workflow.editors = ['luz', 'baja-9999', 'retirado'];
    fixture.data.users.push({ sub: 'ana2', display_name: 'Ana Peña', email: 'ana2@example.test', active: true, role: 'editor', verified_at: 1797500000 });
    requests.push({ id: 'sol2', status: 'pending', target: 'preliminary', reason: 'Siguiente etapa.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    // El equipo cambió fuera de esta pantalla: Actualizar vuelve a pedir los editores del proyecto (P-08).
    await page.click('#refresh');
    await page.waitForTimeout(500);
    await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
    await resetChapter(page);
    const labels = await page.locator('.editor-item .editor-name').allTextContents();
    assert.deepEqual(labels, ['Luz Díaz', 'Ana Peña · cuenta …ana', 'Ana Peña · cuenta …ana2', 'Cuenta no disponible …9999', 'Rosa Gil · ya no es editor']);
    assert.deepEqual(await checkedEditors(page), ['Luz Díaz', 'Cuenta no disponible …9999', 'Rosa Gil · ya no es editor']);
    assert.deepEqual(await page.locator('.editor-item .editor-role').allTextContents(), [' · edición', ' · edición', ' · edición', 'Ya no está en el equipo', 'Ya no está en el equipo']);
    const accepted = await attemptDialog(page, fixture, 'accept', approve);
    assert.match(accepted.dialog, /Preliminar/);
    assert.match(accepted.dialog, /Luz Díaz[\s\S]*Cuenta no disponible …9999[\s\S]*Rosa Gil · ya no es editor/);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 2, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'preliminary', editors: ['luz', 'baja-9999', 'retirado'], request: 'sol2' });
  });
  await check('P-01 guardar etapa y editores confirma altas y bajas, cancelar no envía', async () => {
    await resetChapter(page);
    await pickEditors(page, ['ana', 'ana2']);
    const cancel = await attemptDialog(page, fixture, 'cancel', save);
    assert.deepEqual(cancel.sent, []);
    assert.match(cancel.dialog, /Se agregan Ana Peña · cuenta …ana y Ana Peña · cuenta …ana2\./);
    assert.match(cancel.dialog, /Se quitan Luz Díaz, Cuenta no disponible …9999 y Rosa Gil · ya no es editor\./);
    assert.deepEqual(await checkedEditors(page), ['Ana Peña · cuenta …ana', 'Ana Peña · cuenta …ana2']);
    const accepted = await attemptDialog(page, fixture, 'accept', save);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 3, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'preliminary', editors: ['ana', 'ana2'], reason: '' });
    await page.waitForFunction(() => document.activeElement?.textContent === 'Guardar etapa y editores');
  });
  await check('P-01 aprobar sin editores guardados envía [] y rechazar envía el cuerpo esperado', async () => {
    basis.workflow.editors = [];
    requests.push({ id: 'sol3', status: 'pending', target: 'final', reason: 'Cierre.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    await resetChapter(page);
    await pickEditors(page, ['ana']);
    const accepted = await attemptDialog(page, fixture, 'accept', approve);
    assert.match(accepted.dialog, /Sin editores asignados\./);
    assert.match(accepted.dialog, /no se guardarán/);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 4, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'final', editors: [], request: 'sol3' });
    requests.push({ id: 'sol4', status: 'pending', target: 'draft', reason: 'Volver.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    await resetChapter(page);
    const reject = () => page.getByRole('button', { name: 'Rechazar con motivo' }).click();
    // Accesibilidad del diálogo: Esc cancela y el foco vuelve al botón; el foco no sale con Tab; sin motivo no se rechaza.
    const escaped = await attemptDialog(page, fixture, 'escape', reject);
    assert.deepEqual(escaped.sent, []);
    await page.waitForFunction(() => document.activeElement?.textContent === 'Rechazar con motivo');
    await reject();
    const dialog = page.getByRole('dialog');
    await dialog.waitFor();
    assert.notEqual(await dialog.getAttribute('aria-labelledby'), null);
    for (let i = 0; i < 6; i++) {
      await page.keyboard.press(i % 2 ? 'Shift+Tab' : 'Tab');
      assert.equal(await page.evaluate(() => document.activeElement.closest('section.dialog') !== null), true, 'foco fuera del diálogo');
    }
    const before = requests.length;
    await dialog.getByRole('button', { name: 'Rechazar solicitud' }).click();
    assert.equal(await dialog.count(), 1, 'sin motivo no se cierra');
    assert.equal(requests.slice(before).filter(r => r.method !== 'GET').length, 0);
    await page.keyboard.press('Escape');
    await dialog.waitFor({ state: 'detached' });
    const cancelled = await attemptDialog(page, fixture, 'cancel', reject, { reason: 'No procede.' });
    assert.deepEqual(cancelled.sent, []);
    assert.equal(requests.find(r => r.id === 'sol4').status, 'pending');
    const rejected = await attemptDialog(page, fixture, 'accept', reject, { reason: 'No procede.' });
    assert.deepEqual(body(rejected.sent[0]), { expectedWorkflowVersion: 5, expectedRevision: 3, expectedHash: 'ensayo-3',
      editors: [], reason: 'No procede.', request: 'sol4' });
    assert.equal(requests.find(r => r.id === 'sol4').status, 'rejected');
    await page.waitForFunction(() => !/solicitud/.test(document.querySelector('.chapter[value=cap1]')?.textContent ?? ''));
    assert.match(await page.textContent('.chapter[value=cap1]'), /Final$/);
  });
  await check('P-02 el capítulo sigue elegido aunque su etapa ya no coincida con el filtro', async () => {
    await filterChip(page, 'Final').click();
    await page.click('.chapter[value=cap1]');
    requests.push({ id: 'sol5', status: 'pending', target: 'preliminary', reason: 'Ajuste.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    await resetChapterKeepFilter(page);
    await attemptDialog(page, fixture, 'accept', approve);
    await page.waitForFunction(() => /Preliminar$/.test(document.querySelector('.chapter[value=cap1]')?.textContent ?? ''));
    assert.equal(await page.inputValue('[name=stageFilter]'), 'final');
    assert.equal(await page.getAttribute('.chapter[aria-current]', 'value'), 'cap1');
    assert.match(await page.textContent('#content .paper'), /Preliminar/);
  });
  await check('P3b filtros con recuento y destino como opciones con las cuatro etapas', async () => {
    assert.match(await filterChip(page, 'Todas').innerText(), /\d/);
    assert.deepEqual(await page.locator('[aria-label="Etapa de destino"] [role=radio] .choice-label').allTextContents(), ['Borrador', 'Preliminar', 'Revisión', 'Final']);
    assert.equal(await page.locator('[aria-label="Etapa de destino"] [aria-checked=true]').count(), 1);
    assert.equal(await page.locator('select[name=stageFilter], select[multiple]').count(), 0);
    assert.ok(await page.locator('#content .stage-chip svg').count() > 0);
  });
  await check('Paridad de etiquetas con app/Core/DistinctLabels.cs', () => {
    const source = readFileSync(new URL('../assets/admin-ui/labels.js', import.meta.url), 'utf8');
    const start = source.indexOf('export const safeLabel'), end = source.indexOf('// Equipo de editores');
    const { distinctLabels, idSuffixes } = new Function(source.slice(start, end).replaceAll('export ', '') + '; return { distinctLabels, idSuffixes };')();
    // Esperados calculados a mano siguiendo DistinctLabels.For y Suffixes (no se ejecutó la implementación C#).
    const rows = [['a@b.com', 'u1'], ['', 'u2'], ['Sin nombre', 'u3'], ['Ana', 'xx-aaaa1234'], ['Ana', 'yy-bbbb1234'],
      ['Eva', 'dup1'], ['Eva', 'dup1'], ['Luz', 'luz1']].map(([name, id]) => ({ name, id }));
    assert.deepEqual(distinctLabels(rows), ['Sin nombre · cuenta …u1', 'Sin nombre · cuenta …u2', 'Sin nombre',
      'Ana · cuenta …a1234', 'Ana · cuenta …b1234', 'Eva · cuenta …dup1', 'Eva · cuenta …dup1 (2)', 'Luz']);
    assert.deepEqual(idSuffixes(['x@y.com', 'abcdef']), ['#1', '…cdef']);
  });
}

async function invitations(page, fixture) {
  const submit = () => page.locator('#content button[type=submit]').click();
  const fill = async (email, role) => {
    await page.click('#create');
    await page.fill('[name=email]', email);
    await page.selectOption('[name=role]', role);
  };
  await check('P-05 invitar de nuevo a un correo avisa y cancelar no envía', async () => {
    await fill(sections.invitations, 'editor');
    const cancel = await attempt(page, fixture, false, submit, '/invitations');
    assert.deepEqual(cancel.sent, []);
    assert.match(cancel.dialog, /Ahora\s+Lector · vence el/);
    assert.match(cancel.dialog, /Después\s+Editor · vence el/);
    assert.match(cancel.dialog, /30 días vuelve a empezar/);
    assert.equal(await page.inputValue('[name=email]'), sections.invitations);
    assert.equal(await page.inputValue('[name=role]'), 'editor');
    const accepted = await attempt(page, fixture, true, submit, '/invitations');
    assert.deepEqual(accepted.sent.map(r => r.body), [{ email: sections.invitations, role: 'editor' }]);
  });
  await check('P-05 un correo nuevo no pide confirmación', async () => {
    await fill('nuevo@example.test', 'reader');
    const accepted = await attempt(page, fixture, true, submit, '/invitations');
    assert.equal(accepted.dialog, '');
    assert.equal(accepted.sent.length, 1);
  });
  await check('P-05 administrador conserva su aviso además del reemplazo', async () => {
    await fill(sections.invitations, 'administrator');
    const accepted = await attempt(page, fixture, true, submit, '/invitations');
    assert.match(accepted.dialog, /administrador de todo el estudio/);
    assert.match(accepted.dialog, /Ahora\s+Editor · vence el/);
    assert.equal(accepted.sent.length, 1);
  });
}

async function permissions(page, fixture) {
  const save = () => page.getByRole('button', { name: 'Guardar permiso' }).click();
  const change = async role => {
    await page.selectOption('[name=role]', role);
  };
  await check('P-13 bajar de rol confirma con cuenta, proyecto y recuperación; cancelar no envía', async () => {
    await change('reader');
    const cancel = await attempt(page, fixture, false, save, '/permission');
    assert.deepEqual(cancel.sent, []);
    for (const text of ['Luz Díaz', 'Órbita', 'Rol anterior: Editor.', 'Rol nuevo: Lector.', 'vuelve a asignar']) assert.ok(cancel.dialog.includes(text), text);
    assert.equal(await page.inputValue('[name=role]'), 'reader');
    const accepted = await attempt(page, fixture, true, save, '/permission');
    assert.deepEqual(accepted.sent.map(r => r.body), [{ projectId: 'orbita', sub: 'luz', role: 'reader' }]);
  });
  await check('P-13 subir de rol no pide confirmación nueva', async () => {
    await change('editor');
    const accepted = await attempt(page, fixture, true, save, '/permission');
    assert.equal(accepted.dialog, '');
    assert.deepEqual(accepted.sent.map(r => r.body), [{ projectId: 'orbita', sub: 'luz', role: 'editor' }]);
  });
  await check('P-13 retirar el permiso dice cuenta y proyecto; cancelar no envía', async () => {
    await change('');
    const cancel = await attempt(page, fixture, false, save, '/permission');
    assert.deepEqual(cancel.sent, []);
    for (const text of ['Luz Díaz', 'Órbita', 'Rol anterior: Editor.', 'Rol nuevo: ninguno.', 'vuelve a asignar']) assert.ok(cancel.dialog.includes(text), text);
    const accepted = await attempt(page, fixture, true, save, '/permission');
    assert.deepEqual(accepted.sent.map(r => r.body), [{ projectId: 'orbita', sub: 'luz', role: null }]);
  });
}

async function scenario(browser, name, faults, test, { slow = false } = {}) {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, serviceWorkers: 'block', timezoneId: 'America/Mexico_City', locale: 'es-MX' });
  page.setDefaultTimeout(5000);
  const errors = [];
  let fixture;
  try {
    fixture = await installAdmin(page, { errors, faults: { ...faults } });
    await page.goto(origin + '/admin');
    await test(page, fixture);
    assert.deepEqual(errors, [], 'errores inesperados');
    if (!slow) assert.ok(fixture.expected.length > 0, 'el fallo provocado no llegó a ocurrir');
    report('PASS', 'fallo ' + name);
  } catch (error) {
    report('FAILED', 'fallo ' + name + ' · ' + error.message.split('\n')[0]);
  } finally {
    if (fixture) requestLog('fallo-' + name.slice(0, 12), fixture.requests);
    await page.close();
  }
}

const counts = page => page.locator('.overview-grid strong').allTextContents();
const retry = page => page.getByRole('button', { name: 'Reintentar' });
async function section(page, key) {
  await openMenu(page);
  await page.click('[data-section="' + key + '"]');
  await page.waitForSelector('[data-section="' + key + '"][aria-current="page"]', { state: 'attached' });
}

async function appearance(browser) {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, serviceWorkers: 'block', locale: 'es-MX', colorScheme: 'dark' });
  page.setDefaultTimeout(5000);
  const requests = [];
  page.on('request', r => { if (!r.url().includes('/admin')) requests.push(r.method() + ' ' + new URL(r.url()).pathname); });
  const root = () => page.evaluate(() => [...document.documentElement.classList].filter(name => name !== 'tema-fade').sort().join(' '));
  const color = name => page.evaluate(n => getComputedStyle(document.documentElement).getPropertyValue(n).trim().toUpperCase(), name);
  try {
    await installAdmin(page, { empty: false, errors: [], faults: {} });
    await page.goto(origin + '/admin');
    await page.locator('#account-name').waitFor();
    await check('PT sin preferencia guardada: Sistema (oscuro del equipo) y Lavanda', async () => {
      assert.equal(await root(), 'e-lavanda t-oscuro');
      assert.equal(await color('--accent'), '#C9ACFA');
    });
    await check('PT Sistema sigue prefers-color-scheme en caliente', async () => {
      await page.emulateMedia({ colorScheme: 'light' });
      await page.waitForFunction(() => document.documentElement.classList.contains('t-claro'));
      assert.equal(await color('--bg'), '#F6F5F9');
      assert.equal(await color('--accent'), '#6C45C4');
      await page.emulateMedia({ colorScheme: 'dark' });
      await page.waitForFunction(() => document.documentElement.classList.contains('t-oscuro'));
    });
    await check('PT el menú de cuenta cambia tema y énfasis, y los guarda solo en localStorage', async () => {
      const before = requests.length;
      await page.click('#account-menu');
      await page.locator('#account-panel').waitFor();
      await page.getByRole('radio', { name: 'Claro' }).click();
      await page.getByRole('radio', { name: 'Coral' }).click();
      assert.equal(await root(), 'e-coral t-claro');
      assert.equal(await color('--accent'), '#B2441F');
      assert.equal(await page.getByRole('radio', { name: 'Claro' }).getAttribute('aria-checked'), 'true');
      assert.equal(await page.evaluate(() => localStorage.getItem('infinity-admin-tema') + '/' + localStorage.getItem('infinity-admin-enfasis')), 'claro/coral');
      assert.equal(await page.evaluate(() => sessionStorage.getItem('infinity-admin-tema')), null);
      assert.deepEqual(requests.slice(before), [], 'cambiar la apariencia no debe pedir nada al servidor');
      await page.keyboard.press('Escape');
      await page.locator('#account-panel').waitFor({ state: 'hidden' });
      assert.equal(await page.locator('#account-menu:focus').count(), 1);
    });
    await check('PT la preferencia se aplica antes del primer pintado al recargar', async () => {
      await page.addInitScript(() => {
        new MutationObserver((_, observer) => {
          if (!document.body) return;
          window.claseAlCrearBody = document.documentElement.className.trim().split(/\s+/).sort().join(' ');
          observer.disconnect();
        }).observe(document, { childList: true, subtree: true });
      });
      await page.reload();
      await page.locator('#account-name').waitFor();
      assert.equal(await page.evaluate(() => window.claseAlCrearBody), 'e-coral t-claro');
    });
    await check('PT con menos movimiento no hay animaciones ni transiciones', async () => {
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await page.click('#account-menu');
      const motion = await page.evaluate(() => {
        const style = getComputedStyle(document.getElementById('account-panel'));
        return style.animationName + '|' + getComputedStyle(document.querySelector('#account-menu')).transitionDuration;
      });
      assert.equal(motion, 'none|0s');
      await page.keyboard.press('Escape');
    });
  } catch (error) {
    report('FAILED', 'PT apariencia ' + error.message);
  } finally {
    await page.close();
  }
}

async function layout(browser) {
  const open = async (viewport, hash) => {
    const page = await browser.newPage({ viewport, serviceWorkers: 'block', locale: 'es-MX', timezoneId: 'America/Mexico_City' });
    page.setDefaultTimeout(5000);
    const fixture = await installAdmin(page, { empty: false, errors: [], faults: {} });
    await page.goto(origin + '/admin#' + hash);
    await page.locator('#status').getByText(/Datos actualizados a las \d\d:\d\d/).waitFor({ state: 'attached' });
    return { page, fixture };
  };
  await check('P-04 datos antiguos de solo lectura hasta revalidar y borrado al perder acceso', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'invitations');
    try {
      const path = '/v1/admin/invitations';
      const time = (await page.innerText('#status')).slice(-5);
      fixture.faults[path] = { offline: true };
      await page.click('#refresh');
      await page.waitForSelector('#stale-list');
      assert.ok((await page.innerText('#stale')).includes(time));
      assert.match(await page.innerText('#stale-list'), /sol@example.test/);
      assert.equal(await page.locator('#work-area').evaluate(area => area.inert), true);
      await page.locator('#content form').evaluate(form => form.requestSubmit());
      assert.equal(fixture.requests.filter(req => req.method !== 'GET').length, 0);
      delete fixture.faults[path];
      await retry(page).click();
      await page.waitForSelector('#records button');
      assert.equal(await page.locator('#work-area').evaluate(area => area.inert), false);
      fixture.faults[path] = { offline: true };
      await page.click('#refresh');
      await page.waitForSelector('#stale-list');
      fixture.faults[path] = { status: 403, error: 'forbidden' };
      await retry(page).click();
      await page.getByRole('button', { name: 'Volver a Inicio' }).waitFor();
      assert.doesNotMatch(await page.textContent('body'), /sol@example.test/);
      assert.equal(await page.locator('#stale-list').count(), 0);
    } finally { await page.close(); }
  });
  await check('P-04 sin red no se pierde lo escrito y un 403 al guardar no borra la sección', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'invitations');
    try {
      const path = '/v1/admin/invitations';
      await page.click('#create');
      await page.fill('[name=email]', 'nueva@example.test');
      fixture.faults['GET ' + path] = { offline: true };
      await page.click('#refresh');
      await page.waitForSelector('#stale:not([hidden])');
      delete fixture.faults['GET ' + path];
      await retry(page).click();
      await page.waitForSelector('#stale', { state: 'hidden' });
      assert.equal(await page.locator('section.dialog').count(), 0);
      assert.equal(await page.inputValue('[name=email]'), 'nueva@example.test');
      fixture.faults['POST ' + path] = { status: 403, error: 'drive_folder_write_denied' };
      await page.locator('#content button[type=submit]').click();
      await page.locator('#status.negative').waitFor();
      assert.equal(await page.inputValue('[name=email]'), 'nueva@example.test');
      assert.equal(await page.getByRole('button', { name: 'Volver a Inicio' }).count(), 0);
    } finally { await page.close(); }
  });
  await check('P-04 sin red en etapas conserva la ficha y al cerrar sesión borra lista y editores', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    try {
      await page.waitForSelector('.editor-item');
      fixture.faults['/v1/production'] = { offline: true };
      await page.click('#refresh');
      await page.waitForSelector('#stale');
      assert.match(await page.innerText('#content'), /Luz Díaz/);
      assert.equal(await page.locator('#work-area').evaluate(area => area.inert), true);
      await page.click('#account-menu');
      await page.click('#logout');
      await page.waitForSelector('#login');
      assert.doesNotMatch(await page.textContent('body'), /Luz Díaz|El faro|Órbita/);
    } finally { await page.close(); }
  });
  await check('P-01 historial solo con decisiones, varias solicitudes y una obsoleta', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    try {
      const { requests } = fixture.data.chapters[0];
      requests.push({ ...requests[0], id: 'vieja', version: 0 });
      for (const status of ['approved', 'rejected', 'canceled', 'superseded']) {
        requests.push({ ...requests[0], id: status, status, decidedBy: 'ana', decidedAt: 1797500000000 });
      }
      await page.click('#refresh');
      await page.waitForSelector('.request-stale');
      assert.equal(await page.locator('.request-card').count(), 2);
      assert.equal(await page.getByRole('button', { name: 'Aprobar solicitud' }).count(), 1);
      assert.equal(await page.getByRole('button', { name: 'Rechazar con motivo' }).count(), 2);
      assert.equal(await page.locator('.decisions>div').count(), 2);
      assert.match(await page.innerText('.decisions'), /Ana Peña aprobó/);
      assert.match(await page.innerText('.decisions'), /Ana Peña rechazó/);
    } finally { await page.close(); }
  });
  await check('P-05 revocar y cambiar acceso respetan Escape y restauran el foco', async () => {
    for (const [hash, label] of [['invitations', 'Revocar invitación'], ['users', 'Guardar acceso']]) {
      const { page, fixture } = await open({ width: 1440, height: 900 }, hash);
      try {
        if (hash === 'users') await page.selectOption('[name=role]', 'reader');
        const result = await attemptDialog(page, fixture, 'escape', () => page.getByRole('button', { name: label }).click());
        assert.deepEqual(result.sent, []);
        assert.match(result.dialog, /@example.test/);
        assert.equal(await page.innerText('button:focus'), label);
      } finally { await page.close(); }
    }
  });
  await check('P-06 cambios sin guardar: navegar, elegir otra ficha y actualizar no los pierden sin avisar', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'users');
    try {
      await page.locator('#records button').filter({ hasText: 'Luz Díaz' }).click();
      const name = page.locator('#content input[name=name]');
      await name.fill('Nombre a medias');
      await page.click('[data-section=projects]');
      const dialog = page.getByRole('dialog', { name: /Descartar/ });
      await dialog.waitFor();
      await dialog.getByRole('button', { name: 'Seguir editando' }).click();
      await dialog.waitFor({ state: 'detached' });
      assert.equal(await page.locator('[data-section=users][aria-current=page]').count(), 1);
      assert.equal(await page.evaluate(() => location.hash), '#users');
      assert.equal(await name.inputValue(), 'Nombre a medias');
      const before = fixture.requests.length;
      await page.click('#refresh');
      await page.locator('#status').getByText('sigue sin guardar').waitFor();
      assert.equal(await name.inputValue(), 'Nombre a medias');
      assert.ok(fixture.requests.slice(before).some(r => r.path === '/v1/admin/users'), 'actualizar debe consultar los datos');
      await page.locator('#records button').filter({ hasText: 'Ana Peña' }).click();
      await dialog.waitFor();
      await page.keyboard.press('Escape');
      await dialog.waitFor({ state: 'detached' });
      assert.equal(await name.inputValue(), 'Nombre a medias');
      const sent = fixture.requests.length;
      await page.locator('#records button').filter({ hasText: 'Ana Peña' }).click();
      await dialog.getByRole('button', { name: 'Descartar cambios' }).click();
      await page.waitForFunction(() => document.querySelector('#content input[name=name]')?.value === 'Ana Peña');
      assert.equal(fixture.requests.slice(sent).filter(r => r.method !== 'GET').length, 0, 'descartar no escribe nada');
      await page.click('[data-section=projects]');
      await page.waitForSelector('[data-section=projects][aria-current=page]');
      assert.equal(await page.getByRole('dialog').count(), 0, 'sin cambios no se pregunta');
    } finally { await page.close(); }
  });
  await check('P4b-a tocar la fila ya abierta con la ficha sucia no la reconstruye (también en móvil)', async () => {
    const { page } = await open({ width: 390, height: 844 }, 'users');
    try {
      await page.locator('#records button').filter({ hasText: 'Luz Díaz' }).click();
      const name = page.locator('#content input[name=name]');
      await name.fill('Nombre a medias');
      await page.getByRole('button', { name: 'Volver a la lista' }).click();
      await page.locator('#records button').filter({ hasText: 'Luz Díaz' }).click();
      await page.waitForTimeout(300);
      assert.equal(await page.getByRole('dialog').count(), 0);
      assert.equal(await page.locator('#content').isVisible(), true);
      assert.equal(await name.inputValue(), 'Nombre a medias');
    } finally { await page.close(); }
  });
  await check('P4b-b Actualizar con la ficha de Producción sucia no deja lecturas colgadas', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    try {
      await page.locator('.production-title').getByText('Órbita').waitFor();
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      await page.click('.rollout summary');
      await page.locator('[name=draft]').click();
      fixture.faults['GET /v1/projects/orbita/documents/cap1/workflow'] = { delayMs: 700 };
      await page.click('.chapter[value=cap1]');
      await page.click('#refresh');
      await page.locator('[name=editor]').first().waitFor({ timeout: 8000 });
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      assert.equal(await page.locator('#content .negative').count(), 0);
      assert.equal(await page.getByText('Consultando etapa y solicitudes…').count(), 0);
    } finally { await page.close(); }
  });
  await check('P4b-c Esc cierra el diálogo aunque se haya hecho clic en el fondo, y el foco vuelve al diálogo', async () => {
    const { page } = await open({ width: 1440, height: 900 }, 'production');
    try {
      await page.locator('.production-title').getByText('Órbita').waitFor();
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      await page.click('.chapter[value=cap1]');
      await page.getByRole('button', { name: 'Rechazar con motivo' }).click();
      const dialog = page.getByRole('dialog');
      await dialog.waitFor();
      await page.mouse.click(5, 5);
      assert.equal(await page.evaluate(() => document.activeElement.closest('section.dialog') !== null), true);
      await page.evaluate(() => document.body.focus());
      await page.keyboard.press('Escape');
      await dialog.waitFor({ state: 'detached' });
    } finally { await page.close(); }
  });
  await check('P4b-d el motivo de rechazo en blanco no pasa y se envía recortado; hay textos para los códigos nuevos', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    try {
      await page.locator('.production-title').getByText('Órbita').waitFor();
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      await page.click('.chapter[value=cap1]');
      await page.getByRole('button', { name: 'Rechazar con motivo' }).click();
      const dialog = page.getByRole('dialog');
      await dialog.waitFor();
      await dialog.getByLabel('Motivo del rechazo').fill('    ');
      const before = fixture.requests.length;
      await dialog.getByRole('button', { name: 'Rechazar solicitud' }).click();
      assert.equal(await dialog.count(), 1);
      assert.equal(fixture.requests.length, before);
      await dialog.getByLabel('Motivo del rechazo').fill('  No procede.  ');
      await dialog.getByRole('button', { name: 'Rechazar solicitud' }).click();
      await dialog.waitFor({ state: 'detached' });
      await page.waitForTimeout(300);
      const sent = fixture.requests.filter(r => r.method === 'POST' && r.path.endsWith('/reject'));
      assert.equal(sent.length, 1);
      assert.equal(sent[0].body.reason, 'No procede.');
      const source = readFileSync(new URL('../assets/admin-ui/core.js', import.meta.url), 'utf8');
      for (const code of ['decision_reason_required', 'invalid_role', 'invalid_permission', 'invalid_user_profile']) assert.match(source, new RegExp(code + ": '"));
    } finally { await page.close(); }
  });
  await scenario(browser, 'decision_reason_required se explica', { 'POST /v1/projects/orbita/documents/cap1/workflow/reject': { status: 400, error: 'decision_reason_required' } }, async page => {
    await section(page, 'production');
    await page.locator('.production-title').getByText('Órbita').waitFor();
    await page.click('.chapter[value=cap1]');
    await page.getByRole('button', { name: 'Rechazar con motivo' }).click();
    await page.getByRole('dialog').getByLabel('Motivo del rechazo').fill('Motivo.');
    await page.getByRole('dialog').getByRole('button', { name: 'Rechazar solicitud' }).click();
    await page.locator('#status').getByText('Escribe el motivo de la decisión.').waitFor();
  });
  await check('P4b-e cambiar capítulo o filtro con editores sin guardar pide descartar', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    try {
      const other = structuredClone(fixture.data.chapters[0]);
      other.chapter.documentId = 'cap2';
      other.chapter.title = 'Otro capítulo';
      fixture.data.chapters.push(other);
      await page.click('#refresh');
      await page.waitForSelector('.chapter[value=cap2]');
      await page.locator('.production-title').getByText('Órbita').waitFor();
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      await page.click('.chapter[value=cap1]');
      await page.locator('[name=editor]').first().waitFor();
      await pickEditors(page, ['ana']);
      const dialog = page.getByRole('dialog', { name: /Descartar/ });
      await page.click('.chapter[value=cap2]');
      await dialog.waitFor();
      await dialog.getByRole('button', { name: 'Seguir editando' }).click();
      await dialog.waitFor({ state: 'detached' });
      assert.equal(await page.getAttribute('.chapter[aria-current]', 'value'), 'cap1');
      assert.deepEqual(await checkedEditors(page), ['Ana Peña']);
      await filterChip(page, 'Final').click();
      await dialog.waitFor();
      await dialog.getByRole('button', { name: 'Seguir editando' }).click();
      await dialog.waitFor({ state: 'detached' });
      assert.equal(await filterChip(page, 'Todas').getAttribute('aria-checked'), 'true');
      assert.equal(await page.inputValue('[name=stageFilter]'), '');
      await filterChip(page, 'Borrador').click();
      await dialog.getByRole('button', { name: 'Descartar cambios' }).click();
      await page.waitForFunction(() => !document.querySelector('[name=editor]'));
    } finally { await page.close(); }
  });
  await check('P4b-f el panel sigue funcionando si theme-boot.js no carga', async () => {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, serviceWorkers: 'block', locale: 'es-MX' });
    page.setDefaultTimeout(5000);
    const errors = [];
    try {
      await installAdmin(page, { empty: false, errors, faults: {} });
      await page.route('**/admin-ui/theme-boot.js', route => route.abort());
      await page.goto(origin + '/admin');
      await page.locator('#account-name').waitFor();
      await page.click('#account-menu');
      await page.locator('#account-panel').waitFor();
      await page.getByRole('radio', { name: 'Claro' }).click();
      assert.equal(await page.getByRole('radio', { name: 'Claro' }).getAttribute('aria-checked'), 'true');
      await page.keyboard.press('Escape');
      await page.locator('#account-panel').waitFor({ state: 'hidden' });
      assert.deepEqual(errors.filter(error => !/theme-boot|Failed to load/.test(error)), []);
    } finally { await page.close(); }
  });
  await check('P-07 sesión caducada al abrir: aviso persistente y foco en Google', async () => {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, serviceWorkers: 'block', locale: 'es-MX' });
    page.setDefaultTimeout(5000);
    try {
      await installAdmin(page, { empty: false, errors: [], faults: {} });
      await page.addInitScript(() => sessionStorage.setItem('infinity-admin-session', JSON.stringify({ token: 'viejo', sub: 'admin', name: 'Cuenta de ensayo', expiresAt: 1000 })));
      await page.goto(origin + '/admin');
      await page.locator('#login').waitFor({ state: 'visible' });
      await page.getByText('La sesión caducó. Inicia sesión de nuevo con Google.').waitFor();
      await page.waitForFunction(() => document.activeElement?.id === 'google-login');
      await page.waitForTimeout(400);
      assert.match(await page.textContent('#login-message'), /La sesión caducó/);
    } finally { await page.close(); }
  });
  await check('P-08 los editores del proyecto se piden una vez y de nuevo al actualizar; actualizar repetido no rompe la pantalla', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    try {
      await page.locator('.production-title').getByText('Órbita').waitFor();
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      const editorReads = () => fixture.requests.filter(r => r.path.endsWith('/workflow-editors')).length;
      await page.click('.chapter[value=cap1]');
      await page.locator('[name=editor]').first().waitFor();
      await filterChip(page, 'Borrador').click();
      await page.click('.chapter[value=cap1]');
      await page.locator('[name=editor]').first().waitFor();
      assert.equal(editorReads(), 1);
      await page.click('#refresh');
      await page.click('#refresh');
      await page.locator('#status').getByText(/Datos actualizados a las \d\d:\d\d/).waitFor({ state: 'attached' });
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      await page.click('.chapter[value=cap1]');
      await page.locator('[name=editor]').first().waitFor();
      assert.equal(editorReads(), 2);
    } finally { await page.close(); }
  });
  await check('P-14 Actividad: acciones y referencias en español, últimos 100 eventos y búsqueda por responsable y proyecto', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'events');
    try {
      fixture.data.events.push({ id: 'evt2', action: 'project.permission.updated', actor_sub: 'luz', target_sub: 'orbita:ana', at: 1797500100 },
        { id: 'evt3', action: 'algo.nuevo.sin.traducir', actor_sub: 'luz', target_sub: 'desconocido:otro:mas', at: 1797500200 });
      await page.click('#refresh');
      await page.locator('#records button').nth(2).waitFor();
      assert.match(await page.locator('#records').innerText(), /Últimos 100 eventos/);
      assert.equal(await page.locator('#records').getByText('algo.nuevo').count(), 0);
      await page.fill('#filter', 'Luz Díaz');
      assert.equal(await page.locator('#records button').count(), 2);
      await page.fill('#filter', 'Órbita');
      assert.equal(await page.locator('#records button').count(), 2);
      await page.fill('#filter', '');
      await page.locator('#records button').filter({ hasText: 'Permiso de proyecto actualizado' }).click();
      assert.match(await page.locator('#content').innerText(), /Órbita · Ana Peña/);
      assert.equal(await page.locator('#content').getByText('orbita:ana').count(), 0);
      await page.locator('#records button').filter({ hasText: 'Otra acción del estudio' }).click();
      assert.match(await page.locator('#content').innerText(), /Ya no está disponible/);
      assert.equal(await page.locator('#content').getByText('desconocido').count(), 0);
    } finally { await page.close(); }
  });
  await check('P-10 PC: lista y ficha se desplazan por separado y el pie queda a la vista', async () => {
    const { page } = await open({ width: 1440, height: 500 }, 'users');
    try {
      const overflow = await page.evaluate(() => [...document.querySelectorAll('#registry, #content')].map(node => getComputedStyle(node).overflowY).join(','));
      assert.equal(overflow, 'auto,auto');
      const box = await page.locator('footer.statusbar').boundingBox();
      assert.ok(box.y + box.height <= 500, 'el pie sale de la ventana');
      assert.equal(await page.locator('#back-to-list').isVisible(), false);
    } finally { await page.close(); }
  });
  await check('P-10 móvil: lista, ficha y volver conservan la consulta y el registro', async () => {
    const { page } = await open({ width: 390, height: 844 }, 'users');
    try {
      assert.equal(await page.locator('#registry').isVisible(), true);
      assert.equal(await page.locator('#content').isVisible(), false);
      await page.fill('#filter', 'ana');
      await page.locator('#records button').filter({ hasText: 'Ana Peña' }).click();
      assert.equal(await page.locator('#registry').isVisible(), false);
      assert.equal(await page.textContent('#page-title'), 'Ana Peña');
      await page.getByRole('button', { name: 'Volver a la lista' }).click();
      assert.equal(await page.locator('#registry').isVisible(), true);
      assert.equal(await page.inputValue('#filter'), 'ana');
      assert.equal(await page.locator('#records [aria-current=true]:focus').count(), 1);
    } finally { await page.close(); }
  });
  await check('P3 aprobar: aviso con icono y cierre, el aviso se va solo y la sección de etapa destella', async () => {
    const { page, fixture } = await open({ width: 1440, height: 900 }, 'production');
    fixture.answer.accept = true;
    try {
      await page.locator('.production-title').getByText('Órbita').waitFor();
      await page.waitForSelector('[name=draft]:enabled', { state: 'attached' });
      await page.click('.chapter[value=cap1]');
      await page.getByRole('button', { name: 'Aprobar solicitud' }).click();
      await page.locator('section.dialog .dialog-actions button').first().click();
      const notice = page.locator('#content .notice');
      await notice.waitFor();
      assert.match(await notice.innerText(), /Decisión de producción confirmada/);
      assert.equal(await page.locator('#content .stage-chip').count(), 1);
      assert.equal(await page.locator('#board .chapter.mv-destello').count(), 1);
      await notice.waitFor({ state: 'detached', timeout: 6000 });
    } finally { await page.close(); }
  });
}

async function failures(browser) {
  await scenario(browser, '401 sesión vencida lleva al inicio de sesión', { '/v1/admin/users': { status: 401 } }, async page => {
    await page.locator('#login').waitFor({ state: 'visible' });
    await page.getByText('Inicia sesión para continuar.').waitFor();
    await page.waitForFunction(() => document.activeElement?.id === 'google-login');
  });
  await scenario(browser, '403 sin rol de administrador lleva al inicio de sesión', { '/v1/admin/users': { status: 403 } }, async page => {
    await page.locator('#login').waitFor({ state: 'visible' });
    await page.getByText('Esta cuenta necesita el rol de administrador.').waitFor();
  });
  await scenario(browser, '403 permiso denegado en un bloque no vacía los demás', { '/v1/admin/invitations': { status: 403, error: 'forbidden' } }, async page => {
    await page.getByText('Esta cuenta no tiene permiso para consultar esto.').waitFor();
    assert.deepEqual(await counts(page), ['2', '1', '1', '—']);
    assert.equal(await retry(page).count(), 1);
  });
  await scenario(browser, '409 al aprobar muestra el aviso y conserva la ficha', { 'POST /v1/projects/orbita/documents/cap1/workflow/approve': { status: 409 } }, async page => {
    await section(page, 'production');
    await page.locator('.production-title').getByText('Órbita').waitFor();
    await page.click('.chapter[value=cap1]');
    await page.getByRole('button', { name: 'Aprobar solicitud' }).click();
    await page.locator('section.dialog .dialog-actions button').first().click();
    await page.locator('#status').getByText('Cambió la revisión del capítulo.', { exact: false }).waitFor();
    assert.equal(await page.getByRole('button', { name: 'Aprobar solicitud' }).count(), 1);
  });
  await scenario(browser, '429 en Usuarios se distingue de un vacío y se recupera con Reintentar', { '/v1/admin/users': { status: 429 } }, async (page, fixture) => {
    await section(page, 'users');
    await page.locator('.state-box').getByText('Hubo demasiados intentos.', { exact: false }).waitFor();
    assert.equal(await page.locator('#records').getByText('Sin registros').count(), 0);
    delete fixture.faults['/v1/admin/users'];
    await retry(page).first().click();
    await page.locator('#records button').filter({ hasText: 'Luz Díaz' }).waitFor();
  });
  await scenario(browser, '500 en un recurso de Inicio no vacía los demás y se reintenta', { '/v1/admin/projects': { status: 500 } }, async (page, fixture) => {
    await page.locator('.failed').getByText('No se pudo cargar').waitFor();
    assert.deepEqual(await counts(page), ['2', '—', '1', '1']);
    assert.ok(await page.getByText('Google Drive', { exact: true }).count() > 0);
    assert.equal(await retry(page).count(), 1);
    delete fixture.faults['/v1/admin/projects'];
    await retry(page).click();
    await page.waitForFunction(() => document.querySelectorAll('.overview-grid strong')[1]?.textContent === '1');
    assert.deepEqual(await counts(page), ['2', '1', '1', '1']);
  });
  await scenario(browser, 'sin red en Invitaciones no se presenta como vacío', { '/v1/admin/invitations': { offline: true } }, async (page, fixture) => {
    await section(page, 'invitations');
    await page.locator('.state-box').getByText('Sin conexión con Infinity Script.', { exact: false }).waitFor();
    assert.equal(await page.locator('#records').getByText('Sin registros').count(), 0);
    delete fixture.faults['/v1/admin/invitations'];
    await retry(page).first().click();
    await page.locator('#records button').filter({ hasText: 'sol@example.test' }).waitFor();
  });
  await scenario(browser, 'lentitud muestra Cargando y no Sin registros', { '/v1/admin/users': { delayMs: 1200 } }, async page => {
    await section(page, 'users');
    assert.equal(await page.locator('.state-box').innerText(), 'Cargando usuarios…');
    assert.equal(await page.locator('.skeleton').count(), 5);
    await page.locator('#records button').filter({ hasText: 'Luz Díaz' }).waitFor();
  }, { slow: true });
  await scenario(browser, 'parcial en Estado del estudio conserva los conteos y ofrece Reintentar', { '/v1/admin/drive/status': { status: 500 } }, async (page, fixture) => {
    await page.getByText('No se pudo consultar. Vuelve a intentarlo.').waitFor();
    assert.deepEqual(await counts(page), ['2', '1', '1', '1']);
    assert.equal(await retry(page).count(), 1);
    delete fixture.faults['/v1/admin/drive/status'];
    await retry(page).click();
    await page.getByText('drive@example.test').waitFor();
  });
}

// theme: preferencia guardada en el navegador antes de abrir el panel (sin etiqueta = la predeterminada).
async function run(browser, viewport, empty, theme) {
  const plain = viewport.width + 'x' + viewport.height + (empty ? '-vacio' : '-datos');
  const label = plain + (theme ? '-' + theme.tag : '');
  const page = await browser.newPage({ viewport, serviceWorkers: 'block', timezoneId: 'America/Mexico_City', locale: 'es-MX' });
  if (theme) await page.addInitScript(([mode, accent]) => {
    localStorage.setItem('infinity-admin-tema', mode);
    localStorage.setItem('infinity-admin-enfasis', accent);
  }, [theme.mode, theme.accent]);
  page.setDefaultTimeout(5000);
  let current = label;
  const errors = [];
  let fixture;
  try {
    const missing = process.env.ADMIN_UI_MISSING;
    fixture = await installAdmin(page, { empty, errors, faults: missing ? { [missing]: { status: 404 } } : {} });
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
      assert.deepEqual(await page.evaluate(() => [...document.querySelectorAll('html,body,main,article,aside,section,header,footer,.work-area,.chapter,.dialog')]
      .filter(node => node.clientWidth && node.scrollWidth > node.clientWidth + 1).map(node => node.id || node.className)), [], 'desborde horizontal');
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
      if (key === 'overview' && theme) {
        await openMenu(page);
        await page.click('#account-menu');
        await page.locator('#account-panel').waitFor();
        assert.equal(await page.getByRole('radio', { name: theme.mode === 'claro' ? 'Claro' : 'Oscuro' }).getAttribute('aria-checked'), 'true');
        await capture('menu-cuenta');
        await page.keyboard.press('Escape');
        await page.locator('#account-panel').waitFor({ state: 'hidden' });
      }
      if (!empty && viewport.width === 1440 && ['users', 'production', 'invitations', 'permissions'].includes(key)) {
        try {
          await observe(page, fixture, key);
        } catch (error) {
          report('FAILED', key + ' · no se reprodujo el recorrido: ' + error.message);
        }
      }
    }
  } catch (error) {
    report('FAILED', current + ' ' + error.message);
  } finally {
    if (fixture) requestLog(label, fixture.requests, plain);
    await page.close();
    for (const error of new Set(errors)) report('FAILED', label + ' ' + error);
  }
}

let browser;
try {
  browser = await chromium.launch({ channel: 'msedge', headless: true });
  console.log('Edge ' + browser.version());
  const screens = [{ width: 1440, height: 900 }, { width: 390, height: 844 }].map(async viewport => {
    for (const empty of [false, true]) await run(browser, viewport, empty);
    await run(browser, viewport, false, { tag: 'claro-coral', mode: 'claro', accent: 'coral' });
    await run(browser, viewport, false, { tag: 'oscuro-lavanda', mode: 'oscuro', accent: 'lavanda' });
  });
  await Promise.all([...screens, layout(browser), (async () => { await appearance(browser); await failures(browser); })()]);
} catch (error) {
  report('FAILED', error.message);
} finally {
  writeFileSync(join(output, 'checks.txt'), checks.join('\n') + '\n');
  await browser?.close();
}
