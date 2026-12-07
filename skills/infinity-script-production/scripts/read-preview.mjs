// Create one instance per OAuth grant in clients that manage their own session.
export function sharedSession(current, renew) {
  let pending;
  return async () => {
    if (current.expiresAt > Date.now()) return current;
    pending ??= Promise.resolve().then(() => renew(current)).then(next => {
      current = next;
      return next;
    }).finally(() => { pending = undefined; });
    return pending;
  };
}

// read(args) returns the decoded MCP tool value, or throws a transport error
// with status and headers. commit(page, checkpoint) must persist both atomically.
export async function readPreview(identity, checkpoint, read, commit, {
  session, sleep = ms => new Promise(resolve => setTimeout(resolve, ms))
} = {}) {
  const keys = ['projectId','documentId','previewId','hash','fingerprint','workflowVersion'];
  const matches = value => keys.every(key => value[key] === identity[key]);
  if (checkpoint && !matches(checkpoint)) throw Error('new_review_required');
  if (checkpoint?.complete) return;
  let cursor = checkpoint?.cursor;
  for (;;) {
    let page;
    for (let attempt = 0; ; attempt++) {
      try {
        page = await read({projectId:identity.projectId, documentId:identity.documentId,
          previewId:identity.previewId, format:'entries', ...(cursor ? {cursor} : {})}, await session?.());
        if (page.error) throw Object.assign(Error(page.error),page);
        break;
      } catch (error) {
        if (error.status !== 429 || attempt >= 2) throw error;
        const header = error.headers?.get('Retry-After') ?? error.retryAfter;
        const delay = header == null ? NaN : /^\d+$/.test(String(header))
          ? Number(header)*1000 : Date.parse(header)-Date.now();
        const wait = Math.max(250*2**attempt, Number.isNaN(delay) ? 0 : delay);
        if (wait > 60000) throw error;
        await sleep(wait);
      }
    }
    if (!matches({...page,projectId:identity.projectId})) throw Error('new_review_required');
    const next = page.nextCursor;
    if (next !== null && (typeof next !== 'string' || next === cursor)) throw Error('invalid_cursor');
    if (next === null && !page.reviewReceipt) throw Error('preview_review_incomplete');
    await commit(page,{...identity,cursor:next,complete:next === null,reviewReceipt:page.reviewReceipt});
    if (next === null) return;
    cursor = next;
  }
}
