export const state = {
  session: undefined, currentSection: 'overview', selected: null, creating: false, loading: false, saving: false,
  latestLoad: 0, data: {}, failures: {}, driveReturn: '',
  dirty: new Set(), editors: new Map(),
};
// admin.js registra aquí refresh y render para evitar dependencias circulares con las secciones.
export const hooks = {};

export const find = id => document.getElementById(id);
export const sections = {
  overview: { title: 'Inicio' },
  users: { title: 'Usuarios' },
  projects: { title: 'Proyectos', create: 'Nuevo proyecto' },
  production: { title: 'Gestión de etapas' },
  permissions: { title: 'Permisos', create: 'Asignar permiso' },
  invitations: { title: 'Invitaciones', create: 'Autorizar invitación' },
  events: { title: 'Actividad' },
};
export const roles = { administrator: 'Administrador', editor: 'Editor', commenter: 'Comentarista', reader: 'Lector' };
export const invitationStates = { pending: 'Pendiente', accepted: 'Aceptada', revoked: 'Revocada', expired: 'Vencida' };
export const actions = {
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
  'android.release.revoked': 'Versión de Android retirada',
  'windows.release.revoked': 'Versión de Windows retirada',
  'document.published': 'Documento publicado',
  'episode.renumbered': 'Capítulos renumerados',
  'project.cheatguys.linked': 'Proyecto vinculado',
  'project.cover.updated': 'Carátula del proyecto actualizada',
};
// Acción sin traducir: se dice en español y el código queda como detalle, nunca como título.
export const actionName = code => actions[code] || 'Otra acción del estudio';
export const errors = {
  administrator_required: 'Esta cuenta necesita el rol de administrador.',
  session_required: 'Inicia sesión para continuar.',
  session_expired_or_revoked: 'La sesión terminó: caducó o se cerró desde otro lugar. Vuelve a iniciar sesión.',
  session_expired_local: 'La sesión caducó. Inicia sesión de nuevo con Google.',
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
  invalid_user_profile: 'Revisa el nombre de la cuenta.',
  invalid_role: 'Elige un rol válido.',
  invalid_permission: 'Revisa el proyecto, la cuenta y el rol del permiso.',
  decision_reason_required: 'Escribe el motivo de la decisión.',
  network: 'No se pudo conectar con Infinity Script. Vuelve a intentarlo.',
};
export const sessionKey = 'infinity-admin-session';
export const stages = { draft: 'Borrador', review: 'Revisión', preliminary: 'Preliminar', final: 'Final' };
export const loginKey = 'infinity-admin-login';
export const dateFormat = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short' });
export const date = value => value ? dateFormat.format(new Date(value * 1000)) : '—';
export function element(tag, text, className) {
  const node = document.createElement(tag);
  if (text !== undefined) node.textContent = text;
  if (className) node.className = className;
  return node;
}

