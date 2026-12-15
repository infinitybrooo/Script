import {createHash} from 'node:crypto';
import {execFileSync} from 'node:child_process';
import {lstat, mkdir, mkdtemp, readFile, rm, writeFile} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join, resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {zipSync, strToU8} from 'fflate';
import {compareCatalog, discoverProduction} from './deploy-mcp.mjs';

const tagPattern = /^mcp-v((?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*))$/;
const skillDirectory = 'infinity-script-production';
const skillFile = skillDirectory + '.skill.zip';
const catalogFile = 'mcp-discovery.json';
const sourcePath = 'skills/' + skillDirectory + '/';
const mcpGuide = 'https://help.openai.com/en/articles/12584461-connecting-custom-mcp-servers-in-chatgpt';
const checksum = bytes => createHash('sha256').update(bytes).digest('hex');
const compareNames = (a, b) => a < b ? -1 : a > b ? 1 : 0;
const pack = files => zipSync(files, {mtime: new Date('2000-01-01T00:00:00Z')});

export function releaseVersion(tag) {
  const version = tagPattern.exec(tag)?.[1];
  if (!version) throw new Error('Usa una etiqueta como mcp-v1.8.0.');
  return version;
}

function compareVersions(a, b) {
  const left = a.split('.'), right = b.split('.');
  for (const i of [0, 1, 2]) {
    const x = BigInt(left[i]), y = BigInt(right[i]);
    if (x !== y) return x < y ? -1 : 1;
  }
  return 0;
}

export function previousRelease(releases, version) {
  return releases
    .filter(r => !r.draft && !r.prerelease && tagPattern.test(r.tag_name))
    .filter(r => compareVersions(releaseVersion(r.tag_name), version) < 0)
    .sort((a, b) => compareVersions(releaseVersion(b.tag_name), releaseVersion(a.tag_name)))[0];
}

export function makePackage({tag, expected, baseline, baselineLabel, active, commit, commits, skillFiles, candidate = false}) {
  const version = releaseVersion(tag);
  if (version !== expected.version) throw new Error('La etiqueta no coincide con la versión MCP que anuncian las pruebas.');
  if (!skillFiles[skillDirectory + '/SKILL.md']) throw new Error('No se encontró el SKILL.md de producción.');
  const changes = compareCatalog(baseline, expected);
  const activeChanges = compareCatalog(active, expected);
  const changedActive = Object.values(activeChanges).some(names => names.length);
  const notes = [
    '# Infinity Script MCP ' + version,
    '',
    ...(candidate ? ['Paquete de ensayo local. El catálogo y la skill incluidos corresponden al candidato.', ''] : []),
    'Commit verificado · `' + commit + '`',
    '',
    '## Catálogo MCP',
    '',
    'Referencia para la comparación · ' + baselineLabel,
    '',
    ...describeChanges(changes),
    '',
    '## Activación en ChatGPT',
    '',
    'Versión activa al empaquetar · ' + active.version,
    '',
    ...describeChanges(activeChanges),
    '',
    changedActive
      ? 'Después de publicar el Worker, un administrador debe revisar, actualizar y publicar el catálogo en cada espacio de trabajo de ChatGPT.'
      : 'El catálogo coincide con el activo al empaquetar. Esta comparación no requiere refrescar las acciones.',
    '',
    'La publicación del Worker se inicia desde **Deploy Infinity Script MCP** en GitHub Actions. Antes de activar las acciones, comprueba desde un chat nuevo que Infinity Script responda con la versión esperada.',
    '',
    '[Guía de ChatGPT](' + mcpGuide + ')',
    '',
    '## Cambios en el repositorio',
    '',
    ...commits.map(line => '- ' + line.replace(/[\r\n<>]/g, ' ')),
    ''
  ].join('\n');
  const internalZip = pack(skillFiles);
  const snapshot = strToU8(JSON.stringify({version, tools: expected.tools.slice().sort((a, b) => compareNames(a.name, b.name))}, null, 2) + '\n');
  const files = {'NOTAS.md': strToU8(notes), [catalogFile]: snapshot, [skillFile]: internalZip};
  const checksums = values => strToU8(Object.keys(values).sort().map(name => checksum(values[name]) + '  ' + name).join('\n') + '\n');
  const bundle = 'Infinity-Script-MCP-' + version + '-actualizacion.zip';
  const assets = {...files, [bundle]: pack({...files, 'SHA256SUMS.txt': checksums(files)})};
  return {...assets, 'SHA256SUMS.txt': checksums(assets)};
}

