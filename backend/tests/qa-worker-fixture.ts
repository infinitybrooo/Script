import {base64url, type JWTPayload} from 'jose';
import {createQa, type QaEnv} from '../qa/worker';
import api from '../src/index';
export {McpGateway} from '../src/worker';

const qa = createQa(api, async (token, audience) => {
  const payload = JSON.parse(new TextDecoder().decode(base64url.decode(token.split('.')[1]!))) as JWTPayload;
  if (payload.aud !== audience) throw new Error('Fixture audience does not match');
  return payload;
});

export default {
  async fetch(request: Request<unknown, IncomingRequestCfProperties>, env: QaEnv & {PRODUCTION_DB: D1Database}, ctx: ExecutionContext) {
    const url = new URL(request.url);
    if (url.pathname.startsWith('/__qa/production/')) {
      url.pathname = url.pathname.slice('/__qa/production'.length);
      return api.fetch!(new Request(url, request) as Request<unknown, IncomingRequestCfProperties>, {...env, DB: env.PRODUCTION_DB, QA_ORIGIN: ''} as Env, ctx);
    }
    return qa.fetch!(request, env, ctx);
  }
};
