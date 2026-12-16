// Production code + real workerd/SQLite/D1/RPC, with network I/O isolated in MockDrive.
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync,mkdirSync} from 'node:fs';
import {randomUUID,createHash} from 'node:crypto';
import {unzipSync,strFromU8} from 'fflate';
const origin=process.env.INFINITY_TEST_ORIGIN,doc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document,project=doc.Identity.ProjectId,document=doc.Id,path=`/v1/projects/${project}/documents/${document}`,flow=path+'/workflow',results=[];
const admin='a'.repeat(64),editor='d'.repeat(64),reader='e'.repeat(64),adminMcp='mcp_'+'f'.repeat(64);
const schemas=new URL('../migrations/',import.meta.url),schema=readdirSync(schemas).filter(n=>n.endsWith('.sql')).sort().map(n=>readFileSync(new URL(n,schemas),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
async function api(route,body,token=admin){const r=await fetch(origin+route,{method:body===undefined?'GET':'POST',headers:{Authorization:'Bearer '+token},body:body===undefined?undefined:body instanceof FormData?body:JSON.stringify(body)});return {status:r.status,value:await r.json()};}
async function view(){const r=await api(flow);assert.equal(r.status,200);return r.value;}
async function stage(target){const v=await view();return api(flow+(v.managed?'/transition':'/enroll'),{requestId:randomUUID(),expectedWorkflowVersion:v.workflow?.version??0,expectedRevision:v.revision,expectedHash:v.hash,stage:target,editors:[]});}
async function mcp(name,args={}){const r=await api('/mcp',{jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:{projectId:project,documentId:document,...args}}},adminMcp);return JSON.parse(r.value.result.content[0].text);}
const sha=bytes=>createHash('sha256').update(bytes).digest('hex');
doc.Title='Final delivery runtime fixture';doc.Status='PRIVATE DRAFT LABEL';doc.SourceFileName='C:/internal/private.docx';doc.Characters[0].Notes='PRIVATE CHARACTER NOTES';doc.Scenes[0].Blocks[0].Text='El borrador sigue aquí. No es una nota técnica.';doc.Scenes[0].Blocks.push({Id:randomUUID(),Kind:'Note',Mode:'Spoken',Text:'PRIVATE EDITORIAL NOTE',Parenthetical:'',Cue:'',ExportStyle:'Action',SourceLines:null});
assert.equal((await api('/__seed',{schema,project,document})).status,200);assert.equal((await api('/__seed-work',doc)).status,200);await api('/__workflow-native-tokens',{});
assert.equal((await stage('draft')).status,200);assert.equal((await stage('final')).status,200);
let state=await view();
const review=await api(path+'/delivery/review');
assert.equal(review.status,200);
assert.equal(review.value.hash,state.hash);
assert.equal(review.value.revision,state.revision);
assert.equal(review.value.version,state.workflow.version);
assert.equal(review.value.script.Scenes[0].Blocks[0].Id,doc.Scenes[0].Blocks[0].Id);
assert.equal(review.value.script.Characters[0].Notes,undefined);
assert.equal((await api(path+'/delivery/review',undefined,reader)).status,403);
results.push('PASS delivery review identifies the current shared revision and block IDs without exposing character dossiers');
const initialHash=state.hash,initialRevision=state.revision;
assert.equal((await api(path+'/delivery')).value.pending,true);
const command={expectedWorkflowVersion:state.workflow.version,expectedRevision:state.revision,expectedHash:state.hash};
assert.equal((await api(path+'/delivery/publish',command,editor)).status,403);
const published=await api(path+'/delivery/publish',command);assert.equal(published.status,200,JSON.stringify(published));assert.equal(published.value.guardadoDrive,true);assert.equal(published.value.delivery.profile,'production-clean-v1');
state=await view();assert.equal(state.hash,initialHash);assert.equal(state.revision,initialRevision);
results.push('PASS empty Final room initializes from official CGS and publishes a clean delivery without rewriting content hash or content revision');
let status=(await api(path+'/delivery',undefined,reader)).value;assert.equal(status.pending,false);assert.equal(status.current.workflowVersion,2);assert.equal(status.current.revision,initialRevision);assert.equal(status.history.length,1);
for(const format of ['word','pdf','markdown']){const r=await fetch(origin+path+'/delivery/'+format+'?receipt='+status.current.id,{headers:{Authorization:'Bearer '+reader}});assert.equal(r.status,200);const bytes=new Uint8Array(await r.arrayBuffer());assert.equal(sha(bytes),status.current.files[format].sha256);if(format==='word'){const text=strFromU8(unzipSync(bytes)['word/document.xml']);assert.ok(text.includes('El borrador sigue aquí'));assert.ok(!text.includes('PRIVATE'));}if(format==='markdown'){const text=new TextDecoder().decode(bytes);assert.ok(text.includes('El borrador sigue aquí'));assert.ok(!text.includes('PRIVATE'));}if(format==='pdf')assert.ok(new TextDecoder().decode(bytes.slice(0,8)).startsWith('%PDF-'));
 const out=new URL('../../artifacts/p5-runtime-delivery/',import.meta.url);mkdirSync(out,{recursive:true});writeFileSync(new URL('official.'+(format==='word'?'docx':format==='markdown'?'md':'pdf'),out),bytes);}
const cgs=await (await fetch(origin+path+'/cgs',{headers:{Authorization:'Bearer '+admin}})).json();assert.equal(cgs.Scenes[0].Blocks.at(-1).Text,'PRIVATE EDITORIAL NOTE');assert.equal(cgs.Characters[0].Notes,'PRIVATE CHARACTER NOTES');
results.push('PASS authorized reader downloads Word/PDF/Markdown matching receipt hashes; internal editable still retains notes and character references');
const retry=await api(path+'/delivery/publish',command);assert.equal(retry.status,200);assert.equal(retry.value.delivery.id,status.current.id);assert.equal((await api(path+'/delivery')).value.history.length,1);
results.push('PASS same delivery retry is idempotent with unchanged receipt and no content revision bump');
let read=await mcp('read_script');assert.equal(read.guardadoDrive,true);let block=read.scenes[0].Blocks[0];
await api('/__fail',{});const changed=await mcp('edit_script_blocks',{requestId:randomUUID(),expectedWorkflowVersion:2,changes:[{key:block.key,base:block.base,fields:{Text:'Nueva revisión administrativa. El borrador es parte del diálogo.'}}]});assert.equal(changed.changeRegistered,true);assert.equal(changed.guardadoDrive,false,JSON.stringify(changed));
let pending=(await api(path+'/delivery')).value;assert.equal(pending.pending,true);assert.equal(pending.current,null);assert.equal(pending.history.length,1);
assert.equal((await fetch(origin+path+'/delivery/pdf',{headers:{Authorization:'Bearer '+reader}})).status,409);
results.push('PASS failed partial Drive upload preserves previous delivery in history and never labels it current after an administrative edit');
const changedReview=await api(path+'/delivery/review');
assert.equal(changedReview.value.script.Scenes[0].Blocks[0].Text,'Nueva revisión administrativa. El borrador es parte del diálogo.');
assert.ok(changedReview.value.revision>review.value.revision);
results.push('PASS preflight reads shared edits even when Drive still has the previous content');
const saved=await mcp('save_script',{expectedWorkflowVersion:2});assert.equal(saved.guardadoDrive,true,JSON.stringify(saved));assert.notEqual(saved.delivery.id,status.current.id);
pending=(await api(path+'/delivery')).value;assert.equal(pending.history.length,2);assert.equal(pending.pending,false);
assert.equal((await fetch(origin+path+'/delivery/pdf?receipt='+status.current.id,{headers:{Authorization:'Bearer '+reader}})).status,409);
results.push('PASS retry completes the same new immutable delivery, keeps previous output and rejects stale download receipts');
assert.equal((await api(path+'/delivery/publish',command)).value.error,'delivery_basis_changed');
const forge=new FormData();const raw=await (await fetch(origin+path+'/cgs',{headers:{Authorization:'Bearer '+admin}})).text();forge.set('cgs',new File([raw],'fixture.cgs.json'));forge.set('word',new File(['FORGED CLIENT WORD'],'forged.docx'));forge.set('baseHash',pending.current.hash);const currentView=await view();const currentRead=await mcp('read_script');forge.set('metadata',JSON.stringify({Id:doc.Id,Identity:doc.Identity,Title:doc.Title,Season:doc.Season,Episode:doc.Episode,Scenes:[{}],sharedFingerprint:currentRead.fingerprint}));const forged=await fetch(origin+path,{method:'POST',headers:{Authorization:'Bearer '+admin,'X-Workflow-Version':'2'},body:forge});assert.equal(forged.status,200,await forged.clone().text());assert.equal((await api(path+'/delivery')).value.current.id,pending.current.id);
results.push('PASS stale publication basis is rejected and a supplied client Word cannot replace a verified Final delivery');
assert.equal((await stage('review')).status,200);assert.equal((await api(path+'/delivery')).value.current,null);assert.equal((await api(path+'/delivery')).value.history.length,2);assert.equal((await fetch(origin+path+'/delivery/pdf',{headers:{Authorization:'Bearer '+reader}})).status,409);
results.push('PASS leaving Final preserves delivery history while withholding official-current downloads');

await api('/__reset-throttle',{});
const longDoc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;longDoc.Id=randomUUID();longDoc.Title='Long clean delivery runtime fixture';longDoc.Episode='77';longDoc.Identity.Episode='77';longDoc.Scenes=Array.from({length:20},(_,i)=>({Id:randomUUID(),Heading:`INT. ESTACIÓN ${i} — NOCHE`,SourceHeading:null,Blocks:Array.from({length:50},(_,j)=>({Id:randomUUID(),Kind:'Action',Mode:'Spoken',CharacterId:null,Parenthetical:'',Cue:'',SpeakerCue:null,ExportStyle:'Action',SourceLines:null,Text:`Escena ${i} bloque ${j}. `+'La señal cruza la ciudad, todavía visible entre la lluvia. '.repeat(4)}))}));
const created=await mcp('create_script',{requestId:randomUUID(),scriptJson:JSON.stringify(longDoc)});assert.equal(created.guardadoDrive,true,JSON.stringify(created));
const longPath=`/v1/projects/${project}/documents/${created.documentId}`;
for(const [action,target] of [['enroll','draft'],['transition','final']]){const v=(await api(longPath+'/workflow')).value;assert.equal((await api(longPath+'/workflow/'+action,{requestId:randomUUID(),expectedWorkflowVersion:v.workflow?.version??0,expectedRevision:v.revision,expectedHash:v.hash,stage:target,editors:[]})).status,200);}
const lv=(await api(longPath+'/workflow')).value;const started=Date.now();const finalLarge=await api(longPath+'/delivery/publish',{expectedWorkflowVersion:lv.workflow.version,expectedRevision:lv.revision,expectedHash:lv.hash});assert.equal(finalLarge.status,200,JSON.stringify(finalLarge));assert.equal(finalLarge.value.guardadoDrive,true);assert.ok(Date.now()-started<30000,'Long delivery exceeded its DO CPU/latency budget');
results.push('PASS real DO renders and publishes a 1000-block episode within 30 seconds without exceeding runtime memory');
console.log(results.join('\n'));writeFileSync(process.argv[2],results.join('\n')+`\nRESULT ${results.length} delivery integration checks passed\n`);
