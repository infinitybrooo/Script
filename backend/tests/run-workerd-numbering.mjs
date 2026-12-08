
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {randomUUID} from 'node:crypto';

const origin=process.env.INFINITY_TEST_ORIGIN;
assert.ok(['localhost','127.0.0.1'].includes(new URL(origin).hostname));
const fixture=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url))).document;
const projectId=fixture.Identity.ProjectId;
const post=(path,body)=>fetch(origin+path,{method:'POST',body:JSON.stringify(body)});
const schemaDir=new URL('../migrations/',import.meta.url);
const schema=readdirSync(schemaDir).filter(n=>n.endsWith('.sql')).sort().map(n=>readFileSync(new URL(n,schemaDir),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
assert.ok((await post('/__seed',{schema,project:projectId,document:fixture.Id})).ok);
assert.ok((await post('/__seed-work',fixture)).ok);

const pad=n=>String(n).padStart(2,'0');
const titles=['CheatRift!','CheatClosure!','CheatMansion!','CheatBloom!','CheatUltimatum!','CheatMissing!','CheatRebellion!','CheatProxy!','CheatSigned!','CheatDate!','CheatMiau!','CheatBirthday!','CheatShopping!','CheatVideo!','CheatSpeech!','CheatVolley!','New Game+!'];
const specs=Array.from({length:23},(_,i)=>[pad(i+1),i<6?'Fixture '+(i+1):titles[i-6],'Episode']);
specs.push(['06A','CheatLuck!','Episode'],['16-EXTRA','CheatGrowing!','Minisode'],['17-EXTRA','No pesa igual','Minisode'],['21-EXTRA','CheatAuto!','Minisode']);
const makeDoc=([episode,title,category],season=3)=>({...structuredClone(fixture),Id:randomUUID(),Title:title,Episode:episode,Season:season,SceneNumberOffset:0,
 Identity:{ProjectId:projectId,Category:category,Season:season,Episode:episode},Scenes:Array.from({length:episode==='06A'?52:episode==='07'?11:2},(_,i)=>({
  Id:randomUUID(),Heading:'INT. LUGAR — DÍA',SourceHeading:episode==='06A'?'CL.'+pad(i+1)+' INT. LUGAR — DÍA':null,
  ...(episode==='06A'?{DisplayNumber:'CL.'+pad(i+1)}:{}),
  Blocks:Array.from({length:episode==='06A'?(i<50?29:28):1},(_,j)=>({Id:randomUUID(),Kind:'Action',Text:'Bloque '+j+' conserva la referencia narrativa 07.01',Cue:'',Parenthetical:'',Mode:'Spoken',CharacterId:null,SourceLines:null}))
 }))});
const docs=specs.map(x=>makeDoc(x)),luck=docs.find(d=>d.Episode==='06A'),rift=docs.find(d=>d.Episode==='07');
const other=makeDoc(['07','Other season','Episode'],4);
const seeded=await post('/__numbering-seed',{docs:[...docs,other],managed:rift.Id});
assert.equal(seeded.status,200,await seeded.clone().text());
const {token}=await seeded.json();
let calls=0;
async function rpc(method,params={},access=token){
 if(++calls%18===0)await post('/__reset-throttle',{});
 const response=await fetch(origin+'/mcp',{method:'POST',headers:{Authorization:'Bearer '+access,'Content-Type':'application/json'},
  body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method,params})});
 assert.ok(response.ok,await response.clone().text());
 return (await response.json()).result;
}
async function call(name,args={},access=token){
 const r=await rpc('tools/call',{name,arguments:{projectId,...args}},access);
 const v=JSON.parse(r.content[0].text);
 if(r.isError)throw Object.assign(new Error(v.error),v);
 return v;
}
const native=async(action,args={})=>{
 const r=await fetch(origin+'/v1/projects/'+projectId+'/episode-numbering/'+action,{method:'POST',headers:{Authorization:'Bearer '+'a'.repeat(64)},body:JSON.stringify(args)});
 assert.ok(r.ok,await r.clone().text());return r.json();
};
async function download(document){
 const url=origin+'/v1/projects/'+projectId+'/documents/'+document+'/cgs';
 const r=await fetch(url,{headers:{Authorization:'Bearer '+'a'.repeat(64)}});
 assert.equal(r.status,200);return r.json();
}
async function review(plan){
 let cursor=plan.nextCursor,receipt=null;
 while(cursor!==null){
  const p=await call('preview_episode_renumber',{previewId:plan.previewId,cursor});cursor=p.nextCursor;receipt=p.reviewReceipt??receipt;
  if(p.document.documentId===luck.Id){assert.equal(p.document.sceneCount,52);assert.equal(p.document.blockCount,1506);}
 }
 assert.ok(receipt);return receipt;
}
const toolNames=['preview_episode_renumber','apply_episode_renumber','episode_renumber_status','restore_episode_renumber','validate_season_numbering','resume_episode_renumber','cancel_episode_renumber'];
const listed=(await rpc('tools/list')).tools;
for(const n of toolNames)assert.ok(listed.some(t=>t.name===n));
await assert.rejects(call('preview_episode_renumber',{season:3},'mcp_'+'b'.repeat(64)),/administrator_required/);
const args={season:3,mappings:[{documentId:luck.Id,expectedEpisode:'06A',newEpisode:'07'}],shift:{start:7,end:23,by:1}};
const collision=await native('preview_episode_renumber',{season:3,mappings:args.mappings});
assert.equal(collision.collisions[0]?.code,'episode_collision');
const expired=await call('preview_episode_renumber',args);
await post('/__numbering-expire',expired);
await assert.rejects(review(expired),/episode_preview_expired/);
const p=await call('preview_episode_renumber',args);
assert.equal(p.affected,21);
await assert.rejects(call('preview_episode_renumber',{previewId:p.previewId,cursor:10000}),/episode_review_out_of_order/);
const requestId=randomUUID(),argsApply={previewId:p.previewId,requestId,reviewReceipt:'invalid'};
await assert.rejects(call('apply_episode_renumber',argsApply),/episode_review_required/);
argsApply.reviewReceipt=await review(p);
const delayed=fetch(origin+'/mcp',{method:'POST',headers:{Authorization:'Bearer '+token,'X-Fixture-Delay-Reply':'true','Content-Type':'application/json'},
 signal:AbortSignal.timeout(700),body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name:'apply_episode_renumber',arguments:{projectId,...argsApply}}})});
