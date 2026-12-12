import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {readFile, writeFile} from 'node:fs/promises';

const origin = process.env.INFINITY_QA_ORIGIN ?? '';
if (!/^https:\/\/infinity-script-maintenance-qa\.[a-z0-9-]+\.workers\.dev$/.test(origin))
  throw new Error('Configure INFINITY_QA_ORIGIN for the isolated Worker');

const timeout = () => AbortSignal.timeout(45_000);
const sessionUrl = origin + '/__qa/session';
function auth(token) { return {Authorization: 'Bearer ' + token}; }

async function call(path, token, body) {
  return fetch(origin + path, {
    method: body === undefined ? 'GET' : 'POST',
    headers: {...auth(token), 'Content-Type': 'application/json'},
    body: body === undefined ? undefined : JSON.stringify(body),
    redirect: 'error', signal: timeout(),
  });
}

// GitHub mints a fresh, audience-bound assertion for each exchange. Never retry an assertion.
async function issue(profile) {
  const request = new URL(process.env.ACTIONS_ID_TOKEN_REQUEST_URL);
  assert.equal(request.protocol, 'https:');
  assert.ok(request.hostname.endsWith('.actions.githubusercontent.com'));
  request.searchParams.set('audience', sessionUrl);
  const oidc = await fetch(request, {headers: auth(process.env.ACTIONS_ID_TOKEN_REQUEST_TOKEN), redirect: 'error', signal: timeout()});
  assert.equal(oidc.status, 200, 'GitHub OIDC');
  const {value} = await oidc.json();
  const response = await call('/__qa/session', value, {profile});
  assert.equal(response.status, 200, 'QA session exchange');
  const session = await response.json();
  assert.equal(session.audience, origin + (profile === 'DEV_MCP' ? '/mcp' : ''));
  assert.equal(session.profile, profile);
  // Mask minted secrets against accidental console echo in GitHub Actions.
  if (process.env.GITHUB_ACTIONS === 'true') console.log('::add-mask::' + session.session);
  return session;
}
async function mcp(token, name, args) {
  const response = await call('/mcp', token, {
    jsonrpc: '2.0', id: randomUUID(), method: 'tools/call', params: {name, arguments: args},
  });
  assert.equal(response.status, 200, name);
  const rpc = await response.json();
  assert.ok(!rpc.error && rpc.result?.content?.[0]?.text, name + ' RPC result');
  return {error: rpc.result.isError, value: JSON.parse(rpc.result.content[0].text)};
}
async function availability(session) {
  for (const delay of [0, 3000, 8000]) {
    if (delay) await new Promise(resolve => setTimeout(resolve, delay));
    try {
      const response = await call('/v1/admin/drive/status', session);
      if (response.status === 429 || response.status >= 500) continue;
      assert.equal(response.status, 200, 'Drive status');
      const status = await response.json();
      if (status.retryable) continue;
      return status.connected ? 'ready' : status.reauthorizationRequired && status.configured ? 'authorization' : 'configuration';
    } catch (error) {
      if (!(error instanceof TypeError) && error.name !== 'TimeoutError') throw error;
    }
  }
  return 'unavailable';
}

const health = await fetch(origin + '/health', {redirect: 'error', signal: timeout()});
assert.equal(health.status, 200);
assert.equal((await health.json()).stage, 'qa');
const [command, argument] = process.argv.slice(2);
if (command === 'session') {
  const session = await issue('DEV_ADMIN');
  let journey = null;
  const path = process.env.INFINITY_QA_JOURNEY;
  if (path) journey = JSON.parse(await readFile(path, 'utf8'));
  await writeFile(argument, JSON.stringify({...session, journey}), {mode: 0o600, flag: 'wx'});
} else if (command === 'check') {
  const admin = await issue('DEV_ADMIN');
  const reader = await issue('DEV_READER');
  assert.equal((await call('/v1/admin/users', admin.session)).status, 200);
  assert.equal((await call('/v1/admin/users', reader.session)).status, 403);
  const connector = await issue('DEV_MCP');
  assert.ok(!(await mcp(connector.session, 'studio_projects', {})).error);
  const state = await availability(admin.session);
  await writeFile(argument, JSON.stringify({identity: 'pass', drive: state}) + '\n');
  if (process.env.GITHUB_OUTPUT) await writeFile(process.env.GITHUB_OUTPUT, 'drive=' + state + '\n', {flag: 'a'});
  for (const login of [admin, reader]) {
    assert.equal((await call('/v1/logout', login.session, {})).status, 200);
    assert.equal((await call('/v1/me', login.session)).status, 401);
  }
  if (state !== 'ready') console.log('::warning::Google Drive QA dependency: ' + state);
} else if (command === 'authorize-drive') {
  const session = await issue('DEV_ADMIN');
  const response = await call('/v1/admin/drive/authorize', session.session, {legacyRead: false});
  assert.equal(response.status, 200);
  const {url} = await response.json();
  // The initiating session remains valid only until consent completes or the 15-minute TTL elapses.
  await writeFile(argument, url + '\n', {mode: 0o600, flag: 'wx'});
} else if (command === 'mcp-edit') {
  const {projectId, documentId, firstBlock, secondBlock} = JSON.parse(await readFile(argument, 'utf8'));
  const ids = {projectId, documentId};
  const connector = await issue('DEV_MCP');
  const read = await mcp(connector.session, 'read_script', ids);
  assert.ok(!read.error, 'Read Android publication');
  const blocks = read.value.scenes[0].Blocks;
  assert.equal(blocks[0].Id, firstBlock);
  assert.equal(blocks[0].Text, 'Cambio Android QA');
  assert.equal(blocks[1].Id, secondBlock);
  const requestId = randomUUID();
  const edit = { ...ids, requestId, changes: [{key: blocks[1].key, base: blocks[1].base, fields: {Text: 'Cambio MCP QA'}}] };
  const changed = await mcp(connector.session, 'edit_script_blocks', edit);
  assert.ok(!changed.error && changed.value.changeRegistered, 'MCP edit');
  if (!changed.value.guardadoDrive) {
    const retry = await mcp(connector.session, 'save_script', ids);
    assert.ok(!retry.error && retry.value.guardadoDrive, 'MCP Drive checkpoint retry');
  }
  const again = await mcp(connector.session, 'edit_script_blocks', edit);
  assert.ok(!again.error && again.value.guardadoDrive, 'MCP request retry');
  const stale = await mcp(connector.session, 'edit_script_blocks', {...edit, requestId: randomUUID()});
  assert.equal(stale.value.error, 'revision_conflict_read_again');
  const final = await mcp(connector.session, 'read_script', ids);
  assert.equal(final.value.history.filter(item => item.id === requestId).length, 1);
  console.log('PASS: MCP retained IDs, accepted one edit, rejected the stale base and confirmed Drive.');
} else {
  throw new Error('Unknown QA check');
}
