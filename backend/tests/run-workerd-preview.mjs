import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {randomUUID} from 'node:crypto';
import {readPreview} from '../../skills/infinity-script-production/scripts/read-preview.mjs';

const origin=process.env.INFINITY_TEST_ORIGIN;
assert.ok(['localhost','127.0.0.1'].includes(new URL(origin).hostname));
const doc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url))).document;
const {ProjectId:projectId}=doc.Identity,documentId=doc.Id,ids={projectId,documentId};
let blockNumber=0;
doc.Characters=[{Id:'speaker',Name:'Fixture',FullName:'Fixture',ProfileFields:{}}];
doc.Scenes=Array.from({length:24},(_,i)=>({Id:randomUUID(),Heading:'INT. FIXTURE',Blocks:
 Array.from({length:i<10?(i===9?77:78):(i<22?58:57)},()=>{
  const n=blockNumber++,dialogue=n<383;
  return {Id:randomUUID(),Kind:dialogue?'Dialogue':'Action',CharacterId:dialogue?'speaker':null,
   Text:'Fixture '+n+' 🛰 '+ 'x'.repeat(420),Cue:'',Mode:'Spoken',Parenthetical:'',ExportStyle:'Action',SourceLines:null};
 })}));
assert.equal(blockNumber,1589);
const post=(path,body)=>fetch(origin+path,{method:'POST',body:JSON.stringify(body)});
const migrations=new URL('../migrations/',import.meta.url);
const schema=readdirSync(migrations).filter(n=>n.endsWith('.sql')).sort().map(n=>readFileSync(new URL(n,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
assert.ok((await post('/__seed',{schema,project:projectId,document:documentId})).ok);
assert.ok((await post('/__seed-work',doc)).ok);
const headers={Authorization:'Bearer mcp_'+'b'.repeat(64),'Content-Type':'application/json'};
async function call(name,args,extra={}){
 const resp=await fetch(origin+'/mcp',{method:'POST',headers:{...headers,...extra},
  body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:args}})});
 if(!resp.ok)throw Object.assign(Error('transport'),{status:resp.status,headers:resp.headers});
 const rpc=await resp.json(),value=JSON.parse(rpc.result.content[0].text);
 if(rpc.result.isError)throw Object.assign(Error(value.error),value);
 return value;
}
const before=await call('read_script',ids),base={...ids,expectedHash:before.hash,expectedFingerprint:before.fingerprint};
const operations=[...doc.Scenes.slice(10).map(s=>({op:'deleteScene',sceneId:s.Id,deleteBlocks:true})),
 ...doc.Scenes[8].Blocks.slice(0,12).map((b,i)=>({op:'editBlock',blockId:b.Id,fields:i===0?
  {Kind:'SequenceStart',Text:'synthetic open sequence'}:{Text:'synthetic '+i}})),
 {op:'updateCharacter',characterId:'speaker',fields:{Notes:'synthetic catalog change'}}];
const preview=()=>call('preview_script_patch',{...base,operations});
const first=await preview(),previewId=first.previewId;
const legacy=async()=>{
 let json=first.jsonFragment,offset=first.nextOffset,count=1;
 while(offset!==null){
  const p=await call('preview_script_patch',{...ids,previewId,offset});
  json+=p.jsonFragment;offset=p.nextOffset;count++;
 }
 return {plan:JSON.parse(json),count};
};
// All read metrics below start with one valid, pre-seeded session.
const bad=doc.Scenes[0].Blocks.slice(0,2);
await assert.rejects(call('preview_script_patch',{...base,operations:bad.map(b=>({op:'editBlock',blockId:b.Id,fields:{CharacterId:'missing'}}))}),
 e=>e.error==='dialogue_missing_character'&&JSON.stringify(e.details.speakers)==JSON.stringify([{characterId:'missing',blockIds:bad.map(b=>b.Id),count:2}]));