await assert.rejects(delayed,e=>e.name==='TimeoutError');
const start=await native('episode_renumber_status',{requestId});
const again=await call('apply_episode_renumber',argsApply);
await assert.rejects(call('apply_episode_renumber',{...argsApply,reviewReceipt:'different'}),/operation_id_reused/);
assert.equal(start.requestId,again.requestId);assert.equal(again.changesRegistered,false);
const visibleBefore=(await call('studio_episodes')).filter(r=>r.season===3);
await post('/__numbering-limit',{});
let state=await call('resume_episode_renumber',{requestId});
assert.equal(state.errors[0]?.code,'episode_drive_retry',JSON.stringify(state.errors));
assert.ok(state.retryAt>Date.now());
const metrics=await (await fetch(origin+'/__metrics')).json();
assert.equal((await call('resume_episode_renumber',{requestId})).retryAt,state.retryAt);
assert.deepEqual(await (await fetch(origin+'/__metrics')).json(),metrics);
assert.deepEqual((await call('studio_episodes')).filter(r=>r.season===3),visibleBefore);
await new Promise(r=>setTimeout(r,1100));
await post('/__fail',{});
state=await call('resume_episode_renumber',{requestId});
assert.equal(state.errors[0]?.code,'episode_drive_write_failed',JSON.stringify(state.errors));
assert.deepEqual((await call('studio_episodes')).filter(r=>r.season===3),visibleBefore);
for(let i=0;state.state!=='committed'&&i<26;i++){
 state=await call('resume_episode_renumber',{requestId});assert.deepEqual(state.errors,[]);
 if(state.state==='staging')assert.equal((await native('episode_renumber_status',{requestId})).changesRegistered,false);
}
assert.equal(state.state,'committed');assert.equal(state.guardadoDrive,false);
const catalog=await call('studio_episodes'),after=catalog.filter(r=>r.season===3);
assert.equal(after.length,27);assert.equal(new Set(after.map(r=>r.documentId)).size,27);
assert.equal(after.find(r=>r.documentId===luck.Id).episode,'07');
assert.equal(after.find(r=>r.documentId===other.Id),undefined);
assert.equal(catalog.find(r=>r.documentId===other.Id).episode,'07');
assert.equal((await native('episode_renumber_status',{requestId})).state,'committed');
// Simulate a reconnect after a lost response. Status needs no CGS download.
const lastMetrics=await (await fetch(origin+'/__metrics')).json();
await call('episode_renumber_status',{requestId});
assert.deepEqual(await (await fetch(origin+'/__metrics')).json(),lastMetrics);
for(let i=0;state.canResume&&i<25;i++){
 state=await call('resume_episode_renumber',{requestId});assert.deepEqual(state.errors,[]);
}
assert.equal(state.state,'complete');assert.equal(state.guardadoDrive,true);
assert.equal(state.processed,21);assert.equal(state.pending,0);
const main=docs.filter(d=>d.Identity.Category==='Episode');
assert.equal(main.length,24);
for(const old of docs){
 const current=await download(old.Id),match=p.mappings.find(m=>m.documentId===old.Id);
 assert.equal(current.Episode,match?.to??old.Episode);
 assert.equal(current.Identity.Episode,current.Episode);
 assert.equal(current.Scenes.length,old.Scenes.length);
 if(old.Id===luck.Id){assert.equal(current.Scenes[0].DisplayNumber,'07.01');assert.equal(current.Scenes[51].DisplayNumber,'07.52');}
 const filter=d=>{const c=structuredClone(d);delete c.Episode;delete c.Identity.Episode;delete c.Revision;delete c.UpdatedAt;
  for(const scene of c.Scenes){delete scene.DisplayNumber;delete scene.SourceHeading;}return c;};
 assert.deepEqual(filter(current),filter(old));
}
const riftShared=await call('read_script',{documentId:rift.Id});
assert.equal(riftShared.workflow.workflow.stage,'final');assert.equal(riftShared.workflow.workflow.version,2);
assert.equal(riftShared.deliveryPending,null);
assert.ok(riftShared.delivery);
assert.ok(riftShared.history.some(h=>h.text.includes('Persistent note')));
assert.ok(riftShared.history.some(h=>h.text.includes(requestId)));
const audit=await call('validate_season_numbering',{season:3});
assert.deepEqual(audit.duplicates,[]);assert.deepEqual(audit.unlinkedMinisodes,[]);assert.deepEqual(audit.numberingGaps,[]);
for(let cursor=0;cursor!==null;){
 const r=await call('validate_season_numbering',{season:3,cursor,verifyPublished:true});
 assert.deepEqual(r.errors,[],JSON.stringify(r));cursor=r.nextCursor;
}
// Reversal makes a fresh history entry and restores the original custom scene label.
const restore=await call('restore_episode_renumber',{requestId});
assert.equal(restore.affected,21);
const undoId=randomUUID(),reviewReceipt=await review(restore);
let undo=await call('apply_episode_renumber',{requestId:undoId,previewId:restore.previewId,reviewReceipt});
for(let i=0;undo.canResume&&i<46;i++){undo=await call('resume_episode_renumber',{requestId:undoId});assert.deepEqual(undo.errors,[]);}
assert.equal(undo.state,'complete');assert.equal((await download(luck.Id)).Scenes[0].DisplayNumber,'CL.01');
const restoredRift=await call('read_script',{documentId:rift.Id});
assert.ok(restoredRift.history.some(h=>h.text.includes(requestId)));
assert.ok(restoredRift.history.some(h=>h.text.includes(undoId)));
const one=await call('preview_episode_renumber',{season:3,mappings:[{documentId:luck.Id,expectedEpisode:'06A',newEpisode:'06B'}]});
const cancelId=randomUUID();
await call('apply_episode_renumber',{requestId:cancelId,previewId:one.previewId,reviewReceipt:await review(one)});
assert.deepEqual((await call('resume_episode_renumber',{requestId:cancelId})).errors,[]);
await call('cancel_episode_renumber',{requestId:cancelId});
assert.equal((await call('resume_episode_renumber',{requestId:cancelId})).state,'canceled');
assert.equal((await download(luck.Id)).Episode,'06A');
const individual=docs.find(d=>d.Episode==='01');
const single=await call('preview_episode_renumber',{season:3,mappings:[{documentId:individual.Id,expectedEpisode:'01',newEpisode:'01A'}],updateSceneNumbers:false});
const singleId=randomUUID();let singleState=await call('apply_episode_renumber',{requestId:singleId,previewId:single.previewId,reviewReceipt:await review(single)});
while(singleState.canResume){singleState=await call('resume_episode_renumber',{requestId:singleId});assert.deepEqual(singleState.errors,[]);}
assert.equal((await download(individual.Id)).Episode,'01A');
assert.equal((await download(individual.Id)).Scenes[0].DisplayNumber,'01.01');

