import { state } from './core.js';
import { confirmDialog } from './dialog.js';

// Cambios sin guardar: los formularios que la persona tocó desde que se dibujaron. Con root, solo los de esa zona.
export function hasUnsaved(root) {
  for (const node of state.dirty) if (!node.isConnected) state.dirty.delete(node);
  return [...state.dirty].some(node => !root || root.contains(node));
}

export async function confirmDiscard(root) {
  if (!hasUnsaved(root)) return true;
  const answer = await confirmDialog({
    title: '¿Descartar los cambios sin guardar?', lines: ['Lo que escribiste en esta ficha todavía no se guardó.'],
    confirm: 'Descartar cambios', cancel: 'Seguir editando', tone: 'danger', mark: 'alert',
  });
  if (answer) for (const node of [...state.dirty]) if (!root || root.contains(node)) state.dirty.delete(node);
  return Boolean(answer);
}