// Iconos de trazo (estilo Lucide) para los estados; cada uno con su forma y siempre junto a una palabra.
const iconPaths = {
  menu: ['M3 5h18M3 12h18M3 19h18'],
  folder: ['M3 6.5A1.5 1.5 0 0 1 4.5 5H9l2 2.5h8.5A1.5 1.5 0 0 1 21 9v9.5a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 3 18.5z'],
  search: ['M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14M20 20l-4-4'],
  forward: ['M9 6l6 6-6 6'],
  tick: ['m5 12.5 4.5 4.5L19 7'],
  next: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z','M8 12h8M13 9l3 3-3 3'],
  away: ['M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8M2 21a7 7 0 0 1 7-7M15 15l6 6M21 15l-6 6'],
  save: ['M5 3h11l3 3v15H5zM8 3v6h7V3M8 21v-7h8v7'],
  lock: ['M7 11h10q2 0 2 2v5q0 2-2 2H7q-2 0-2-2v-5q0-2 2-2M8 11V8a4 4 0 0 1 8 0v3'],
  plus: ['M12 5v14M5 12h14'],
  refresh: ['M20 11a8 8 0 0 0-14-4L4 9M4 4v5h5M4 13a8 8 0 0 0 14 4l2-2M20 20v-5h-5'],

  error: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'M12 7v6M12 16.6v.01'],
  info: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'M12 11v5M12 7.8v.01'],
  loading: ['M12 3v4M12 17v4m-6.4-15.4 2.8 2.8m7.2 7.2 2.8 2.8M3 12h4M17 12h4'],
  home: ['M3 10.5 12 3l9 7.5M5 9.5V21h14V9.5M10 21v-6h4v6'],
  mail: ['M5 5h14q2 0 2 2v10q0 2-2 2H5q-2 0-2-2V7q0-2 2-2M3 7l9 6 9-6'],
  invite: ['M3 8v10a1 1 0 0 0 1 1h9M3 8a1 1 0 0 1 1-1h16a1 1 0 0 1 1 1v3M3 8l9 6 5-3M19 15v6M16 18h6'],
  alert: ['M12 3 2 20h20z', 'M12 10v4', 'M12 17.2v.01'],
  offline: ['M3 3l18 18M5 12.5a10 10 0 0 1 5-2.6M14 9.9a10 10 0 0 1 5 2.6M8.5 16a5 5 0 0 1 7 0M12 20h.01'],
  check: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'm8 12 3 3 5-6'],
  inbox: ['M3 13h5l1.5 3h5L16 13h5', 'M5.5 5h13L21 13v6H3v-6z'],
  close: ['M6 6l12 12', 'M18 6 6 18'],
  back: ['M15 6l-6 6 6 6'],
  draft: ['M12 20h9', 'M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z'],
  preliminary: ['M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z', 'M14 3v6h6', 'M8 13h8', 'M8 17h5'],
  review: ['M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z', 'M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z'],
  final: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'm8 12 3 3 5-6'],
  none: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'M8 12h8'],
  clock: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'M12 7v5l3 2'],
  user: ['M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8z', 'M4 21a8 8 0 0 1 16 0'],
};
export function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  for (const [key, value] of Object.entries({ width: 20, height: 20, viewBox: '0 0 24 24', fill: 'none', stroke: 'currentColor', 'stroke-width': 1.75, 'stroke-linecap': 'round', 'stroke-linejoin': 'round', 'aria-hidden': 'true' })) svg.setAttribute(key, value);
  svg.classList.add('icon');
  for (const d of iconPaths[name]) {
    const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
    path.setAttribute('d', d);
    svg.append(path);
  }
  return svg;
}

// Aviso de resultado en la ficha: entra con el gesto de aviso y se va solo a los 4 s (con menos movimiento se queda hasta cerrarlo).
let noticeTimer;
export function notice(text) {
  clearTimeout(noticeTimer);
  find('content').querySelector('.notice')?.remove();
  const box = element('div', undefined, 'notice');
  box.setAttribute('role', 'status');
  const close = button(undefined, () => { clearTimeout(noticeTimer); box.remove(); }, 'icon-button');
  close.setAttribute('aria-label', 'Cerrar aviso');
  close.append(icon('close'));
  box.append(icon('check'), element('span', text), close);
  const paperNode = find('content').querySelector('.paper');
  if (!paperNode) return;
  paperNode.querySelector('header').after(box);
  if (!matchMedia('(prefers-reduced-motion: reduce)').matches) noticeTimer = setTimeout(() => box.remove(), 4000);
}

export function button(text, onClick, className) {
  const node = element('button', text, className);
  node.type = 'button';
  node.addEventListener('click', onClick);
  return node;
}

// Tras perder la sesión el aviso se queda en la pantalla de acceso; lo que llegue tarde de consultas viejas no lo pisa.
let loginNotice = '';
export const hasLoginNotice = () => Boolean(loginNotice);
export const clearLoginNotice = () => { loginNotice = ''; };
export function endSession(text) {
  showLogin();
  loginNotice = text;
  status(text, 'negative');
  find('google-login').focus();
}

