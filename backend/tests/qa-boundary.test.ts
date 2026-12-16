import {test} from 'node:test';
import assert from 'node:assert/strict';
import {URL, fileURLToPath} from 'node:url';
import {readFile, readdir} from 'node:fs/promises';
import {build} from 'esbuild';
import {exportJWK, generateKeyPair, SignJWT} from 'jose';
import {Miniflare, convertV4MiniflareOptions} from 'miniflare';

test('isolated QA issuer, sessions, MCP scopes, replay and revocation', async () => {
  const entry = new URL('./qa-worker-fixture.ts', import.meta.url);
  const bundled = await build({
    entryPoints: [fileURLToPath(entry)], bundle: true, write: false,
    loader: {'.ttf': 'binary'}, format: 'esm', platform: 'neutral',
    conditions: ['workerd', 'worker', 'browser'], mainFields: ['browser', 'module', 'main'],
    external: ['cloudflare:workers', 'node:*'],
  });
  const origin = 'https://infinity-script-maintenance-qa.example.invalid';
  const production = 'https://infinity-script-api-staging.ramonhern11.workers.dev';
  const workflow = 'infinitybrooo/Script/.github/workflows/infinity-script-qa.yml@refs/heads/main';
  const sub = 'repo:infinitybrooo/Script:environment:infinity-qa';
  const pair = await generateKeyPair('RS256');
  const jwks = JSON.stringify({keys: [await exportJWK(pair.publicKey)]});
  const forged = await generateKeyPair('RS256');
  const runtime = new Miniflare(convertV4MiniflareOptions({workers: [{
    name: 'qa-boundary-fixture', modules: true, script: bundled.outputFiles[0]!.text,
    compatibilityDate: '2026-11-03', compatibilityFlags: ['nodejs_compat'],
    d1Databases: ['DB', 'PRODUCTION_DB'],
    durableObjects: {MCP_GATEWAYS: {className: 'McpGateway', useSQLite: true}},
    bindings: {QA_ORIGIN: origin, QA_REPOSITORY_ID: '100', QA_OWNER_ID: '200', QA_WORKFLOW_REF: workflow, QA_SUBJECT: sub, FIXTURE_JWKS: jwks},
  }]}));
  try {
    const db = await runtime.getD1Database('DB');
    const productionDb = await runtime.getD1Database('PRODUCTION_DB');
    const fixtureFetch = (path: string, init?: Parameters<Miniflare['dispatchFetch']>[1]) => runtime.dispatchFetch(origin + path, init);
    assert.equal((await fixtureFetch('/health')).status, 503);
    const migrations = new URL('../migrations/', import.meta.url);
    const oneLine = (sql: string) => sql.replace(/^\s*--.*$/gm, '').replace(/\r?\n/g, ' ');
    for (const file of (await readdir(migrations)).filter(f => f.endsWith('.sql')).sort()) {
      const sql = oneLine(await readFile(new URL(file, migrations), 'utf8'));
      await db.exec(sql);
      if (file === '0001_studio.sql') await productionDb.exec(sql);
    }
    await db.exec(oneLine(await readFile(new URL('../qa/guard.sql', import.meta.url), 'utf8')));
    await db.prepare('INSERT INTO maintenance_boundary VALUES(1, ?, 1)').bind(origin).run();
    assert.equal((await runtime.dispatchFetch(production + '/health')).status, 421);
    assert.equal((await fixtureFetch('/health')).status, 200);

    // The test substitutes only the JWKS. Both environments verify JWS and registered claims.
    const claims = {
      sub, workflow_ref: workflow, ref: 'refs/heads/main', repository_id: '100',
      repository_owner_id: '200', event_name: 'schedule', runner_environment: 'github-hosted',
      environment: 'infinity-qa', exp: Math.floor(Date.now() / 1000) + 60, aud: origin + '/__qa/session',
    };
    async function issue(profile: string, overrides: Record<string, unknown> = {}, key = pair.privateKey) {
      const jwt = await new SignJWT({iss: 'https://token.actions.githubusercontent.com',
        iat: Math.floor(Date.now() / 1000), ...claims, jti: crypto.randomUUID(), ...overrides})
        .setProtectedHeader({alg: 'RS256'}).sign(key);
      return fixtureFetch('/__qa/session', {
        method: 'POST', headers: {Authorization: 'Bearer ' + jwt, 'Content-Type': 'application/json'},
        body: JSON.stringify({profile}),
      });
    }
    for (const invalid of [
      {repository_id: '999'}, {repository_owner_id: '999'}, {sub: 'wrong'}, {environment: 'elsewhere'},
      {ref: 'refs/heads/untrusted'}, {workflow_ref: 'wrong'}, {runner_environment: 'self-hosted'},
      {event_name: 'pull_request'},
    ]) assert.equal((await issue('DEV_EDITOR', invalid)).status, 403);
    assert.equal((await issue('DEV_EDITOR', {aud: production})).status, 401);
    assert.equal((await issue('DEV_EDITOR', {exp: 1})).status, 401);
    assert.equal((await issue('DEV_EDITOR', {iss: production})).status, 401);
    assert.equal((await issue('DEV_EDITOR', {}, forged.privateKey)).status, 401);
    assert.equal((await issue('invalid')).status, 400);
    assert.equal((await issue('DEV_ADMIN')).status, 400);
    const jti = crypto.randomUUID();
    const race = await Promise.all([issue('DEV_EDITOR', {jti}), issue('DEV_EDITOR', {jti})]);
    assert.deepEqual(race.map(r => r.status).sort(), [200, 401]);
    const {session, scope, audience} = await race.find(r => r.ok)!.json() as Record<string, string>;
    assert.equal(scope, 'qa:edit');
    assert.equal(audience, origin);
    const auth = (token: string) => ({Authorization: 'Bearer ' + token});
    assert.equal((await fixtureFetch('/v1/admin/users', {headers: auth(session!)})).status, 403);
    assert.equal((await fixtureFetch('/v1/me', {headers: auth(session!)})).status, 200);
    const drive = await fixtureFetch('/__qa/drive', {headers: auth(session!)});
    assert.equal(drive.status, 200);
    assert.deepEqual(await drive.json(), {configured: false, connected: false, reauthorizationRequired: true, retryable: false});
    assert.equal((await fixtureFetch('/__qa/project', {method: 'POST', headers: auth(session!)})).status, 503);
    assert.equal((await fixtureFetch('/v1/admin/project-storage/preview',
      {method: 'POST', headers: auth(session!), body: '{}'})).status, 403);
    assert.equal((await fixtureFetch('/__qa/production/v1/me', {headers: auth(session!)})).status, 401);
    assert.equal((await fixtureFetch('/__qa/production/__qa/session', {method: 'POST'})).status, 401);
    const {session: read} = await (await issue('DEV_READER')).json() as {session: string};
    assert.equal((await fixtureFetch('/v1/me', {headers: auth(read)})).status, 200);
    assert.equal((await fixtureFetch('/v1/admin/users', {headers: auth(read)})).status, 403);
    assert.equal((await fixtureFetch('/__qa/drive', {headers: auth(read)})).status, 403);
    assert.equal((await fixtureFetch('/__qa/project', {method: 'POST', headers: auth(read)})).status, 403);
    await db.prepare('UPDATE sessions SET expires_at=0 WHERE user_sub=?').bind('qa:maintenance-reader').run();
    assert.equal((await fixtureFetch('/v1/me', {headers: auth(read)})).status, 401);
    assert.equal((await fixtureFetch('/v1/logout', {method: 'POST', headers: auth(session!)})).status, 200);
    assert.equal((await fixtureFetch('/v1/me', {headers: auth(session!)})).status, 401);

    const {session: mcp, scope: mcpScope, audience: mcpAudience} = await (await issue('DEV_MCP')).json() as Record<string, string>;
    assert.deepEqual(mcpScope?.split(' '), ['scripts:read', 'scripts:write', 'scripts:comment']);
    assert.equal(mcpAudience, origin + '/mcp');
    const mcpRequest = () => fixtureFetch('/mcp', {
      method: 'POST', headers: {...auth(mcp!), 'Content-Type': 'application/json'},
      body: JSON.stringify({jsonrpc: '2.0', method: 'tools/call', params: {name: 'studio_projects', arguments: {}}, id: 1}),
    });
    assert.equal((await mcpRequest()).status, 200);
    assert.equal((await fixtureFetch('/v1/me', {headers: auth(mcp!)})).status, 401);
    await db.prepare('UPDATE mcp_grants SET revoked=1').run();
    assert.equal((await mcpRequest()).status, 401);
    await db.prepare('UPDATE maintenance_boundary SET enabled=0').run();
    assert.equal((await issue('DEV_EDITOR')).status, 503);
  } finally {
    await runtime.dispose();
  }
});
