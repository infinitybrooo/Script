import {createApi} from '../src/index';
export {CollaborationLab, ScriptRoom, McpGateway} from '../src/worker';

const api = createApi(undefined, async () => new Response(null, {status: 503}));

export default {
  async fetch(request, env, context) {
    const url = new URL(request.url);
    if (url.hostname !== '127.0.0.1' || url.protocol !== 'http:')
      return new Response(null, {status: 421});
    if (request.method === 'GET' && url.pathname === '/health')
      return Response.json({stage: 'local-maintenance'});
    return api.fetch!(request, env, context);
  }
} satisfies ExportedHandler<Env>;
