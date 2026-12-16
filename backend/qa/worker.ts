import {createRemoteJWKSet, jwtVerify, type JWTPayload, type JWTVerifyGetKey} from 'jose';
import api from '../src/index';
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
};

const issuer = 'https://token.actions.githubusercontent.com';
const keys = createRemoteJWKSet(new URL(issuer + '/.well-known/jwks'), {timeoutDuration: 5000});
export const verifyGithubAssertion = (jwks: JWTVerifyGetKey) => async (token: string, audience: string) => (await jwtVerify(token, jwks, {
  issuer, audience, algorithms: ['RS256'], requiredClaims: ['sub', 'jti', 'iat', 'exp'],
  maxTokenAge: '5 minutes'
})).payload;

const profiles = {
  DEV_ADMIN: {sub: 'qa:maintenance', role: 'administrator', scope: 'qa:admin'},
  DEV_READER: {sub: 'qa:maintenance-reader', role: 'reader', scope: 'qa:read'},
  DEV_MCP: {sub: 'qa:maintenance', role: 'administrator', scope: MCP_SCOPES.join(' ')}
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
  if (kind !== 'DEV_ADMIN' && kind !== 'DEV_READER' && kind !== 'DEV_MCP')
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

export function createQa(apiHandler = api, verifyAssertion = verifyGithubAssertion(keys)): ExportedHandler<QaEnv> {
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
