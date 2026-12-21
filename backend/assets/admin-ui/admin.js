const find = id => document.getElementById(id);
const sections = {
  overview: { title: 'Inicio' },
  users: { title: 'Usuarios' },
  projects: { title: 'Proyectos', create: 'Nuevo proyecto' },
  production: { title: 'Producción' },
  permissions: { title: 'Permisos', create: 'Asignar permiso' },
  invitations: { title: 'Invitaciones', create: 'Autorizar invitación' },
  events: { title: 'Actividad' },
};
const roles = { administrator: 'Administrador', editor: 'Editor', commenter: 'Comentarista', reader: 'Lector' };
const invitationStates = { pending: 'Pendiente', accepted: 'Aceptada', revoked: 'Revocada', expired: 'Vencida' };
const actions = {
  'user.updated': 'Acceso de usuario actualizado',
  'user.profile.updated': 'Nombre de usuario actualizado',
  'project.registered': 'Proyecto registrado',
  'project.renamed': 'Proyecto renombrado',
  'project.storage.configured': 'Carpetas de Drive configuradas',
  'workflow.rollout_new_documents': 'Política de capítulos nuevos actualizada',
  'drive.connected': 'Cuenta oficial de Drive autorizada',
  'project.permission.updated': 'Permiso de proyecto actualizado',
  'invitation.authorized': 'Invitación autorizada',
  'invitation.revoked': 'Invitación revocada',
};
const errors = {
  administrator_required: 'Esta cuenta necesita el rol de administrador.',
  session_required: 'Inicia sesión para continuar.',
  session_expired_or_revoked: 'La sesión terminó. Vuelve a iniciar sesión.',
  login_expired: 'El acceso caducó. Vuelve a intentarlo con Google.',
  login_cancelled: 'Se canceló el acceso con Google.',
  google_not_configured: 'El acceso con Google aún no está configurado en este servidor.',
  google_exchange_failed: 'Google no pudo completar el acceso. Vuelve a intentarlo.',
  too_many_login_attempts: 'Hubo demasiados intentos. Espera un minuto.',
  account_already_registered: 'Este correo ya está registrado. Gestiona su acceso en Usuarios.',
  invitation_not_found: 'La invitación ya no está disponible.',
  manage_registered_user: 'Esta invitación ya fue aceptada. Gestiona el acceso en Usuarios.',
  administrator_protected_or_update_failed: 'No se pudo cambiar el acceso. Debe quedar al menos un administrador activo.',
  administrator_has_all_projects: 'Los administradores ya tienen acceso a todos los proyectos.',
  project_already_registered: 'Ya existe un proyecto con ese identificador.',
  project_or_user_not_found: 'El usuario o el proyecto ya no está disponible.',
  project_not_found: 'El proyecto ya no está disponible.',
  project_name_taken: 'Ya existe un proyecto con ese nombre. Búscalo en Proyectos para configurar sus carpetas.',
  project_storage_missing: 'Primero vincula una carpeta principal para este proyecto.',
  choose_existing_folder: 'Ya hay una carpeta con ese nombre en Mi unidad. Verifica su ID y usa la opción de vincular una carpeta existente.',
  folder_already_linked: 'La carpeta ya está vinculada a otro proyecto.',
  duplicate_drive_folders: 'Hay carpetas con el mismo nombre. Revisa la estructura en Drive.',
  invalid_folder_name: 'Usa un nombre de carpeta de hasta 100 caracteres, sin barras ni caracteres reservados.',
  invalid_storage_spec: 'Revisa el nombre del proyecto y el identificador de la carpeta de Drive.',
  drive_not_configured: 'Google Drive aún no está configurado en este servidor.',
  drive_not_connected: 'Conecta la cuenta oficial en Inicio, en Estado del estudio.',
  drive_reauthorization_required: 'Vuelve a autorizar la cuenta oficial en Inicio, en Estado del estudio.',
  drive_folder_missing: 'La carpeta no existe o la cuenta oficial de Drive no puede verla.',
  drive_folder_write_denied: 'La cuenta oficial de Drive no tiene permiso para crear las carpetas en esta ubicación.',
  drive_temporarily_unavailable: 'Google Drive no está disponible temporalmente. Intenta reanudar la configuración.',
  project_storage_busy: 'Ya se está configurando este proyecto. Espera un momento y actualiza la vista.',
  project_root_immutable: 'El proyecto ya tiene una carpeta vinculada. Actualiza la vista para consultarla.',
  storage_plan_expired: 'La revisión caducó. Actualiza la vista para retomar la configuración.',
  storage_preview_changed: 'El contenido de Drive cambió. Revisa la carpeta antes de continuar.',
  storage_incomplete: 'La configuración sigue pendiente. Actualiza la vista para reanudarla.',
  workflow_basis_changed: 'Cambió la revisión del capítulo. Vuelve a abrir su ficha para revisar la versión vigente.',
  workflow_request_stale: 'La solicitud corresponde a una revisión anterior del capítulo.',
  workflow_projection_pending: 'La decisión se registró. Reintenta la misma acción para actualizar el tablero.',
  user_not_found: 'La cuenta ya no está disponible.',
  project_changed: 'El proyecto cambió en otra sesión. Actualiza antes de volver a editar.',
  user_profile_changed: 'La cuenta cambió en otra sesión. Actualiza antes de volver a editar.',
  invalid_email: 'Escribe un correo válido.',
  invalid_project: 'Revisa el identificador y el nombre del proyecto.',
  invalid_user_update: 'Revisa los datos del usuario.',
  network: 'No se pudo conectar con Infinity Script. Vuelve a intentarlo.',
};
const sessionKey = 'infinity-admin-session';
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
const stages = { draft: 'Borrador', review: 'Revisión', preliminary: 'Preliminar', final: 'Final' };
const loginKey = 'infinity-admin-login';
const dateFormat = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short' });
const date = value => value ? dateFormat.format(new Date(value * 1000)) : '—';
let session;
let currentSection = 'overview';
let selected = null;
let creating = false;
let loading = false;
let saving = false;
let latestLoad = 0;
let data = {};
let failures = {};
let driveReturn = '';

