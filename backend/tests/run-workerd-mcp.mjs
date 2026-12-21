// Isolated loopback workerd + mocked Google/Drive. Does not use real accounts or files.
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {randomUUID,createHash} from 'node:crypto';
import {dirname,join} from 'node:path';
import WebSocket from 'ws';
import {unzipSync,strFromU8} from 'fflate';
import {structuralChecks} from './structural-mcp-fixture.mjs';
const origin=process.env.INFINITY_TEST_ORIGIN??'http://127.0.0.1:8796',doc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
if(!process.env.ROLLBACK_PHASE)doc.Identity.ProjectId='b25e23ee-a59f-4423-b004-8b66008d19d8'; // Local technical project only.
const projectId=doc.Identity.ProjectId,documentId=doc.Id,results=[],migrations=new URL('../migrations/',import.meta.url);
const schema=readdirSync(migrations).filter(f=>f.endsWith('.sql')).sort().map(f=>readFileSync(new URL(f,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
const phase=process.env.ROLLBACK_PHASE;
if(phase)assert.equal(new URL(origin).hostname,'127.0.0.1');
if(!phase||phase==='C-before'){
let response=await fetch(origin+'/__seed',{method:'POST',body:JSON.stringify({schema,project:projectId,document:documentId})});assert.equal(response.status,200,await response.text());
response=await fetch(origin+'/__seed-work',{method:'POST',body:JSON.stringify(doc)});assert.equal(response.status,200,await response.text());
}
if(phase){
 await rollback(phase,join(dirname(process.argv[2]),'state.json'));
 console.log('PASS '+phase);
 process.exit(0);
}
const messages=[],socket=new WebSocket(origin.replace('http','ws')+`/v1/projects/${projectId}/documents/${documentId}/live`,{headers:{Authorization:'Bearer '+'a'.repeat(64)}});
socket.on('message',b=>messages.push(JSON.parse(b)));await new Promise((resolve,reject)=>{socket.once('open',resolve);socket.once('error',reject);});
async function rollback(stage,path){
 const storage=process.env.ROLLBACK_STORAGE;
 assert.ok(storage);
 const state=stage==='C-before'?{storage}:JSON.parse(readFileSync(path,'utf8'));
 assert.equal(state.storage,storage);
 assert.equal((await call('studio_status')).value.connectorVersion,stage==='B'?'1.17.0':'1.20.0');
 if(stage==='C-before'){
  const script=structuredClone(doc);
  delete script.Id;
  script.Season=script.Identity.Season=74;
  script.Episode=script.Identity.Episode='196';
  const line=script.Scenes[0].Blocks.find(b=>b.Kind==='Dialogue'&&b.CharacterId);
  script.Scenes=[{Id:randomUUID(),Heading:'INT. ENSAYO',Blocks:[{...line,Id:randomUUID(),Mode:'Spoken',Text:'Dos palabras'}]}];
  const created=await call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(script)});
  assert.equal(created.value.guardadoDrive,true,JSON.stringify(created));
  state.id=created.value.documentId;
 }
 const scope={projectId,documentId:state.id};
 const run=async(name,args={})=>{
  const result=await call(name,{...scope,...args});
  assert.ok(!result.error,JSON.stringify(result));return result.value;
 };
 const read=await run('read_script'),scene=read.scenes[0],line=scene.Blocks[0];
 const board=await run('script_review_board');
 const base={expectedFingerprint:board.fingerprint,expectedWorkflowVersion:board.workflowVersion??undefined};
 const mark=async name=>{
  const requestId=randomUUID();
  assert.equal((await run('name_script_revision',{...base,name,requestId})).id,requestId);
  return requestId;
 };
 const note=async(text,assigneeSub)=>{
  const requestId=randomUUID();
  assert.equal((await run('add_scene_note',{...base,requestId,text,assigneeSub,sceneId:scene.Id,blockId:line.Id})).id,requestId);
  return requestId;
 };
 if(stage==='C-before'){
  state.scene=scene.Id;state.block=line.Id;state.actor=line.CharacterId;
  state.from=await mark('C inicial');state.original=board.fingerprint;
  state.assigned=await note('Pendiente de revisión','work-commenter');
  const changed=await run('edit_script_blocks',{requestId:randomUUID(),changes:[{key:line.key,base:line.base,fields:{Text:'Texto cambiado para comparar'}}]});
  assert.equal(changed.guardadoDrive,true);
 }else{
  assert.equal(scene.Id,state.scene);assert.equal(line.Id,state.block);
  const assigned=board.notes.find(n=>n.id===state.assigned);
  assert.equal(assigned.author,'work-editor');assert.equal(assigned.assigneeSub,'work-commenter');
  assert.equal(assigned.blockId,state.block);assert.equal(assigned.sceneId,state.scene);
  if(stage==='B'){
   assert.notEqual(board.fingerprint,state.original);
   state.to=await mark('B posterior');state.modified=board.fingerprint;
   state.comment=await note('Comentario en 1.17');
   const endpoint='/v1/projects/'+projectId;
   for(const [route,body,status,code] of [
    ['/season/usage',{season:74},404,'not_found'],
    ['/documents/'+state.id+'/workflow/reviews',{action:'impact',from:state.from,to:state.to},400,'invalid_review_action']
   ]){
    const r=await fetch(origin+endpoint+route,{method:'POST',headers:{Authorization:'Bearer '+'a'.repeat(64),'Content-Type':'application/json'},body:JSON.stringify(body)});
    const data=await r.json();
    console.log(route,r.status,data);
    assert.equal(r.status,status);assert.equal(data.error,code);
   }
   state.restore=randomUUID();
   const restored=await run('restore_script_revision',{...base,milestoneId:state.from,requestId:state.restore});
   assert.equal(restored.status,'accepted');assert.equal(restored.fingerprint,state.original);state.backup=restored.backupMilestoneId;
  }else{
   assert.equal(stage,'C-after');
   assert.equal(board.fingerprint,state.original);assert.equal(line.Text,'Dos palabras');
   assert.equal(board.notes.find(n=>n.id===state.comment).author,'work-editor');
   assert.ok(read.history.some(h=>h.id===state.restore));
   for(const [key,fp] of [[state.from,state.original],[state.to,state.modified],[state.backup,state.modified]]){
    const revision=board.revisions.find(r=>r.id===key);
    assert.equal(revision.author,'work-editor');assert.equal(revision.fingerprint,fp);
   }
   const impact=await run('production_change_report',{from:state.from,to:state.to,summary:true});
   assert.equal(impact.total,1);assert.equal(impact.facts.modified,1);
   assert.deepEqual(impact.characters,[{characterId:state.actor,count:1}]);
   assert.deepEqual(impact.sources.map(s=>s.fingerprint),[state.original,state.modified]);
   const usage=(await call('character_usage_report',{projectId,season:74})).value;
   assert.deepEqual(usage.skipped,[]);assert.equal(usage.episodes.length,1);
   const episode=usage.episodes[0];
   assert.equal(episode.documentId,state.id);assert.equal(episode.fingerprint,state.original);
   assert.equal(episode.rows[0].characterId,state.actor);assert.equal(episode.rows[0].spoken,1);assert.equal(episode.rows[0].words,2);
  }
 }
 writeFileSync(path,JSON.stringify(state));
}
async function call(name,args={},reader=false,tokenOverride){const r=await fetch(origin+'/mcp',{method:'POST',headers:{Authorization:'Bearer '+(tokenOverride??'mcp_'+(reader?'c':'b').repeat(64)),'Content-Type':'application/json'},body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:args}})});assert.equal(r.status,200,await r.clone().text());assert.equal(r.headers.get('X-Fixture-Mcp-Execution'),'durable-object','MCP must execute in the DO, including script-sized requests');const rpc=await r.json();return {error:rpc.result?.isError,value:JSON.parse(rpc.result.content[0].text)};}
try {
const catalogResponse=await fetch(origin+'/mcp',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({jsonrpc:'2.0',id:1,method:'tools/list'})});
assert.equal(catalogResponse.headers.get('X-Fixture-Mcp-Execution'),'durable-object');
const catalog=(await catalogResponse.json()).result.tools,headingTool=catalog.find(t=>t.name==='edit_scene_heading');
assert.ok(headingTool);assert.deepEqual(headingTool.securitySchemes[0].scopes,['scripts:write']);
for(const property of ['sceneId','base','expectedHash','expectedFingerprint','heading','requestId'])assert.ok(headingTool.inputSchema.required.includes(property));
assert.equal(catalog.length,59);assert.equal(new Set(catalog.map(t=>t.name)).size,59);
assert.equal((await call('studio_status')).value.connectorVersion,'1.20.0');
const invalidJson=await fetch(origin+'/mcp',{method:'POST',body:'not json'});assert.equal(invalidJson.status,400);assert.equal((await invalidJson.json()).error,'invalid_json');
const invalidOrigin=await fetch(origin+'/mcp',{method:'POST',headers:{Origin:'https://invalid.example'},body:'{}'});assert.equal(invalidOrigin.status,403);
const tooLarge=await fetch(origin+'/mcp',{method:'POST',body:'x'.repeat(2*1024*1024+1)});assert.equal(tooLarge.status,413);
results.push('PASS streaming MCP gateway exposes heading tool, enforces request/origin limits and runs in a Durable Object');
const projects=await call('studio_projects');assert.equal(projects.value[0].projectId,projectId);results.push('PASS connector lists only assigned studio projects');
let read=await call('read_script',{projectId,documentId});assert.ok(!read.error);const block=read.value.scenes[0].Blocks[0];const originalId=block.Id;
const args={projectId,documentId,requestId:randomUUID(),changes:[{key:block.key,base:block.base,fields:{Text:'Cambio de Work verificado ñ 日本語',Parenthetical:'con calma'}}]};
const denied=await call('edit_script_blocks',args,true);assert.equal(denied.value.error,'editor_required');results.push('PASS reader cannot edit even with write scope');
const edit=await call('edit_script_blocks',args);assert.ok(!edit.error,JSON.stringify(edit));assert.equal(edit.value.changeRegistered,true);assert.equal(edit.value.guardadoDrive,true,JSON.stringify(edit));results.push('PASS real RPC edits native block, records history and commits both files');
for(let n=0;n<100&&!messages.some(m=>m.type==='snapshot'&&m.history?.some(h=>h.id===args.requestId));n++)await new Promise(r=>setTimeout(r,50));
const broadcast=messages.find(m=>m.type==='snapshot'&&m.history?.some(h=>h.id===args.requestId));assert.ok(broadcast);assert.equal(broadcast.history.find(h=>h.id===args.requestId).author,'work-editor');results.push('PASS native WebSocket receives Work change with authenticated author');
read=await call('read_script',{projectId,documentId});assert.equal(read.value.scenes[0].Blocks[0].Id,originalId);assert.equal(read.value.scenes[0].Blocks[0].Text,'Cambio de Work verificado ñ 日本語');
const duplicate=await call('edit_script_blocks',args);assert.equal(duplicate.value.guardadoDrive,true);read=await call('read_script',{projectId,documentId});assert.equal(read.value.history.filter(h=>h.id===args.requestId).length,1);results.push('PASS retry uses same operation ID without duplicate history');
const stale=await call('edit_script_blocks',{...args,requestId:randomUUID(),changes:[{...args.changes[0],fields:{Text:'Do not overwrite'}}]});assert.equal(stale.value.error,'revision_conflict_read_again');results.push('PASS stale revision cannot overwrite another change');
const comment=await call('comment_script_change',{projectId,documentId,requestId:randomUUID(),target:args.requestId,text:'Nota de revisión desde Work',kind:'note'});assert.equal(comment.value.status,'accepted');results.push('PASS notes target native change history');
const apiPath=`/v1/projects/${projectId}/documents/${documentId}`;
const boardArgs={projectId,documentId};
const board=(await call('script_review_board',boardArgs)).value;
assert.equal(board.fingerprint,read.value.fingerprint);
const firstMilestone={...boardArgs,requestId:randomUUID(),name:'Primer corte',expectedFingerprint:board.fingerprint};
assert.equal((await call('name_script_revision',firstMilestone,true)).value.error,'editor_required');
assert.equal((await call('name_script_revision',firstMilestone)).value.id,firstMilestone.requestId);
assert.equal((await call('name_script_revision',firstMilestone)).value.duplicate,true);
assert.equal((await call('name_script_revision',{...firstMilestone,name:'Otro corte'})).value.error,'review_request_reused');
const noteArgs={...boardArgs,requestId:randomUUID(),sceneId:read.value.scenes[0].Id,blockId:originalId,assignee:'Edición',text:'Revisar el ritmo',expectedFingerprint:board.fingerprint};
assert.equal((await call('add_scene_note',{...noteArgs,blockId:randomUUID()})).value.error,'review_anchor_missing');
assert.equal((await call('add_scene_note',noteArgs)).value.id,noteArgs.requestId);
const nativeBoard=async body=>{
 const response=await fetch(origin+apiPath+'/workflow/reviews',{method:'POST',headers:{Authorization:'Bearer '+'a'.repeat(64),'Content-Type':'application/json'},body:JSON.stringify(body)});
 assert.equal(response.status,200,await response.clone().text());return response.json();
};
const nativeRead=await nativeBoard({action:'list'});
assert.equal(nativeRead.notes[0].currentSceneId,noteArgs.sceneId);
const updateNote={...boardArgs,requestId:randomUUID(),noteId:noteArgs.requestId,expectedVersion:1,expectedFingerprint:board.fingerprint,status:'resolved',assignee:'Edición'};
assert.equal((await call('update_scene_note',updateNote)).value.id,noteArgs.requestId);
assert.equal((await call('update_scene_note',{...updateNote,requestId:randomUUID()})).value.error,'review_version_changed');
assert.equal((await nativeBoard({action:'list'})).notes[0].status,'resolved');
const reopened=await nativeBoard({action:'update',requestId:randomUUID(),noteId:noteArgs.requestId,expectedVersion:2,expectedFingerprint:board.fingerprint,status:'open',assignee:'Equipo'});
assert.equal(reopened.id,noteArgs.requestId);
const reassigned=(await call('script_review_board',boardArgs,true)).value.notes[0];
assert.equal(reassigned.version,3);assert.equal(reassigned.assignee,'Equipo');assert.equal(reassigned.assigneeSub,null);assert.equal(reassigned.status,'open');
assert.equal((await call('update_scene_note',{...updateNote,requestId:randomUUID(),expectedVersion:3},true)).value.error,'commenter_required');
const changeOwner={action:'update',noteId:noteArgs.requestId,expectedFingerprint:board.fingerprint,status:'open'};
await nativeBoard({...changeOwner,requestId:randomUUID(),expectedVersion:3,assigneeSub:'work-commenter'});
assert.equal((await nativeBoard({action:'list'})).notes[0].assigneeSub,'work-commenter');
await nativeBoard({...changeOwner,requestId:randomUUID(),expectedVersion:4,assigneeSub:null});
const cleared=(await nativeBoard({action:'list'})).notes[0];
assert.equal(cleared.assigneeSub,null);assert.equal(cleared.assignee,'');
results.push('PASS status preserves legacy owner, explicit sub assigns and null clears');
results.push('PASS immutable checkpoint retries, valid anchors, native visibility and optimistic scene note resolution');
await fetch(origin+'/__reset-throttle',{method:'POST'}); // New rate-limit window for the assignment scenario.
const assignment={...noteArgs,requestId:randomUUID(),assigneeSub:'work-commenter'};
assert.equal((await call('add_scene_note',assignment,true)).value.error,'commenter_required');
assert.equal((await call('add_scene_note',assignment)).value.id,assignment.requestId);
const assignmentHeaders={Authorization:'Bearer '+'9'.repeat(64)};
const inbox=await fetch(origin+'/v1/projects/'+projectId+'/assignments?mine=1',{headers:assignmentHeaders});
assert.equal(inbox.status,200);const assigned=await inbox.json();
const members=await (await fetch(origin+'/v1/projects/'+projectId+'/members',{headers:assignmentHeaders})).json();
assert.ok(members.some(m=>m.sub==='work-commenter'&&m.role==='commenter'));assert.ok(members.every(m=>!('email' in m)));
assert.deepEqual((await call('review_assignments',{projectId},false,'mcp_'+'9'.repeat(64))).value,assigned);
assert.equal(assigned.byDocument[documentId],1);assert.equal(assigned.items[0].noteId,assignment.requestId);
results.push('PASS editor assigns to commenter inbox, reader cannot assign');
const usageResponse=await fetch(origin+'/v1/projects/'+projectId+'/season/usage',{method:'POST',headers:{...assignmentHeaders,'Content-Type':'application/json'},body:JSON.stringify({season:doc.Season})});
assert.equal(usageResponse.status,200);
const usageResult=await usageResponse.json();
assert.equal(usageResult.episodes.find(e=>e.documentId===documentId).fingerprint,read.value.fingerprint);
assert.ok(!JSON.stringify(usageResult).includes('Cambio de Work'));
const searchArgs={season:doc.Season,query:'Cambio de Work'};
const searchPage=body=>fetch(origin+'/v1/projects/'+projectId+'/season/search',{method:'POST',headers:{...assignmentHeaders,'Content-Type':'application/json'},body:JSON.stringify(body)});
const searchResponse=await searchPage({...searchArgs,mode:'search'});
assert.equal(searchResponse.status,200);
const nativeSearch=await searchResponse.json(),mcpSearch=(await call('search_season',{...searchArgs,projectId})).value;
assert.equal(nativeSearch.hits[0].blockId,originalId);assert.equal(nativeSearch.hits[0].text,mcpSearch.hits[0].text);
const characterId=doc.Scenes[0].Blocks.find(b=>b.CharacterId).CharacterId;
const filtered=await (await searchPage({...searchArgs,mode:'search',characterId})).json();
assert.equal(filtered.hits.length,0);
const continuity={season:doc.Season,characterId,throughEpisode:Number(doc.Episode)};
const evidence=await (await searchPage({...continuity,mode:'continuity'})).json();
const mcpEvidence=(await call('character_continuity',{...continuity,projectId})).value;
assert.ok(evidence.hits.length);assert.deepEqual(evidence.hits.map(h=>h.blockId),mcpEvidence.hits.map(h=>h.key.slice(6)));
for(const body of [{mode:'search'},{mode:'continuity',characterId},{mode:'continuity',throughEpisode:1}]){
 const invalid=await searchPage({...body,season:doc.Season});
 assert.equal(invalid.status,400);assert.equal((await invalid.json()).error,'invalid_arguments');
}
await fetch(origin+'/__fail-download',{method:'POST',body:'true'});
try{
 const unavailable=await (await searchPage({...searchArgs,mode:'search'})).json();
 assert.deepEqual(unavailable.skipped,[{documentId,reason:'document_download_failed'}]);
}finally{await fetch(origin+'/__fail-download',{method:'POST',body:'false'});}
results.push('PASS native season search and continuity use MCP character IDs and require mode-specific arguments');
const cgs=await fetch(origin+apiPath+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}});assert.equal(cgs.status,200);const raw=await cgs.text(),saved=JSON.parse(raw);assert.equal(saved.Id,documentId);assert.equal(createHash('sha256').update(raw).digest('hex'),edit.value.hash);assert.equal(saved.Scenes[0].Blocks[0].SourceLines,null);
const word=await fetch(origin+apiPath+'/word',{headers:{Authorization:'Bearer '+'a'.repeat(64)}}),bytes=new Uint8Array(await word.arrayBuffer());assert.equal(word.status,200);const zip=unzipSync(bytes);assert.match(strFromU8(zip['word/document.xml']),/Cambio de Work verificado ñ 日本語/);results.push('PASS API downloads complete native editable and Word with updated text and matching hash');
await fetch(origin+'/__fail',{method:'POST',body:'{}'});const updated=read.value.scenes[0].Blocks[0],retryId=randomUUID();const partial=await call('edit_script_blocks',{projectId,documentId,requestId:retryId,changes:[{key:updated.key,base:updated.base,fields:{Text:'Cambio guardado tras reintento'}}]});assert.equal(partial.value.changeRegistered,true);assert.equal(partial.value.guardadoDrive,false);const pendingRead=await call('read_script',{projectId,documentId});assert.equal(pendingRead.value.guardadoDrive,false);
const pendingManifest=(await call('studio_episodes',{projectId})).value.find(d=>d.documentId===documentId);assert.equal(pendingManifest.guardadoDrive,null);assert.equal(pendingManifest.revisionDriveDisponible,true);
results.push('PASS failed Drive upload reports shared change recorded; read shows pending and manifest does not falsely confirm synchronization');
const pendingBoard=await nativeBoard({action:'list'});
assert.equal((await call('name_script_revision',{...firstMilestone,requestId:randomUUID()})).value.error,'review_base_changed');
const secondMilestone=await nativeBoard({action:'name',requestId:randomUUID(),name:'Pendiente de Drive',expectedFingerprint:pendingBoard.fingerprint});
const comparison=(await call('compare_script_revisions',{...boardArgs,from:firstMilestone.requestId,to:secondMilestone.id},true)).value;
assert.equal(comparison.total,1);assert.ok(comparison.changes[0].changes.includes('Texto'));
assert.equal((await nativeBoard({action:'list'})).fingerprint,pendingBoard.fingerprint);
results.push('PASS reader compares two immutable snapshots during a Drive outage without changing the shared script');
await fetch(origin+'/__reset-throttle',{method:'POST'}); // New rate-limit window for the restore scenario.
const restoreArgs={...boardArgs,milestoneId:firstMilestone.requestId,requestId:randomUUID(),expectedFingerprint:pendingBoard.fingerprint};
assert.equal((await call('restore_script_revision',restoreArgs,true)).value.error,'editor_required');
assert.equal((await call('restore_script_revision',{...restoreArgs,expectedFingerprint:board.fingerprint})).value.error,'review_base_changed');
assert.equal((await call('restore_script_revision',{...restoreArgs,sceneIds:[randomUUID()]})).value.error,'restore_scene_missing');
const restored=(await call('restore_script_revision',restoreArgs)).value;
assert.equal(restored.status,'accepted');assert.equal(restored.fingerprint,board.fingerprint);
assert.equal((await call('restore_script_revision',restoreArgs)).value.status,'duplicate');
assert.ok((await nativeBoard({action:'list'})).revisions.some(r=>r.id===restored.backupMilestoneId&&r.fingerprint===pendingBoard.fingerprint));
assert.ok((await call('read_script',boardArgs)).value.history.some(h=>h.id===restoreArgs.requestId&&h.author==='work-editor'));
assert.ok(messages.some(m=>m.type==='snapshot'&&m.history?.some(h=>h.id===restoreArgs.requestId)));
const back=await nativeBoard({action:'restore',milestoneId:restored.backupMilestoneId,sceneIds:[noteArgs.sceneId],expectedFingerprint:board.fingerprint,requestId:randomUUID()});
assert.equal(back.restoredScenes,1);assert.equal(back.fingerprint,pendingBoard.fingerprint);
results.push('PASS restore permissions, stale base, retry, authored history and scene recovery from automatic backup');
const retry=await call('save_script',{projectId,documentId});assert.equal(retry.value.guardadoDrive,true,JSON.stringify(retry));results.push('PASS save_script retries incomplete pair without repeating the edit');
const latestNative=await fetch(origin+apiPath+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}});const replacement=await latestNative.json();
replacement.SourceFileName='Work-approved.docx';replacement.SourceSha256='d'.repeat(64);replacement.SourceParagraphs=100;replacement.ImportWarnings=[];
replacement.Scenes.unshift({Id:randomUUID(),Heading:'INT. NUEVA ESCENA — DÍA',SourceHeading:null,Blocks:[{Id:randomUUID(),Kind:'Action',CharacterId:null,Mode:'Spoken',Parenthetical:'',Text:'Escena añadida desde la revisión de Work.',Cue:'',SpeakerCue:null,ExportStyle:'Action',SourceLines:null}]});
const beforeImport=await call('read_script',{projectId,documentId}),importId=randomUUID();
const importArgs={projectId,documentId,requestId:importId,expectedFingerprint:beforeImport.value.fingerprint,expectedHash:beforeImport.value.hash,revisionJson:JSON.stringify(replacement)};
const notAllowed=await call('import_script_revision',importArgs,true);assert.equal(notAllowed.value.error,'editor_required');
const bad=await call('import_script_revision',{...importArgs,requestId:randomUUID(),expectedFingerprint:'0'.repeat(64)});assert.equal(bad.value.error,'revision_conflict_read_again');results.push('PASS structural import rejects reader and stale full-document fingerprint');
const imported=await call('import_script_revision',importArgs);assert.equal(imported.value.guardadoDrive,true,JSON.stringify(imported));
const afterImport=await call('read_script',{projectId,documentId});assert.equal(afterImport.value.totalScenes,replacement.Scenes.length);assert.equal(afterImport.value.scenes[0].Blocks[0].Text,replacement.Scenes[0].Blocks[0].Text);assert.ok(afterImport.value.history.some(h=>h.id===importId&&h.author==='work-editor'));results.push('PASS whole Word revision adds scenes atomically with native history and Drive receipt');
const importAgain=await call('import_script_revision',importArgs);assert.equal(importAgain.value.guardadoDrive,true,JSON.stringify(importAgain));const confirmed=await fetch(origin+apiPath+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}});const importedNative=await confirmed.json();assert.equal(importedNative.SourceSha256,replacement.SourceSha256);assert.equal(importedNative.Scenes[1].Blocks[0].Id,originalId);results.push('PASS imported provenance and existing IDs persist; duplicate import is idempotent');

