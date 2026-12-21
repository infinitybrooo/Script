import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import test from 'node:test';

// Las paletas del panel web deben ser las de app/Core/StudioTheme.cs: este archivo las lee las dos y las compara.
const css = readFileSync(resolve(import.meta.dirname, '../assets/admin-ui/admin.css'), 'utf8');
const cs = readFileSync(resolve(import.meta.dirname, '../../app/Core/StudioTheme.cs'), 'utf8');

const hex = (value: string) => value.trim().toUpperCase();
// «#9E000000» (ARGB) -> [0, 0, 0, 0.62]; y «rgba(0,0,0,.62)» -> [0, 0, 0, 0.62].
const veilFromCs = (argb: string) => {
  const [, a, r, g, b] = argb.toUpperCase().match(/^#([0-9A-F]{2})([0-9A-F]{2})([0-9A-F]{2})([0-9A-F]{2})$/)!;
  return [parseInt(r, 16), parseInt(g, 16), parseInt(b, 16), Math.round(parseInt(a, 16) / 255 * 100) / 100];
};
const veilFromCss = (value: string) => value.match(/^rgba\(([^)]+)\)$/)![1].split(',').map(Number);

// Variables de la regla cuya lista de selectores contiene el selector pedido y que declara la variable `marca`.
function rule(selector: string, marca: string) {
  const found = [...css.matchAll(/(^|\n)([^{}\n@][^{}]*)\{([^{}]*)\}/g)].find(m => m[2].split(',').map(x => x.trim()).includes(selector) && m[3].includes(marca + ':'));
  assert.ok(found, 'No hay una regla ' + selector + ' con ' + marca + ' en admin.css');
  return Object.fromEntries([...found[3].matchAll(/(--[a-z-]+):([^;]+)/g)].map(m => [m[1], m[2]]));
}

const fields = ['Background', 'Surface', 'Raised', 'Bar', 'Ink', 'Muted', 'Line', 'Control', 'Hover', 'Veil', 'Accent', 'OnAccent', 'Selected',
  'Draft', 'Preliminary', 'Review', 'Final', 'Error', 'Success', 'Pending', 'Info'];
const variables = ['--bg', '--surface', '--raised', '--bar', '--ink', '--muted', '--line', '--control', '--hover', '--veil', '--accent', '--on-accent', '--selected',
  '--borrador', '--preliminar', '--revision', '--final', '--error', '--exito', '--pendiente', '--info'];

function palette(isDark: boolean) {
  const row = [...cs.matchAll(/new\(([^;]*?),\s*(true|false)\)/g)].find(m => m[2] === String(isDark));
  assert.ok(row, 'No se encontró la paleta ' + (isDark ? 'oscura' : 'clara') + ' en StudioTheme.cs');
  const values = row[1].split(',').map(x => x.trim().replace(/^"|"$/g, ''));
  assert.equal(values.length, fields.length);
  return Object.fromEntries(variables.map((name, i) => [name, values[i]]));
}
function emphasis() {
  const rows = [...cs.matchAll(/\(StudioAccent\.(\w+), (true|false)\) => \("(#\w+)", "(#\w+)", "(#\w+)"\)/g)];
  const result: Record<string, Record<string, string[]>> = {};
  for (const [, name, dark, accent, on, selected] of rows) (result[name] ??= {})[dark] = [accent, on, selected];
  result.Lavender = { true: ['#C9ACFA', '#211333', '#30283E'], false: ['#6C45C4', '#FFFFFF', '#ECE4FB'] };
  return result;
}

for (const [isDark, selector] of [[true, '.t-oscuro'], [false, '.t-claro']] as const) {
  test('admin.css: paleta ' + (isDark ? 'oscura' : 'clara') + ' igual a StudioTheme.cs', () => {
    const css = rule(selector, '--bg');
    for (const [name, expected] of Object.entries(palette(isDark))) {
      if (name === '--accent' || name === '--on-accent' || name === '--selected') continue;
      if (name === '--veil') assert.deepEqual(veilFromCss(css[name] ?? ''), veilFromCs(expected), selector + ' ' + name);
      else assert.equal(hex(css[name] ?? 'FALTA'), hex(expected), selector + ' ' + name);
    }
  });
}

test('admin.css: los cinco énfasis, oscuro y claro, iguales a StudioTheme.cs', () => {
  const css: Record<string, string> = { Lavender: 'lavanda', Orchid: 'orquidea', Turquoise: 'turquesa', Coral: 'coral', Graphite: 'grafito' };
  const expected = emphasis();
  assert.deepEqual(Object.keys(expected).sort(), Object.keys(css).sort());
  for (const [name, slug] of Object.entries(css)) {
    for (const dark of ['true', 'false']) {
      const vars = rule(dark === 'true' ? '.e-' + slug : '.t-claro.e-' + slug, '--accent');
      const [accent, on, selected] = expected[name][dark];
      assert.deepEqual([hex(vars['--accent']), hex(vars['--on-accent']), hex(vars['--selected'])], [accent, on, selected].map(hex), slug + ' ' + dark);
    }
  }
});

test('admin.css: sin colores sueltos fuera de las paletas y de las muestras de énfasis', () => {
  const rest = css.split('\n').filter(line => !/^(:root,|\.t-|\.e-|\.swatches \.sw-|\.t-claro \.swatches)/.test(line) && !line.startsWith('/*')).join('\n');
  const loose = rest.match(/#[0-9a-fA-F]{3,8}\b/g) ?? [];
  assert.deepEqual(loose, []);
});

test('admin.css: el modo «menos movimiento» apaga animaciones y transiciones', () => {
  assert.match(css, /@media \(prefers-reduced-motion:reduce\)\{[^}]*animation:none!important;transition:none!important/);
});
