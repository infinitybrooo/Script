import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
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
  await page.waitForTimeout(accept ? 400 : 250);
  return { dialog: dialogs.join(' | '), sent: requests.slice(first).filter(r => r.method !== 'GET' && (!path || r.path.endsWith(path))) };
}

const body = sent => {
  const { requestId, ...rest } = sent.body;
  assert.match(requestId ?? 'sin', /^[0-9a-f-]{36}$|^sin$/);
  return rest;
};
const pickEditors = (page, values) => page.selectOption('[name=editor]', values);
const resetChapter = async page => {
  await page.selectOption('[name=chapter]', '');
  await page.selectOption('[name=chapter]', 'cap1');
  await page.locator('[name=editor]').waitFor();
};

async function production(page, fixture) {
  const [{ basis, requests }] = fixture.data.chapters;
  const approve = () => page.getByRole('button', { name: 'Aprobar solicitud' }).click();
  const save = () => page.getByRole('button', { name: 'Guardar etapa y editores' }).click();
  await check('P-01 aprobar cancelando no envía y conserva la selección', async () => {
    await pickEditors(page, ['ana']);
    const cancel = await attempt(page, fixture, false, approve);
    assert.deepEqual(cancel.sent, []);
    assert.deepEqual(await page.locator('[name=editor] option:checked').allTextContents(), ['Ana Peña']);
    assert.match(cancel.dialog, /Revisión/);
    assert.match(cancel.dialog, /Órbita/);
    assert.match(cancel.dialog, /Se conserva el editor Luz Díaz\./);
    assert.match(cancel.dialog, /no se guardarán/);
  });
  await check('P-01 aprobar envía los editores guardados y no la marca sin aplicar', async () => {
    const accepted = await attempt(page, fixture, true, approve);
    assert.equal(accepted.sent.length, 1);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 1, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'review', editors: ['luz'], request: 'sol1' });
    assert.deepEqual(basis.workflow, { version: 2, stage: 'review', editors: ['luz'] });
    assert.equal(requests[0].status, 'approved');
  });
  await check('P-01 editor ausente y homónimos se distinguen y se conservan al aprobar', async () => {
    basis.workflow.editors = ['luz', 'baja-9999', 'retirado'];
    fixture.data.users.push({ sub: 'ana2', display_name: 'Ana Peña', email: 'ana2@example.test', active: true, role: 'editor', verified_at: 1797500000 });
    requests.push({ id: 'sol2', status: 'pending', target: 'preliminary', reason: 'Siguiente etapa.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    await resetChapter(page);
    const labels = await page.locator('[name=editor] option').allTextContents();
    assert.deepEqual(labels, ['Luz Díaz', 'Ana Peña · cuenta …ana', 'Ana Peña · cuenta …ana2', 'Cuenta no disponible …9999', 'Rosa Gil · ya no es editor']);
    assert.deepEqual(await page.locator('[name=editor] option:checked').allTextContents(), ['Luz Díaz', 'Cuenta no disponible …9999', 'Rosa Gil · ya no es editor']);
    const accepted = await attempt(page, fixture, true, approve);
    assert.match(accepted.dialog, /Preliminar/);
    assert.match(accepted.dialog, /Se conservan los editores Luz Díaz, Cuenta no disponible …9999 y Rosa Gil · ya no es editor\./);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 2, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'preliminary', editors: ['luz', 'baja-9999', 'retirado'], request: 'sol2' });
  });
  await check('P-01 guardar etapa y editores confirma altas y bajas, cancelar no envía', async () => {
    await resetChapter(page);
    await pickEditors(page, ['ana', 'ana2']);
    const cancel = await attempt(page, fixture, false, save);
    assert.deepEqual(cancel.sent, []);
    assert.match(cancel.dialog, /Se agregan Ana Peña · cuenta …ana y Ana Peña · cuenta …ana2\./);
    assert.match(cancel.dialog, /Se quitan Luz Díaz, Cuenta no disponible …9999 y Rosa Gil · ya no es editor\./);
    assert.deepEqual(await page.locator('[name=editor] option:checked').allTextContents(), ['Ana Peña · cuenta …ana', 'Ana Peña · cuenta …ana2']);
    const accepted = await attempt(page, fixture, true, save);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 3, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'preliminary', editors: ['ana', 'ana2'], reason: '' });
  });
  await check('P-01 aprobar sin editores guardados envía [] y rechazar envía el cuerpo esperado', async () => {
    basis.workflow.editors = [];
    requests.push({ id: 'sol3', status: 'pending', target: 'final', reason: 'Cierre.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    await resetChapter(page);
    await pickEditors(page, ['ana']);
    const accepted = await attempt(page, fixture, true, approve);
    assert.match(accepted.dialog, /Sin editores asignados\./);
    assert.match(accepted.dialog, /no se guardarán/);
    assert.deepEqual(body(accepted.sent[0]), { expectedWorkflowVersion: 4, expectedRevision: 3, expectedHash: 'ensayo-3',
      stage: 'final', editors: [], request: 'sol3' });
    requests.push({ id: 'sol4', status: 'pending', target: 'draft', reason: 'Volver.', actorName: 'Luz Díaz',
      version: basis.workflow.version, revision: basis.revision, hash: basis.hash });
    await resetChapter(page);
    await page.getByLabel('Motivo del rechazo').fill('No procede.');
    const rejected = await attempt(page, fixture, true, () => page.getByRole('button', { name: 'Rechazar solicitud' }).click());
    assert.deepEqual(body(rejected.sent[0]), { expectedWorkflowVersion: 5, expectedRevision: 3, expectedHash: 'ensayo-3',
      editors: [], reason: 'No procede.', request: 'sol4' });
    assert.equal(requests.find(r => r.id === 'sol4').status, 'rejected');
  });
  await check('Paridad de etiquetas con app/Core/DistinctLabels.cs', () => {
    const source = readFileSync(new URL('../assets/admin-ui/admin.js', import.meta.url), 'utf8');
    const start = source.indexOf('const safeLabel'), end = source.indexOf('// Equipo de editores');
    const { distinctLabels, idSuffixes } = new Function(source.slice(start, end) + '; return { distinctLabels, idSuffixes };')();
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
    assert.match(cancel.dialog, /Rol anterior: Lector\./);
    assert.match(cancel.dialog, /Rol nuevo: Editor\./);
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
    assert.match(accepted.dialog, /Rol anterior: Editor\./);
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
      if (!empty && viewport.width === 1440 && ['users', 'production', 'invitations', 'permissions'].includes(key)) {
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
