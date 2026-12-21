// Se carga sin diferir en <head>, antes del primer pintado, para que el tema guardado no produzca destello.
// La preferencia vive solo en este navegador (localStorage); el servidor no la conoce.
(function () {
  var modes = ['sistema', 'oscuro', 'claro'];
  var accents = ['lavanda', 'orquidea', 'turquesa', 'coral', 'grafito'];
  var keys = { mode: 'infinity-admin-tema', accent: 'infinity-admin-enfasis' };
  var system = window.matchMedia('(prefers-color-scheme: light)');
  function read(key, list, fallback) {
    try {
      var value = localStorage.getItem(key);
      return list.indexOf(value) >= 0 ? value : fallback;
    } catch (error) { return fallback; }
  }
  function current() {
    return { mode: read(keys.mode, modes, 'sistema'), accent: read(keys.accent, accents, 'lavanda') };
  }
  function apply() {
    var choice = current();
    var dark = choice.mode === 'sistema' ? !system.matches : choice.mode === 'oscuro';
    var root = document.documentElement;
    root.className = root.className.replace(/(^|\s)(t|e)-\S+/g, '').trim() + ' t-' + (dark ? 'oscuro' : 'claro') + ' e-' + choice.accent;
    return choice;
  }
  function save(change) {
    var choice = Object.assign(current(), change);
    try {
      localStorage.setItem(keys.mode, choice.mode);
      localStorage.setItem(keys.accent, choice.accent);
    } catch (error) { /* sin almacenamiento: se aplica solo en esta visita */ }
    // El fundido solo existe mientras cambia el tema, y no con «reducir movimiento».
    var root = document.documentElement;
    if (!window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      root.classList.add('tema-fade');
      setTimeout(function () { root.classList.remove('tema-fade'); }, 280);
    }
    apply();
    return choice;
  }
  apply();
  system.addEventListener('change', apply);
  window.addEventListener('storage', apply);
  window.infinityAppearance = { modes: modes, accents: accents, current: current, save: save };
})();
