import { button, element, icon } from './core.js';

let counter = 0;
const focusable = 'button:not([disabled]), textarea:not([disabled]), input:not([disabled]), select:not([disabled]), [href], [tabindex]:not([tabindex="-1"])';

// Diálogo propio de confirmación: role=dialog y aria-modal, foco atrapado, Esc cancela y el foco vuelve al botón de origen.
// Devuelve null si se cancela, o { reason } si se confirma (reason solo cuando se pidió un motivo).
export function confirmDialog({ title, lines = [], warning = [], confirm, cancel: cancelLabel = 'Cancelar', tone = 'primary', mark = 'check', reason, content, context }) {
  return new Promise(resolve => {
    const opener = document.activeElement;
    const id = 'dialog-' + ++counter;
    const backdrop = element('div', undefined, 'dialog-backdrop');
    const box = element('section', undefined, 'dialog');
    box.setAttribute('role', 'dialog');
    box.setAttribute('aria-modal', 'true');
    box.setAttribute('aria-labelledby', id + '-title');
    box.setAttribute('aria-describedby', id + '-body');
    const heading = element('h2');
    heading.id = id + '-title';
    heading.append(icon(mark), element('span', title));
    const body = element('div', undefined, 'dialog-body');
    body.id = id + '-body';
    if (context) body.append(element('p', context, 'dialog-context'));
    if (content) body.append(content);
    for (const line of lines) body.append(element('p', line));
    for (const line of warning) {
      const note = element('p', undefined, 'dialog-warning');
      note.append(icon('alert'), element('span', line));
      body.append(note);
    }
    let area;
    if (reason) {
      area = Object.assign(element('textarea'), { name: 'reason', maxLength: 3000, rows: 3, required: true });
      const wrapper = element('label', undefined, 'field');
      wrapper.append(element('span', reason), area);
      body.append(wrapper);
    }
    const actions = element('div', undefined, 'dialog-actions');
    const cancel = button(cancelLabel, () => finish(null), 'secondary');
    const accept = button(confirm, () => {
      if (area) {
        area.value = area.value.trim();
        area.setCustomValidity(area.value ? '' : 'Escribe el motivo.');
        if (!area.reportValidity()) return;
      }
      finish({ reason: area?.value });
    }, tone);
    accept.prepend(icon(tone === 'danger' ? 'close' : 'tick'));
    actions.append(accept, cancel);
    box.append(heading, body, actions);
    backdrop.append(box);

    const others = [...document.body.children].filter(node => node.tagName !== 'SCRIPT').map(node => [node, node.inert]);
    let closing = false;
    function finish(result) {
      if (closing) return;
      closing = true;
      backdrop.classList.add('closing');
      if (matchMedia('(prefers-reduced-motion: reduce)').matches) close();
      else setTimeout(close, 140);
      function close() {
        if (backdrop.dataset.cancelled) result = null;
        cleanup(result);
      }
    }
    backdrop.cancel = () => { backdrop.dataset.cancelled = 'true'; finish(null); };
    function cleanup(result) {
      document.removeEventListener('focusin', keep, true);
      document.removeEventListener('keydown', escape, true);
      backdrop.remove();
      for (const [node, value] of others) node.inert = value;
      if (opener?.isConnected && !opener.disabled) opener.focus();
      resolve(result);
    }
    // Si el foco se escapa del diálogo, vuelve al primer control.
    function keep(event) {
      if (!box.contains(event.target)) (area ?? cancel).focus();
    }
    // Esc se escucha en todo el documento: sigue cancelando aunque el foco haya caído al fondo.
    function escape(event) {
      if (event.key === 'Escape') { event.preventDefault(); event.stopPropagation(); finish(null); }
    }
    document.addEventListener('keydown', escape, true);
    backdrop.addEventListener('mousedown', event => {
      if (event.target === backdrop) { event.preventDefault(); (area ?? cancel).focus(); }
    });
    box.addEventListener('keydown', event => {
      if (event.key !== 'Tab') return;
      const items = [...box.querySelectorAll(focusable)];
      const first = items[0], last = items.at(-1);
      if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
      else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
    });
    document.body.append(backdrop);
    for (const [node] of others) node.inert = true;
    document.addEventListener('focusin', keep, true);
    (area ?? cancel).focus();
  });
}
