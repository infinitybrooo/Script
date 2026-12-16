import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {test} from 'node:test';
import {strFromU8, strToU8, unzipSync} from 'fflate';
import {makePackage, previousRelease, releaseVersion} from './package-mcp-release.mjs';

const tool = (name, properties = {}) => ({name, inputSchema: {type: 'object', properties}});
const baseline = {version: '1.8.0', tools: [tool('read'), tool('old')]};
const expected = {version: '1.9.0', tools: [tool('preview'), tool('read', {id: {type: 'string'}})]};
const options = {
  tag: 'mcp-v1.9.0', expected, baseline, baselineLabel: 'release mcp-v1.8.0', active: baseline,
  commit: '1ffbbe9c28539fd1102ddf40491b00b1062862bf', commits: ['abc1234 Mejora de previsualización'],
  skillFiles: {'infinity-script-production/SKILL.md': strToU8('# Skill de prueba')}
};
const bundle = 'Infinity-Script-MCP-1.9.0-actualizacion.zip';

test('requires a stable MCP tag matching the verified server version', () => {
  assert.equal(releaseVersion('mcp-v1.9.0'), '1.9.0');
  assert.throws(() => releaseVersion('v1.9.0'));
  assert.throws(() => releaseVersion('mcp-v01.9.0'));
  assert.throws(() => makePackage({...options, tag: 'mcp-v1.9.1'}), /no coincide/);
});

test('chooses the highest previous stable MCP release', () => {
  const releases = ['mcp-v1.8.1', 'mcp-v1.10.0', 'windows-v3.0.0', 'mcp-v1.8.19', 'mcp-v1.9.0']
    .map(tag_name => ({tag_name, draft: false, prerelease: false}));
  releases.push({tag_name: 'mcp-v1.8.20', draft: true}, {tag_name: 'mcp-v1.8.22', prerelease: true});
  assert.equal(previousRelease(releases, '1.9.0').tag_name, 'mcp-v1.8.19');
  assert.equal(previousRelease(releases, '1.0.0'), undefined);
});

test('builds a normal package with nested skill, sorted snapshot, notes and checksum', () => {
  const files = makePackage(options);
  const packed = unzipSync(files[bundle]);
  assert.deepEqual(Object.keys(packed).sort(), ['NOTAS.md', 'SHA256SUMS.txt', 'infinity-script-production.skill.zip', 'mcp-discovery.json']);
  const skill = unzipSync(packed['infinity-script-production.skill.zip']);
  assert.equal(strFromU8(skill['infinity-script-production/SKILL.md']), '# Skill de prueba');
  const notes = strFromU8(packed['NOTAS.md']);
  assert.match(notes, /Agregadas.*preview/);
  assert.match(notes, /Retiradas.*old/);
  assert.match(notes, /Actualizadas.*read/);
  assert.match(notes, /un administrador debe revisar/);
  const snapshot = JSON.parse(strFromU8(packed['mcp-discovery.json']));
  assert.deepEqual(snapshot, expected);
  const bundleHash = createHash('sha256').update(files[bundle]).digest('hex');
  assert.ok(strFromU8(files['SHA256SUMS.txt']).includes(bundleHash + '  ' + bundle));
  assert.deepEqual(makePackage(options)[bundle], files[bundle]);
});

test('distinguishes historical changes from whether the active catalog needs a refresh', () => {
  const notes = strFromU8(makePackage({...options, active: expected})['NOTAS.md']);
  assert.match(notes, /Agregadas.*preview/);
  assert.match(notes, /no requiere refrescar las acciones/);
  assert.doesNotMatch(notes, /un administrador debe revisar/);
});

test('labels the local candidate and reports the version it was compared against', () => {
  const notes = strFromU8(makePackage({...options, candidate: true})['NOTAS.md']);
  assert.match(notes, /Paquete de ensayo local/);
  assert.match(notes, /Versión activa al empaquetar · 1\.8\.0/);
  assert.doesNotMatch(strFromU8(makePackage(options)['NOTAS.md']), /Paquete de ensayo local/);
});