await fetch(origin+'/__throttle',{method:'POST'});
const limited=await call('studio_projects');assert.equal(limited.value.error,'tool_rate_limited');assert.equal(limited.value.retryAfter,60);
results.push('PASS general tool limit remains distinct from login attempts');
await fetch(origin+'/__reset-throttle',{method:'POST'});
// Regression: a patch retry must survive subsequent edits of a different field.
let current=await call('read_script',{projectId,documentId}),target=current.value.scenes[0].Blocks[0];
const stableArgs={projectId,documentId,requestId:randomUUID(),changes:[{key:target.key,base:target.base,fields:{Text:'Idempotency fixture'}}]};
assert.equal((await call('edit_script_blocks',stableArgs)).value.guardadoDrive,true);
current=await call('read_script',{projectId,documentId});target=current.value.scenes[0].Blocks[0];
assert.equal((await call('edit_script_blocks',{projectId,documentId,requestId:randomUUID(),changes:[{key:target.key,base:target.base,fields:{Parenthetical:'concurrent fixture'}}]})).value.guardadoDrive,true);
assert.equal((await call('edit_script_blocks',stableArgs)).value.changeRegistered,true);
current=await call('read_script',{projectId,documentId});assert.equal(current.value.scenes[0].Blocks[0].Parenthetical,'concurrent fixture');assert.equal(current.value.history.filter(h=>h.id===stableArgs.requestId).length,1);
assert.equal((await call('edit_script_blocks',{...stableArgs,changes:[{...stableArgs.changes[0],fields:{Text:'different payload'}}]})).value.error,'operation_id_reused');
results.push('PASS request identity survives intervening field edits and rejects payload reuse');
const secondToken=(await (await fetch(origin+'/__second-token',{method:'POST'})).json()).token;
const secondSessionRetry=await call('edit_script_blocks',stableArgs,false,secondToken);assert.equal(secondSessionRetry.value.changeRegistered,true);assert.equal(secondSessionRetry.value.guardadoDrive,true);
assert.equal((await call('read_script',{projectId,documentId},false,secondToken)).value.history.filter(h=>h.id===stableArgs.requestId).length,1);
results.push('PASS separate session processors share durable request receipts and cannot duplicate an edit');
// Regression: query durable operation status with Drive unavailable and old history.
await fetch(origin+'/__history',{method:'POST',body:JSON.stringify({projectId,documentId})});
await fetch(origin+'/__fail-download',{method:'POST',body:'true'});
const status=await call('script_request_status',{projectId,documentId,requestId:stableArgs.requestId});assert.equal(status.value.changeRegistered,true);assert.equal(status.value.guardadoDrive,null);
assert.equal((await call('script_request_status',{projectId,documentId,requestId:randomUUID()})).value.registered,false);
assert.equal((await call('script_request_status',{projectId,documentId,requestId:stableArgs.requestId},true)).value.registered,false);
await fetch(origin+'/__fail-download',{method:'POST',body:'false'});
results.push('PASS request status works without Drive beyond latest 100 history entries and is actor scoped');
const oldImportRetry=await call('import_script_revision',importArgs);assert.equal(oldImportRetry.value.guardadoDrive,true,JSON.stringify(oldImportRetry));
assert.equal((await call('read_script',{projectId,documentId})).value.scenes[0].Blocks[0].Parenthetical,'concurrent fixture');
results.push('PASS import retry beyond 100 history entries uses durable receipt without reverting newer edits');
// Regression: recover a committed immutable pair after losing its room checkpoint.
const beforeRecovery=await call('read_script',{projectId,documentId}),metricsBefore=await (await fetch(origin+'/__metrics')).json();
await fetch(origin+'/__forget-checkpoint',{method:'POST',body:JSON.stringify({projectId,documentId})});
const receiptRecovery=await call('save_script',{projectId,documentId});assert.equal(receiptRecovery.value.guardadoDrive,true,JSON.stringify(receiptRecovery));assert.equal(receiptRecovery.value.hash,beforeRecovery.value.hash);assert.equal(receiptRecovery.value.alreadySaved,true);
const metricsAfter=await (await fetch(origin+'/__metrics')).json();assert.equal(metricsAfter.uploads,metricsBefore.uploads);assert.equal(metricsAfter.downloads-metricsBefore.downloads,1);
results.push('PASS lost checkpoint recovers same hash without another revision or upload; save downloads once');
await fetch(origin+'/__reset-throttle',{method:'POST'});
// Regression: structural heading edit checks scene base, full fingerprint and manifest hash.
current=await call('read_script',{projectId,documentId});const scene=current.value.scenes[0],blocksBefore=scene.Blocks;
const headingArgs={projectId,documentId,requestId:randomUUID(),sceneId:scene.Id,base:scene.base,heading:'INT. TECHNICAL FIXTURE — NEW DATE',expectedHash:current.value.hash,expectedFingerprint:current.value.fingerprint};
assert.equal((await call('edit_scene_heading',headingArgs,true)).value.error,'editor_required');
assert.equal((await call('edit_scene_heading',{...headingArgs,expectedFingerprint:'0'.repeat(64)})).value.error,'revision_conflict_read_again');
assert.equal((await call('edit_scene_heading',{...headingArgs,expectedHash:'0'.repeat(64)})).value.error,'document_changed_read_again');
const staleSceneBase=await call('edit_scene_heading',{...headingArgs,requestId:randomUUID(),base:headingArgs.base+10});assert.equal(staleSceneBase.value.error,'revision_conflict_read_again');
const headingEdit=await call('edit_scene_heading',headingArgs);assert.equal(headingEdit.value.guardadoDrive,true,JSON.stringify(headingEdit));
assert.equal((await call('edit_scene_heading',headingArgs)).value.hash,headingEdit.value.hash);
const afterHeading=await call('read_script',{projectId,documentId});assert.equal(afterHeading.value.scenes[0].Id,scene.Id);assert.deepEqual(afterHeading.value.scenes[0].Blocks,blocksBefore);assert.equal(afterHeading.value.scenes[0].SourceHeading,null);
assert.equal(afterHeading.value.history.filter(h=>h.id===headingArgs.requestId).length,1);
const headingWord=await fetch(origin+apiPath+'/word',{headers:{Authorization:'Bearer '+'a'.repeat(64)}});assert.match(strFromU8(unzipSync(new Uint8Array(await headingWord.arrayBuffer()))['word/document.xml']),/NEW DATE/);
results.push('PASS scene heading changes preserve all block IDs/text, check concurrency, export Word and replay once');
await fetch(origin+'/__reset-throttle',{method:'POST'});
socket.terminate();// Creation is exercised on isolated fixture episodes, never production.
const fresh=structuredClone(doc);delete fresh.Id;fresh.Episode='91';fresh.Identity.Episode='91';fresh.Title='Creación técnica';fresh.Scenes.forEach(s=>{delete s.Id;s.Blocks.forEach(b=>delete b.Id);});
const createArgs={projectId,requestId:randomUUID(),scriptJson:JSON.stringify(fresh)};
assert.equal((await call('create_script',createArgs,true)).value.error,'editor_required');
const created=await call('create_script',createArgs);assert.ok(!created.error,JSON.stringify(created));assert.equal(created.value.guardadoDrive,true);assert.ok(created.value.editable&&created.value.word&&created.value.fingerprint);const createdId=created.value.documentId;
const createdRead=await call('read_script',{projectId,documentId:createdId});assert.equal(createdRead.value.totalScenes,fresh.Scenes.length);assert.ok(createdRead.value.history.some(h=>h.id===createArgs.requestId&&h.author==='work-editor'&&h.text.includes('creación de guion')));assert.ok((await call('studio_episodes',{projectId})).value.some(d=>d.documentId===createdId));results.push('PASS create_script preserves document/catalog/history and publishes both files');
const createdAgain=await call('create_script',createArgs);assert.equal(createdAgain.value.documentId,createdId);assert.equal(createdAgain.value.hash,created.value.hash);assert.equal((await call('read_script',{projectId,documentId:createdId})).value.history.filter(h=>h.id===createArgs.requestId).length,1);results.push('PASS creation retry retains generated IDs and creates no duplicate history');
assert.equal((await call('create_script',{...createArgs,requestId:randomUUID()})).value.error,'script_identity_exists');assert.equal((await call('create_script',{...createArgs,scriptJson:JSON.stringify({...fresh,Title:'Otro contenido'})})).value.error,'operation_id_reused');results.push('PASS duplicate chapter and reused request with different content are rejected');
const offline=structuredClone(fresh);offline.Episode='92';offline.Identity.Episode='92';offline.Title='Creación con Drive pendiente';
await fetch(origin+'/__fail',{method:'POST',body:'2'});
const pendingArgs={projectId,requestId:randomUUID(),scriptJson:JSON.stringify(offline)},pendingCreated=await call('create_script',pendingArgs);assert.ok(!pendingCreated.error,JSON.stringify(pendingCreated));assert.equal(pendingCreated.value.guardadoDrive,false);assert.equal(pendingCreated.value.changeRegistered,true);const pendingId=pendingCreated.value.documentId;
assert.equal((await call('read_script',{projectId,documentId:pendingId})).value.title,offline.Title);assert.ok((await call('studio_episodes',{projectId})).value.some(d=>d.documentId===pendingId&&!d.guardadoDrive));
const pendingSocket=new WebSocket(origin.replace('http','ws')+`/v1/projects/${projectId}/documents/${pendingId}/live`,{headers:{Authorization:'Bearer '+'a'.repeat(64)}});
const pendingSnapshot=await new Promise((resolve,reject)=>{const timeout=setTimeout(()=>reject(new Error('pending native connection timeout')),5000);pendingSocket.once('error',e=>{clearTimeout(timeout);reject(e);});pendingSocket.on('message',b=>{const msg=JSON.parse(b);if(msg.type==='snapshot'){clearTimeout(timeout);resolve(msg);}});});
assert.equal(JSON.parse(pendingSnapshot.values.metadata.value).Title,offline.Title);pendingSocket.close();results.push('PASS registered pending chapter opens native collaboration before Drive recovery');
const recoveredCreate=await call('save_script',{projectId,documentId:pendingId});assert.equal(recoveredCreate.value.guardadoDrive,true,JSON.stringify(recoveredCreate));assert.equal((await call('create_script',pendingArgs)).value.documentId,pendingId);results.push('PASS failed initial Drive publication remains readable and save_script finishes same chapter');
const race=structuredClone(fresh);race.Episode='93';race.Identity.Episode='93';const competing=await Promise.all([call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(race)}),call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(race)})]);assert.equal(competing.filter(r=>r.value.changeRegistered).length,1);assert.equal(competing.filter(r=>r.value.error==='script_identity_exists').length,1);results.push('PASS competing creations reserve one episode atomically');

