import { confirmDialog } from './dialog.js';
import { api, date, element, field, find, form, group, input, paper, roles, rows, select, sessionKey, showLogin, state } from './core.js';

export function userDetails(user) {
  const root = paper(user.display_name, user.email);
  rows(group(root, 'Perfil'), [['Estado', user.active ? 'Activo' : 'Inactivo'], ['Verificado', date(user.verified_at)]]);
  form(root, [field('Nombre visible', input('name', user.display_name, { maxLength: 160 }))], 'Guardar nombre', async fields => {
    const name = fields.get('name').trim();
    await api('/v1/admin/user-profile', 'PATCH', { sub: user.sub, displayName: name, previousName: user.display_name });
    if (state.session?.sub === user.sub) {
      state.session.name = name;
      find('account-name').textContent = name;
      sessionStorage.setItem(sessionKey, JSON.stringify(state.session));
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
    const ownAccount = user.sub === state.session?.sub;
    if (!await confirmDialog({ title: '¿Cambiar el acceso de ' + user.email + ' y cerrar sus sesiones?', confirm: 'Cambiar acceso', mark: 'alert', tone: 'danger' })) return false;
    await api('/v1/admin/user', 'PATCH', { sub: user.sub, role, active });
    if (ownAccount) showLogin();
    return ownAccount ? 'Acceso actualizado. Inicia sesión de nuevo.' : 'Acceso actualizado.';
  });
}
