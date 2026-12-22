import { api, button, element, icon, failureBlock, form, group, input, navigate, paper, rows, state } from './core.js';

export function overview() {
  if (state.loading && !Object.keys(state.data).length && !Object.keys(state.failures).length) return paper('Administración del estudio', 'Consultando el estudio…');
  const root = paper('Administración del estudio', 'Cuentas, proyectos y acceso al espacio de trabajo.');
  const counts = [
    ['users', state.data.users?.filter(user => user.active).length, 'Usuarios activos'],
    ['projects', state.data.projects?.length, 'Proyectos registrados'],
    ['permissions', state.data.permissions?.length, 'Permisos asignados'],
    ['invitations', state.data.invitations?.filter(item => item.status === 'pending').length, 'Invitaciones pendientes'],
  ];
  const cards = element('div', undefined, 'overview-grid');
  for (const [key, number, label] of counts) {
    if (state.failures[key]) {
      const card = element('div', undefined, 'failed');
      card.append(element('strong', '—'), element('span', label));
      const failure = failureBlock(card, [key]);
      const retry = failure.querySelector('button');
      retry.prepend(icon('refresh'));
      card.append(retry);
      card.prepend(failure);
      if (state.failures[key].status === 500) failure.querySelector('p').textContent = 'No se pudo cargar';
      cards.append(card);
      continue;
    }
    const card = button(undefined, () => navigate(key));
    card.append(element('strong', number ?? '…'), element('span', label));
    cards.append(card);
  }
  root.append(cards);
  if (cards.querySelector('.failed')) {
    const note = element('p', undefined, 'note partial');
    note.append(icon('info'), 'Las demás tarjetas conservan sus cifras. Solo se reintenta lo que falló.');
    root.append(note);
  }
  const connection = group(root, 'Estado del estudio');
  if (['readiness', 'drive/status'].some(path => state.failures[path])) return failureBlock(connection, ['readiness', 'drive/status']);
  const ready = state.data.readiness;
  const drive = state.data['drive/status'];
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
