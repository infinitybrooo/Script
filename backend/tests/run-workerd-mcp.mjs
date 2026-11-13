// Isolated loopback workerd + mocked Google/Drive. Does not use real accounts or files.
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {randomUUID,createHash} from 'node:crypto';
import WebSocket from 'ws';
import {unzipSync,strFromU8} from 'fflate';
const origin=process.env.INFINITY_TEST_ORIGIN??'http://127.0.0.1:8796',doc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
const projectId=doc.Identity.ProjectId,documentId=doc.Id,results=[],migrations=new URL('../migrations/',import.meta.url);
const schema=readdirSync(migrations).filter(f=>f.endsWith('.sql')).sort().map(f=>readFileSync(new URL(f,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
let response=await fetch(origin+'/__seed',{method:'POST',body:JSON.stringify({schema,project:projectId,document:documentId})});assert.equal(response.status,200,await response.text());
response=await fetch(origin+'/__seed-work',{method:'POST',body:JSON.stringify(doc)});assert.equal(response.status,200,await response.text());
const messages=[],socket=new WebSocket(origin.replace('http','ws')+`/v1/projects/${projectId}/documents/${documentId}/live`,{headers:{Authorization:'Bearer '+'a'.repeat(64)}});
socket.on('message',b=>messages.push(JSON.parse(b)));await new Promise((resolve,reject)=>{socket.once('open',resolve);socket.once('error',reject);});
async function call(name,args={},reader=false){
 for(let attempt=0;attempt<2;attempt++){
  const r=await fetch(origin+'/mcp',{method:'POST',headers:{Authorization:'Bearer mcp_'+(reader?'c':'b').repeat(64),'Content-Type':'application/json'},body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:args}})});
  assert.equal(r.status,200,await r.clone().text());const rpc=await r.json(),value=JSON.parse(rpc.result.content[0].text);
  // Respect the real limiter. A validation-stage 429 has not performed a write.
  if(attempt===0&&value.status===429&&value.stage==='validate'&&value.changeRegistered!==true){await new Promise(resolve=>setTimeout(resolve,61000));continue;}
  return {error:rpc.result?.isError,value};
 }
}
try {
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
const requestStatus=await call('script_request_status',{projectId,documentId,requestId:args.requestId});
assert.equal(requestStatus.value.changeRegistered,true);assert.equal(requestStatus.value.guardadoDrive,null);
assert.equal((await call('script_request_status',{projectId,documentId,requestId:args.requestId},true)).value.changeRegistered,false);
results.push('PASS request status checks own durable registration without claiming a Drive save');
const scene=read.value.scenes[0],headingArgs={projectId,documentId,requestId:randomUUID(),sceneId:scene.Id,base:scene.base,heading:'INT. ESTUDIO QA — NOCHE',expectedHash:read.value.hash,expectedFingerprint:read.value.fingerprint};
assert.equal((await call('edit_scene_heading',headingArgs,true)).value.error,'editor_required');
assert.equal((await call('edit_scene_heading',{...headingArgs,requestId:randomUUID(),expectedFingerprint:'0'.repeat(64)})).value.error,'revision_conflict_read_again');
const heading=await call('edit_scene_heading',headingArgs);assert.equal(heading.value.guardadoDrive,true,JSON.stringify(heading));
assert.equal((await call('edit_scene_heading',headingArgs)).value.guardadoDrive,true);
read=await call('read_script',{projectId,documentId});assert.equal(read.value.scenes[0].Heading,headingArgs.heading);assert.equal(read.value.scenes[0].SourceHeading,null);assert.equal(read.value.scenes[0].Blocks[0].Id,originalId);
results.push('PASS heading edits publish native-compatible snapshots and reject readers/stale fingerprints');
const nativeBlock=read.value.scenes[0].Blocks[0],nativeId=randomUUID(),nativeValue={...nativeBlock,Text:'Edición nativa posterior a Work',SourceLines:null};delete nativeValue.key;delete nativeValue.base;
socket.send(JSON.stringify({type:'edit',opId:nativeId,changes:[{key:nativeBlock.key,base:nativeBlock.base,value:JSON.stringify(nativeValue)}]}));
for(let n=0;n<100&&!messages.some(m=>m.type==='ack'&&m.opId===nativeId);n++)await new Promise(r=>setTimeout(r,50));
assert.equal(messages.find(m=>m.type==='ack'&&m.opId===nativeId)?.status,'accepted');
const retryOld=await call('edit_script_blocks',args);assert.equal(retryOld.value.guardadoDrive,true,JSON.stringify(retryOld));
read=await call('read_script',{projectId,documentId});assert.equal(read.value.scenes[0].Blocks[0].Text,nativeValue.Text);assert.equal(read.value.history.filter(h=>h.id===args.requestId).length,1);
const changedRequest=await call('edit_script_blocks',{...args,changes:[{...args.changes[0],fields:{Text:'UUID reused incorrectly'}}]});assert.equal(changedRequest.value.error,'operation_id_reused');
results.push('PASS lost-response retry preserves a later native edit and refuses altered UUID content');
const apiPath=`/v1/projects/${projectId}/documents/${documentId}`;
const cgs=await fetch(origin+apiPath+'/cgs',{headers:{Authorization:'Bearer '+'a'.repeat(64)}});assert.equal(cgs.status,200);const raw=await cgs.text(),saved=JSON.parse(raw);assert.equal(saved.Id,documentId);assert.equal(createHash('sha256').update(raw).digest('hex'),retryOld.value.hash);assert.equal(saved.Scenes[0].Blocks[0].SourceLines,null);
const word=await fetch(origin+apiPath+'/word',{headers:{Authorization:'Bearer '+'a'.repeat(64)}}),bytes=new Uint8Array(await word.arrayBuffer());assert.equal(word.status,200);const zip=unzipSync(bytes);assert.match(strFromU8(zip['word/document.xml']),/Edición nativa posterior a Work/);results.push('PASS API downloads complete native editable and Word with updated text and matching hash');
await fetch(origin+'/__fail',{method:'POST',body:'{}'});const updated=read.value.scenes[0].Blocks[0],retryId=randomUUID();const partial=await call('edit_script_blocks',{projectId,documentId,requestId:retryId,changes:[{key:updated.key,base:updated.base,fields:{Text:'Cambio guardado tras reintento'}}]});assert.equal(partial.value.changeRegistered,true);assert.equal(partial.value.guardadoDrive,false);results.push('PASS failed Drive upload reports shared change recorded and Drive pending');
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
writeFileSync(process.argv[2]??'mcp-results.txt',results.join('\n')+'\nRESULT '+results.length+' checks passed (local workerd, mocked Google/Drive)\n');console.log(results.join('\n'));

} finally { socket.close(); }
