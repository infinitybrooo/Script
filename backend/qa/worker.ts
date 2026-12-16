import {createRemoteJWKSet, jwtVerify, type JWTPayload, type JWTVerifyGetKey} from 'jose';
import api, {userFor} from '../src/index';
import {driveAdministration} from '../src/drive';
import {projectStorage} from '../src/project-storage';
import {now, response} from '../src/administration';
import {ApiError, hash, jsonBody, randomToken} from '../src/security';
import {MCP_SCOPES} from '../src/mcp-oauth';
import {STUDIO_ORIGIN} from '../src/service-origin';
export {CollaborationLab, ScriptRoom, McpGateway} from '../src/worker';

export type QaEnv = Env & {
  QA_ORIGIN: string;
  QA_REPOSITORY_ID: string;
  QA_OWNER_ID: string;
  QA_WORKFLOW_REF: string;
  QA_SUBJECT: string;
  QA_DRIVE_PARENT?: string;
};

const issuer = 'https://token.actions.githubusercontent.com';
const keys = createRemoteJWKSet(new URL(issuer + '/.well-known/jwks'), {timeoutDuration: 5000});
export const verifyGithubAssertion = (jwks: JWTVerifyGetKey) => async (token: string, audience: string) => (await jwtVerify(token, jwks, {
  issuer, audience, algorithms: ['RS256'], requiredClaims: ['sub', 'jti', 'iat', 'exp'],
  maxTokenAge: '5 minutes'
})).payload;

const profiles = {
  DEV_EDITOR: {sub: 'qa:maintenance-editor', role: 'editor', scope: 'qa:edit'},
  DEV_READER: {sub: 'qa:maintenance-reader', role: 'reader', scope: 'qa:read'},
  DEV_MCP: {sub: 'qa:maintenance-editor', role: 'editor', scope: MCP_SCOPES.join(' ')}
} as const;

export function authorizedAssertion(payload: JWTPayload, env: QaEnv): payload is JWTPayload & {jti: string; exp: number} {
  return typeof payload.jti === 'string' && payload.jti.length > 0 && payload.jti.length <= 128
    && typeof payload.exp === 'number' && payload.exp > now()
    && !!env.QA_SUBJECT && payload.sub === env.QA_SUBJECT
    && /^\d+$/.test(env.QA_REPOSITORY_ID) && payload.repository_id === env.QA_REPOSITORY_ID
    && /^\d+$/.test(env.QA_OWNER_ID) && payload.repository_owner_id === env.QA_OWNER_ID
    && !!env.QA_WORKFLOW_REF && payload.workflow_ref === env.QA_WORKFLOW_REF
    && payload.ref === 'refs/heads/main' && payload.environment === 'infinity-qa'
    && payload.runner_environment === 'github-hosted'
    && (payload.event_name === 'schedule' || payload.event_name === 'workflow_dispatch');
}

async function exchange(request: Request, env: QaEnv, verifyAssertion: ReturnType<typeof verifyGithubAssertion>): Promise<Response> {
  const body = await jsonBody(request, 16_384);
  const kind = body.profile;
  if (kind !== 'DEV_EDITOR' && kind !== 'DEV_READER' && kind !== 'DEV_MCP')
    throw new ApiError(400, 'invalid_qa_profile');
  const assertion = request.headers.get('Authorization') ?? '';
  if (!/^Bearer [\w-]+\.[\w-]+\.[\w-]+$/.test(assertion) || assertion.length > 16_384)
    throw new ApiError(401, 'qa_assertion_required');
  let claims: JWTPayload;
  try {
    claims = await verifyAssertion(assertion.slice(7), env.QA_ORIGIN + '/__qa/session');
  } catch {
    throw new ApiError(401, 'qa_assertion_invalid');
  }
  if (!authorizedAssertion(claims, env)) throw new ApiError(403, 'qa_workflow_forbidden');

  const profile = profiles[kind];
  const token = (kind === 'DEV_MCP' ? 'mcp_' : '') + randomToken();
  const digest = await hash(token);
  const issued = now();
  const expiresAt = issued + 900;
  const jti = await hash(claims.jti);
  const audience = env.QA_ORIGIN + (kind === 'DEV_MCP' ? '/mcp' : '');
  const user = {sub: profile.sub, displayName: 'Infinity Maintenance', role: profile.role};
  const statements = [
    env.DB.prepare('DELETE FROM maintenance_assertions WHERE expires_at <= ?').bind(issued),
    env.DB.prepare('DELETE FROM mcp_grants WHERE client_id = ? AND expires_at <= ?').bind('infinity-maintenance', issued),
    env.DB.prepare('DELETE FROM sessions WHERE expires_at <= ?').bind(issued),
    env.DB.prepare('INSERT INTO maintenance_assertions VALUES (?, ?)').bind(jti, claims.exp),
    env.DB.prepare('INSERT OR IGNORE INTO users VALUES (?, ?, ?, ?, 1, ?)')
      .bind(user.sub, profile.role + '@maintenance.example.invalid', user.displayName, user.role, issued),
    env.DB.prepare('INSERT INTO sessions SELECT ?, sub, ? FROM users WHERE sub = ? AND role = ? AND active = 1')
      .bind(digest, expiresAt, user.sub, user.role)
  ];
  if (kind === 'DEV_MCP') {
    statements.push(
      env.DB.prepare("INSERT OR IGNORE INTO mcp_clients VALUES (?, ?, '[]', ?)").bind('infinity-maintenance', user.displayName, issued),
      env.DB.prepare(`INSERT INTO mcp_grants SELECT ?, ?, ?, ?, ?, ?, ?, ?, ?, 0
        WHERE EXISTS (SELECT 1 FROM sessions WHERE token_hash = ?)`)
        .bind(crypto.randomUUID(), 'infinity-maintenance', user.sub, audience, profile.scope,
          digest, await hash(randomToken()), expiresAt, expiresAt, digest)
    );
  }
  try {
    const result = await env.DB.batch(statements);
    if (result[5]?.meta.changes !== 1) throw new ApiError(403, 'qa_identity_disabled');
  } catch (error) {
    if (error instanceof ApiError) throw error;
    if (await env.DB.prepare('SELECT jti FROM maintenance_assertions WHERE jti = ?').bind(jti).first())
      throw new ApiError(401, 'qa_assertion_consumed');
    throw error;
  }
  return response({session: token, expiresAt, user, audience, scope: profile.scope, profile: kind});
}