export function currentTime() {
  return new Date().toLocaleTimeString('es-MX', { hourCycle: 'h23', hour: '2-digit', minute: '2-digit' });
}

export function status(text, tone = '') {
  if (state.stale && !state.loading && !tone) return;
  if (find('workspace').hidden && loginNotice && text !== loginNotice) return;
  const target = find('workspace').hidden ? find('login-message') : find('status');
  target.textContent = text;
  target.className = tone;
  if (target.id === 'status') {
    const updated = text === 'Datos actualizados' && state.updated;
    target.prepend(icon(tone === 'negative' ? 'alert' : state.loading ? 'clock' : 'check'));
    if (updated) target.append(' a las ' + updated);
  }
}

export function message(error) {
  return errors[error.code] || 'No se pudo completar la operación. Vuelve a intentarlo.';
}

// Sin conexión, permiso denegado y error del servidor se dicen distinto; nunca como «vacío».
export function failureText(error) {
  if (error.code === 'network') return 'Sin conexión con Infinity Script. Revisa tu red.';
  if (error.status === 403 && !errors[error.code]) return 'Esta cuenta no tiene permiso para consultar esto.';
  return errors[error.code] || 'No se pudo consultar. Vuelve a intentarlo.';
}

// Las lecturas iguales en curso se comparten y se cancelan cuando una consulta nueva las deja obsoletas. Las escrituras no se tocan.
const reads = { controller: new AbortController(), shared: new Map() };
export function cancelReads() {
  reads.controller.abort();
  reads.controller = new AbortController();
  reads.shared.clear();
  state.editors = new Map();
}

export function api(path, method = 'GET', body) {
  if (state.stale && method !== 'GET' && path !== '/v1/logout') return Promise.reject({ code: 'network' });
  if (method !== 'GET') return send(path, method, body);
  const key = (state.session?.token || '') + ' ' + path;
  let shared = reads.shared.get(key);
  if (!shared) {
    shared = send(path, method, body, reads.controller.signal).finally(() => { if (reads.shared.get(key) === shared) reads.shared.delete(key); });
    reads.shared.set(key, shared);
  }
  return shared;
}

async function send(path, method, body, signal) {
  const session = state.session;
  const section = state.currentSection;
  const headers = new Headers();
  if (state.session?.token) headers.set('Authorization', 'Bearer ' + state.session.token);
  if (body !== undefined) headers.set('Content-Type', 'application/json');
  let result;
  try {
    result = await fetch(path, {
      method, headers, cache: 'no-store', redirect: 'error',
      body: body === undefined ? undefined : JSON.stringify(body), signal,
    });
  } catch {
    if (signal?.aborted) throw Object.assign(new Error('aborted'), { code: 'aborted' });
    if (session && session === state.session && section === state.currentSection && !state.loading) hooks.offline?.();
    throw Object.assign(new Error('network'), { code: 'network' });
  }
  const value = await result.json().catch(() => ({}));
  if (session !== state.session || signal?.aborted) throw Object.assign(new Error('aborted'), { code: 'aborted' });
  if (!result.ok) {
    // Solo una lectura denegada (o perder el proyecto) borra la sección; otras escrituras rechazadas solo avisan.
    if (result.status === 403 && (method === 'GET' || value.error === 'project_not_authorized') && value.error !== 'administrator_required' && section === state.currentSection && section !== 'overview' && !state.loading) hooks.denied?.();
    if (state.session && (result.status === 401 || value.error === 'administrator_required')) {
      endSession(value.error === 'administrator_required' ? errors.administrator_required : errors[value.error] || errors.session_required);
    }
    throw Object.assign(new Error(value.error), { code: value.error, status: result.status });
  }
  return value;
}

