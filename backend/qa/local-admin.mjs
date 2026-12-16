import assert from 'node:assert/strict';
import {spawn} from 'node:child_process';
import {createHash, randomBytes} from 'node:crypto';
import {mkdir, mkdtemp, readFile, readdir, rm, writeFile} from 'node:fs/promises';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {build} from 'esbuild';
import {Miniflare, convertV4MiniflareOptions} from 'miniflare';

const editor = process.argv[2];
const profile = join(process.env.LOCALAPPDATA, 'InfinityScriptLocalMaintenance');
await mkdir(profile, {recursive: true});
const handoff = await mkdtemp(join(profile, 'launch-'));
const runtimePath = fileURLToPath(new URL('./local-worker.ts', import.meta.url));
let runtime;
try {
  const bundle = await build({
    entryPoints: [runtimePath], bundle: true, write: false, loader: {'.ttf': 'binary'},
    format: 'esm', platform: 'neutral', conditions: ['workerd', 'worker', 'browser'],
    mainFields: ['browser', 'module', 'main'], external: ['cloudflare:workers', 'node:*'],
  });
  runtime = new Miniflare(convertV4MiniflareOptions({host: '127.0.0.1', port: 0, workers: [{
    name: 'infinity-local-maintenance', modules: true, script: bundle.outputFiles[0].text,
    compatibilityDate: '2026-11-03', compatibilityFlags: ['nodejs_compat'],
    d1Databases: {DB: 'infinity-local-maintenance'}, d1Persist: join(profile, 'D1'),
    durableObjects: {
      COLLAB_LAB: {className: 'CollaborationLab', useSQLite: true},
      SCRIPT_ROOMS: {className: 'ScriptRoom', useSQLite: true},
      MCP_GATEWAYS: {className: 'McpGateway', useSQLite: true},
    },
  }]}));
  const {origin} = await runtime.ready;
  assert.match(origin, /^http:\/\/127\.0\.0\.1:\d+$/);

  const db = await runtime.getD1Database('DB');
  const migrations = new URL('../migrations/', import.meta.url);
  await db.exec('CREATE TABLE IF NOT EXISTS local_schema (name TEXT PRIMARY KEY)');
  for (const file of (await readdir(migrations)).filter(f => f.endsWith('.sql')).sort()) {
    if (await db.prepare('SELECT 1 FROM local_schema WHERE name = ?').bind(file).first()) continue;
    const sql = (await readFile(new URL(file, migrations), 'utf8')).replace(/^\s*--.*$/gm, '').trim();
    await db.exec(sql.replace(/\r?\n/g, ' '));
    await db.prepare('INSERT INTO local_schema VALUES (?)').bind(file).run();
  }
  const token = randomBytes(32).toString('hex');
  const digest = createHash('sha256').update(token).digest('hex');
  const issued = Math.floor(Date.now() / 1000);
  const expiresAt = issued + 8 * 3600;
  const user = {sub: 'qa:local-admin', displayName: 'Infinity Maintenance Local', role: 'administrator'};
  await db.batch([
    db.prepare('INSERT OR IGNORE INTO users VALUES (?, ?, ?, ?, 1, ?)')
      .bind(user.sub, 'local@maintenance.example.invalid', user.displayName, user.role, issued),
    db.prepare('DELETE FROM sessions WHERE user_sub = ?').bind(user.sub),
    db.prepare('INSERT INTO sessions SELECT ?, sub, ? FROM users WHERE sub = ? AND active = 1 AND role = ?')
      .bind(digest, expiresAt, user.sub, user.role),
  ]);
  const users = origin + '/v1/admin/users';
  assert.equal((await fetch(users, {redirect: 'error'})).status, 401);
  assert.equal((await fetch(users, {headers: {Authorization: 'Bearer ' + token}, redirect: 'error'})).status, 200);
  if (editor !== '--check') {
    const file = join(handoff, 'session.json');
    await writeFile(file, JSON.stringify({session: token, expiresAt, user, audience: origin,
      scope: 'qa:admin', profile: 'LOCAL_DEV'}), {mode: 0o600, flag: 'wx'});
    await new Promise((resolve, reject) => {
      const app = spawn(editor, ['--local-maintenance', file], {stdio: 'ignore'});
      app.once('error', reject);
      app.once('exit', code => code === 0 ? resolve() : reject(new Error('Local editor exited with code ' + code)));
    });
  } else {
    console.log('PASS: el administrador de programación funciona en loopback y requiere una sesión local.');
  }
  await db.prepare('DELETE FROM sessions WHERE token_hash = ?').bind(digest).run();
} finally {
  if (runtime) await runtime.dispose();
  await rm(handoff, {recursive: true, force: true});
}
