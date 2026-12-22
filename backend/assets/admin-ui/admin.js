import './apariencia.js';
import { actionName, api, button, cancelReads, clearLoginNotice, currentTime, date, element, endSession, errors, failureText, fetchPaths, find, hasLoginNotice, hooks, icon, invitationStates, loginKey, message, navigate, paper, roles, sectionFromUrl, sections, sessionKey, showLogin, showWorkspace, state, status } from './core.js';
import { confirmDiscard, hasUnsaved } from './unsaved.js';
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
// Los datos nuevos no reemplazan una ficha con cambios sin guardar sin avisar (unsaved.js).
function markEdited(event) {
  const node = event.target.closest?.('form');
  if (node && !node.querySelector('.changes[hidden]')) state.dirty.add(node);
}
find('work-area').addEventListener('input', markEdited);
find('work-area').addEventListener('change', markEdited);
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

const menu = find('menu');
const navigation = find('navigation');
menu.append(icon('menu'));
const mobile = matchMedia('(max-width:790px)');
function placeAccount() {
  (mobile.matches ? navigation : document.querySelector('.titlebar')).append(find('account'));
  toggleMenu(false);
}
mobile.addEventListener('change', placeAccount);
placeAccount();
function toggleMenu(open) {
  navigation.classList.toggle('expanded', open);
  menu.setAttribute('aria-expanded', String(open));
  if (open) navigation.querySelector('[aria-current]')?.focus();
}
menu.addEventListener('click', () => toggleMenu(!navigation.classList.contains('expanded')));
document.addEventListener('keydown', event => {
  if (!event.defaultPrevented && event.key === 'Escape' && navigation.classList.contains('expanded')) { toggleMenu(false); menu.focus(); }
});
document.addEventListener('pointerdown', event => {
  if (!event.target.closest('#navigation,#menu')) toggleMenu(false);
});

function setStale(stale) {
  state.stale = stale;
  find('work-area').inert = stale;
  const banner = find('stale');
  find('work-area').before(banner);
  find('stale-list')?.remove();
  banner.hidden = !stale;
  banner.replaceChildren();
  if (stale) {
    document.querySelector('.dialog-backdrop')?.cancel();
    const retry = button('Reintentar', () => refresh(), 'secondary');
    retry.prepend(icon('refresh'));
    banner.append(icon('offline'), element('span', 'Sin conexión. Los datos mostrados son de las ' + state.updated), retry);
    if (state.currentSection === 'invitations' && state.data.invitations?.length && !state.detailOpen && !state.creating) {
      const snapshot = element('div', undefined, 'paper section-state');
      snapshot.id = 'stale-list';
      const header = element('header');
      header.append(element('h1', 'Invitaciones'), element('p', 'Quién puede entrar al estudio y con qué rol.', 'muted'));
      snapshot.append(header, banner);
      for (const item of state.data.invitations) {
        const row = element('div', undefined, 'old-invitation');
        const identity = element('span', item.email);
        identity.append(element('small', roles[item.role]));
        const label = element('span', undefined, item.status === 'accepted' ? 'positive' : 'pending');
        label.append(icon(item.status === 'accepted' ? 'check' : 'clock'), invitationStates[item.status]);
        row.append(identity, label);
        snapshot.append(row);
      }
      find('work-area').before(snapshot);
    }
    status('Datos antiguos · Solo lectura', 'negative');
  }
}
hooks.offline = () => {
  if (state.updated && !state.stale) setStale(true);
};
hooks.clear = () => {
  document.querySelector('.dialog-backdrop')?.cancel();
  setStale(false);
  state.updated = state.chapter = undefined;
  state.detailOpen = false;
  state.dirty.clear();
  recordCache = { key: '', sources: [], records: [] };
  for (const id of ['board', 'records', 'content', 'profile-email', 'profile-name', 'avatar']) find(id).replaceChildren();
  find('filter').value = '';
};
hooks.denied = () => {
  hooks.clear();
  state.profileEmail = undefined;
  state.data = {};
  state.failures = {};
  cancelReads();
  state.selected = null;
  state.creating = false;
  sectionState({ status: 403 });
  syncView();
};
window.addEventListener('offline', hooks.offline);
function selectSection() {
  if (!state.session) return;
  hooks.clear();
  state.currentSection = sectionFromUrl();
  cancelReads();
  state.data = {};
  state.failures = {};
  state.selected = null;
  state.creating = false;
  state.detailOpen = false;
  find('filter').value = '';
  const section = sections[state.currentSection];
  find('mobile-title').textContent = section.title;
  find('breadcrumb').textContent = 'Estudio / ' + section.title;
  find('registry-title').textContent = section.title;
  find('registry').hidden = state.currentSection === 'overview';
  find('work-area').classList.toggle('single', state.currentSection === 'overview');
  find('create').hidden = !section.create;
  find('create').textContent = section.create || '';
  for (const item of find('navigation').querySelectorAll('[data-section]')) {
    if (item.dataset.section === state.currentSection) item.setAttribute('aria-current', 'page');
    else item.removeAttribute('aria-current');
  }
  refresh();
}