async function runFixture(request: Request, env: QaEnv, path: string, driveFetch: typeof fetch) {
  const editor = await userFor(request, env);
  if (editor.sub !== profiles.DEV_EDITOR.sub || editor.role !== 'editor')
    throw new ApiError(403, 'qa_editor_required');

  // Only these two operations are delegated. CI never receives an administrator session.
  const fixtureActor = {...editor, role: 'administrator'} as const;
  if (path === '/__qa/drive' && request.method === 'GET') {
    const status = await driveAdministration(request, env, fixtureActor, '/v1/admin/drive/status', driveFetch);
    const {configured, connected, reauthorizationRequired, retryable} =
      await status!.json<{configured: boolean; connected: boolean; reauthorizationRequired: boolean; retryable: boolean}>();
    return response({configured: configured && !!env.QA_DRIVE_PARENT, connected: connected && !!env.QA_DRIVE_PARENT,
      reauthorizationRequired, retryable});
  }
  if (path !== '/__qa/project' || request.method !== 'POST')
    throw new ApiError(405, 'method_not_allowed');

  const parent = env.QA_DRIVE_PARENT;
  if (!parent || !/^[a-zA-Z0-9_-]{10,160}$/.test(parent)) throw new ApiError(503, 'qa_drive_parent_required');
  const id = crypto.randomUUID();
  const name = 'Infinity QA ' + id;
  const storage = async (action: 'preview' | 'commit', body: Record<string, unknown>) => {
    const route = '/v1/admin/project-storage/' + action;
    return (await projectStorage(new Request(env.QA_ORIGIN + route, {method: 'POST',
      headers: {'Content-Type': 'application/json'}, body: JSON.stringify(body)}), env, fixtureActor, route, driveFetch))!;
  };
  const preview = await storage('preview', {id, name, mode: 'new', parentId: parent, rootName: name,
    folders: [{key: 'scripts', path: 'Guiones QA'}]});
  if (!preview.ok) return preview;
  const {planId} = await preview.json<{planId: string}>();
  const configured = await storage('commit', {planId});
  if (configured.status !== 200) return configured;
  await env.DB.prepare("INSERT INTO project_permissions (project_id, user_sub, role) VALUES (?, ?, 'editor')")
    .bind(id, editor.sub).run();
  return configured;
}

export function createQa(apiHandler = api, verifyAssertion = verifyGithubAssertion(keys), driveFetch: typeof fetch = fetch): ExportedHandler<QaEnv> {
  return {
    async fetch(request, env, ctx) {
      try {
        const url = new URL(request.url);
        if (url.protocol !== 'https:' || url.origin !== env.QA_ORIGIN || url.origin === STUDIO_ORIGIN)
          return response({error: 'qa_origin_required'}, 421);
        const boundary = await env.DB.prepare('SELECT enabled FROM maintenance_boundary WHERE id = 1 AND origin = ?')
          .bind(url.origin).first<{enabled: number}>();
        if (boundary?.enabled !== 1) return response({error: 'qa_disabled'}, 503);
        if (url.pathname === '/__qa/session') {
          if (request.method !== 'POST') return response({error: 'method_not_allowed'}, 405);
          return await exchange(request, env, verifyAssertion);
        }
        if (url.pathname === '/__qa/drive' || url.pathname === '/__qa/project')
          return await runFixture(request, env, url.pathname, driveFetch);
        if (url.pathname === '/health' && request.method === 'GET')
          return response({service: 'infinity-script-api', stage: 'qa'});
        // QA reuses the offline Drive flow with the narrow drive.file authorization.
        if (url.pathname === '/v1/admin/drive/authorize' && request.method === 'POST') {
          const body = await jsonBody(request.clone());
          if (body.legacyRead !== false) return response({error: 'qa_drive_file_scope_required'}, 400);
        }
        return await apiHandler.fetch!(request, env, ctx);
      } catch (error) {
        if (error instanceof ApiError) return response({error: error.code}, error.status);
        console.error('qa_unavailable', {name: error instanceof Error ? error.name : 'unknown'});
        return response({error: 'qa_unavailable'}, 503);
      }
    }
  };
}

export default createQa();