const expired=await preview(),stale=await preview();
const expiringPage=await call('preview_script_patch',{...ids,previewId:expired.previewId,format:'entries'});
assert.ok(expiringPage.nextCursor);
await assert.rejects(call('preview_script_patch',{...ids,previewId,format:'entries',cursor:expiringPage.nextCursor}),/invalid_pagination/);
await post('/__expire-preview',{...ids,previewId:expired.previewId});
await assert.rejects(call('preview_script_patch',{...ids,previewId:expired.previewId,format:'entries',cursor:expiringPage.nextCursor}),/preview_missing_or_expired/);
await assert.rejects(call('apply_script_patch',{...ids,previewId:expired.previewId,requestId:randomUUID()}),/preview_missing_or_expired/);
const write={...ids,previewId,requestId:randomUUID()};
let committed,attempts=0,interrupt=true,lastCursor,waited=0;
const sections={},identity={...ids,previewId,hash:first.hash,fingerprint:first.fingerprint,workflowVersion:first.workflowVersion};
await readPreview(identity,null,async args=>{
 attempts++;
 if(attempts===6){
  await assert.rejects(call('apply_script_patch',write),/preview_review_incomplete/);
  const current=await call('read_script',ids);
  assert.equal(current.hash,before.hash);assert.equal(current.fingerprint,before.fingerprint);
  assert.deepEqual(current.history,before.history);
  lastCursor=args.cursor;return call('preview_script_patch',args,{'X-Fixture-Interrupt':'once'});
 }
 if(attempts===7){assert.equal(args.cursor,lastCursor);interrupt=false;}
 return call('preview_script_patch',args);
},async(page,checkpoint)=>{
 const items=sections[page.section]??=[];
 assert.equal(page.firstIndex,items.length);items.push(...page.items);committed=checkpoint;
},{sleep:async ms=>{waited=ms;await new Promise(resolve=>setTimeout(resolve,ms));}});
assert.equal(waited,1000);assert.equal(interrupt,false);assert.ok(committed.complete);
const auth=await (await fetch(origin+'/__auth-counts')).json();assert.deepEqual(auth,{renewals:0,logins:0,exchanges:0});
const original=await legacy();assert.deepEqual(sections,original.plan);
assert.ok(sections.warnings.length>0);assert.ok(sections.entries.length>=835);
assert.equal(new Set(sections.entries.map(e=>e.key)).size,sections.entries.length);
assert.ok(sections.entries.some(e=>e.key==='characters'));assert.ok(sections.entries.some(e=>e.beforePosition));
let staleReceipt;
await readPreview({...identity,previewId:stale.previewId},null,args=>call('preview_script_patch',args),async(page)=>{staleReceipt=page.reviewReceipt;});
await assert.rejects(call('apply_script_patch',write),/preview_review_receipt_required/);
await assert.rejects(call('apply_script_patch',{...write,reviewReceipt:staleReceipt}),/preview_review_receipt_required/);
write.reviewReceipt=committed.reviewReceipt;
await call('apply_script_patch',write); // Discard first reply, then recover by the same request.
const recovered=await call('apply_script_patch',write);assert.ok(recovered.duplicate);assert.ok(recovered.guardadoDrive);
await assert.rejects(call('apply_script_patch',{...ids,previewId:stale.previewId,reviewReceipt:staleReceipt,requestId:randomUUID()}),/patch_conflict_read_again/);
const after=await call('read_script',ids);assert.equal(after.history.filter(h=>h.id===write.requestId).length,1);
const native=await (await fetch(origin+'/v1/projects/'+projectId+'/documents/'+documentId+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}})).json();
assert.deepEqual(native.Scenes.map(s=>[s.Id,s.Blocks.map(b=>b.Id)]),doc.Scenes.slice(0,10).map(s=>[s.Id,s.Blocks.map(b=>b.Id)]));
const blocks=native.Scenes.flatMap(s=>s.Blocks);
assert.equal(blocks.length,779);assert.equal(blocks.filter(b=>b.Kind==='Dialogue'&&b.CharacterId==='speaker').length,383);
const report={base:[24,1589],result:[10,779,383],legacyPages:original.count,structuredPages:attempts-1,readAttempts:attempts,
 auth,entries:sections.entries.length,waitMs:waited,historyReceipts:1};
console.log('PASS preview audit',report);writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');