function describeChanges(changes) {
  const lines = [['Agregadas', changes.added], ['Retiradas', changes.removed], ['Actualizadas', changes.updated]]
    .filter(([, names]) => names.length)
    .map(([label, names]) => '- ' + label + ' · ' + names.map(name => '`' + name + '`').join(', '));
  return lines.length ? lines : ['El catálogo MCP coincide con la referencia.'];
}

function git(...args) {
  return execFileSync('git', args, {encoding: 'utf8', maxBuffer: 4 * 1024 * 1024});
}
function gh(...args) {
  return execFileSync('gh', args, {encoding: 'utf8', maxBuffer: 8 * 1024 * 1024});
}

async function build() {
  const {RUNNER_TEMP: temp, GITHUB_REPOSITORY: repository, GITHUB_REF_NAME: ref, GITHUB_REF_TYPE: refType} = process.env;
  if (!temp || !repository) throw new Error('Faltan RUNNER_TEMP y GITHUB_REPOSITORY.');
  const expected = JSON.parse(await readFile(join(temp, 'infinity-package-tests', catalogFile), 'utf8'));
  const tag = refType === 'tag' ? ref : 'mcp-v' + expected.version;
  const version = releaseVersion(tag);
  if (version !== expected.version) throw new Error('La etiqueta no coincide con la versión MCP que anuncian las pruebas.');
  const commit = git('rev-parse', 'HEAD').trim();
  if (refType === 'tag') git('merge-base', '--is-ancestor', commit, 'origin/main');

  const releases = [];
  for (let page = 1; ; page++) {
    const items = JSON.parse(gh('api', 'repos/' + repository + '/releases?per_page=100&page=' + page));
    releases.push(...items);
    if (items.length < 100) break;
  }
  const previous = previousRelease(releases, version);
  const active = await discoverProduction();
  let baseline = active, baselineLabel = 'catálogo activo ' + active.version + ' al empaquetar';
  if (previous) {
    const scratch = await mkdtemp(join(tmpdir(), 'infinity-mcp-baseline-'));
    try {
      gh('release', 'download', previous.tag_name, '--repo', repository, '--dir', scratch, '--pattern', catalogFile);
      baseline = JSON.parse(await readFile(join(scratch, catalogFile), 'utf8'));
      if (baseline.version !== releaseVersion(previous.tag_name)) throw new Error('El catálogo anterior difiere de su etiqueta.');
      baselineLabel = 'release ' + previous.tag_name;
    } finally {
      await rm(scratch, {recursive: true, force: true});
    }
  }

  const range = previous ? [previous.tag_name + '..' + commit] : ['-12', commit];
  const commits = git('log', '--no-merges', '--format=%h %s', ...range).trim().split('\n').filter(Boolean);
  const output = join(temp, 'infinity-mcp-update');
  await mkdir(output, {recursive: true});
  await writePackage(output, {tag, expected, baseline, baselineLabel, active, commit, commits});
}

async function writePackage(output, inputs) {
  const root = git('rev-parse', '--show-toplevel').trim();
  const paths = git('-C', root, 'ls-files', '-z', '--', sourcePath).split('\0').filter(Boolean).sort();
  const skillFiles = {};
  for (const path of paths) {
    const name = join(root, path);
    if (!(await lstat(name)).isFile()) throw new Error('Archivo de skill inesperado · ' + path);
    skillFiles[path.slice('skills/'.length)] = await readFile(name);
  }
  const files = makePackage({...inputs, skillFiles});
  await Promise.all(Object.entries(files).map(([name, contents]) => writeFile(join(output, name), contents)));
  console.log('Paquete generado para ' + inputs.tag + ' · ' + Object.keys(files).join(', '));
}

async function buildCandidate(args) {
  if (args.length !== 2) throw new Error('Usa --candidate <mcp-discovery.json> <carpeta nueva>.');
  const expected = JSON.parse(await readFile(args[0], 'utf8'));
  const tag = 'mcp-v' + expected.version;
  releaseVersion(tag);
  const active = await discoverProduction();
  const commit = git('rev-parse', 'HEAD').trim();
  const commits = git('log', '--no-merges', '--format=%h %s', '-12', commit).trim().split('\n').filter(Boolean);
  const output = resolve(args[1]);
  await mkdir(output);
  await writePackage(output, {tag, expected, baseline: active, baselineLabel: 'catálogo activo ' + active.version + ' al empaquetar',
    active, commit, commits, candidate: true});
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  const args = process.argv.slice(2);
  const operation = args[0] === '--candidate' ? buildCandidate(args.slice(1)) : args.length ?
    Promise.reject(new Error('Opción desconocida. Usa --candidate o ejecuta desde GitHub Actions.')) : build();
  operation.catch(error => {
    console.error(error.message);
    process.exitCode = 1;
  });
}