export function showLogin() {
  cancelReads();
  hooks.clear?.();
  find('account-panel').hidden = true;
  find('account-menu').setAttribute('aria-expanded', 'false');
  state.profileEmail = undefined;
  state.session = undefined;
  state.dirty.clear();
  state.editors = new Map();
  sessionStorage.removeItem(sessionKey);
  state.latestLoad++;
  state.loading = false;
  state.data = {};
  state.failures = {};
  state.selected = null;
  state.creating = false;
  find('records').replaceChildren();
  find('content').replaceChildren();
  find('account-name').textContent = '';
  find('workspace').hidden = true;
  find('account').hidden = true;
  find('login').hidden = false;
}

export function showWorkspace() {
  clearLoginNotice();
  find('account-name').textContent = state.session.name;
  find('workspace').hidden = false;
  find('account').hidden = false;
  find('login').hidden = true;
}

export const sectionFromUrl = () => {
  const key = location.hash.slice(1);
  return Object.hasOwn(sections, key) ? key : 'overview';
};

export function navigate(key) {
  if (sectionFromUrl() === key) return;
  location.hash = key;
}

export async function fetchPaths(paths) {
  const results = await Promise.allSettled(paths.map(path => api(path.startsWith('/') ? path : '/v1/admin/' + path)));
  return paths.map((path, index) => results[index].status === 'fulfilled'
    ? { path, value: results[index].value } : { path, error: results[index].reason });
}

// Reintenta solo los recursos que fallaron, sin tocar los que ya cargaron.
export async function retryPaths(paths) {
  const request = state.latestLoad;
  status('Consultando el estudio…');
  const results = await fetchPaths(paths);
  if (request !== state.latestLoad) {
    const failed = results.find(result => result.error);
    if (!state.session && failed) status(failureText(failed.error), 'negative');
    return;
  }
  for (const result of results) {
    if (result.error) state.failures[result.path] = result.error;
    else {
      state.data[result.path] = result.value;
      delete state.failures[result.path];
    }
  }
  if (state.stale) return;
  if (results.some(result => !result.error)) state.updated = currentTime();
  hooks.render();
  const failed = results.find(result => result.error);
  status(failed ? failureText(failed.error) : 'Datos actualizados', failed ? 'negative' : '');
}

export function failureBlock(root, paths) {
  const pending = paths.filter(path => state.failures[path]);
  const box = element('div', undefined, 'failure');
  box.append(icon(state.failures[pending[0]].code === 'network' ? 'offline' : 'error'), element('p', failureText(state.failures[pending[0]]), 'negative'), button('Reintentar', () => retryPaths(pending), 'secondary'));
  root.append(box);
  return box;
}

export function paper(title, subtitle) {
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

export function group(root, title) {
  const section = element('section');
  section.append(element('h2', title));
  root.append(section);
  return section;
}

export function rows(root, values) {
  const list = element('dl', undefined, 'rows');
  for (const [label, value] of values) {
    const row = element('div');
    row.append(element('dt', label), element('dd', value || '—'));
    list.append(row);
  }
  root.append(list);
}

export function field(label, input) {
  const wrapper = element('label', undefined, 'field');
  wrapper.append(element('span', label), input);
  return wrapper;
}

export function input(name, value = '', config = {}) {
  return Object.assign(element('input'), { name, value, required: true, ...config });
}

export function select(name, options, value) {
  const control = Object.assign(element('select'), { name });
  for (const [key, label] of options) control.append(new Option(label, key));
  if (value !== undefined) control.value = value;
  return control;
}

export function form(root, fields, label, submit, className = 'primary') {
  const node = element('form');
  const action = element('button', label, className);
  action.type = 'submit';
  node.append(...fields, action);
  node.addEventListener('submit', async event => {
    event.preventDefault();
    if (state.saving || state.loading || state.stale) return;
    const values = new FormData(node);
    state.saving = true;
    action.setAttribute('aria-disabled', 'true');
    try {
      const result = await submit(values);
      if (result === false) return;
      state.dirty.delete(node);
      if (result && state.session) await hooks.refresh(result);
      else if (result) status(result, 'positive');
    } catch (error) {
      status(message(error), 'negative');
    } finally {
      state.saving = false;
      action.removeAttribute('aria-disabled');
    }
  });
  root.append(node);
  return node;
}
