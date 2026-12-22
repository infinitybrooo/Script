import { element, icon } from './core.js';

// Grupo de opciones excluyentes (segmentado o chips): role=radiogroup, una sola parada de tabulador y flechas para moverse.
// Un input oculto con el nombre dado lleva el valor para los formularios y las pruebas.
export function choiceGroup({ name, label, options, value, onChange, className = '' }) {
  const group = element('div', undefined, 'choice-group ' + className);
  group.setAttribute('role', 'radiogroup');
  group.setAttribute('aria-label', label);
  const hidden = Object.assign(element('input'), { type: 'hidden', name, value });
  const buttons = new Map();
  group.append(hidden);
  function mark() {
    for (const [key, item] of buttons) {
      item.setAttribute('aria-checked', String(key === hidden.value));
      item.tabIndex = key === hidden.value ? 0 : -1;
    }
  }
  function pick(key, focus) {
    const changed = hidden.value !== key;
    hidden.value = key;
    mark();
    if (focus) buttons.get(key).focus();
    if (changed) {
      hidden.dispatchEvent(new Event('change', { bubbles: true }));
      onChange?.(key);
    }
  }
  for (const option of options) {
    const item = element('button', undefined, 'choice' + (option.stage ? ' stage-' + option.stage : ''));
    item.type = 'button';
    item.setAttribute('role', 'radio');
    if (option.icon) item.append(icon(option.icon));
    item.append(element('span', option.label, 'choice-label'));
    if (option.count !== undefined) item.append(element('span', String(option.count), 'choice-count'));
    if (option.note) item.append(element('small', option.note, 'choice-note'));
    item.addEventListener('click', () => pick(option.value, false));
    buttons.set(option.value, item);
    group.append(item);
  }
  group.addEventListener('keydown', event => {
    const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[event.key];
    if (!step) return;
    event.preventDefault();
    const keys = [...buttons.keys()];
    pick(keys[(keys.indexOf(hidden.value) + step + keys.length) % keys.length], true);
  });
  // Vuelve a una opción sin avisar (cuando la persona decide no descartar cambios).
  group.set = key => { hidden.value = key; mark(); };
  group.counts = counts => {
    for (const [key, item] of buttons) item.querySelector('.choice-count')?.replaceChildren(String(counts[key] ?? 0));
  };
  mark();
  return group;
}
