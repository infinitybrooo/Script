export const STUDIO_ORIGIN = 'https://infinity-script-api-staging.ramonhern11.workers.dev';

// Production has no QA_ORIGIN binding. The QA entry point verifies its origin and database.
export function serviceOrigin(env: Env): string {
  return (env as Env & {QA_ORIGIN?: string}).QA_ORIGIN || STUDIO_ORIGIN;
}

export function googleCallbackUrl(env: Env): string {
  return serviceOrigin(env) + '/v1/drive/oauth/callback';
}