await fetch(origin+'/__reset-throttle',{method:'POST'});
const provenanceOnly=await (await fetch(origin+apiPath+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}})).json();
provenanceOnly.SourceSha256='e'.repeat(64);provenanceOnly.SourceFileName='approved-provenance-fixture.docx';
const provenanceBase=await call('read_script',{projectId,documentId});
const provenanceSaved=await call('import_script_revision',{projectId,documentId,requestId:randomUUID(),expectedHash:provenanceBase.value.hash,expectedFingerprint:provenanceBase.value.fingerprint,revisionJson:JSON.stringify(provenanceOnly)});
assert.equal(provenanceSaved.value.guardadoDrive,true,JSON.stringify(provenanceSaved));assert.notEqual(provenanceSaved.value.hash,provenanceBase.value.hash);
const provenanceRead=await (await fetch(origin+apiPath+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}})).json();assert.equal(provenanceRead.SourceSha256,'e'.repeat(64));assert.equal(provenanceRead.SourceFileName,provenanceOnly.SourceFileName);
results.push('PASS receipt recovery does not skip publication of new import provenance with unchanged scene content');
const large=structuredClone(fresh);large.Episode='94';large.Identity.Episode='94';large.Title='Prueba técnica de 40 escenas';
const template=doc.Scenes[0].Blocks[0];
large.Scenes=Array.from({length:40},()=>({Id:randomUUID(),Heading:'INT. PRUEBA TÉCNICA — DÍA',SourceHeading:null,Blocks:Array.from({length:54},()=>({...template,Id:randomUUID(),Text:'Datos ficticios de prueba técnica. '.repeat(3),SourceLines:null}))}));
const largeCreated=await call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(large)});assert.equal(largeCreated.value.guardadoDrive,true,JSON.stringify(largeCreated));
for(const startScene of [0,5,20,39]){const page=await call('read_script',{projectId,documentId:largeCreated.value.documentId,startScene,sceneCount:1});assert.equal(page.value.totalScenes,40);assert.equal(page.value.scenes.length,1);assert.equal(page.value.scenes[0].Blocks.length,54);assert.equal(page.value.guardadoDrive,true);}
const largeScope={projectId,documentId:largeCreated.value.documentId};
const largeBoard=(await call('script_review_board',largeScope)).value;
const largeName={...largeScope,expectedFingerprint:largeBoard.fingerprint,expectedWorkflowVersion:largeBoard.workflowVersion??undefined};
const largeA=await call('name_script_revision',{...largeName,name:'Hito grande A',requestId:randomUUID()});
const largeB=await call('name_script_revision',{...largeName,name:'Hito grande B',requestId:randomUUID()});
assert.ok(largeA.value.id&&largeB.value.id,JSON.stringify([largeA,largeB]));
assert.equal((await call('compare_script_revisions',{...largeScope,from:largeA.value.id,to:largeB.value.id})).value.total,0);
assert.equal((await call('compare_script_revisions',{...largeScope,from:firstMilestone.requestId,to:largeB.value.id})).value.error,'milestone_missing');
const impactArgs={...largeScope,from:largeA.value.id,to:largeB.value.id};
const impactHttp=(args,token='a'.repeat(64))=>fetch(origin+'/v1/projects/'+args.projectId+'/documents/'+args.documentId+'/workflow/reviews',{
 method:'POST',headers:{Authorization:'Bearer '+token,'Content-Type':'application/json'},
 body:JSON.stringify({action:'impact',from:args.from,to:args.to,cursor:args.cursor})});
