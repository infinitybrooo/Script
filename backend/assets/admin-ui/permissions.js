import { confirmDialog } from './dialog.js';
import { api, element, field, form, paper, roles, select, state } from './core.js';

export function permissionForm(permission) {
  const root = permission
    ? paper(permission.display_name, permission.email + ' · ' + permission.project_name)
    : paper('Asignar permiso a un proyecto');
  const users = state.data.users.filter(user => user.role !== 'administrator' && user.active);
  if (!permission && (!users.length || !state.data.projects.length)) {
    root.append(element('p', 'Necesitas al menos un proyecto y un usuario activo con un rol distinto de administrador.', 'note'));
    return;
  }
  const accessRoles = Object.entries(roles).filter(([key]) => key !== 'administrator');
  if (permission) accessRoles.push(['', 'Retirar el permiso']);
  const fields = permission ? [] : [
    field('Proyecto', select('projectId', state.data.projects.map(project => [project.id, project.name]))),
    field('Usuario', select('sub', users.map(user => [user.sub, user.display_name + ' · ' + user.email]))),
  ];
  const role = select('role', accessRoles, permission?.role || 'reader');
  fields.push(field('Permiso del proyecto', role));
  const hint = element('p', '', 'note');
  root.append(hint);
  const userField = fields[1]?.querySelector('select');
  function showEffectiveRole() {
    const account = state.data.users.find(user => user.sub === (permission?.user_sub || userField?.value));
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
    const previous = state.data.permissions.find(item => item.project_id === projectId && item.user_sub === sub)?.role;
    const levels = ['reader', 'commenter', 'editor'];
    if (previous && levels.indexOf(role ?? '') < levels.indexOf(previous)) {
      const account = state.data.users.find(user => user.sub === sub), project = state.data.projects.find(item => item.id === projectId);
      const text = (role ? '¿Bajar el permiso de ' : '¿Retirar el acceso de ') + (account?.display_name || sub) +
        (account?.email ? ' (' + account.email + ')' : '') + (role ? ' en ' : ' al proyecto ') + (project?.name || projectId) + '?\n' +
        'Rol anterior: ' + roles[previous] + '. Rol nuevo: ' + (role ? roles[role] : 'ninguno') + '.\n' +
        'Para recuperarlo, vuelve a asignar el permiso en Permisos.';
      const [title, ...lines] = text.split('\n');
      if (!await confirmDialog({ title, lines, confirm: role ? 'Bajar permiso' : 'Retirar acceso', mark: 'lock', tone: 'danger' })) return false;
    }
    await api('/v1/admin/permission', 'PATCH', { projectId, sub, role });
    if (state.currentSection === 'permissions') {
      state.creating = false;
      state.selected = role ? JSON.stringify([projectId, sub]) : null;
    }
    return role ? 'Permiso guardado.' : 'Permiso retirado.';
  });
}
