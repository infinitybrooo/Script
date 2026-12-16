import {appendFile, mkdtemp, readFile, readdir, rm} from 'node:fs/promises';
import {spawn} from 'node:child_process';
import {tmpdir} from 'node:os';
import {join, resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {setTimeout as delay} from 'node:timers/promises';

const worker = 'infinity-script-api-staging';
const endpoint = new URL('https://infinity-script-api-staging.ramonhern11.workers.dev/mcp');
const compareNames = (a, b) => a.name.localeCompare(b.name, 'en');

function canonical(value) {
  if (Array.isArray(value)) return value.map(canonical);
  if (value && typeof value === 'object') {
    return Object.fromEntries(Object.keys(value).sort().map(key => [key, canonical(value[key])]));
  }
  return value;
}

const equal = (a, b) => JSON.stringify(canonical(a)) === JSON.stringify(canonical(b));

function catalog(discovery) {
  if (typeof discovery?.version !== 'string' || !discovery.version ||
      !Array.isArray(discovery.tools) || !discovery.tools.length) {
    throw new Error('Respuesta de descubrimiento MCP inválida.');
  }
  const tools = new Map();
  for (const tool of discovery.tools) {
    if (typeof tool?.name !== 'string' || !/^[A-Za-z0-9_.-]+$/.test(tool.name) ||
        !tool.inputSchema || tools.has(tool.name)) {
      throw new Error('El catálogo MCP contiene una herramienta inválida o duplicada.');
    }
    tools.set(tool.name, tool);
  }
  return tools;
}

export function compareCatalog(before, after) {
  const oldTools = catalog(before), newTools = catalog(after);
  return {
    added: [...newTools.keys()].filter(name => !oldTools.has(name)).sort(),
    removed: [...oldTools.keys()].filter(name => !newTools.has(name)).sort(),
    updated: [...newTools.keys()].filter(name => oldTools.has(name) && !equal(oldTools.get(name), newTools.get(name))).sort()
  };
}

const catalogChanged = changes => Object.values(changes).some(names => names.length > 0);
export function compareDiscovery(current, expected) {
  const changes = compareCatalog(current, expected);
  return {
    status: current.version === expected.version && !catalogChanged(changes) ? 'match' : 'different',
    activeVersion: current.version,
    expectedVersion: expected.version,
    changes
  };
}

function activeVersion(deployment) {
  const [route] = deployment?.versions ?? [];
  if (!deployment?.id || deployment.versions.length !== 1 || route.percentage !== 100 || !route.version_id) {
    throw new Error('Se esperaba un despliegue del Worker con una sola versión activa.');
  }
  return route.version_id;
}

function equivalentResources(previous, candidate) {
  const a = previous.resources, b = candidate.resources;
  return Array.isArray(a?.bindings) && Array.isArray(b?.bindings) && a.script_runtime &&
    equal(a.bindings.slice().sort(compareNames), b.bindings.slice().sort(compareNames)) &&
    equal(a.script_runtime, b.script_runtime) &&
    equal(a.script?.named_handlers, b.script?.named_handlers);
}

async function verifyCatalog(target, discover, attempts, pause) {
  for (let attempt = 0; attempt < attempts; attempt++) {
    try {
      if (compareDiscovery(await discover(), target).status === 'match') return;
    } catch {
      // A newly promoted version can take time to propagate.
    }
    if (attempt + 1 < attempts) await pause();
  }
  throw new Error('El endpoint público no devolvió la versión y el catálogo esperados.');
}

export async function publishRelease({expected, cloud, discover, verifyAdmin = async () => {}, attempts = 12, pause = () => delay(5000), report = console.log}) {
  catalog(expected);
  const startingDeployment = await cloud.active();
  const previousId = activeVersion(startingDeployment);
  const before = await discover();
  const changes = compareCatalog(before, expected);
  const previous = await cloud.version(previousId);
  const candidate = await cloud.upload(previous);
  if (!candidate?.id || candidate.id === previousId) throw new Error('Cloudflare no devolvió una versión candidata nueva.');
  report('Versión candidata en Cloudflare · ' + candidate.id);
  if (!equivalentResources(previous, await cloud.version(candidate.id))) {
    throw new Error('La versión candidata difiere en bindings, clases o configuración de ejecución.');
  }
  if ((await cloud.active())?.id !== startingDeployment.id) {
    throw new Error('El despliegue activo cambió durante la preparación. Repite desde el nuevo estado.');
  }

  let promotion;
  try {
    promotion = await cloud.promote(candidate.id);
    await verifyCatalog(expected, async () => {
      const current = await cloud.active();
      if (activeVersion(current) !== candidate.id || (promotion.id && current.id !== promotion.id)) {
        throw new Error('Cloudflare todavía no muestra el despliegue candidato al 100 %.');
      }
      await verifyAdmin();
      return discover();
    }, attempts, pause);
  } catch (error) {
    const current = await cloud.active();
    if (activeVersion(current) === candidate.id && (!promotion?.id || current.id === promotion.id)) {
      report('Verificación fallida. Restaurando la versión ' + previousId);
      await cloud.promote(previousId);
      if (activeVersion(await cloud.active()) !== previousId) {
        throw new Error('Cloudflare no confirmó la reversión. Revisa el panel del Worker.', {cause: error});
      }
      await verifyCatalog(before, discover, attempts, pause);
      throw new Error('La publicación falló y se verificó la restauración de la versión anterior.', {cause: error});
    }
    throw error;
  }
  return {previousId, versionId: candidate.id, deploymentId: promotion.id, changes};
}

export async function discoverProduction() {
  async function rpc(method) {
    const response = await fetch(endpoint, {
      method: 'POST',
      headers: {'Content-Type': 'application/json', Origin: 'https://chatgpt.com', 'Cache-Control': 'no-cache'},
      body: JSON.stringify({jsonrpc: '2.0', id: 1, method}),
      redirect: 'error',
      signal: AbortSignal.timeout(10000)
    });
    if (!response.ok) throw new Error('El endpoint MCP respondió HTTP ' + response.status + ' durante ' + method);
    const {result} = await response.json();
    if (!result) throw new Error('El endpoint MCP no devolvió un resultado para ' + method);
    return result;
  }
  const [init, list] = await Promise.all([rpc('initialize'), rpc('tools/list')]);
  return {version: init.serverInfo?.version, tools: list.tools};
}

export async function adminSmoke(directory, origin = endpoint.origin) {
  const assets = [
    ['/admin', 'admin.html'],
    ...(await readdir(join(directory, 'admin-ui'))).map(name => ['/admin-ui/' + name, 'admin-ui/' + name])
  ];
  const expected = await Promise.all(assets.map(async ([url, file]) => [url, await readFile(join(directory, file))]));
  return async () => {
    await Promise.all(expected.map(async ([path, bytes]) => {
      const response = await fetch(new URL(path, origin), {
        redirect: 'error', cache: 'no-store', signal: AbortSignal.timeout(10000)
      });
      if (!response.ok || !bytes.equals(Buffer.from(await response.arrayBuffer()))) {
        throw new Error('El archivo público del panel no coincide con el paquete · ' + path);
      }
      if (response.headers.get('x-content-type-options') !== 'nosniff' ||
          (path === '/admin' && (!response.headers.has('content-security-policy') ||
            response.headers.get('cache-control') !== 'no-store'))) {
        throw new Error('Faltan cabeceras del panel · ' + path);
      }
    }));
  };
}

async function uploadWithWrangler({account, artifact, commit, token}) {
  // Use the verified JavaScript bundle. Wrangler uploads the assets with the same config as local dev.
  for (const entry of await readdir(artifact, {withFileTypes: true})) {
    if (!entry.isFile() || !/^(worker\.js|README\.md|[a-f0-9]{40}-[\w-]+\.ttf)$/.test(entry.name)) {
      throw new Error('Archivo de compilación inesperado · ' + entry.name);
    }
  }
  const directory = await mkdtemp(join(tmpdir(), 'infinity-upload-'));
  const output = join(directory, 'upload.jsonl');
  try {
    await new Promise((done, reject) => {
      const child = spawn('npm', ['exec', '--no', '--', 'wrangler', 'versions', 'upload',
        join(artifact, 'worker.js'), '--config', resolve('wrangler.jsonc'), '--no-bundle', '--no-upload-source-maps', '--keep-vars', '--strict',
        '--message', 'Infinity Script MCP · ' + commit], {
        stdio: 'inherit',
        env: {...process.env, CLOUDFLARE_ACCOUNT_ID: account, CLOUDFLARE_API_TOKEN: token,
          WRANGLER_OUTPUT_FILE_PATH: output}
      });
      child.once('error', reject);
      child.once('exit', code => code === 0 ? done() : reject(new Error('Wrangler no pudo subir la versión candidata.')));
    });
    const events = (await readFile(output, 'utf8')).trim().split('\n').map(line => JSON.parse(line));
    const uploaded = events.find(event => event.type === 'version-upload' && event.worker_name === worker);
    if (!uploaded?.version_id) throw new Error('Wrangler no confirmó la versión candidata.');
    return {id: uploaded.version_id};
  } finally {
    await rm(directory, {recursive: true, force: true});
  }
}

function cloudflare({account, token, artifact, commit}) {
  if (!/^[0-9a-f]{32}$/.test(account ?? '') || !token?.trim()) {
    throw new Error('Configura CLOUDFLARE_ACCOUNT_ID y CLOUDFLARE_API_TOKEN en GitHub.');
  }
  const base = 'https://api.cloudflare.com/client/v4/accounts/' + account + '/workers/scripts/' + worker;
  async function api(path, method = 'GET', body) {
    const headers = {Authorization: 'Bearer ' + token};
    if (body && !(body instanceof FormData)) {
      headers['Content-Type'] = 'application/json';
      body = JSON.stringify(body);
    }
    const response = await fetch(base + path, {method, headers, body, redirect: 'error', signal: AbortSignal.timeout(45000)});
    const result = await response.json();
    if (!response.ok || !result.success) {
      const codes = (result.errors ?? []).map(error => error.code).filter(Number.isInteger);
      throw new Error('Cloudflare ' + method + ' ' + path + ' · HTTP ' + response.status + ' · códigos ' + codes.join(', '));
    }
    return result.result;
  }
  return {
    active: async () => (await api('/deployments')).deployments?.[0],
    version: id => api('/versions/' + encodeURIComponent(id)),
    promote: id => api('/deployments', 'POST', {
      strategy: 'percentage', versions: [{version_id: id, percentage: 100}],
      annotations: {'workers/message': 'Infinity Script MCP · ' + commit}
    }),
    upload: () => uploadWithWrangler({account, token, artifact, commit})
  };
}

async function summary(lines) {
  const output = lines.join('\n') + '\n';
  console.log(output);
  if (process.env.GITHUB_STEP_SUMMARY) await appendFile(process.env.GITHUB_STEP_SUMMARY, output);
}

function describeChanges(changes) {
  return [
    ...[['Agregadas', changes.added], ['Retiradas', changes.removed], ['Actualizadas', changes.updated]]
      .filter(([, names]) => names.length).map(([label, names]) => '- ' + label + ' · ' + names.join(', ')),
    catalogChanged(changes)
      ? 'Para disponer de este catálogo en ChatGPT, un administrador debe revisarlo, actualizarlo y publicarlo en cada espacio de trabajo.'
      : 'El catálogo coincide con el de la versión activa.'
  ];
}

async function main(mode, args) {
  if (mode === 'check') {
    if (args.length !== 1) throw new Error('Usa check <mcp-discovery.json generado por la integración local>.');
    const expected = JSON.parse(await readFile(args[0], 'utf8'));
    const result = compareDiscovery(await discoverProduction(), expected);
    console.log(JSON.stringify(result, null, 2));
    process.exitCode = result.status === 'match' ? 0 : 2;
    return;
  }
  if (args.length) throw new Error('preview y publish usan el artefacto del workflow.');
  const {RUNNER_TEMP: temp, CLOUDFLARE_ACCOUNT_ID: account, CLOUDFLARE_API_TOKEN: token,
    GITHUB_SHA: commit, GITHUB_REF: ref, GITHUB_EVENT_NAME: event} = process.env;
  if (!temp || !['preview', 'publish'].includes(mode)) throw new Error('Usa check <mcp-discovery.json>, o preview y publish con RUNNER_TEMP.');
  const expected = JSON.parse(await readFile(join(temp, 'infinity-release-tests', 'mcp-discovery.json'), 'utf8'));
  if (mode === 'preview') {
    const before = await discoverProduction();
    await summary(['## Catálogo de Infinity Script MCP', 'Versión activa · ' + before.version,
      'Versión del ensayo · ' + expected.version, '', ...describeChanges(compareCatalog(before, expected))]);
    return;
  }

  if (ref !== 'refs/heads/main' || event !== 'workflow_dispatch' || !/^[a-f0-9]{40}$/.test(commit ?? '')) {
    throw new Error('La publicación requiere una ejecución manual desde main en GitHub Actions.');
  }
  const cloud = cloudflare({account, token, artifact: join(temp, 'infinity-worker'), commit});
  const verifyAdmin = await adminSmoke(resolve('assets'));
  const result = await publishRelease({expected, cloud, discover: discoverProduction, verifyAdmin});
  await summary(['## Infinity Script MCP ' + expected.version + ' publicado',
    'Despliegue · ' + result.deploymentId, 'Versión de Cloudflare · ' + result.versionId,
    'Versión anterior · ' + result.previousId, '', ...describeChanges(result.changes)]);
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  main(process.argv[2], process.argv.slice(3)).catch(error => {
    console.error(error.message);
    if (error.cause?.message) console.error(error.cause.message);
    process.exitCode = 1;
  });
}