assert.equal((await impactHttp({...impactArgs,from:firstMilestone.requestId})).status,404);
assert.equal((await impactHttp({...impactArgs,to:randomUUID()})).status,404);
assert.deepEqual((await (await impactHttp(impactArgs)).json()).changes,[]);
results.push('PASS multi-part snapshots round trip 2160 blocks and reject a milestone from another room');
const repeatedSave=await call('save_script',{projectId,documentId:largeCreated.value.documentId});assert.equal(repeatedSave.value.hash,largeCreated.value.hash);assert.equal(repeatedSave.value.alreadySaved,true);
results.push('PASS 40 scenes / 2160 synthetic blocks create, paginated reads and repeated save retain verified hash');
await structuralChecks({call,origin,catalog,projectId,fresh,results,secondToken});
await fetch(origin+'/__reset-throttle',{method:'POST'});
const bytePage=(await call('read_script_page',{...largeScope,sceneCount:5},true)).value;
assert.ok(bytePage.records.length&&bytePage.nextCursor);
assert.ok(Buffer.byteLength(JSON.stringify(JSON.stringify(bytePage)))<=10000);
const trial=structuredClone(fresh);
trial.Episode=trial.Identity.Episode='195';
const speech=doc.Scenes[0].Blocks.find(b=>b.CharacterId&&b.Kind==='Dialogue');
trial.Scenes=Array.from({length:41},()=>({Id:randomUUID(),Heading:'INT. ENSAYO',Blocks:[{...speech,Id:randomUUID(),Mode:'Spoken',Text:'Uno',SourceLines:null}]}));
const trialScope={projectId,documentId:(await call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(trial)})).value.documentId};
const snapshot=async()=> (await call('read_script',{...trialScope,sceneCount:1})).value;
const mark=async name=>{
 const state=(await call('script_review_board',trialScope)).value;
 return (await call('name_script_revision',{...trialScope,name,requestId:randomUUID(),expectedFingerprint:state.fingerprint,expectedWorkflowVersion:state.workflowVersion??undefined})).value.id;
};
const fromTrial=await mark('Inicio');
const longLine='Ensayo 😀 '.repeat(1800);
const changes=trial.Scenes.map((s,i)=>({key:'block:'+s.Blocks[0].Id,base:1,fields:{Text:i?'Dos':longLine}}));
const resetReportThrottle=async()=>assert.equal((await fetch(origin+'/__reset-throttle',{method:'POST'})).status,200);
await resetReportThrottle();
for(let startScene=0;startScene<41;startScene+=5){
 const part=(await call('read_script',{...trialScope,startScene,sceneCount:5})).value;
 assert.ok(Array.isArray(part.scenes),JSON.stringify(part.error));
 part.scenes.forEach((scene,i)=>Object.assign(changes[startScene+i],{key:scene.Blocks[0].key,base:scene.Blocks[0].base}));
}
assert.equal((await call('edit_script_blocks',{...trialScope,requestId:randomUUID(),changes})).value.guardadoDrive,true);
const pair={...trialScope,from:fromTrial,to:await mark('Final')};
const uploads=async()=> (await (await fetch(origin+'/__metrics')).json()).uploads;
const beforeReports=await uploads();
await resetReportThrottle();
const priorImpact=await snapshot();
let impactCalls=0;
async function impactMcp(args){
 if(impactCalls>0&&impactCalls%20===0)await resetReportThrottle();
 impactCalls++;
 return (await call('production_change_report',args,true)).value;
}
const summary=await impactMcp({...pair,summary:true});
assert.equal(summary.total,41);
assert.equal(summary.characters[0].count,41);
assert.equal(summary.scenes.length+summary.omittedScenes,41);
assert.equal((await impactMcp({...pair,summary:true,cursor:'x'})).error,'invalid_arguments');
async function collectImpact(mcp,filter={}){
 const rows=[],seen=new Set();
 let cursor,firstNext,sources,fragment='';
 do{
  const request={...pair,...filter,cursor};
  const page=mcp?await impactMcp(request):await (await impactHttp(request)).json();
  assert.equal(page.error,undefined,JSON.stringify(page.error));
  assert.equal(page.from,pair.from);assert.equal(page.to,pair.to);
  sources??=page.sources;
  assert.deepEqual(page.sources,sources);
  const raw=JSON.stringify(page);
  assert.ok(mcp?Buffer.byteLength(JSON.stringify(raw))<=9900:Buffer.byteLength(raw)<=500000);
  for(const row of page.changes){
   if('fragment' in row){
    fragment+=row.fragment;
    if(row.last){rows.push(JSON.parse(fragment));fragment='';}
   }else{
    assert.equal(fragment,'');
    rows.push(row);
   }
  }
  cursor=page.next;
  if(cursor!=null){
   assert.ok(!seen.has(cursor));seen.add(cursor);
   firstNext??=cursor;
  }
 }while(cursor!=null);
 assert.equal(fragment,'');
 return {rows,sources,firstNext};
}
const nativeImpact=await collectImpact(false);
const {rows:impactRows,firstNext,sources:impactSources}=await collectImpact(true);
assert.ok(firstNext);assert.equal(impactRows.length,41);
assert.equal(nativeImpact.rows.length,41);assert.equal(nativeImpact.firstNext,undefined);
assert.deepEqual(impactSources,nativeImpact.sources);
assert.equal(impactRows[0].after.block.Text,longLine);
const relevant=['Kind','CharacterId','Mode','Text','Parenthetical','Cue','SpeakerCue'];
for(const [i,row] of impactRows.entries()){
 const native=nativeImpact.rows[i];
 for(const key of ['blockId','facts','characters','suggestion'])assert.deepEqual(row[key],native[key]);
 assert.equal(row.suggestion,'Regrabación sin confirmar');assert.ok(!('evidence' in row));
 for(const side of ['before','after']){
  for(const block of [native[side].block,row[side].block])assert.ok(Object.keys(block).every(k=>relevant.includes(k)));
  for(const key of ['index','number','sceneIndex'])assert.equal(row[side][key],native[side][key]);
 }
 assert.equal(native.before.block.Text,'Uno');assert.equal(native.before.block.CharacterId,speech.CharacterId);
 assert.deepEqual(row.before.block,{Text:'Uno'});
 assert.deepEqual(row.after.block,native.after.block);
 assert.equal(row.after.block.Text,i?'Dos':longLine);
}
const actorFilter={characterId:speech.CharacterId};
assert.deepEqual((await collectImpact(true,actorFilter)).rows,impactRows);
assert.deepEqual((await collectImpact(true,{characterId:'absent-fixture'})).rows,[]);
assert.equal((await impactMcp({...pair,...actorFilter,cursor:firstNext})).error,'invalid_cursor');
assert.equal((await impactMcp({...pair,from:pair.to,to:pair.from,cursor:firstNext})).error,'invalid_cursor');
assert.equal((await impactMcp({...pair,cursor:'bad'})).error,'invalid_cursor');
assert.equal((await impactHttp({...pair,cursor:'bad'})).status,400);
const afterImpact=await snapshot();
for(const key of ['history','fingerprint','hash','workflow'])assert.deepEqual(afterImpact[key],priorImpact[key]);
await fetch(origin+'/__reset-throttle',{method:'POST'});
const usageDocs=[1,2,3,4].map(n=>{
 const d=structuredClone(doc);
 d.Id=randomUUID();d.Season=d.Identity.Season=73;d.Episode=d.Identity.Episode=String(n);
 d.Scenes=[{...d.Scenes[0],Blocks:n===4?[]:[{...template,Kind:'Dialogue',Mode:'Spoken',CharacterId:characterId,Text:'Uno',SourceLines:null}]}];
 return d;
});
assert.equal((await fetch(origin+'/__usage-seed',{method:'POST',body:JSON.stringify({docs:usageDocs})})).status,200);
const usageRequest=cursor=>fetch(origin+'/v1/projects/'+projectId+'/season/usage',{method:'POST',
 headers:{...assignmentHeaders,'Content-Type':'application/json'},body:JSON.stringify({season:73,cursor})});
