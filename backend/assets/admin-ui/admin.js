import './apariencia.js';
import { actionName, api, button, cancelReads, clearLoginNotice, date, element, endSession, errors, failureBlock, failureText, fetchPaths, find, hasLoginNotice, hooks, icon, invitationStates, loginKey, message, navigate, paper, retryPaths, roles, sectionFromUrl, sections, sessionKey, showLogin, showWorkspace, state, status } from './core.js';
import { confirmDialog } from './dialog.js';
import { overview } from './overview.js';
import { userDetails } from './users.js';
import { projectDetails, projectForm, providerName } from './projects.js';
import { productionDetails } from './production.js';
import { permissionForm } from './permissions.js';
import { invitationDetails, invitationForm } from './invitations.js';
import { actorName, eventDetails, referenceName } from './events.js';

const required = {
  overview: [], users: ['users'], projects: ['projects'], permissions: ['permissions', 'users', 'projects'],
  production: ['projects', '/v1/production', '/v1/production/requests'], invitations: ['invitations'], events: ['events'],
};
const resources = {
  overview: ['users', 'projects', 'permissions', 'invitations', 'readiness', 'drive/status'],
  users: ['users'],
  projects: ['projects'],
  production: ['projects', 'users', '/v1/production', '/v1/production/requests'],
  permissions: ['permissions', 'users', 'projects'],
  invitations: ['invitations'],
  events: ['events', 'users', 'projects'],
};
// Cambios sin guardar: los formularios que la persona tocó desde que se dibujaron. Los datos nuevos no los reemplazan sin avisar.
const hasUnsaved = () => {
  for (const node of state.dirty) if (!node.isConnected) state.dirty.delete(node);
  return state.dirty.size > 0;
};
async function confirmDiscard() {
  if (!hasUnsaved()) return true;
  const answer = await confirmDialog({
    title: '¿Descartar los cambios sin guardar?', lines: ['Lo que escribiste en esta ficha todavía no se guardó.'],
    confirm: 'Descartar cambios', cancel: 'Seguir editando', tone: 'danger', mark: 'alert',
  });
  if (answer) state.dirty.clear();
  return Boolean(answer);
}
function markEdited(event) {
  const node = event.target.closest?.('form');
  if (node && find('content').contains(node)) state.dirty.add(node);
}
find('content').addEventListener('input', markEdited);
find('content').addEventListener('change', markEdited);
window.addEventListener('beforeunload', event => {
  if (state.session && hasUnsaved()) { event.preventDefault(); event.returnValue = ''; }
});

async function beginLogin() {
  try {
    clearLoginNotice();
    sessionStorage.removeItem(loginKey);
    const hex = bytes => Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('');
    const proof = hex(crypto.getRandomValues(new Uint8Array(32)));
    const proofHash = hex(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(proof))));
    const login = await api('/v1/mobile/start', 'POST', { proofHash, returnToAdmin: true });
    const destination = new URL(login.url);
    if (destination.origin !== 'https://accounts.google.com') throw new Error('oauth_destination');
    sessionStorage.setItem(loginKey, JSON.stringify({ id: login.id, proof }));
    location.assign(destination);
  } catch (error) {
    status(message(error), 'negative');
    find('google-login').disabled = false;
  }
}

async function finishLogin() {
  const pending = JSON.parse(sessionStorage.getItem(loginKey));
  if (!pending) throw Object.assign(new Error('login_expired'), { code: 'login_expired' });
  const auth = await api('/v1/mobile/poll', 'POST', { ...pending, retainResult: true });
  if (auth.pending) throw Object.assign(new Error('login_expired'), { code: 'login_expired' });
  state.session = { token: auth.session, expiresAt: auth.expiresAt, name: auth.user.displayName, sub: auth.user.sub };
  sessionStorage.setItem(sessionKey, JSON.stringify(state.session));
  sessionStorage.removeItem(loginKey);
  history.replaceState(null, '', '/admin' + location.hash);
  await api('/v1/mobile/ack', 'POST', pending).catch(() => {});
}

