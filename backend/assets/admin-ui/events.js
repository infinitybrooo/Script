import { actions, date, group, paper, rows, state } from './core.js';

export function eventDetails(event) {
  const root = paper(actions[event.action] || event.action, date(event.at));
  const actor = (state.data.users || []).find(user => user.sub === event.actor_sub);
  const target = (state.data.users || []).find(user => user.sub === event.target_sub) || (state.data.projects || []).find(project => project.id === event.target_sub);
  rows(group(root, 'Registro de actividad'), [
    ['Cuenta', actor?.display_name || event.actor_sub],
    ['Referencia', target?.display_name || target?.name || event.target_sub],
  ]);
}
