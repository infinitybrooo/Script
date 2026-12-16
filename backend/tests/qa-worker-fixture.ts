import {createLocalJWKSet} from 'jose';
import {createQa, verifyGithubAssertion, type QaEnv} from '../qa/worker';
import api from '../src/index';
export {McpGateway} from '../src/worker';

export default {
  async fetch(request: Request<unknown, IncomingRequestCfProperties>, env: QaEnv & {PRODUCTION_DB: D1Database; FIXTURE_JWKS: string}, ctx: ExecutionContext) {
    const url = new URL(request.url);
    if (url.pathname.startsWith('/__qa/production/')) {
      url.pathname = url.pathname.slice('/__qa/production'.length);
      return api.fetch!(new Request(url, request) as Request<unknown, IncomingRequestCfProperties>, {...env, DB: env.PRODUCTION_DB, QA_ORIGIN: ''} as Env, ctx);
    }
    const qa = createQa(api, verifyGithubAssertion(createLocalJWKSet(JSON.parse(env.FIXTURE_JWKS))));
    return qa.fetch!(request, env, ctx);
  }
};