async function refresh(success = '') {
  // Una actualización manual con una edición abierta trae los datos pero no reconstruye la ficha ni cancela sus lecturas.
  const keepForm = !success && hasUnsaved();
  const request = ++state.latestLoad;
  if (!keepForm) cancelReads();
  state.loading = true;
  status('Consultando el estudio…');
  if (!Object.keys(state.data).length && !Object.keys(state.failures).length) render();
  const results = await fetchPaths(resources[state.currentSection]);
  const failed = results.filter(result => result.error);
  if (request !== state.latestLoad && (state.session || !failed.length)) return;
  state.loading = false;
  if (!state.session) return;
  if (state.updated && failed.some(item => item.error.code === 'network') &&
      !failed.some(item => item.error.status === 403)) return setStale(true);
  setStale(false);
  state.updated = results.some(item => !item.error) ? currentTime() : '';
  state.data = {};
  state.failures = {};
  for (const result of results) {
    if (result.error) state.failures[result.path] = result.error;
    else state.data[result.path] = result.value;
  }
  const denied = failed.find(result => result.error.status === 403);
  if (denied && state.currentSection !== 'overview') {
    hooks.denied();
    status(failureText(denied.error), 'negative');
    return;
  }
  if (state.failures.users) state.profileEmail = undefined;
  if (state.data.users) state.profileEmail = state.data.users.find(user => user.sub === state.session.sub)?.email;
  find('profile-email').textContent = state.profileEmail || '';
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

  if (!matches.length) {
    const item = element('li', undefined, 'empty-records');
    item.append(icon('inbox'), element('span', term ? 'Sin resultados' : 'Sin registros'));
    list.append(item);
  }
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
  // Tocar la fila ya abierta solo vuelve a mostrar su ficha: no se reconstruye ni se pierde lo escrito.
  if (record.key === state.selected && !state.creating) {
    state.detailOpen = true;
    syncView();
    if (matchMedia('(max-width: 790px)').matches) find('content').focus();
    return;
  }
  if (!await confirmDiscard()) return;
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
  if (!node || ['overview', 'production'].includes(state.currentSection)) return;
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
  if (area.classList.contains('single')) {
    area.dataset.view = 'both';
    find('back-to-list').hidden = true;
    return;
  }
  const hasRecords = state.currentSection !== 'overview' && recordData().length > 0 && !required[state.currentSection].some(path => state.failures[path]);
  area.dataset.view = !hasRecords ? 'both' : state.detailOpen ? 'detail' : 'list';
  find('back-to-list').hidden = !(state.detailOpen && hasRecords);
}

