import { icon } from './core.js';
// Menú de cuenta: preferencia de tema y énfasis. La lógica de aplicar vive en theme-boot.js.
// Si theme-boot.js no cargó (bloqueado), el panel sigue funcionando con el tema por defecto en esta visita.
const appearance = window.infinityAppearance ?? (() => {
  const choice = { mode: 'sistema', accent: 'lavanda' };
  return { modes: ['sistema', 'oscuro', 'claro'], accents: ['lavanda', 'orquidea', 'turquesa', 'coral', 'grafito'], current: () => ({ ...choice }), save: change => Object.assign(choice, change) };
})();
const trigger = document.getElementById('account-menu');
const panel = document.getElementById('account-panel');
const modeGroup = document.getElementById('theme-modes');
const accentGroup = document.getElementById('theme-accents');
const accentName = document.getElementById('accent-name');
const names = { lavanda: 'Lavanda', orquidea: 'Orquídea', turquesa: 'Turquesa', coral: 'Coral', grafito: 'Grafito' };
let closing = 0;

function sync() {
  const choice = appearance.current();
  modeGroup.dataset.sel = String(appearance.modes.indexOf(choice.mode));
  for (const item of modeGroup.querySelectorAll('[data-mode]')) mark(item, item.dataset.mode === choice.mode);
  for (const item of accentGroup.querySelectorAll('[data-accent]')) mark(item, item.dataset.accent === choice.accent);
  accentName.textContent = names[choice.accent];
}
function mark(item, on) {
  item.setAttribute('aria-checked', String(on));
  item.tabIndex = on ? 0 : -1;
}
function open() {
  const name = document.getElementById('account-name').textContent;
  document.getElementById('profile-name').textContent = name;
  document.getElementById('avatar').replaceChildren(icon('user'));
  clearTimeout(closing);
  panel.classList.remove('closing');
  panel.hidden = false;
  trigger.setAttribute('aria-expanded', 'true');
  sync();
  panel.querySelector('[aria-checked=true]').focus();
}
function close(restoreFocus = true) {
  if (panel.hidden) return;
  trigger.setAttribute('aria-expanded', 'false');
  const hide = () => { panel.hidden = true; panel.classList.remove('closing'); };
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) hide();
  else { panel.classList.add('closing'); closing = setTimeout(hide, 140); }
  if (restoreFocus) trigger.focus();
}

trigger.addEventListener('click', () => (panel.hidden || panel.classList.contains('closing') ? open() : close()));
panel.addEventListener('keydown', event => {
  if (event.key === 'Escape') { event.preventDefault(); close(); }
});
document.addEventListener('pointerdown', event => {
  if (!panel.hidden && !event.target.closest('#account')) close(false);
});
for (const [group, attribute, field] of [[modeGroup, 'mode', 'mode'], [accentGroup, 'accent', 'accent']]) {
  group.addEventListener('click', event => {
    const item = event.target.closest('[data-' + attribute + ']');
    if (!item) return;
    appearance.save({ [field]: item.dataset[attribute] });
    sync();
  });
  group.addEventListener('keydown', event => {
    const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[event.key];
    if (!step) return;
    event.preventDefault();
    const items = [...group.querySelectorAll('[data-' + attribute + ']')];
    const next = items[(items.indexOf(document.activeElement) + step + items.length) % items.length];
    appearance.save({ [field]: next.dataset[attribute] });
    sync();
    next.focus();
  });
}
// Si se cierra la sesión con el menú abierto, no debe reaparecer abierto al volver a entrar.
new MutationObserver(() => { if (document.getElementById('account').hidden) { clearTimeout(closing); panel.hidden = true; panel.classList.remove('closing'); trigger.setAttribute('aria-expanded', 'false'); } })
  .observe(document.getElementById('account'), { attributes: true, attributeFilter: ['hidden'] });
window.addEventListener('storage', sync);
matchMedia('(prefers-color-scheme: light)').addEventListener('change', sync);
sync();