// Misma regla que app/Core/DistinctLabels.cs: un correo no sirve de nombre y los homónimos llevan el final de su ID.
const safeLabel = value => !value || /^[^\s@]+@[\p{L}\p{N}-]+(?:\.[\p{L}\p{N}-]+)+$/u.test(value) ? '' : value;

function idSuffixes(ids) {
  const values = ids.map(safeLabel);
  const result = new Array(ids.length);
  let pending = values.map((_, index) => index);
  for (let length = 4; pending.length; length++) {
    for (const i of pending) result[i] = values[i] === '' ? '#' + (i + 1) : '…' + values[i].slice(Math.max(0, values[i].length - length));
    pending = pending.filter(i => values[i].length > length && pending.filter(j => result[j] === result[i]).length > 1);
  }
  return result;
}

function distinctLabels(rows) {
  const names = rows.map(row => safeLabel(row.name));
  const used = new Set(), pending = [];
  const claim = value => !used.has(value) && Boolean(used.add(value));
  const groupBy = (indexes, key) => {
    const groups = new Map();
    for (const i of indexes) groups.set(key(i), [...(groups.get(key(i)) || []), i]);
    return groups;
  };
  for (const [name, indexes] of groupBy(names.keys(), i => names[i])) {
    if (indexes.length === 1 && name !== '') used.add(name);
    else pending.push(...indexes);
  }
  for (const i of pending) if (names[i] === '') names[i] = 'Sin nombre';
  const duplicates = [];
  for (const indexes of groupBy(pending, i => names[i]).values()) {
    if (indexes.length > 1 || !claim(names[indexes[0]])) duplicates.push(...indexes);
  }
  const suffixes = idSuffixes(duplicates.map(i => rows[i].id));
  duplicates.forEach((i, j) => {
    const basis = names[i] + ' · cuenta ' + suffixes[j];
    let candidate = basis;
    for (let number = 2; !claim(candidate); number++) candidate = basis + ' (' + number + ')';
    names[i] = candidate;
  });
  return names;
}

// Equipo de editores con nombres distinguibles; las cuentas guardadas que ya no están en el equipo siguen en la lista.
function editorChoices(team, saved, known = new Map()) {
  const people = [...new Map(team.map(person => [person.sub, person])).values()];
  const missing = saved.filter(sub => !people.some(person => person.sub === sub));
  const unknown = missing.filter(sub => !known.get(sub));
  const suffixes = idSuffixes(unknown);
  const all = [...people.map(person => ({ id: person.sub, name: person.name })),
    ...missing.map(sub => ({ id: sub, name: known.get(sub) ? known.get(sub) + ' · ya no es editor' : 'Cuenta no disponible ' + suffixes[unknown.indexOf(sub)] }))];
  const labels = distinctLabels(all);
  return all.map((person, i) => [person.id, labels[i]]);
}

function listNames(names) {
  return names.length === 1 ? names[0] : names.slice(0, -1).join(', ') + ' y ' + names.at(-1);
}

function element(tag, text, className) {
  const node = document.createElement(tag);
  if (text !== undefined) node.textContent = text;
  if (className) node.className = className;
  return node;
}

function button(text, onClick, className) {
  const node = element('button', text, className);
  node.type = 'button';
  node.addEventListener('click', onClick);
  return node;
}

function status(text, tone = '') {
  const target = find('workspace').hidden ? find('login-message') : find('status');
  target.textContent = text;
  target.className = tone;
}

function message(error) {
  return errors[error.code] || 'No se pudo completar la operación. Vuelve a intentarlo.';
}

// Sin conexión, permiso denegado y error del servidor se dicen distinto; nunca como «vacío».
function failureText(error) {
  if (error.code === 'network') return 'Sin conexión con Infinity Script. Revisa tu red.';
  if (error.status === 403 && !errors[error.code]) return 'Esta cuenta no tiene permiso para consultar esto.';
  return errors[error.code] || 'No se pudo consultar. Vuelve a intentarlo.';
}