function selectSection() {
  if (!state.session) return;
  state.currentSection = sectionFromUrl();
  cancelReads();
  state.data = {};
  state.failures = {};
  state.selected = null;
  state.creating = false;
  state.detailOpen = false;
  find('filter').value = '';
  const section = sections[state.currentSection];
  find('breadcrumb').textContent = 'Estudio / ' + section.title;
  find('registry-title').textContent = section.title;
  find('registry').hidden = state.currentSection === 'overview';
  find('work-area').classList.toggle('single', state.currentSection === 'overview');
  find('create').hidden = !section.create;
  find('create').textContent = section.create || '';
  for (const item of find('navigation').querySelectorAll('button')) {
    if (item.dataset.section === state.currentSection) item.setAttribute('aria-current', 'page');
    else item.removeAttribute('aria-current');
  }
  refresh();
}

async function refresh(success = '') {
  const request = ++state.latestLoad;
  cancelReads();
  // Una actualización manual con una edición abierta trae los datos pero no reconstruye la ficha.
  const keepForm = !success && hasUnsaved();
  state.loading = true;
  status('Consultando el estudio…');
  if (!Object.keys(state.data).length && !Object.keys(state.failures).length) render();
  const results = await fetchPaths(resources[state.currentSection]);
  const failed = results.filter(result => result.error);
  if (request !== state.latestLoad && (state.session || !failed.length)) return;
  state.loading = false;
  if (!state.session) return status(failureText(failed[0].error), 'negative');
  state.data = {};
  state.failures = {};
  for (const result of results) {
    if (result.error) state.failures[result.path] = result.error;
    else state.data[result.path] = result.value;
  }
  render(keepForm && !failed.length);
  if (!failed.length) {
    status(success || state.driveReturn || (keepForm ? 'Datos actualizados. Lo que escribiste en la ficha sigue sin guardar.' : 'Datos actualizados'), success ? 'positive' : '');
    state.driveReturn = '';
  } else {
    status((success ? success + ' ' : '') + (failed.length === results.length ? failureText(failed[0].error) : 'Algunos datos no se pudieron consultar.'), 'negative');
  }
}

// Los registros y su texto de búsqueda se calculan una vez por consulta, no en cada pulsación (P-09).
let recordCache = { key: '', sources: [], records: [] };
function recordData() {
  const section = state.currentSection;
  const sources = [state.data[section === 'production' ? 'projects' : section], state.data.users, state.data.projects];
  if (recordCache.key === section && sources.every((source, i) => source === recordCache.sources[i])) return recordCache.records;
  const records = buildRecords();
  for (const record of records) record.text = searchText(record);
  recordCache = { key: section, sources, records };
  return records;
}

function buildRecords() {
  const records = state.data[state.currentSection === 'production' ? 'projects' : state.currentSection] || [];
  switch (state.currentSection) {
    case 'users': return records.map(r => ({ key: r.sub, name: r.display_name, caption: r.email, value: r }));
    case 'projects':
    case 'production': return records.map(r => ({ key: r.id, name: r.name, caption: providerName(r.provider), value: r }));
    case 'permissions': return records.map(r => ({ key: JSON.stringify([r.project_id, r.user_sub]), name: r.display_name, caption: r.project_name + ' · ' + roles[r.role], value: r }));
    case 'invitations': return records.map(r => ({ key: r.email, name: r.email, caption: invitationStates[r.status], value: r }));
    case 'events': return records.map(r => {
      const who = actorName(r);
      return { key: r.id, name: actionName(r.action), caption: date(r.at) + ' · ' + who, search: who + ' ' + referenceName(r), value: r };
    });
    default: return [];
  }
}

