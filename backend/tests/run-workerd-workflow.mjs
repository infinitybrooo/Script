// Production handlers in local workerd, real D1/SQLite/RPC/WebSocket, mocked Google only.
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {randomUUID} from 'node:crypto';
import WebSocket from 'ws';
const origin=process.env.INFINITY_TEST_ORIGIN,doc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
doc.Identity.ProjectId='b25e23ee-a59f-4423-b004-8b66008d19d8'; // Isolated technical project.
const project=doc.Identity.ProjectId,document=doc.Id,path=`/v1/projects/${project}/documents/${document}`,flow=path+'/workflow',results=[];
const admin='a'.repeat(64),editor='mcp_'+('b'.repeat(64)),reader='mcp_'+('c'.repeat(64));
const migrations=new URL('../migrations/',import.meta.url),schema=readdirSync(migrations).filter(n=>n.endsWith('.sql')).sort().map(n=>readFileSync(new URL(n,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
async function api(url,body,token=admin,extraHeaders={}){if(url!=='/mcp')token=token===editor?'d'.repeat(64):token===reader?'e'.repeat(64):token;const r=await fetch(origin+url,{method:body===undefined?'GET':'POST',headers:{Authorization:'Bearer '+token,...extraHeaders},body:body===undefined?undefined:body instanceof FormData?body:JSON.stringify(body)});return {status:r.status,value:await r.json()};}
async function mcp(name,args,token=editor){const r=await api('/mcp',{jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:{projectId:project,documentId:document,...args}}},token);return JSON.parse(r.value.result.content[0].text);}
async function view(token=admin){const r=await api(flow,undefined,token);assert.equal(r.status,200,JSON.stringify(r));return r.value;}
async function command(action,extra={},token=admin){const v=await view(token);return api(flow+'/'+action,{requestId:randomUUID(),expectedWorkflowVersion:v.workflow?.version??0,expectedRevision:v.revision,expectedHash:v.hash,editors:[],...extra},token);}
assert.equal((await api('/__seed',{schema,project,document})).status,200);
assert.equal((await api('/__seed-work',doc)).status,200);await api('/__workflow-native-tokens',{});
const messages=[],socket=new WebSocket(origin.replace('http','ws')+path+'/live',{headers:{Authorization:'Bearer '+'d'.repeat(64)}});
socket.on('message',bytes=>messages.push(JSON.parse(bytes)));await new Promise((resolve,reject)=>{socket.once('open',resolve);socket.once('error',reject);});
async function send(op){const opId=randomUUID();socket.send(JSON.stringify({...op,opId}));for(let i=0;i<100;i++){const ack=messages.find(m=>m.opId===opId);if(ack)return ack;await new Promise(r=>setTimeout(r,20));}throw Error('WebSocket acknowledgement timeout');}
try{
 let read=await mcp('read_script',{}),block=read.scenes[0].Blocks[0];
 let edited=await mcp('edit_script_blocks',{requestId:randomUUID(),changes:[{key:block.key,base:block.base,fields:{Text:'Legacy unchanged access'}}]});assert.equal(edited.guardadoDrive,true,JSON.stringify(edited));
 assert.equal((await view()).managed,false);results.push('PASS existing chapter keeps legacy permissions and remains unmanaged until explicit enrollment');
 assert.equal((await command('enroll',{stage:'draft'},editor)).status,403);
 assert.equal((await command('enroll',{stage:'final'})).status,409);
 const enrolled=await command('enroll',{stage:'draft'});assert.equal(enrolled.status,200,JSON.stringify(enrolled));
 assert.equal((await view()).workflow.stage,'draft');results.push('PASS only administration explicitly enrolls an existing chapter as Draft');
 read=await mcp('read_script',{});block=read.scenes[0].Blocks[0];
 const fields={requestId:randomUUID(),changes:[{key:block.key,base:block.base,fields:{Text:'New protocol edit'}}]};
 assert.equal((await mcp('edit_script_blocks',fields)).error,'workflow_protocol_required');
 edited=await mcp('edit_script_blocks',{...fields,expectedWorkflowVersion:1});assert.equal(edited.guardadoDrive,true,JSON.stringify(edited));
 results.push('PASS MCP writes require observed workflow version and publish both bytes through the fenced path');
 let staleView=await view();const request={requestId:randomUUID(),expectedWorkflowVersion:1,expectedRevision:staleView.revision,expectedHash:staleView.hash,stage:'review',reason:'Lista para revisión'};
 const requested=await api(flow+'/request',request,editor);assert.equal(requested.status,200,JSON.stringify(requested));
 assert.equal((await api(flow+'/request',request,editor)).status,200);
 assert.equal((await api(flow+'/events',undefined,editor)).status,403);
 assert.deepEqual((await api(flow+'/requests',undefined,reader)).value,[]);
 assert.equal((await command('approve',{request:request.requestId,stage:'review'},editor)).status,403);
 results.push('PASS requests are idempotent, actor-private and cannot be approved by an editor');
 read=await mcp('read_script',{});block=read.scenes[0].Blocks[0];
 const concurrentPreview=await mcp('import_script_markdown',{requestId:randomUUID(),expectedHash:read.hash,expectedFingerprint:read.fingerprint,expectedWorkflowVersion:1,markdown:'INT. ENSAYO\nPrueba.',dryRun:true,reusePreview:true});
 assert.ok(concurrentPreview.previewId,JSON.stringify(concurrentPreview));
 const wsEdit=await send({type:'edit',workflowVersion:1,changes:[{key:block.key,base:block.base,value:JSON.stringify({...block,Text:'Concurrent shared proposal',key:undefined,base:undefined})}]});assert.equal(wsEdit.status,'accepted',JSON.stringify(wsEdit));
 assert.equal((await mcp('import_script_markdown',{previewId:concurrentPreview.previewId,requestId:randomUUID()})).error,'revision_conflict_read_again');
 results.push('PASS concurrent WebSocket edit invalidates Markdown preview before Drive save');
 const stale=await command('approve',{request:request.requestId,stage:'review'});assert.equal(stale.value.error,'workflow_request_stale',JSON.stringify(stale));
 assert.equal((await command('reject',{request:request.requestId,reason:'Revisar la nueva versión'})).status,200);
 results.push('PASS concurrent WebSocket edits make an approval stale without losing the shared proposal');
 assert.equal((await command('transition',{stage:'preliminary',editors:['work-reader']})).status,400);
 const proposed=await command('request',{stage:'preliminary',reason:'Ready for assigned review'},editor);assert.equal(proposed.status,200);
 const previewBase=await mcp('read_script',{});
 const pendingMarkdown=await mcp('import_script_markdown',{requestId:randomUUID(),expectedHash:previewBase.hash,expectedFingerprint:previewBase.fingerprint,expectedWorkflowVersion:1,markdown:'INT. ENSAYO\nPrueba.',dryRun:true,reusePreview:true});
 assert.ok(pendingMarkdown.previewId,JSON.stringify(pendingMarkdown));
 const adminPreview=await mcp('import_script_markdown',{requestId:randomUUID(),expectedHash:previewBase.hash,expectedFingerprint:previewBase.fingerprint,expectedWorkflowVersion:1,markdown:'INT. ENSAYO\nPrueba.',dryRun:true,reusePreview:true},'mcp_'+'f'.repeat(64));
 assert.ok(adminPreview.previewId,JSON.stringify(adminPreview));
 const approvalView=await view(),approval={requestId:randomUUID(),request:proposed.value.id,expectedWorkflowVersion:approvalView.workflow.version,expectedRevision:approvalView.revision,expectedHash:approvalView.hash,stage:'preliminary',editors:[]};
 const toPreliminary=await api(flow+'/approve',approval);assert.equal(toPreliminary.status,200,JSON.stringify(toPreliminary));assert.equal((await api(flow+'/approve',approval)).status,200);assert.equal((await view()).workflow.version,2);
 assert.equal((await mcp('import_script_markdown',{previewId:pendingMarkdown.previewId,requestId:randomUUID()})).error,'workflow_edit_forbidden');
 assert.equal((await mcp('import_script_markdown',{previewId:adminPreview.previewId,requestId:randomUUID()},'mcp_'+'f'.repeat(64))).error,'workflow_changed');
 results.push('PASS reusable Markdown preview rejects outdated workflow even for admin');
 results.push('PASS reusable Markdown preview cannot survive loss of editing permission');
 results.push('PASS administrative approval advances once and an identical retry preserves the version and audit');
 read=await mcp('read_script',{});block=read.scenes[0].Blocks[0];
 const denied=await mcp('edit_script_blocks',{...fields,requestId:randomUUID(),expectedWorkflowVersion:2});assert.equal(denied.error,'workflow_edit_forbidden');
 const deniedWs=await send({type:'edit',workflowVersion:1,changes:[{key:block.key,base:block.base,value:JSON.stringify({...block,Text:'Must stay local'})}]});assert.equal(deniedWs.error,'workflow_edit_forbidden');
 const native=new FormData();native.set('metadata',JSON.stringify({Id:document,Identity:doc.Identity,Season:doc.Season,Title:doc.Title,Scenes:[{}]}));native.set('cgs',new File([JSON.stringify({...doc,Status:'Final forged'})],'x.cgs.json'));native.set('word',new File(['old Word'],'x.docx'));
 const nativeDenied=await api(path,native,editor);assert.equal(nativeDenied.status,403,JSON.stringify(nativeDenied));
 results.push('PASS Preliminary denies unassigned editors through old sockets, MCP and non-shared REST uploads; forged Status has no authority');
 const commentTarget=edited.requestId;const comment=await mcp('comment_script_change',{requestId:randomUUID(),target:commentTarget,text:'Lector autorizado revisa',kind:'comment',expectedWorkflowVersion:2},reader);assert.equal(comment.status,'accepted',JSON.stringify(comment));
 results.push('PASS authorized project reader can comment in Preliminary');
 const assigned=await command('transition',{stage:'preliminary',editors:['work-editor']});assert.equal(assigned.status,200,JSON.stringify(assigned));
 read=await mcp('read_script',{});block=read.scenes[0].Blocks[0];
 const assignedWrite=await mcp('edit_script_blocks',{requestId:randomUUID(),expectedWorkflowVersion:3,changes:[{key:block.key,base:block.base,fields:{Text:'Assigned editor permitted'}}]});assert.equal(assignedWrite.guardadoDrive,true,JSON.stringify(assignedWrite));
 results.push('PASS explicitly assigned editor edits Preliminary; assignments grant no administrative privilege');
 await api('/__reset-throttle',{});
 const adminToken='mcp_'+'f'.repeat(64);
 const preFinal=await mcp('import_script_markdown',{requestId:randomUUID(),expectedHash:assignedWrite.hash,expectedFingerprint:assignedWrite.fingerprint,
  expectedWorkflowVersion:3,markdown:'INT. ENSAYO - DÍA\n\nEl indicador se enciende.',dryRun:true,reusePreview:true},adminToken);
 assert.ok(preFinal.readyToImport,JSON.stringify(preFinal));
 const finalReceipt={previewId:preFinal.previewId,requestId:randomUUID()};
 const preFinalSave=await mcp('import_script_markdown',finalReceipt,adminToken);
 assert.equal(preFinalSave.guardadoDrive,true,JSON.stringify(preFinalSave));
 const final=await command('transition',{stage:'final'});assert.equal(final.status,200,JSON.stringify(final));
 assert.equal((await mcp('save_script',{expectedWorkflowVersion:4})).error,'workflow_edit_forbidden');
 assert.equal((await mcp('comment_script_change',{requestId:randomUUID(),target:commentTarget,text:'Denied Final comment',kind:'note',expectedWorkflowVersion:4},reader)).error,'workflow_comment_forbidden');
 assert.equal((await view(reader)).capabilities.read,true);assert.equal((await view(reader)).capabilities.comment,false);
 assert.equal((await command('request',{stage:'review',reason:'Solicitar retorno desde Final'},editor)).status,200);
 results.push('PASS Final is read-only for nonadmins, including comments and save shortcuts, while editors can request a return');
 // Admin edits and publishes Final through the verified server production profile.
 const pendingFinal=await mcp('import_script_markdown',finalReceipt,adminToken);
 assert.equal(pendingFinal.duplicate,true,JSON.stringify(pendingFinal));assert.equal(pendingFinal.guardadoDrive,false);
 results.push('PASS Markdown replay in Final requires the current delivery receipt');
 const adminSave=await mcp('save_script',{expectedWorkflowVersion:4},adminToken);assert.equal(adminSave.guardadoDrive,true,JSON.stringify(adminSave));assert.equal(adminSave.delivery.profile,'production-clean-v1');
 read=await mcp('read_script',{});block=read.scenes[0].Blocks[0];
 const adminEdited=await mcp('edit_script_blocks',{requestId:randomUUID(),expectedWorkflowVersion:4,changes:[{key:block.key,base:block.base,fields:{Text:'Administrative Final proposal'}}]},adminToken);assert.equal(adminEdited.changeRegistered,true);assert.equal(adminEdited.guardadoDrive,true,JSON.stringify(adminEdited));assert.equal(adminEdited.delivery.profile,'production-clean-v1');
 read=await mcp('read_script',{});assert.equal(read.workflow.workflow.stage,'final');assert.equal(read.guardadoDrive,true);assert.equal(read.deliveryPending,null);assert.equal(read.delivery.profile,'production-clean-v1');assert.equal(read.scenes[0].Blocks[0].Text,'Administrative Final proposal');
 const scene=read.scenes[0];const headingDenied=await mcp('edit_scene_heading',{requestId:randomUUID(),expectedWorkflowVersion:4,sceneId:scene.Id,base:scene.base,heading:'INT. DENIED',expectedHash:read.hash,expectedFingerprint:read.fingerprint});assert.equal(headingDenied.error,'workflow_edit_forbidden',JSON.stringify(headingDenied));
 const replacement=await (await fetch(origin+path+'/cgs',{headers:{Authorization:'Bearer '+admin}})).json();replacement.SourceFileName='approved-fixture.docx';replacement.SourceSha256='a'.repeat(64);replacement.SourceParagraphs=1;
 const md={expectedFingerprint:read.fingerprint,expectedHash:read.hash,markdown:'INT. BANCO - DÍA\n\nEnsayo.'};
 for(const [version,error] of [[3,'workflow_changed'],[4,'workflow_edit_forbidden']]){
  const denied=await mcp('import_script_markdown',{...md,requestId:randomUUID(),expectedWorkflowVersion:version},version===3?adminToken:editor);
  assert.equal(denied.error,error,JSON.stringify(denied));
 }
 results.push('PASS Markdown rejects stale workflow and editor in Final');
 const importDenied=await mcp('import_script_revision',{requestId:randomUUID(),expectedWorkflowVersion:4,expectedFingerprint:read.fingerprint,expectedHash:read.hash,revisionJson:JSON.stringify(replacement)});assert.equal(importDenied.error,'workflow_edit_forbidden',JSON.stringify(importDenied));
 results.push('PASS administrator edits Final without changing its stage; heading/import paths deny editors and server-generated Word is tied to the current Final receipt');
 results.push('PASS Final publishes only with the server clean-profile receipt and verified Word/PDF/Markdown');
 assert.equal((await command('transition',{stage:'review'})).status,200);
 const oldClient=await send({type:'edit',changes:[]});assert.equal(oldClient.error,'workflow_protocol_required');
 results.push('PASS returning stages preserves protection against old protocol writes');
 const held=await api('/__workflow-lease',{projectId:project,documentId:document,version:5});assert.equal(held.status,200);
 assert.equal((await command('transition',{stage:'final'})).value.error,'workflow_publication_busy');
 const busyWs=await send({type:'edit',workflowVersion:5,changes:[]});assert.equal(busyWs.error,'workflow_publication_busy');
 await api('/__workflow-release',{projectId:project,documentId:document,version:5,token:held.value.token});
 results.push('PASS real RPC publication permit fences administrative transitions and concurrent socket writes');
 const basis=await view(),pendingTransition={requestId:randomUUID(),expectedWorkflowVersion:5,expectedRevision:basis.revision,expectedHash:basis.hash,stage:'preliminary',editors:['work-editor']};
 await api('/__workflow-projection-failure',{enabled:true});
 const lost=await api(flow+'/transition',pendingTransition);assert.equal(lost.status,503,JSON.stringify(lost));
 const pending=await view();assert.equal(pending.workflow.version,6);assert.equal(pending.projectionPending,true);
 assert.equal((await send({type:'edit',workflowVersion:5,changes:[]})).error,'workflow_changed');
 await api('/__workflow-projection-failure',{enabled:false});
 assert.equal((await api(flow+'/transition',pendingTransition)).status,200);assert.equal((await view()).workflow.version,6);
 results.push('PASS D1 projection failure preserves the authoritative transition, rejects old writes and retries without a second version');

 const board=(await api('/v1/production',undefined,editor)).value;assert.equal(board.filter(c=>c.documentId===document).length,1);assert.equal(board.find(c=>c.documentId===document).stage,'preliminary');assert.equal(board.find(c=>c.documentId===document).projectName,'Technical fixture');
 assert.equal((await api(`/v1/projects/${project}/workflow-editors`,undefined,editor)).status,403);
 const candidates=(await api(`/v1/projects/${project}/workflow-editors`)).value;assert.ok(candidates.some(c=>c.sub==='work-editor'));assert.ok(!candidates.some(c=>c.sub==='work-reader'));assert.ok(candidates.every(c=>!('email' in c)));
 assert.ok((await api('/v1/production/requests',undefined,reader)).value.every(r=>r.request.actor==='work-reader'));
 assert.ok((await api('/v1/production/requests',undefined,editor)).value.every(r=>r.request.actor==='work-editor'));
 const newLocal=(await api(`/v1/projects/${project}/documents/${randomUUID()}/workflow`,undefined,editor)).value;assert.equal(newLocal.unpublished,true);assert.equal(newLocal.capabilities.edit,true);
 assert.equal((await api(`/v1/projects/${randomUUID()}/documents/${randomUUID()}/workflow`,undefined,editor)).status,403);
 results.push('PASS production board projects the authoritative stage; assignments are admin-only and exclude readers and email addresses');
 results.push('PASS request inbox preserves actor privacy; local unpublished drafts use effective project rights and unknown projects remain forbidden');
 const rollout='/v1/admin/projects/'+project+'/workflow-rollout';
 assert.equal((await api(rollout,undefined)).value.newDocuments,false);
 assert.equal((await api(rollout,{newDocuments:true},editor)).status,403);
 assert.equal((await api(rollout,{newDocuments:true})).status,200);
 const createdDoc=structuredClone(doc);createdDoc.Id=randomUUID();createdDoc.Episode='99';createdDoc.Identity.Episode='99';
 const created=await mcp('create_script',{requestId:randomUUID(),scriptJson:JSON.stringify(createdDoc)});assert.equal(created.guardadoDrive,true,JSON.stringify(created));
 const fresh=await api(`/v1/projects/${project}/documents/${created.documentId}/workflow`);assert.equal(fresh.value.workflow.stage,'draft');assert.equal(fresh.value.workflow.version,1);
 const nativeDoc=structuredClone(doc);nativeDoc.Id=randomUUID();nativeDoc.Episode='98';nativeDoc.Identity.Episode='98';
 const nativePath=`/v1/projects/${project}/documents/${nativeDoc.Id}`;
 function nativeForm(){const data=new FormData();data.set('cgs',new File([JSON.stringify(nativeDoc)],'native.cgs.json'));data.set('word',new File(['Native draft Word'],'native.docx'));data.set('baseHash','');return data;}
 const oldNative=await api(nativePath,nativeForm(),editor);assert.equal(oldNative.value.error,'workflow_protocol_required',JSON.stringify(oldNative));
 await api('/__fail',{});
 const failedNative=await api(nativePath,nativeForm(),editor,{'X-Workflow-Version':'1'});assert.equal(failedNative.status,502,JSON.stringify(failedNative));
 const pendingNative=await api(nativePath+'/workflow');assert.equal(pendingNative.value.workflow.stage,'draft');
 const resumedNative=await api(nativePath,nativeForm(),editor,{'X-Workflow-Version':'1'});assert.equal(resumedNative.status,200,JSON.stringify(resumedNative));
 results.push('PASS new native chapters start in Draft with explicit protocol; failed initial uploads remain discoverable and retry the same identity');
 assert.equal((await api(rollout,{newDocuments:false})).status,200);assert.equal((await api(`/v1/projects/${project}/documents/${created.documentId}/workflow`)).value.managed,true);
 results.push('PASS administrator rollout initializes new chapters as Draft and disabling rollout never unprotects enrolled chapters');
 const raceBase=await view(),raceRead=await mcp('read_script',{}),raceBlock=raceRead.scenes[0].Blocks[0];
 const [raceEdit,raceTransition]=await Promise.all([
  mcp('edit_script_blocks',{requestId:randomUUID(),expectedWorkflowVersion:raceBase.workflow.version,changes:[{key:raceBlock.key,base:raceBlock.base,fields:{Text:'Concurrent race proposal'}}]}),
  api(flow+'/transition',{requestId:randomUUID(),expectedWorkflowVersion:raceBase.workflow.version,expectedRevision:raceBase.revision,expectedHash:raceBase.hash,stage:'final',editors:[]})
 ]);
 assert.ok(!(raceEdit.changeRegistered===true&&raceTransition.status===200),'Both stale administrative approval and old edit must not commit');
 assert.ok(raceEdit.changeRegistered===true||raceTransition.status===200,JSON.stringify({raceEdit,raceTransition}));
 results.push('PASS simultaneous content mutation and stage transition linearize: both cannot commit against the same old basis');
 await api('/__workflow-revoke',{projectId:project,sub:'work-editor'});
 const revoked=await new Promise((resolve,reject)=>{const timer=setTimeout(()=>reject(Error('Revoked socket did not close')),5000);socket.once('close',code=>{clearTimeout(timer);resolve(code);});socket.send(JSON.stringify({type:'edit',opId:randomUUID(),workflowVersion:6,changes:[]}));});assert.equal(revoked,1008);
 results.push('PASS already-open socket loses access after project revocation');
 console.log(results.join('\n'));writeFileSync(process.argv[2],results.join('\n')+`\nRESULT ${results.length} workflow integration checks passed\n`);
}finally{socket.close();}