const commenter='mcp_'+'9'.repeat(64);
const usageMcp=async cursor=>(await call('character_usage_report',{projectId,season:73,cursor},false,commenter)).value;
const batch=await (await usageRequest()).json();
assert.deepEqual(batch.episodes.map(e=>[e.documentOffset,e.rows[0].words]),[[0,1],[2,3]]);
assert.deepEqual(batch.skipped,[{documentId:usageDocs[1].Id,reason:'document_missing'}]);
assert.deepEqual(batch.next,{documentOffset:3,matchOffset:0});
assert.deepEqual(await (await usageRequest()).json(),batch);
const tailUsage=await (await usageRequest(batch.next)).json();
assert.deepEqual(await usageMcp(),batch);assert.deepEqual(await usageMcp(batch.next),tailUsage);
assert.equal([...batch.episodes,...tailUsage.episodes].flatMap(e=>e.rows).filter(r=>r.characterId===characterId).reduce((sum,r)=>sum+r.words,0),4);
assert.equal((await usageMcp({documentOffset:-1,matchOffset:0})).error,'invalid_filter');
assert.equal(tailUsage.next,null);assert.deepEqual(tailUsage.episodes.map(e=>e.rows),[[]]);
await fetch(origin+'/__fail-download',{method:'POST',body:'true'});
try{
 const empty=await (await usageRequest()).json();
 assert.deepEqual(await usageMcp(),empty);
 assert.equal(empty.skipped.length,3);assert.deepEqual(empty.next,batch.next);
}finally{await fetch(origin+'/__fail-download',{method:'POST',body:'false'});}
assert.equal(await uploads(),beforeReports);
await fetch(origin+'/__workflow-revoke',{method:'POST',body:JSON.stringify({projectId,sub:'work-commenter'})});
assert.equal((await usageRequest(batch.next)).status,403);
assert.equal((await impactHttp(pair,'9'.repeat(64))).status,403);
assert.equal((await usageMcp(batch.next)).status,403);
assert.equal((await call('production_change_report',{...pair,cursor:firstNext},false,commenter)).value.status,403);
results.push('PASS bounded MCP page, season usage, missing Word, live room and revoked access');
{
 await resetReportThrottle();
 const fixture=name=>readFileSync(new URL('./fixtures/markdown/'+name,import.meta.url),'utf8');
 for(const {archived,...profile} of JSON.parse(fixture('ensayo-personajes.json'))){
  const put=await call('put_project_character',{projectId,expectedRevision:0,profile});
  assert.equal(put.value.profile?.Id,profile.Id,JSON.stringify(put));
 }
 const scope={projectId,documentId:createdId},run=async(name,fields={},reader=false)=>(await call(name,{...scope,...fields},reader)).value;
 const outline=()=>run('script_outline',{includeMetadata:true}),before=await outline(),read=await run('read_script',{includeMetadata:true});
 assert.equal(before.metadata.identity.ProjectId,projectId);assert.equal(before.metadata.authors,fresh.Authors);
 assert.deepEqual(before.metadata,read.metadata);assert.equal(before.hash,read.hash);assert.equal(before.fingerprint,read.fingerprint);
 assert.ok(!('metadata' in await run('read_script'))&&!('hash' in await run('script_outline')));
 const base=o=>({expectedHash:o.hash,expectedFingerprint:o.fingerprint,...(o.workflowVersion?{expectedWorkflowVersion:o.workflowVersion}:{})});
 const args={...base(before),markdown:fixture('ensayo-maestro.md'),requestId:randomUUID()},speakerMap={ECO:'ensayo-luz'};
 const md=extra=>run('import_script_markdown',{...args,...extra});
 assert.equal((await run('import_script_markdown',args,true)).error,'editor_required');
 assert.equal((await md({expectedHash:'0'.repeat(64)})).error,'document_changed_read_again');
 const registered=async()=> (await run('script_request_status',{requestId:args.requestId})).changeRegistered;
 assert.equal(await registered(),false);
 assert.equal((await md({speakerMap,expectedFingerprint:'0'.repeat(64)})).error,'revision_conflict_read_again');
 const ambiguous=await md({});assert.equal(ambiguous.error,'ambiguous_speakers',JSON.stringify(ambiguous));
 assert.equal(ambiguous.status,409);assert.equal(ambiguous.details[0].candidates.length,2);assert.equal(ambiguous.nextAction,'retry_with_speakerMap');
 assert.equal((await md({dryRun:true})).speakers.ambiguous[0].cue,'ECO');
 assert.ok((await md({speakerMap,dryRun:true})).wouldChange>0);
 assert.equal(await registered(),false);assert.equal((await outline()).hash,before.hash);
 assert.deepEqual((await run('read_script')).history,read.history);
 results.push('PASS Markdown metadata, reader, hash, fingerprint, ambiguity and dryRun without registration');
 const saved=await md({speakerMap});assert.equal(saved.guardadoDrive,true,JSON.stringify(saved));
 assert.ok(saved.word&&saved.editable);assert.equal(saved.blocks,15);assert.ok(Buffer.byteLength(JSON.stringify(saved))<2048);
 const retry=await md({speakerMap});assert.equal(retry.duplicate,true);assert.equal(retry.hash,saved.hash);
 assert.equal((await md({markdown:args.markdown+'!'})).error,'operation_id_reused');
 const history=await run('get_script_history',{changeId:args.requestId});
 assert.match(history.jsonFragment,/Importación Markdown · MCP/);
 const live=await run('read_script');assert.equal(live.history.filter(h=>h.id===args.requestId).length,1);
 assert.equal(live.scenes[1].Blocks[1].CharacterId,'ensayo-luz');
 results.push('PASS Markdown speakerMap, compact Drive pair, history source and idempotent replay');
 await resetReportThrottle();
 const operations=[{op:'editBlock',blockId:live.scenes[0].Blocks[0].Id,fields:{Text:'Ensayo de resumen.'}}];
 const preview=()=>run('preview_script_patch',{...base(saved),operations,format:'summary'});
 const summary=await preview(),other=await preview();
 assert.ok(summary.reviewReceipt,JSON.stringify(summary));assert.equal(summary.affectedScenes[0].sceneId,live.scenes[0].Id);
 const apply=reviewReceipt=>run('apply_script_patch',{requestId:randomUUID(),previewId:summary.previewId,reviewReceipt});
 for(const invalid of [randomUUID(),other.reviewReceipt,undefined])assert.equal((await apply(invalid)).error,'preview_review_receipt_required');
 for(const extra of [{offset:0},{cursor:'bad'}])assert.equal((await run('preview_script_patch',{previewId:summary.previewId,format:'summary',...extra})).error,'invalid_pagination');
 assert.equal((await run('preview_script_patch',{previewId:summary.previewId,format:'summary'})).reviewReceipt,summary.reviewReceipt);
 const applied=await apply(summary.reviewReceipt);assert.equal(applied.guardadoDrive,true,JSON.stringify(applied));
 let cursor,audit;
 do{audit=await run('preview_script_patch',{...summary.audit,cursor});cursor=audit.nextCursor;}while(cursor);
 assert.equal(audit.reviewReceipt,summary.reviewReceipt);
 results.push('PASS summary binds receipt to the preview, applies and supports subsequent entries audit');
 const pending={...base(await outline()),speakerMap,requestId:randomUUID(),markdown:args.markdown.replace('brújula','moneda')};
 await fetch(origin+'/__fail',{method:'POST',body:'{}'});
 const failed=await md(pending);assert.equal(failed.changeRegistered,true,JSON.stringify(failed));
 assert.equal(failed.guardadoDrive,false);assert.equal(failed.nextAction,'save_script');
 assert.equal((await md({markdown:pending.markdown})).error,'operation_id_reused');
 assert.equal((await run('read_script')).guardadoDrive,false);
 assert.equal((await run('save_script',{expectedWorkflowVersion:pending.expectedWorkflowVersion})).guardadoDrive,true);
 assert.equal((await run('read_script')).history.filter(h=>h.id===pending.requestId).length,1);
 const revisionJson=JSON.stringify({SourceFileName:'ensayo.docx',SourceSha256:'b'.repeat(64),Scenes:[{Heading:'INT. PRUEBA',Blocks:[{Kind:'Action',Text:'Prueba mínima.'}]}]});
 assert.ok((await run('preview_script_revision',{revisionJson})).total>0);
 const minimal={...base(await outline()),requestId:randomUUID(),revisionJson};
 const imported=await run('import_script_revision',minimal);assert.equal(imported.guardadoDrive,true,JSON.stringify(imported));
 assert.equal((await run('import_script_revision',minimal)).hash,imported.hash);
 // Metadata-only Word receipts cannot be reused as Markdown receipts with the same source hash.
 const text='INT. PRUEBA\n\nPrueba mínima.',sha=createHash('sha256').update(text).digest('hex');
 const wordOnly={...base(await outline()),requestId:randomUUID(),revisionJson:JSON.stringify({
  SourceFileName:'metadata.docx',SourceSha256:sha,Scenes:(await run('read_script')).scenes.map(s=>({Id:s.Id,Heading:s.Heading,
   Blocks:s.Blocks.map(b=>({Id:b.Id,Kind:b.Kind,Text:b.Text}))}))})};
 const wordResult=await run('import_script_revision',wordOnly);assert.equal(wordResult.guardadoDrive,true,JSON.stringify(wordResult));
 assert.equal((await md({requestId:wordOnly.requestId,markdown:text})).error,'operation_id_reused');
 const noOp={...base(await outline()),requestId:randomUUID(),markdown:text};
 assert.equal((await md(noOp)).guardadoDrive,true);assert.equal((await md(noOp)).duplicate,true);
 const unchanged={...noOp,...base(await outline()),requestId:randomUUID()};
 assert.equal((await md(unchanged)).guardadoDrive,true);assert.equal((await md(unchanged)).duplicate,true);
 const longText=Array.from({length:25},(_,i)=>['INT. SALA '+i,...Array.from({length:i<21?37:36},(_,j)=>'La ficha '+j+' cae en la bandeja del ensayo '+i+'.')].join('\n\n')).join('\n\n');
 const longArgs={...base(await outline()),requestId:randomUUID(),markdown:longText};
 const large=await md(longArgs);assert.equal(large.guardadoDrive,true,JSON.stringify(large));
 assert.equal(large.scenes,25);assert.equal(large.blocks,921);
 const compact=Buffer.byteLength(JSON.stringify(large));assert.ok(compact<2048);
 const repeated=await md({...base(large),markdown:longText,dryRun:true,requestId:randomUUID()});
 assert.equal(repeated.wouldChange,0,JSON.stringify(repeated));assert.equal(repeated.ids.blocksKept,921);
 results.push('PASS Markdown synthetic 25 scenes, 921 blocks, 0 differences, '+compact+' response bytes');
 await resetReportThrottle();
 const request=(a,reader=false)=>run('import_script_markdown',a,reader);
 const confirm=previewId=>({previewId,requestId:randomUUID()});
 const simulate=async fields=>request({...args,...base(await outline()),requestId:randomUUID(),dryRun:true,reusePreview:true,...fields});
 // Rebuild the exact technical document in the isolated local database, never on the hosted service.
 assert.ok(['localhost','127.0.0.1'].includes(new URL(origin).hostname));
 const episode={Id:'236a0067-f3ca-4944-8d0b-800da1bcab23',SchemaVersion:5,Title:'MCP 1.19 · El laboratorio de cobre · NO CANON',
  Authors:'Codex · Pruebas técnicas',Season:1,Episode:'MCP119',Identity:{ProjectId:projectId,Category:'Unnumbered',Season:1,Episode:'MCP119'},
  Scenes:[{Heading:'INT. LABORATORIO 1 - DÍA',Blocks:[{Kind:'Action',Text:'Inicio del ensayo.'}]}]};
 const technical=await call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(episode)});
 assert.equal(technical.value.documentId,episode.Id,JSON.stringify(technical));
 scope.documentId=episode.Id;
 const attempt={...args,...base(await outline()),requestId:randomUUID(),dryRun:true,reusePreview:true};
 const amb=await request(attempt);
 assert.equal((await request(attempt)).previewId,amb.previewId);
 assert.equal((await request({...attempt,markdown:attempt.markdown+'!'})).error,'operation_id_reused');
 assert.equal(amb.readyToImport,false,JSON.stringify(amb));
 assert.equal((await request(confirm(amb.previewId))).error,'ambiguous_speakers');
 const correction={...confirm(amb.previewId),dryRun:true,speakerMap};
 const fixed=await request(correction);
 assert.equal((await request(correction)).previewId,fixed.previewId);
 results.push('PASS retry after lost preview or speakerMap correction returns same preview');
 assert.equal(fixed.readyToImport,true,JSON.stringify(fixed));assert.notEqual(fixed.previewId,amb.previewId);
 assert.equal((await request(confirm(amb.previewId))).error,'preview_missing_or_expired');
 assert.equal((await request(confirm(fixed.previewId),true)).error,'editor_required');
 for(const bad of [{markdown:'bad'},{expectedHash:large.hash},{speakerMap},{dryRun:true},{reusePreview:true}])
  assert.equal((await request({...confirm(fixed.previewId),...bad})).error,'invalid_arguments');
 assert.equal((await request({...args,reusePreview:true})).error,'invalid_arguments');
 const stale=await simulate({speakerMap});
 const race=await Promise.all([request(confirm(fixed.previewId)),request(confirm(fixed.previewId))]);
 assert.equal(race.filter(r=>r.changeRegistered&&r.guardadoDrive).length,1,JSON.stringify(race));
 assert.ok(race.some(r=>r.error));assert.equal((await request(confirm(stale.previewId))).error,'document_changed_read_again');
 results.push('PASS reusable Markdown ambiguities, replacement, invalid inputs, reader, race and stale hash');
 await resetReportThrottle(); // Separate the catalog/Drive scenario from the concurrency window.
 const catalogPreview=await simulate({speakerMap});
 const renamed=await call('put_project_character',{projectId,expectedRevision:1,profile:{Id:'ensayo-luz',Name:'Luz del ensayo'}});
 assert.ok(renamed.value.profile,JSON.stringify(renamed));
 assert.equal((await request(confirm(catalogPreview.previewId))).error,'preview_catalog_changed');
 const offlinePreview=await simulate({speakerMap,markdown:args.markdown.replace('brújula','lámpara')});
 const offlineRequest=confirm(offlinePreview.previewId);
 await fetch(origin+'/__fail',{method:'POST',body:'{}'});
 const partial=await request(offlineRequest);assert.equal(partial.changeRegistered,true,JSON.stringify(partial));assert.equal(partial.guardadoDrive,false);
 const again=await request(offlineRequest);assert.equal(again.duplicate,true);assert.equal(again.nextAction,'save_script');
 assert.equal((await run('save_script',base(await outline()).expectedWorkflowVersion?{expectedWorkflowVersion:offlinePreview.workflowVersion}:{})).guardadoDrive,true);
 assert.equal((await run('read_script')).history.filter(h=>h.id===offlineRequest.requestId).length,1);
 results.push('PASS reusable Markdown catalog change, Drive recovery and durable replay');
 await resetReportThrottle();
 const master=Array.from({length:25},(_,i)=>['INT. LABORATORIO '+(i+1)+' - DÍA',...Array.from({length:i<21?37:36},(_,j)=>j===1?'EN PANTALLA (TELÉFONO)\nSensor '+(i+1)+' listo.\nREGRESO A LA ESCENA':j===2?'TÉCNICA DE ENSAYO (V.O.)\n(en voz baja)\nComienza la prueba '+(i+1)+'.':'El indicador '+(j+1)+' del módulo '+(i+1)+' se ilumina.')].join('\n\n')).join('\n\n');
 assert.equal(createHash('sha256').update(master).digest('hex'),'cbc88e0c51ca2bcd8ae4bd1079ca28af957ad90760c55bd7b8bcb221579130f5');
 const masterArgs={markdown:master,sourceFileName:'laboratorio.md',speakerMap:{'TÉCNICA DE ENSAYO':'incidental'}};
 const initialIndex=await outline(),initialConfirmation={...scope,requestId:randomUUID(),previewId:null};
 const initialArgs={...scope,...base(initialIndex),...masterArgs,dryRun:true,reusePreview:true,requestId:randomUUID()};
 const firstPreview=await request(initialArgs);assert.equal(firstPreview.readyToImport,true,JSON.stringify(firstPreview));
 initialConfirmation.previewId=firstPreview.previewId;
 const first=await request(initialConfirmation);assert.equal(first.guardadoDrive,true,JSON.stringify(first));
 // All new IDs must come from the simulation, including on a different confirmation requestId.
 function expectedId(i,j){
  const h=createHash('sha256').update([initialArgs.requestId,scope.documentId,i,j].join(':')).digest('hex');
  return h.slice(0,8)+'-'+h.slice(8,12)+'-4'+h.slice(13,16)+'-'+(8|(parseInt(h[16],16)&3)).toString(16)+h.slice(17,20)+'-'+h.slice(20,32);
 }
 for(let startScene=0;startScene<25;startScene+=5){
  const page=await run('read_script',{startScene,sceneCount:5});
  assert.equal(page.scenes.length,5);
  page.scenes.forEach((scene,k)=>{
   assert.equal(scene.Id,expectedId(startScene+k,-1));
   scene.Blocks.forEach((b,j)=>assert.equal(b.Id,expectedId(startScene+k,j)));
  });
 }
 results.push('PASS all 946 new element IDs derive from the original simulation');
 const indexArgs={...scope,includeMetadata:true,startScene:0},index=await run('script_outline',indexArgs);
 const dryArgs={...scope,...base(index),...masterArgs,dryRun:true,reusePreview:true,requestId:randomUUID()};
 const reusable=await request(dryArgs);assert.equal(reusable.ids.blocksKept,921);assert.equal(reusable.wouldChange,0);
 assert.equal((await outline()).hash,index.hash);
 assert.equal((await run('script_request_status',{requestId:dryArgs.requestId})).changeRegistered,false);
 const confirmation={...scope,...confirm(reusable.previewId)};
 const receipt=await request(confirmation);assert.equal(receipt.guardadoDrive,true,JSON.stringify(receipt));
 assert.equal(receipt.blocks,921);assert.equal(receipt.scenes,25);
 await fetch(origin+'/__history',{method:'POST',body:JSON.stringify(scope)});
 const replayAfterNotes=await request(confirmation);
 assert.equal(replayAfterNotes.duplicate,true);assert.equal(replayAfterNotes.guardadoDrive,true);
 results.push('PASS confirmed Markdown receipt after 110 subsequent notes');
 assert.equal((await request(confirm(reusable.previewId))).error,'preview_already_applied');
 const finalIndex=await outline();assert.equal(index.fingerprint,finalIndex.fingerprint);
 for(const v of [receipt,reusable])assert.ok(Buffer.byteLength(JSON.stringify(v))<2048);
 assert.equal(index.metadata.title,episode.Title);assert.equal(index.metadata.authors,episode.Authors);
 writeFileSync(join(dirname(process.argv[2]??'mcp-results.txt'),'markdown-first.json'),JSON.stringify({indexArgs:{...scope,includeMetadata:true},index:initialIndex,dryArgs:initialArgs,reusable:firstPreview,confirmation:initialConfirmation,receipt:first}));
 writeFileSync(join(dirname(process.argv[2]??'mcp-results.txt'),'markdown-measure.json'),JSON.stringify({indexArgs,index,dryArgs,reusable,confirmation,receipt}));
 results.push('PASS El laboratorio de cobre 25 scenes 921 blocks single Markdown transmission, replay and stable IDs');
 results.push('PASS Markdown Drive recovery and minimal JSON preview, import and replay');
}
const initialize=await fetch(origin+'/mcp',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({jsonrpc:'2.0',id:2,method:'initialize'})});
assert.equal(initialize.status,200);
const {serverInfo}= (await initialize.json()).result;
const reportPath=process.argv[2]??'mcp-results.txt';
writeFileSync(join(dirname(reportPath),'mcp-discovery.json'),JSON.stringify({version:serverInfo.version,tools:catalog},null,2)+'\n');
writeFileSync(reportPath,results.join('\n')+'\nRESULT '+results.length+' checks passed (local workerd, mocked Google/Drive)\n');console.log(results.join('\n'));
} finally { socket.close(); }