function renderRegistry(records) {
  const list = find('records');
  list.replaceChildren();
  const term = find('filter').value.trim().toLocaleLowerCase();
  const matches = records.filter(record => record.text.includes(term));
  find('create').disabled = !state.data[state.currentSection] || state.loading;
  const primary = state.currentSection === 'production' ? 'projects' : state.currentSection;
  if (state.failures[primary]) {
    const item = element('li', undefined, 'empty-records');
    item.append(element('span', failureText(state.failures[primary]), 'negative'), button('Reintentar', () => retryPaths([primary]), 'secondary'));
    list.append(item);
    return;
  }
  if (!matches.length) {
    const item = element('li', undefined, 'empty-records');
    if (state.loading) {
      // Esqueleto con brillo lento: lo único que se mueve solo.
      list.setAttribute('aria-busy', 'true');
      item.append(element('span', 'Cargando…'));
      for (let i = 0; i < 3; i++) item.append(element('span', undefined, 'skeleton'));
    } else item.append(icon('inbox'), element('span', term ? 'Sin resultados' : 'Sin registros'));
    list.append(item);
  }
  if (!state.loading) list.removeAttribute('aria-busy');
  if (state.currentSection === 'events' && records.length) {
    list.append(element('li', 'Últimos 100 eventos. Busca por responsable o proyecto.', 'note'));
  }
  const rows = document.createDocumentFragment();
  for (const record of matches) {
    const item = element('li');
    const trigger = element('button');
    trigger.type = 'button';
    rowRecords.set(trigger, record);
    trigger.append(element('span', record.name, 'record-title'), element('small', record.caption));
    if (record.key === state.selected && !state.creating) trigger.setAttribute('aria-current', 'true');
    item.append(trigger);
    rows.append(item);
  }
  list.append(rows);
}

// Un solo manejador para todas las filas: montar 1.000 botones con su propio manejador era lo más caro de cada pulsación.
const rowRecords = new WeakMap();
find('records').addEventListener('click', async event => {
  const record = rowRecords.get(event.target.closest('button'));
  if (!record) return;
  if ((record.key !== state.selected || state.creating) && !await confirmDiscard()) return;
  state.creating = false;
  state.selected = record.key;
  state.detailOpen = true;
  render();
  if (matchMedia('(max-width: 790px)').matches) find('content').focus();
  else find('records').querySelector('[aria-current=true]')?.focus();
});

// Una ficha que la búsqueda dejó fuera se ve pero no se puede usar; lo escrito se conserva.
const searchText = record => (record.name + ' ' + record.caption + ' ' + (record.search || '')).toLocaleLowerCase();

function syncExcluded() {
  const content = find('content');
  content.querySelector('.excluded-note')?.remove();
  const node = content.querySelector('.paper');
  if (!node || state.currentSection === 'overview') return;
  const term = find('filter').value.trim().toLocaleLowerCase();
  const records = recordData();
  const shown = !state.creating && records.some(record => record.key === state.selected);
  const excluded = shown && !records.find(record => record.key === state.selected).text.includes(term);
  for (const control of node.querySelectorAll('input, select, textarea, button')) {
    if (excluded && !control.disabled) {
      control.disabled = true;
      control.dataset.excluded = 'true';
    } else if (!excluded && control.dataset.excluded) {
      control.disabled = false;
      delete control.dataset.excluded;
    }
  }
  node.inert = excluded;
  if (excluded) content.prepend(element('p', 'Esta ficha no coincide con la búsqueda. Borra la búsqueda para volver a editarla.', 'note excluded-note'));
}

// En pantallas estrechas se ve la lista o la ficha, no las dos: lista -> ficha -> volver. Sin registros o con fallo se ven juntas.
function syncView() {
  const area = find('work-area');
  const hasRecords = state.currentSection !== 'overview' && recordData().length > 0 && !required[state.currentSection].some(path => state.failures[path]);
  area.dataset.view = !hasRecords ? 'both' : state.detailOpen ? 'detail' : 'list';
  find('back-to-list').hidden = !(state.detailOpen && hasRecords);
}

