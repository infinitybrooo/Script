import test from 'node:test';
import assert from 'node:assert/strict';
import {readPreview,sharedSession} from '../../skills/infinity-script-production/scripts/read-preview.mjs';
test('concurrent reads share one renewal and reuse the resulting session',async()=>{
 let renewals=0;
 const get=sharedSession({expiresAt:0},async()=>({generation:++renewals,expiresAt:Date.now()+60000}));
 const sessions=await Promise.all(Array.from({length:12},()=>get()));
 assert.equal(new Set(sessions).size,1); assert.equal(await get(),sessions[0]);assert.equal(renewals,1);
});
test('429 exhausts after two waits and leaves the checkpoint intact',async()=>{
 const id={projectId:'p',documentId:'d',previewId:'v',hash:'h',fingerprint:'f',workflowVersion:null};
 const saved={...id,cursor:'v:1'},delays=[];let attempts=0;
 await assert.rejects(readPreview(id,saved,async args=>{
  attempts++;assert.equal(args.cursor,saved.cursor);
  throw Object.assign(Error('throttled'),{status:429,headers:new Headers({'Retry-After':'2'})});
 },()=>assert.fail(),{sleep:async ms=>{delays.push(ms)}}),/throttled/);
 assert.equal(attempts,3);assert.deepEqual(delays,[2000,2000]);
 await assert.rejects(readPreview({...id,previewId:'other'},saved,()=>assert.fail(),()=>assert.fail()),/new_review_required/);
});
test('resume after process interruption commits only the still-pending page',async()=>{
 const id={projectId:'p',documentId:'d',previewId:'v',hash:'h',fingerprint:'f',workflowVersion:null};
 let saved,fail=true;const entries=[],calls=[];
 const read=async({cursor})=>{
  calls.push(cursor);
  if(cursor&&fail)throw Error('offline');
  return {...id,items:[cursor?'b':'a'],reviewReceipt:cursor?'r':undefined,nextCursor:cursor?null:'v:1'};
 };
 const commit=async(page,checkpoint)=>{entries.push(...page.items);saved=checkpoint;};
 await assert.rejects(readPreview(id,null,read,commit),/offline/);
 fail=false;await readPreview(id,saved,read,commit);
 assert.deepEqual(entries,['a','b']);assert.deepEqual(calls,[undefined,'v:1','v:1']);assert.equal(saved.complete,true);
});
