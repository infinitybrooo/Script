import { confirmDialog } from './dialog.js';
import { api, date, element, field, form, group, input, invitationStates, paper, roles, rows, select, state } from './core.js';

export function invitationForm() {
  const root = paper('Autorizar invitación', 'La persona podrá entrar con ese correo de Google durante los próximos 30 días.');
  form(root, [
    field('Correo de Google', input('email', '', { type: 'email', maxLength: 254, autocomplete: 'off' })),
    field('Rol en el estudio', select('role', Object.entries(roles), 'reader')),
  ], 'Autorizar invitación', async fields => {
    const email = fields.get('email').trim().toLowerCase(), role = fields.get('role');
    if (role === 'administrator' && !await confirmDialog({ title: '¿Autorizar a ' + email + ' como administrador de todo el estudio?', confirm: 'Autorizar administrador', mark: 'alert', tone: 'danger' })) return false;
    const known = (state.data.invitations || []).find(item => item.email === email && item.status === 'pending');
    if (known) {
      const until = Math.floor(Date.now() / 1000) + 30 * 86400;
      const content = element('div', undefined, 'replacement');
      const day = seconds => new Date(seconds * 1000).toLocaleDateString('es-MX', { day: 'numeric', month: 'short' });
      content.append(element('p', email + ' ya tiene una invitación como ' + roles[known.role] +
        '. Pasará a ' + roles[role] + ' y el plazo de 30 días vuelve a empezar.'));
      rows(content, [['Ahora', roles[known.role] + ' · vence el ' + day(known.expires_at)],
        ['Después', roles[role] + ' · vence el ' + day(until)]]);
      if (!await confirmDialog({ title: 'Ya hay una invitación', content,
        confirm: 'Cambiar a ' + roles[role], mark: 'mail' })) return false;
    }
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
    if (!await confirmDialog({ title: '¿Revocar la invitación de ' + invitation.email + '?', confirm: 'Revocar invitación', mark: 'alert', tone: 'danger' })) return false;
    await api('/v1/admin/invitation', 'PATCH', { email: invitation.email });
    return 'Invitación revocada.';
  }, 'danger');
}