async function api(path, method = 'GET', body) {
  const headers = new Headers();
  if (session?.token) headers.set('Authorization', 'Bearer ' + session.token);
  if (body !== undefined) headers.set('Content-Type', 'application/json');
  let result;
  try {
    result = await fetch(path, {
      method, headers, cache: 'no-store', redirect: 'error',
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw Object.assign(new Error('network'), { code: 'network' });
  }
  const value = await result.json().catch(() => ({}));
  if (!result.ok) {
    if (session && (result.status === 401 || value.error === 'administrator_required')) {
      showLogin();
    }
    throw Object.assign(new Error(value.error), { code: value.error, status: result.status });
  }
  return value;
}

function showLogin() {
  session = undefined;
  sessionStorage.removeItem(sessionKey);
  latestLoad++;
  loading = false;
  data = {};
  failures = {};
  selected = null;
  creating = false;
  find('records').replaceChildren();
  find('content').replaceChildren();
  find('account-name').textContent = '';
  find('workspace').hidden = true;
  find('account').hidden = true;
  find('login').hidden = false;
}

function showWorkspace() {
  find('account-name').textContent = session.name;
  find('workspace').hidden = false;
  find('account').hidden = false;
  find('login').hidden = true;
}

async function beginLogin() {
  try {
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
  session = { token: auth.session, expiresAt: auth.expiresAt, name: auth.user.displayName, sub: auth.user.sub };
  sessionStorage.setItem(sessionKey, JSON.stringify(session));
  sessionStorage.removeItem(loginKey);
  history.replaceState(null, '', '/admin' + location.hash);
  await api('/v1/mobile/ack', 'POST', pending).catch(() => {});
}

const sectionFromUrl = () => {
  const key = location.hash.slice(1);
  return Object.hasOwn(sections, key) ? key : 'overview';
};

function navigate(key) {
  if (sectionFromUrl() === key) return;
  location.hash = key;
}

function selectSection() {
  if (!session) return;
  currentSection = sectionFromUrl();
  data = {};
  failures = {};
  selected = null;
  creating = false;
  find('filter').value = '';
  const section = sections[currentSection];
  find('breadcrumb').textContent = 'Estudio / ' + section.title;
  find('registry-title').textContent = section.title;
  find('registry').hidden = currentSection === 'overview';
  find('work-area').classList.toggle('single', currentSection === 'overview');
  find('create').hidden = !section.create;
  find('create').textContent = section.create || '';
  for (const item of find('navigation').querySelectorAll('button')) {
    if (item.dataset.section === currentSection) item.setAttribute('aria-current', 'page');
    else item.removeAttribute('aria-current');
  }
  refresh();
}

async function fetchPaths(paths) {
  const results = await Promise.allSettled(paths.map(path => api(path.startsWith('/') ? path : '/v1/admin/' + path)));
  return paths.map((path, index) => results[index].status === 'fulfilled'
    ? { path, value: results[index].value } : { path, error: results[index].reason });
}

async function refresh(success = '') {
  const request = ++latestLoad;
  loading = true;
  status('Consultando el estudio…');
  if (!Object.keys(data).length && !Object.keys(failures).length) render();
  const results = await fetchPaths(resources[currentSection]);
  const failed = results.filter(result => result.error);
  if (request !== latestLoad && (session || !failed.length)) return;
  loading = false;
  if (!session) return status(failureText(failed[0].error), 'negative');
  data = {};
  failures = {};
  for (const result of results) {
    if (result.error) failures[result.path] = result.error;
    else data[result.path] = result.value;
  }
  render();
  if (!failed.length) {
    status(success || driveReturn || 'Datos actualizados', success ? 'positive' : '');
    driveReturn = '';
  } else {
    status((success ? success + ' ' : '') + (failed.length === results.length ? failureText(failed[0].error) : 'Algunos datos no se pudieron consultar.'), 'negative');
  }
}

// Reintenta solo los recursos que fallaron, sin tocar los que ya cargaron.
async function retryPaths(paths) {
  const request = latestLoad;
  status('Consultando el estudio…');
  const results = await fetchPaths(paths);
  if (request !== latestLoad) {
    const failed = results.find(result => result.error);
    if (!session && failed) status(failureText(failed.error), 'negative');
    return;
  }
  for (const result of results) {
    if (result.error) failures[result.path] = result.error;
    else {
      data[result.path] = result.value;
      delete failures[result.path];
    }
  }
  render();
  const failed = results.find(result => result.error);
  status(failed ? failureText(failed.error) : 'Datos actualizados', failed ? 'negative' : '');
}

function failureBlock(root, paths) {
  const pending = paths.filter(path => failures[path]);
  const box = element('div', undefined, 'failure');
  box.append(element('p', failureText(failures[pending[0]]), 'negative'), button('Reintentar', () => retryPaths(pending), 'secondary'));
  root.append(box);
  return box;
}

function recordData() {
  const records = data[currentSection === 'production' ? 'projects' : currentSection] || [];
  switch (currentSection) {
    case 'users': return records.map(r => ({ key: r.sub, name: r.display_name, caption: r.email, value: r }));
    case 'projects':
    case 'production': return records.map(r => ({ key: r.id, name: r.name, caption: providerName(r.provider), value: r }));
    case 'permissions': return records.map(r => ({ key: JSON.stringify([r.project_id, r.user_sub]), name: r.display_name, caption: r.project_name + ' · ' + roles[r.role], value: r }));
    case 'invitations': return records.map(r => ({ key: r.email, name: r.email, caption: invitationStates[r.status], value: r }));
    case 'events': return records.map(r => ({ key: r.id, name: actions[r.action] || r.action, caption: date(r.at), value: r }));
    default: return [];
  }
}

function renderRegistry(records) {
  const list = find('records');
  list.replaceChildren();
  const term = find('filter').value.trim().toLocaleLowerCase();
  const matches = records.filter(record => (record.name + ' ' + record.caption).toLocaleLowerCase().includes(term));
  find('create').disabled = !data[currentSection] || loading;
  const primary = currentSection === 'production' ? 'projects' : currentSection;
  if (failures[primary]) {
    const item = element('li', undefined, 'empty-records');
    item.append(element('span', failureText(failures[primary]), 'negative'), button('Reintentar', () => retryPaths([primary]), 'secondary'));
    list.append(item);
    return;
  }
  if (!matches.length) list.append(element('li', loading ? 'Cargando…' : term ? 'Sin resultados' : 'Sin registros', 'empty-records'));
  for (const record of matches) {
    const item = element('li');
    const trigger = button(undefined, () => {
      creating = false;
      selected = record.key;
      render();
      if (matchMedia('(max-width: 790px)').matches) find('content').focus();
      else find('records').querySelector('[aria-current=true]')?.focus();
    });
    trigger.append(element('span', record.name, 'record-title'), element('small', record.caption));
    if (record.key === selected && !creating) trigger.setAttribute('aria-current', 'true');
    item.append(trigger);
    list.append(item);
  }
}

function paper(title, subtitle) {
  const root = element('article', undefined, 'paper');
  const header = element('header');
  const heading = element('h1', title);
  heading.id = 'page-title';
  header.append(heading);
  if (subtitle) header.append(element('p', subtitle, 'muted'));
  root.append(header);
  find('content').replaceChildren(root);
  return root;
}

function group(root, title) {
  const section = element('section');
  section.append(element('h2', title));
  root.append(section);
  return section;
}

function rows(root, values) {
  const list = element('dl', undefined, 'rows');
  for (const [label, value] of values) {
    const row = element('div');
    row.append(element('dt', label), element('dd', value || '—'));
    list.append(row);
  }
  root.append(list);
}

function field(label, input) {
  const wrapper = element('label', undefined, 'field');
  wrapper.append(element('span', label), input);
  return wrapper;
}

function input(name, value = '', config = {}) {
  return Object.assign(element('input'), { name, value, required: true, ...config });
}

function select(name, options, value) {
  const control = Object.assign(element('select'), { name });
  for (const [key, label] of options) control.append(new Option(label, key));
  if (value !== undefined) control.value = value;
  return control;
}

function form(root, fields, label, submit, className = 'primary') {
  const node = element('form');
  const action = element('button', label, className);
  action.type = 'submit';
  node.append(...fields, action);
  node.addEventListener('submit', async event => {
    event.preventDefault();
    if (saving || loading) return;
    const values = new FormData(node);
    saving = true;
    action.disabled = true;
    try {
      const result = await submit(values);
      if (result && session) await refresh(result);
      else if (result) status(result, 'positive');
    } catch (error) {
      status(message(error), 'negative');
    } finally {
      saving = false;
      action.disabled = false;
    }
  });
  root.append(node);
  return node;
}

function overview() {
  if (loading && !Object.keys(data).length && !Object.keys(failures).length) return paper('Administración del estudio', 'Consultando el estudio…');
  const root = paper('Administración del estudio', 'Cuentas, proyectos y acceso al espacio de trabajo.');
  const counts = [
    ['users', data.users?.filter(user => user.active).length, 'Usuarios activos'],
    ['projects', data.projects?.length, 'Proyectos registrados'],
    ['permissions', data.permissions?.length, 'Permisos asignados'],
    ['invitations', data.invitations?.filter(item => item.status === 'pending').length, 'Invitaciones pendientes'],
  ];
  const cards = element('div', undefined, 'overview-grid');
  for (const [key, number, label] of counts) {
    if (failures[key]) {
      const card = element('div', undefined, 'failed');
      card.append(element('strong', '—'), element('span', label));
      failureBlock(card, [key]);
      cards.append(card);
      continue;
    }
    const card = button(undefined, () => navigate(key));
    card.append(element('strong', number ?? '…'), element('span', label));
    cards.append(card);
  }
  root.append(cards);
  const connection = group(root, 'Estado del estudio');
  if (['readiness', 'drive/status'].some(path => failures[path])) return failureBlock(connection, ['readiness', 'drive/status']);
  const ready = data.readiness;
  const drive = data['drive/status'];
  if (!ready || !drive) return;
  rows(connection, [
    ['Google Drive', drive.connected ? 'Conectado' : drive.retryable ? 'Temporalmente no disponible' : drive.configured ? 'Pendiente de conexión' : 'Sin configurar'],
    ['Cuenta de Drive', drive.connection?.email || (drive.configured ? drive.expectedAccount : null)],
    ['Cuentas fundadoras', ready.foundersReady ? 'Verificadas' : 'Verificación pendiente'],
    ['Aplicación obligatoria del acceso', ready.enforcementRequested ? (ready.enforcementAllowed ? 'Activa' : 'Pendiente de verificación') : 'Desactivada'],
  ]);
  if (drive.configured) {
    const scope = element('label', undefined, 'check');
    scope.append(input('legacyRead', 'on', {
      type: 'checkbox', required: false, checked: drive.connection?.scope?.split(' ').includes('https://www.googleapis.com/auth/drive.readonly') ?? false,
    }), 'Incluir acceso de lectura a archivos históricos');
    form(connection, [scope], drive.connected ? 'Revisar autorización de Drive' : 'Autorizar Drive', async fields => {
      const auth = await api('/v1/admin/drive/authorize', 'POST', { legacyRead: fields.has('legacyRead'), returnToAdmin: true });
      const url = new URL(auth.url);
      if (url.origin !== 'https://accounts.google.com') throw new Error('oauth_destination');
      location.assign(url);
    }, 'secondary');
  }
}

function userDetails(user) {
  const root = paper(user.display_name, user.email);
  rows(group(root, 'Perfil'), [['Estado', user.active ? 'Activo' : 'Inactivo'], ['Verificado', date(user.verified_at)]]);
  form(root, [field('Nombre visible', input('name', user.display_name, { maxLength: 160 }))], 'Guardar nombre', async fields => {
    const name = fields.get('name').trim();
    await api('/v1/admin/user-profile', 'PATCH', { sub: user.sub, displayName: name, previousName: user.display_name });
    if (session?.sub === user.sub) {
      session.name = name;
      find('account-name').textContent = name;
      sessionStorage.setItem(sessionKey, JSON.stringify(session));
    }
    return 'Nombre actualizado.';
  });
  const access = group(root, 'Acceso al estudio');
  access.append(element('p', 'Cambiar el rol o el estado cierra las sesiones abiertas de esta cuenta.', 'muted'));
  const active = element('label', undefined, 'check');
  active.append(input('active', 'on', { type: 'checkbox', required: false, checked: Boolean(user.active) }), 'Cuenta activa');
  form(access, [field('Rol en el estudio', select('role', Object.entries(roles), user.role)), active], 'Guardar acceso', async fields => {
    const role = fields.get('role'), active = fields.has('active');
    if (role === user.role && active === Boolean(user.active)) return 'El acceso ya tiene estos valores.';
    const ownAccount = user.sub === session?.sub;
    if (!confirm('¿Cambiar el acceso de ' + user.email + ' y cerrar sus sesiones?')) return;
    await api('/v1/admin/user', 'PATCH', { sub: user.sub, role, active });
    if (ownAccount) showLogin();
    return ownAccount ? 'Acceso actualizado. Inicia sesión de nuevo.' : 'Acceso actualizado.';
  });
}

function projectDetails(project) {
  const root = paper(project.name, project.id);
  const info = group(root, 'Información del proyecto');
  const storage = project.storage_state === 'configuring' ? 'Configuración pendiente' : providerName(project.provider);
  rows(info, [['Almacenamiento', storage], ['Carpeta de Drive', project.drive_folder_name]]);
  form(info, [field('Nombre del proyecto', input('name', project.name, { maxLength: 160 }))], 'Guardar nombre', async fields => {
    await api('/v1/admin/project', 'PATCH', { id: project.id, name: fields.get('name'), previousName: project.name });
    return 'Proyecto actualizado.';
  });
  if (project.folders.length) {
    const folders = element('ul', undefined, 'folder-list');
    for (const folder of project.folders) folders.append(element('li', folder.path));
    group(root, 'Carpetas vinculadas').append(folders);
  }
  if (project.storage_state === 'configuring') {
    const setup = group(root, 'Carpetas de Drive');
    form(setup, [], 'Reanudar configuración', async () => {
      const plan = await api('/v1/admin/project-storage/resume', 'POST', { projectId: project.id });
      if (setup.isConnected) showStoragePlan(setup, plan);
    });
  } else if (!project.drive_folder_id) {
    storageSetup(group(root, 'Configurar carpetas de Drive'), project);
  } else {
    const setup = group(root, 'Plantilla de carpetas del editor');
    setup.append(element('p', 'Completa los destinos que faltan en la raíz vinculada. Las carpetas que usa el editor conservan su ruta y su ID.', 'muted'));
    form(setup, [], 'Revisar carpetas faltantes', async () => {
      const plan = await api('/v1/admin/project-storage/preview', 'POST', { id: project.id, applyTemplate: true });
      if (!setup.isConnected) return;
      if (plan.steps.length > 1) showStoragePlan(setup, plan);
      else status('Este proyecto ya tiene todos los destinos de la plantilla.', 'positive');
    });
  }
}

function providerName(provider) {
  return provider === 'GoogleDrive' ? 'Google Drive' : provider;
}

function projectForm() {
  storageSetup(group(paper('Nuevo proyecto'), 'Carpetas de Drive'), { id: crypto.randomUUID() });
}

function storageSetup(root, project) {
  const mode = select('mode', [['new', 'Crear carpeta en Mi unidad'], ['existing', 'Vincular una carpeta existente']]);
  const folderId = input('folderId', '', { maxLength: 160, pattern: '[A-Za-z0-9_\\-]{1,160}', disabled: true });
  const location = field('ID de carpeta de Drive', folderId);
  const projectName = input('name', '', { maxLength: 160 });
  const rootName = input('rootName', defaultFolderName(project.name ?? ''), { maxLength: 100 });
  const newFolder = field('Nombre de la carpeta principal', rootName);
  projectName.addEventListener('input', () => {
    if (!rootName.dataset.edited) rootName.value = defaultFolderName(projectName.value);
  });
  rootName.addEventListener('input', () => { rootName.dataset.edited = 'true'; });
  location.hidden = true;
  mode.addEventListener('change', () => {
    location.hidden = mode.value !== 'existing';
    folderId.disabled = location.hidden;
    newFolder.hidden = !location.hidden;
    rootName.disabled = newFolder.hidden;
  });
  const fields = project.name ? [] : [field('Nombre del proyecto', projectName)];
  const editor = form(root, [...fields, field('Carpeta principal', mode), newFolder, location], 'Revisar carpetas', async values => {
    const name = project.name ?? values.get('name').trim();
    const mode = values.get('mode');
    const plan = await api('/v1/admin/project-storage/preview', 'POST', {
      id: project.id, name, mode, parentId: mode === 'new' ? 'root' : values.get('folderId'),
      rootName: values.get('rootName') ?? '',
    });
    if (!root.isConnected) return;
    editor.hidden = true;
    showStoragePlan(root, plan, editor);
  });
}

function defaultFolderName(name) {
  return name.replace(/\s*[:/\\*?"<>|]+\s*/g, ' - ').trim().slice(0, 100).replace(/[. ]+$/, '');
}

function showStoragePlan(root, plan, editor) {
  const review = element('div');
  root.append(review);
  review.append(element('p', 'Drive del estudio / ' + plan.rootName, 'note'));
  const folders = element('ul', undefined, 'folder-list');
  for (const step of plan.steps) {
    folders.append(element('li', (step.path || step.name) + (step.exists ? ' · Se reutiliza' : ' · Se creará')));
  }
  review.append(folders);
  const commit = form(review, [], 'Confirmar y preparar carpetas', async () => {
    for (let attempt = 0; attempt < Math.ceil(plan.steps.length / 3) + 1; attempt++) {
      const result = await api('/v1/admin/project-storage/commit', 'POST', { planId: plan.planId });
      if (result.pending) {
        status('Preparando carpetas de Drive · ' + result.completed + ' de ' + result.total);
        continue;
      }
      if (result.id !== plan.projectId || result.storage_state !== 'ready' || !result.drive_folder_id) break;
      if (currentSection === 'projects') {
        creating = false;
        selected = plan.projectId;
        find('filter').value = '';
      }
      return 'Proyecto listo. Carpetas de Drive vinculadas.';
    }
    throw { code: 'storage_incomplete' };
  });
  if (editor) commit.append(button('Volver', () => {
    if (saving) return;
    review.remove();
    editor.hidden = false;
    editor.querySelector('input, select')?.focus();
  }));
  else root.querySelector('form').hidden = true;
  commit.querySelector('button').focus();
  status('Revisa la estructura antes de confirmar.');
}

function productionDetails(project) {
  const root = paper(project.name, 'Etapas y solicitudes de esta producción');
  const policy = group(root, 'Capítulos nuevos');
  const policyPath = '/v1/admin/projects/' + project.id + '/workflow-rollout';
  const toggle = element('label', undefined, 'check');
  const enabled = input('draft', 'on', { type: 'checkbox', required: false });
  toggle.append(enabled, 'Incorporar los próximos capítulos como Borrador');
  const policyForm = form(policy, [toggle], 'Guardar política', async fields => {
    await api(policyPath, 'POST', { newDocuments: fields.has('draft') });
    status('Política de capítulos nuevos guardada.', 'positive');
  });
  const save = policyForm.querySelector('button');
  save.disabled = enabled.disabled = true;
  api(policyPath).then(value => {
    enabled.checked = value.newDocuments;
    save.disabled = enabled.disabled = false;
  }).catch(error => { if (policy.isConnected) policy.append(element('p', message(error), 'negative')); });

  let chapters, pending;
  function readBoard() {
    chapters = data['/v1/production'].filter(chapter => chapter.projectId === project.id);
    pending = new Map();
    for (const item of data['/v1/production/requests']) {
      if (item.chapter.projectId === project.id && item.request.status === 'pending') {
        pending.set(item.chapter.documentId, (pending.get(item.chapter.documentId) || 0) + 1);
      }
    }
  }
  readBoard();
  const section = group(root, 'Capítulos');
  if (!chapters.length) {
    section.append(element('p', 'Este proyecto todavía no tiene capítulos en el estudio.', 'muted'));
    return;
  }
  const chapter = select('chapter', []);
  const filter = select('stageFilter', [['', 'Todas las etapas'], ...Object.entries(stages), ['unmanaged', 'Sin incorporar']]);
  const detail = element('div');
  section.append(field('Filtrar etapa', filter), field('Capítulo', chapter), detail);
  let loadNumber = 0;
  function listChapters(keep = '') {
    chapter.replaceChildren(new Option('Elige un capítulo', ''));
    const collator = new Intl.Collator('es', { numeric: true });
    for (const item of chapters.filter(item => !filter.value || (item.stage || 'unmanaged') === filter.value || item.documentId === keep)
      .sort((a, b) => a.season - b.season || collator.compare(a.episode || '', b.episode || '') || collator.compare(a.title, b.title))) {
      const requests = pending.get(item.documentId) || 0;
      chapter.append(new Option(`T${item.season} · ${item.episode || '—'} · ${item.title} · ${stages[item.stage] || 'Sin incorporar'}${requests ? ' · Pendientes: ' + requests : ''}`, item.documentId));
    }
    chapter.value = keep;
  }
  let lastFocus;
  detail.addEventListener('focusin', event => {
    lastFocus = { name: event.target.name || '', text: event.target.tagName === 'BUTTON' ? event.target.textContent : '' };
  });
  // Tras una decisión se vuelve a consultar el tablero para que el selector no muestre datos viejos.
  async function reloadBoard() {
    const keep = chapter.value, focus = lastFocus;
    const [board, requests] = await Promise.allSettled([api('/v1/production'), api('/v1/production/requests')]);
    if (!detail.isConnected) return;
    if (board.status === 'fulfilled' && requests.status === 'fulfilled') {
      data['/v1/production'] = board.value;
      data['/v1/production/requests'] = requests.value;
      readBoard();
      listChapters(keep);
    } else {
      status('La decisión se guardó, pero no se pudo actualizar la lista de capítulos.', 'negative');
    }
    await showChapter();
    if (!detail.isConnected) return;
    const same = control => focus && (focus.name || focus.text) && control.name === focus.name &&
      (control.tagName !== 'BUTTON' || control.textContent === focus.text);
    ([...detail.querySelectorAll('button, select, textarea, input')].find(same) ?? chapter).focus();
  }
  async function showChapter() {
    const load = ++loadNumber;
    detail.replaceChildren();
    if (!chapter.value) return;
    const path = '/v1/projects/' + project.id + '/documents/' + chapter.value + '/workflow';
    detail.append(element('p', 'Consultando etapa y solicitudes…', 'note'));
    try {
      const [basis, requests, editors] = await Promise.all([
        api(path), api(path + '/requests'), api('/v1/projects/' + project.id + '/workflow-editors'),
      ]);
      if (load !== loadNumber || !detail.isConnected) return;
      detail.replaceChildren();
      renderChapterWorkflow(detail, path, basis, requests, editors, reloadBoard, project);
    } catch (error) {
      if (load === loadNumber && detail.isConnected) detail.replaceChildren(element('p', message(error), 'negative'));
    }
  }
  listChapters();
  filter.addEventListener('change', () => { listChapters(); showChapter(); });
  chapter.addEventListener('change', showChapter);
}

function renderChapterWorkflow(root, path, basis, requests, editors, reload, project) {
  const stage = basis.workflow?.stage;
  const saved = basis.workflow?.editors ?? [];
  const info = group(root, 'Etapa y editores');
  info.append(element('p', stages[stage] || 'Sin incorporar'));
  if (!basis.capabilities?.admin || !basis.hash) return;
  const choices = editorChoices(editors, saved, new Map((data.users || []).map(user => [user.sub, user.display_name])));
  const names = new Map(choices);
  const selected = select('editor', choices);
  selected.multiple = true;
  for (const option of selected.options) option.selected = saved.includes(option.value);
  let retry;
  async function decide(action, target, reason, request, assigned = Array.from(selected.selectedOptions, option => option.value)) {
    const command = {
      expectedWorkflowVersion: basis.workflow?.version ?? 0, expectedRevision: basis.revision, expectedHash: basis.hash,
      stage: target, editors: assigned, reason, request,
    };
    const key = JSON.stringify([action, command]);
    if (retry?.key !== key) retry = { key, requestId: crypto.randomUUID() };
    await api(path + '/' + action, 'POST', { ...command, requestId: retry.requestId });
    status('Decisión de producción confirmada.', 'positive');
    await reload();
  }
  const stageFields = [field('Editores asignados', selected)];
  if (stage) stageFields.unshift(field('Etapa de destino', select('stage', Object.entries(stages), stage)));
  const reason = () => Object.assign(element('textarea'), { name: 'reason', maxLength: 3000, rows: 2 });
  form(info, [...stageFields, field('Motivo (opcional)', reason())], stage ? 'Guardar etapa y editores' : 'Incorporar como Borrador', async fields => {
    const target = fields.get('stage') || 'draft';
    const chosen = Array.from(selected.selectedOptions, option => option.value);
    const added = chosen.filter(sub => !saved.includes(sub)), removed = saved.filter(sub => !chosen.includes(sub));
    if (added.length || removed.length) {
      let text = stage === target ? '¿Aplicar asignaciones en ' + stages[target] + '?'
        : '¿Cambiar de ' + (stages[stage] || 'Sin incorporar') + ' a ' + stages[target] + '?';
      if (added.length) text += (added.length === 1 ? '\nSe agrega ' : '\nSe agregan ') + listNames(added.map(sub => names.get(sub)));
      if (added.length) text += '.';
      if (removed.length) text += (removed.length === 1 ? '\nSe quita ' : '\nSe quitan ') + listNames(removed.map(sub => names.get(sub))) + '.';
      if (!chosen.length) text += '\nSin editores asignados.';
      if (!confirm(text)) return;
    }
    await decide(stage ? 'transition' : 'enroll', target, fields.get('reason'));
  });
  const inbox = group(root, 'Solicitudes pendientes');
  const waiting = requests.filter(item => item.status === 'pending');
  if (!waiting.length) inbox.append(element('p', 'No hay solicitudes pendientes.', 'muted'));
  for (const item of waiting) {
    const request = group(inbox, (item.actorName || 'Colaborador') + ' · ' + stages[item.target]);
    request.append(element('p', item.reason));
    const fresh = item.version === basis.workflow?.version && item.revision === basis.revision && item.hash === basis.hash;
    if (fresh) form(request, [], 'Aprobar solicitud', async () => {
      const chosen = Array.from(selected.selectedOptions, option => option.value);
      let text = '¿Aprobar el cambio a ' + stages[item.target] + ' en ' + project.name + '?\n';
      text += !saved.length ? 'Sin editores asignados.'
        : (saved.length === 1 ? 'Se conserva el editor ' : 'Se conservan los editores ') + listNames(saved.map(sub => names.get(sub))) + '.';
      if (chosen.length !== saved.length || chosen.some(sub => !saved.includes(sub))) text += '\nLos cambios de editores sin aplicar no se guardarán.';
      if (confirm(text)) await decide('approve', item.target, undefined, item.id, saved);
    }, 'secondary');
    else request.append(element('p', 'El capítulo cambió desde que se envió la solicitud.', 'muted'));
    const refusal = reason();
    refusal.required = true;
    form(request, [field('Motivo del rechazo', refusal)], 'Rechazar solicitud', async fields => {
      await decide('reject', undefined, fields.get('reason'), item.id);
    }, 'danger');
  }
}

function permissionForm(permission) {
  const root = permission
    ? paper(permission.display_name, permission.email + ' · ' + permission.project_name)
    : paper('Asignar permiso a un proyecto');
  const users = data.users.filter(user => user.role !== 'administrator' && user.active);
  if (!permission && (!users.length || !data.projects.length)) {
    root.append(element('p', 'Necesitas al menos un proyecto y un usuario activo con un rol distinto de administrador.', 'note'));
    return;
  }
  const accessRoles = Object.entries(roles).filter(([key]) => key !== 'administrator');
  if (permission) accessRoles.push(['', 'Retirar el permiso']);
  const fields = permission ? [] : [
    field('Proyecto', select('projectId', data.projects.map(project => [project.id, project.name]))),
    field('Usuario', select('sub', users.map(user => [user.sub, user.display_name + ' · ' + user.email]))),
  ];
  const role = select('role', accessRoles, permission?.role || 'reader');
  fields.push(field('Permiso del proyecto', role));
  const hint = element('p', '', 'note');
  root.append(hint);
  const userField = fields[1]?.querySelector('select');
  function showEffectiveRole() {
    const account = data.users.find(user => user.sub === (permission?.user_sub || userField?.value));
    const levels = ['reader', 'commenter', 'editor'];
    const effective = levels[Math.min(levels.indexOf(account?.role), levels.indexOf(role.value))];
    hint.textContent = !role.value ? 'Se retirará el acceso a este proyecto.' : account?.role === 'administrator'
      ? 'Esta cuenta ya tiene acceso de administrador a todos los proyectos.'
      : !account?.active ? 'La cuenta está inactiva.' : 'Acceso efectivo con su rol en el estudio: ' + roles[effective] + '.';
  }
  role.addEventListener('change', showEffectiveRole);
  userField?.addEventListener('change', showEffectiveRole);
  showEffectiveRole();
  form(root, fields, 'Guardar permiso', async values => {
    const sub = permission?.user_sub || values.get('sub');
    const projectId = permission?.project_id || values.get('projectId');
    const role = values.get('role') || null;
    const previous = data.permissions.find(item => item.project_id === projectId && item.user_sub === sub)?.role;
    const levels = ['reader', 'commenter', 'editor'];
    if (previous && levels.indexOf(role ?? '') < levels.indexOf(previous)) {
      const account = data.users.find(user => user.sub === sub), project = data.projects.find(item => item.id === projectId);
      const text = (role ? '¿Bajar el permiso de ' : '¿Retirar el acceso de ') + (account?.display_name || sub) +
        (account?.email ? ' (' + account.email + ')' : '') + (role ? ' en ' : ' al proyecto ') + (project?.name || projectId) + '?\n' +
        'Rol anterior: ' + roles[previous] + '. Rol nuevo: ' + (role ? roles[role] : 'ninguno') + '.\n' +
        'Para recuperarlo, vuelve a asignar el permiso en Permisos.';
      if (!confirm(text)) return;
    }
    await api('/v1/admin/permission', 'PATCH', { projectId, sub, role });
    if (currentSection === 'permissions') {
      creating = false;
      selected = role ? JSON.stringify([projectId, sub]) : null;
    }
    return role ? 'Permiso guardado.' : 'Permiso retirado.';
  });
}

function invitationForm() {
  const root = paper('Autorizar invitación', 'La persona podrá entrar con ese correo de Google durante los próximos 30 días.');
  form(root, [
    field('Correo de Google', input('email', '', { type: 'email', maxLength: 254, autocomplete: 'off' })),
    field('Rol en el estudio', select('role', Object.entries(roles), 'reader')),
  ], 'Autorizar invitación', async fields => {
    const email = fields.get('email').trim().toLowerCase(), role = fields.get('role');
    if (role === 'administrator' && !confirm('¿Autorizar a ' + email + ' como administrador de todo el estudio?')) return;
    const known = (data.invitations || []).find(item => item.email === email && item.status === 'pending');
    if (known && !confirm('¿Sustituir la invitación de ' + email + '?\nRol anterior: ' + roles[known.role] + '. Rol nuevo: ' + roles[role] +
      '.\nEl plazo de 30 días vuelve a empezar.')) return;
    await api('/v1/admin/invitations', 'POST', { email, role });
    if (currentSection === 'invitations') {
      creating = false;
      selected = email;
    }
    return 'Invitación autorizada. Comparte el acceso con la persona invitada.';
  });
}

function invitationDetails(invitation) {
  const root = paper(invitation.email, invitationStates[invitation.status]);
  rows(group(root, 'Datos de la invitación'), [
    ['Rol', roles[invitation.role]], ['Autorizada', date(invitation.created_at)], ['Vencimiento', date(invitation.expires_at)],
  ]);
  if (invitation.status === 'pending') form(root, [], 'Revocar invitación', async () => {
    if (!confirm('¿Revocar la invitación de ' + invitation.email + '?')) return;
    await api('/v1/admin/invitation', 'PATCH', { email: invitation.email });
    return 'Invitación revocada.';
  }, 'danger');
}

function eventDetails(event) {
  const root = paper(actions[event.action] || event.action, date(event.at));
  const actor = (data.users || []).find(user => user.sub === event.actor_sub);
  const target = (data.users || []).find(user => user.sub === event.target_sub) || (data.projects || []).find(project => project.id === event.target_sub);
  rows(group(root, 'Registro de actividad'), [
    ['Cuenta', actor?.display_name || event.actor_sub],
    ['Referencia', target?.display_name || target?.name || event.target_sub],
  ]);
}

// Una ficha que la búsqueda dejó fuera se ve pero no se puede usar; lo escrito se conserva.
function syncExcluded() {
  const content = find('content');
  content.querySelector('.excluded-note')?.remove();
  const node = content.querySelector('.paper');
  if (!node || currentSection === 'overview') return;
  const term = find('filter').value.trim().toLocaleLowerCase();
  const records = recordData();
  const shown = !creating && records.some(record => record.key === selected);
  const excluded = shown && !(records.find(record => record.key === selected).name + ' ' + records.find(record => record.key === selected).caption).toLocaleLowerCase().includes(term);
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

function render() {
  renderSection();
  syncExcluded();
}

function renderSection() {
  if (currentSection === 'overview') return overview();
  const records = recordData();
  if (!creating && !records.some(record => record.key === selected)) selected = records[0]?.key || null;
  renderRegistry(records);
  const blocked = required[currentSection].filter(path => failures[path]);
  if (blocked.length) return failureBlock(paper(sections[currentSection].title, 'No se pudo consultar esta sección.'), blocked);
  if (required[currentSection].some(path => !data[path])) return paper(sections[currentSection].title, loading ? 'Consultando el estudio…' : 'Usa Actualizar para volver a consultar esta sección.');
  if (creating) return { projects: projectForm, invitations: invitationForm, permissions: permissionForm }[currentSection]();
  const current = records.find(record => record.key === selected)?.value;
  if (!current) return paper(sections[currentSection].title, 'Todavía no hay registros en esta sección.');
  const views = { users: userDetails, projects: projectDetails, production: productionDetails, permissions: permissionForm, invitations: invitationDetails, events: eventDetails };
  views[currentSection](current);
}

find('navigation').addEventListener('click', event => {
  const item = event.target.closest('[data-section]');
  if (item) navigate(item.dataset.section);
});
find('refresh').addEventListener('click', () => refresh());
find('filter').addEventListener('input', () => {
  renderRegistry(recordData());
  syncExcluded();
});
find('create').addEventListener('click', () => {
  creating = true;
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
window.addEventListener('hashchange', selectSection);

async function initialize() {
  try {
    session = JSON.parse(sessionStorage.getItem(sessionKey));
    const query = new URLSearchParams(location.search);
    if (query.get('drive')) {
      driveReturn = query.get('drive') === 'connected' ? 'Google Drive autorizado.' : 'No se completó la autorización de Drive.';
      history.replaceState(null, '', '/admin');
    }
    if (query.get('login') === 'return') {
      status('Verificando acceso…');
      await finishLogin();
    }
    if (session?.expiresAt > Date.now() / 1000) {
      showWorkspace();
      selectSection();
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
  }
}

initialize();
