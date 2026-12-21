export const state = {
  session: undefined, currentSection: 'overview', selected: null, creating: false, loading: false, saving: false,
  latestLoad: 0, data: {}, failures: {}, driveReturn: '',
};
// admin.js registra aquí refresh y render para evitar dependencias circulares con las secciones.
export const hooks = {};

export const find = id => document.getElementById(id);
export const sections = {
  overview: { title: 'Inicio' },
  users: { title: 'Usuarios' },
  projects: { title: 'Proyectos', create: 'Nuevo proyecto' },
  production: { title: 'Producción' },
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
};
export const errors = {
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

export function button(text, onClick, className) {
  const node = element('button', text, className);
  node.type = 'button';
  node.addEventListener('click', onClick);
  return node;
}

export function status(text, tone = '') {
  const target = find('workspace').hidden ? find('login-message') : find('status');
  target.textContent = text;
  target.className = tone;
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

export async function api(path, method = 'GET', body) {
  const headers = new Headers();
  if (state.session?.token) headers.set('Authorization', 'Bearer ' + state.session.token);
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
    if (state.session && (result.status === 401 || value.error === 'administrator_required')) {
      showLogin();
    }
    throw Object.assign(new Error(value.error), { code: value.error, status: result.status });
  }
  return value;
}

export function showLogin() {
  state.session = undefined;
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
  hooks.render();
  const failed = results.find(result => result.error);
  status(failed ? failureText(failed.error) : 'Datos actualizados', failed ? 'negative' : '');
}

export function failureBlock(root, paths) {
  const pending = paths.filter(path => state.failures[path]);
  const box = element('div', undefined, 'failure');
  box.append(element('p', failureText(state.failures[pending[0]]), 'negative'), button('Reintentar', () => retryPaths(pending), 'secondary'));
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
    if (state.saving || state.loading) return;
    const values = new FormData(node);
    state.saving = true;
    action.disabled = true;
    try {
      const result = await submit(values);
      if (result && state.session) await hooks.refresh(result);
      else if (result) status(result, 'positive');
    } catch (error) {
      status(message(error), 'negative');
    } finally {
      state.saving = false;
      action.disabled = false;
    }
  });
  root.append(node);
  return node;
}