const parallel=await call('preview_episode_renumber',{season:4,mappings:[{documentId:other.Id,expectedEpisode:'07',newEpisode:'08'}]});
const prior=await call('read_script',{documentId:other.Id});
const parallelId=randomUUID();const parallelReceipt=await review(parallel);
await call('apply_episode_renumber',{requestId:parallelId,previewId:parallel.previewId,reviewReceipt:parallelReceipt});
const block=prior.scenes[0].Blocks[0];
const concurrent=await call('edit_script_blocks',{documentId:other.Id,requestId:randomUUID(),changes:[{key:block.key,base:block.base,fields:{Text:'Concurrent edit remains'}}]});
assert.equal(concurrent.changeRegistered,true);assert.equal(concurrent.guardadoDrive,false);
const conflicted=await call('resume_episode_renumber',{requestId:parallelId});
assert.ok(['episode_unpublished_changes','episode_number_basis_changed'].includes(conflicted.errors[0]?.code),JSON.stringify(conflicted.errors));
assert.equal(conflicted.changesRegistered,false);
await call('cancel_episode_renumber',{requestId:parallelId});
assert.equal((await call('resume_episode_renumber',{requestId:parallelId})).state,'canceled');
assert.equal((await call('read_script',{documentId:other.Id})).scenes[0].Blocks[0].Text,'Concurrent edit remains');
assert.equal((await download(other.Id)).Episode,'07');
writeFileSync(process.argv[2],[
 'PASS MCP tools/list and authenticated execution through the production router',
 'PASS CHEATGUYS! T3 synthetic 24 main + 3 EXTRA, 21 changed, 52 scenes and 1506 blocks',
 'PASS duplicate destinations, out-of-order and expired preview, idempotent apply, Retry-After, incomplete Word upload, restart via status, atomic catalog',
 'PASS full structural comparison, final workflow/notes, Word numbering for all 27, reversal retaining original history, cancellation, individual update, concurrent shared edit'
].join('\n')+'\n');
console.log('PASS isolated episode numbering integration');
