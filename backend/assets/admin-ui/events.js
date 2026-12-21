import { actionName, date, group, paper, rows, state } from './core.js';

const userName = sub => (state.data.users || []).find(user => user.sub === sub)?.display_name;
const projectName = id => (state.data.projects || []).find(project => project.id === id)?.name;

// Responsable y referencia con nombres; una referencia compuesta «proyecto:cuenta» se resuelve por partes y nunca se muestra cruda.
export const actorName = event => userName(event.actor_sub) || 'Cuenta no disponible';
export function referenceName(event) {
  const target = event.target_sub;
  if (!target) return '—';
  const direct = userName(target) || projectName(target);
  if (direct) return direct;
  const [project, account, ...rest] = target.split(':');
  if (project && account && !rest.length && (projectName(project) || userName(account))) {
    return (projectName(project) || 'Proyecto no disponible') + ' · ' + (userName(account) || 'Cuenta no disponible');
  }
  return 'Ya no está disponible';
}

export function eventDetails(event) {
  const root = paper(actionName(event.action), date(event.at));
  rows(group(root, 'Registro de actividad'), [
    ['Responsable', actorName(event)],
    ['Referencia', referenceName(event)],
  ]);
}
