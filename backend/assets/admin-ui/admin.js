const find = id => document.getElementById(id);
const sections = {
  overview: { title: 'Inicio' },
  users: { title: 'Usuarios' },
  projects: { title: 'Proyectos', create: 'Registrar proyecto' },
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
  user_not_found: 'La cuenta ya no está disponible.',
  project_changed: 'El proyecto cambió en otra sesión. Actualiza antes de volver a editar.',
  user_profile_changed: 'La cuenta cambió en otra sesión. Actualiza antes de volver a editar.',
  invalid_email: 'Escribe un correo válido.',
  invalid_project: 'Revisa el identificador y el nombre del proyecto.',
  invalid_user_update: 'Revisa los datos del usuario.',
  network: 'No se pudo conectar con Infinity Script. Vuelve a intentarlo.',
};
const sessionKey = 'infinity-admin-session';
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
    throw Object.assign(new Error(value.error), { code: value.error });
  }
  return value;
}

function showLogin() {
  session = undefined;
  sessionStorage.removeItem(sessionKey);
  latestLoad++;
  loading = false;
  data = {};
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

async function refresh(success = '') {
  const request = ++latestLoad;
  const section = currentSection;
  const resources = {
    overview: ['users', 'projects', 'permissions', 'invitations', 'readiness', 'drive/status'],
    users: ['users'],
    projects: ['projects'],
    permissions: ['permissions', 'users', 'projects'],
    invitations: ['invitations'],
    events: ['events', 'users', 'projects'],
  };
  loading = true;
  status('Consultando el estudio…');
  if (!Object.keys(data).length) render();
  try {
    const values = await Promise.all(resources[section].map(path => api('/v1/admin/' + path)));
    if (request !== latestLoad) return;
    data = Object.fromEntries(resources[section].map((path, index) => [path, values[index]]));
    loading = false;
    status(success || 'Datos actualizados', success ? 'positive' : '');
    render();
  } catch (error) {
    if (request !== latestLoad && session) return;
    loading = false;
    data = {};
    if (session) render();
    status(success ? success + ' No se pudo actualizar la vista.' : message(error), 'negative');
  }
}

function recordData() {
  const records = data[currentSection] || [];
  switch (currentSection) {
    case 'users': return records.map(r => ({ key: r.sub, name: r.display_name, caption: r.email, value: r }));
    case 'projects': return records.map(r => ({ key: r.id, name: r.name, caption: providerName(r.provider), value: r }));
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
}

function overview() {
  const ready = data.readiness;
  if (!ready) return paper('Administración del estudio', loading ? 'Consultando el estudio…' : 'Usa Actualizar para volver a consultar el estudio.');
  const root = paper('Administración del estudio', 'Cuentas, proyectos y acceso al espacio de trabajo.');
  const counts = [
    ['users', data.users.filter(user => user.active).length, 'Usuarios activos'],
    ['projects', data.projects.length, 'Proyectos registrados'],
    ['permissions', data.permissions.length, 'Permisos asignados'],
    ['invitations', data.invitations.filter(item => item.status === 'pending').length, 'Invitaciones pendientes'],
  ];
  const cards = element('div', undefined, 'overview-grid');
  for (const [key, number, label] of counts) {
    const card = button(undefined, () => navigate(key));
    card.append(element('strong', number), element('span', label));
    cards.append(card);
  }
  root.append(cards);
  const drive = data['drive/status'];
  rows(group(root, 'Estado del estudio'), [
    ['Google Drive', drive.connected ? 'Conectado' : drive.retryable ? 'Temporalmente no disponible' : drive.configured ? 'Pendiente de conexión' : 'Sin configurar'],
    ['Cuenta de Drive', drive.connection?.email || (drive.configured ? drive.expectedAccount : null)],
    ['Cuentas fundadoras', ready.foundersReady ? 'Verificadas' : 'Verificación pendiente'],
    ['Aplicación obligatoria del acceso', ready.enforcementRequested ? (ready.enforcementAllowed ? 'Activa' : 'Pendiente de verificación') : 'Desactivada'],
  ]);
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
  rows(info, [['Almacenamiento', providerName(project.provider)], ['Carpeta de Drive', project.drive_folder_name]]);
  form(info, [field('Nombre del proyecto', input('name', project.name, { maxLength: 160 }))], 'Guardar nombre', async fields => {
    await api('/v1/admin/project', 'PATCH', { id: project.id, name: fields.get('name'), previousName: project.name });
    return 'Proyecto actualizado.';
  });
  if (project.folders.length) {
    const folders = element('ul', undefined, 'folder-list');
    for (const folder of project.folders) folders.append(element('li', folder.path));
    group(root, 'Carpetas vinculadas').append(folders);
  }
}

function providerName(provider) {
  return provider === 'GoogleDrive' ? 'Google Drive' : provider;
}

function projectForm() {
  const root = paper('Registrar proyecto', 'El proyecto se registra con almacenamiento local y queda disponible para asignar permisos.');
  const id = input('id', crypto.randomUUID(), { pattern: '[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}' });
  form(root, [field('Nombre del proyecto', input('name', '', { maxLength: 160 })), field('Identificador (UUID)', id)], 'Registrar proyecto', async fields => {
    const projectId = fields.get('id');
    await api('/v1/admin/projects', 'POST', { id: projectId, name: fields.get('name') });
    if (currentSection === 'projects') {
      creating = false;
      selected = projectId;
    }
    return 'Proyecto registrado.';
  });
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
    if (!role && !confirm('¿Retirar a esta cuenta el acceso al proyecto?')) return;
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
  const actor = data.users.find(user => user.sub === event.actor_sub);
  const target = data.users.find(user => user.sub === event.target_sub) || data.projects.find(project => project.id === event.target_sub);
  rows(group(root, 'Registro de actividad'), [
    ['Cuenta', actor?.display_name || event.actor_sub],
    ['Referencia', target?.display_name || target?.name || event.target_sub],
  ]);
}

function render() {
  if (currentSection === 'overview') return overview();
  const records = recordData();
  if (!creating && !records.some(record => record.key === selected)) selected = records[0]?.key || null;
  renderRegistry(records);
  if (!data[currentSection]) return paper(sections[currentSection].title, loading ? 'Consultando el estudio…' : 'Usa Actualizar para volver a consultar esta sección.');
  if (creating) return { projects: projectForm, invitations: invitationForm, permissions: permissionForm }[currentSection]();
  const current = records.find(record => record.key === selected)?.value;
  if (!current) return paper(sections[currentSection].title, 'Todavía no hay registros en esta sección.');
  const views = { users: userDetails, projects: projectDetails, permissions: permissionForm, invitations: invitationDetails, events: eventDetails };
  views[currentSection](current);
}

find('navigation').addEventListener('click', event => {
  const item = event.target.closest('[data-section]');
  if (item) navigate(item.dataset.section);
});
find('refresh').addEventListener('click', () => refresh());
find('filter').addEventListener('input', () => renderRegistry(recordData()));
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
    if (new URLSearchParams(location.search).get('login') === 'return') {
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
