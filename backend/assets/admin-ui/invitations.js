import { api, date, field, form, group, input, invitationStates, paper, roles, rows, select, state } from './core.js';

export function invitationForm() {
  const root = paper('Autorizar invitación', 'La persona podrá entrar con ese correo de Google durante los próximos 30 días.');
  form(root, [
    field('Correo de Google', input('email', '', { type: 'email', maxLength: 254, autocomplete: 'off' })),
    field('Rol en el estudio', select('role', Object.entries(roles), 'reader')),
  ], 'Autorizar invitación', async fields => {
    const email = fields.get('email').trim().toLowerCase(), role = fields.get('role');
    if (role === 'administrator' && !confirm('¿Autorizar a ' + email + ' como administrador de todo el estudio?')) return;
    const known = (state.data.invitations || []).find(item => item.email === email && item.status === 'pending');
    if (known && !confirm('¿Sustituir la invitación de ' + email + '?\nRol anterior: ' + roles[known.role] + '. Rol nuevo: ' + roles[role] +
      '.\nEl plazo de 30 días vuelve a empezar.')) return;
    await api('/v1/admin/invitations', 'POST', { email, role });
    if (state.currentSection === 'invitations') {
      state.creating = false;
      state.selected = email;
    }
    return 'Invitación autorizada. Comparte el acceso con la persona invitada.';
  });
}

export function invitationDetails(invitation) {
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