function render(keepForm = false) {
  if (keepForm) {
    renderRegistry(recordData());
    syncExcluded();
    syncView();
    return;
  }
  renderSection();
  syncExcluded();
  syncView();
}

function renderSection() {
  if (state.currentSection === 'overview') return overview();
  const records = recordData();
  if (!state.creating && !records.some(record => record.key === state.selected)) state.selected = records[0]?.key || null;
  renderRegistry(records);
  const blocked = required[state.currentSection].filter(path => state.failures[path]);
  if (blocked.length) return failureBlock(paper(sections[state.currentSection].title, 'No se pudo consultar esta sección.'), blocked);
  if (required[state.currentSection].some(path => !state.data[path])) return paper(sections[state.currentSection].title, state.loading ? 'Consultando el estudio…' : 'Usa Actualizar para volver a consultar esta sección.');
  if (state.creating) return { projects: projectForm, invitations: invitationForm, permissions: permissionForm }[state.currentSection]();
  const current = records.find(record => record.key === state.selected)?.value;
  if (!current) return paper(sections[state.currentSection].title, 'Todavía no hay registros en esta sección.');
  const views = { users: userDetails, projects: projectDetails, production: productionDetails, permissions: permissionForm, invitations: invitationDetails, events: eventDetails };
  views[state.currentSection](current);
}

hooks.refresh = refresh;
hooks.render = render;

find('navigation').addEventListener('click', event => {
  const item = event.target.closest('[data-section]');
  if (item) navigate(item.dataset.section);
});
find('refresh').addEventListener('click', () => refresh());
// La lista conserva su posición y la consulta mientras se ve la ficha; al volver, el foco regresa al registro abierto.
find('back-to-list').addEventListener('click', () => {
  state.detailOpen = false;
  syncView();
  (find('records').querySelector('[aria-current=true]') ?? find('filter')).focus();
});
find('filter').addEventListener('input', () => {
  renderRegistry(recordData());
  syncExcluded();
});
find('create').addEventListener('click', async () => {
  if (!await confirmDiscard()) return;
  state.creating = true;
  state.detailOpen = true;
  render();
  find('content').querySelector('input, select')?.focus();
});
find('google-login').addEventListener('click', () => {
  find('google-login').disabled = true;
  status('Conectando con Google…');
  beginLogin();
});
find('logout').addEventListener('click', async () => {
  const control = find('logout');
  control.disabled = true;
  try {
    await api('/v1/logout', 'POST');
    showLogin();
    status('Sesión cerrada.');
    find('google-login').focus();
  } catch (error) {
    status(message(error), 'negative');
  } finally {
    control.disabled = false;
  }
});
window.addEventListener('hashchange', async () => {
  if (state.session && hasUnsaved() && sectionFromUrl() !== state.currentSection) {
    const target = location.hash;
    history.replaceState(null, '', '#' + state.currentSection);
    if (!await confirmDiscard()) return;
    location.hash = target;
    return;
  }
  selectSection();
});

async function initialize() {
  try {
    state.session = JSON.parse(sessionStorage.getItem(sessionKey));
    const query = new URLSearchParams(location.search);
    if (query.get('drive')) {
      state.driveReturn = query.get('drive') === 'connected' ? 'Google Drive autorizado.' : 'No se completó la autorización de Drive.';
      history.replaceState(null, '', '/admin');
    }
    if (query.get('login') === 'return') {
      status('Verificando acceso…');
      await finishLogin();
    }
    if (state.session?.expiresAt > Date.now() / 1000) {
      showWorkspace();
      selectSection();
    } else if (state.session) {
      endSession(errors.session_expired_local);
    } else {
      showLogin();
    }
  } catch (error) {
    showLogin();
    if (error.code !== 'network') {
      sessionStorage.removeItem(loginKey);
      history.replaceState(null, '', '/admin' + location.hash);
    }
    status(message(error), 'negative');
  } finally {
    find('google-login').disabled = false;
    if (hasLoginNotice()) find('google-login').focus();
  }
}

initialize();