function render(keepForm = false) {
  if (keepForm && state.currentSection === 'production') {
    if (state.data.projects.some(project => project.id === state.selected)) return;
    hooks.clear();
    keepForm = false;
  }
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

function layout(mode) {
  find('registry').hidden = mode !== 'registry';
  find('board').hidden = mode !== 'board';
  find('work-area').className = 'work-area ' + mode + '-view' + (mode === 'single' ? ' single' : '');
}

function sectionState(error) {
  layout('single');
  const key = state.currentSection;
  const title = sections[key].title;
  const sub = { invitations: 'Quién puede entrar al estudio y con qué rol.', permissions: 'Quién puede trabajar en cada producción.' };
  const root = paper(title, sub[key]);
  root.classList.add('section-state');
  const box = element('div', undefined, 'state-box');
  root.append(box);
  const action = (label, mark, handler, tone = 'secondary') => {
    const trigger = button(label, handler, tone);
    trigger.prepend(icon(mark));
    box.append(trigger);
  };
  if (error?.status === 403) {
    box.classList.add('denied');
    box.append(icon('lock'), element('h2', 'Tu cuenta no puede ver ' + title), element('p', 'Pide acceso a un administrador.'));
    action('Volver a Inicio', 'home', () => navigate('overview'));
  } else if (error) {
    const offline = error.code === 'network';
    box.classList.add('negative');
    box.append(icon(offline ? 'offline' : 'error'), element('h2', offline ? 'Sin conexión' : 'No se pudo cargar la lista'),
      element('p', key === 'invitations' && error.status === 500 ? 'No es que no haya invitaciones: la consulta falló. Inténtalo de nuevo.' : failureText(error)));
    action('Reintentar', 'refresh', () => refresh());
  } else if (state.loading) {
    box.classList.add('loading');
    box.setAttribute('aria-busy', 'true');
    const loading = element('p', 'Cargando ' + title.toLowerCase() + '…');
    loading.prepend(icon('loading'));
    box.append(loading);
    for (let i = 0; i < 5; i++) box.append(element('span', undefined, 'skeleton'));
  } else {
    box.append(icon('inbox'), element('h2', key === 'production' ? 'Todavía no hay proyectos' : 'Todavía no hay ' + title.toLowerCase()));
    if (key === 'invitations') box.append(element('p', 'Cuando invites a alguien, aparecerá aquí con su rol y su plazo.'));
    if (sections[key].create) action(key === 'invitations' ? 'Invitar a alguien' : sections[key].create, key === 'invitations' ? 'invite' : 'plus', () => {
      state.creating = true;
      state.detailOpen = true;
      render();
      find('content').querySelector('input,select')?.focus();
    }, 'primary');
  }
}

function renderSection() {
  const key = state.currentSection;
  if (key === 'overview') { layout('single'); return overview(); }
  const blocked = required[key].map(path => state.failures[path]).filter(Boolean);
  if (blocked.length) return sectionState(blocked.find(error => error.status === 403) || blocked[0]);
  if (required[key].some(path => !state.data[path])) return sectionState();
  const records = recordData();
  if (!state.creating && !records.length) return sectionState();
  if (!state.creating && !records.some(record => record.key === state.selected)) state.selected = records[0]?.key || null;
  if (key === 'production') {
    layout('board');
    return productionDetails(records.find(record => record.key === state.selected).value);
  }
  layout('registry');
  renderRegistry(records);
  if (state.creating) return { projects: projectForm, invitations: invitationForm, permissions: permissionForm }[state.currentSection]();
  const current = records.find(record => record.key === state.selected)?.value;
  if (!current) return paper(sections[state.currentSection].title, 'Todavía no hay registros en esta sección.');
  const views = { users: userDetails, projects: projectDetails, permissions: permissionForm, invitations: invitationDetails, events: eventDetails };
  views[state.currentSection](current);
}

hooks.refresh = refresh;
hooks.render = render;

find('navigation').addEventListener('click', event => {
  const item = event.target.closest('[data-section]');
  if (item) { toggleMenu(false); if (mobile.matches) menu.focus(); navigate(item.dataset.section); }
});
// Agrupa pulsaciones consecutivas antes de reconstruir la ficha y pedir su equipo.
let refreshTimer;
find('refresh').addEventListener('click', () => {
  clearTimeout(refreshTimer);
  const request = state.latestLoad;
  status('Consultando el estudio…');
  refreshTimer = setTimeout(() => {
    if (request === state.latestLoad && state.session) refresh();
  }, 180);
});
// La lista conserva su posición y la consulta mientras se ve la ficha; al volver, el foco regresa al registro abierto.
find('back-to-list').addEventListener('click', () => {
  state.detailOpen = false;
  syncView();
  if (state.currentSection === 'production') {
    (find('board').querySelector('[aria-current]') || find('board').querySelector('input')).focus();
    return;
  }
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
