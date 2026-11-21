import {appendFile, readFile, readdir} from 'node:fs/promises';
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
const discoveryMatches = (current, expected) =>
  current.version === expected.version && !catalogChanged(compareCatalog(current, expected));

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
      if (discoveryMatches(await discover(), target)) return;
    } catch {
      // A newly promoted version can take time to propagate.
    }
    if (attempt + 1 < attempts) await pause();
  }
  throw new Error('El endpoint público no devolvió la versión y el catálogo esperados.');
}

export async function publishRelease({expected, cloud, discover, attempts = 12, pause = () => delay(5000), report = console.log}) {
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
    async upload(previous) {
      const {items} = await api('/versions');
      const latest = items?.[0]?.id;
      if (!latest || (latest !== previous.id && !equivalentResources(previous, await api('/versions/' + encodeURIComponent(latest))))) {
        throw new Error('La última versión cargada tiene una configuración distinta de la activa. Revisa qué bindings se deben heredar.');
      }
      const runtime = previous.resources.script_runtime;
      const metadata = {
        main_module: 'worker.js',
        compatibility_date: runtime.compatibility_date,
        compatibility_flags: runtime.compatibility_flags,
        usage_model: runtime.usage_model,
        bindings: previous.resources.bindings.map(({name}) => ({name, type: 'inherit'})),
        annotations: {'workers/message': 'Infinity Script MCP · ' + commit}
      };
      for (const entry of await readdir(artifact, {withFileTypes: true})) {
        if (!entry.isFile() || !/^(worker\.js|README\.md|[a-f0-9]{40}-[\w-]+\.ttf)$/.test(entry.name)) {
          throw new Error('Archivo de compilación inesperado · ' + entry.name);
        }
      }
      const files = (await readdir(artifact)).filter(name => name.endsWith('.ttf')).sort();
      const form = new FormData();
      form.append('metadata', new Blob([JSON.stringify(metadata)], {type: 'application/json'}));
      form.append('worker.js', new Blob([await readFile(join(artifact, 'worker.js'))],
        {type: 'application/javascript+module'}), 'worker.js');
      for (const name of files) {
        const filename = './' + name;
        form.append(filename, new Blob([await readFile(join(artifact, name))],
          {type: 'application/octet-stream'}), filename);
      }
      return api('/versions?bindings_inherit=strict', 'POST', form);
    }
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

async function main(mode) {
  const {RUNNER_TEMP: temp, CLOUDFLARE_ACCOUNT_ID: account, CLOUDFLARE_API_TOKEN: token,
    GITHUB_SHA: commit, GITHUB_REF: ref, GITHUB_EVENT_NAME: event} = process.env;
  if (!temp || !['preview', 'publish'].includes(mode)) throw new Error('Usa preview o publish con RUNNER_TEMP.');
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
  const result = await publishRelease({expected, cloud, discover: discoverProduction});
  await summary(['## Infinity Script MCP ' + expected.version + ' publicado',
    'Despliegue · ' + result.deploymentId, 'Versión de Cloudflare · ' + result.versionId,
    'Versión anterior · ' + result.previousId, '', ...describeChanges(result.changes)]);
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  main(process.argv[2]).catch(error => {
    console.error(error.message);
    if (error.cause?.message) console.error(error.cause.message);
    process.exitCode = 1;
  });
}
