import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {createHash,randomUUID} from 'node:crypto';
import {unzipSync,strFromU8} from 'fflate';

const origin=process.env.INFINITY_TEST_ORIGIN;
assert.ok(['localhost','127.0.0.1'].includes(new URL(origin).hostname));
const projectId='c4ea7001-11f1-4111-8111-000000000001',documentId=randomUUID(),ids={projectId,documentId};
const doc=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url))).document;
const importedId=name=>'imported:'+createHash('sha256').update(name).digest('hex').slice(0,12).toUpperCase();
const block=(Text,CharacterId=null,extra={})=>({Id:randomUUID(),Kind:CharacterId?'Dialogue':'Action',CharacterId,Text,
 Cue:'',Mode:'Spoken',Parenthetical:'',SpeakerCue:null,ExportStyle:'Action',SourceLines:null,...extra});
const first=block('Primera línea original','akane',{Mode:'OffScreen',Parenthetical:'pausa',SpeakerCue:'AKANE (O.S.)',
 SourceLines:[{Style:'Character',Text:'AKANE (O.S.)'},{Style:'Parenthetical',Text:'(pausa)'},{Style:'Dialogue',Text:'Primera línea original'}]});
const mergeA=block('Parte A','rika'),mergeB=block('Parte B','rika'),retired=block('Acción duplicada');
const embedded=block('Cierra la carpeta. Respuesta.','momo');
const missing=block('Referencia pendiente','invalid-fixture-speaker');
const bible='bible:c5be8c011f67',legacy=importedId('PERSONA DE PRUEBA');
const bulk=Array.from({length:125},(_,i)=>block('Texto original '+i,['akane','jun','kenji','reiko','mitsuki',bible][i%6]));
const local=Array.from({length:9},(_,i)=>({
 Id:importedId('LOCAL '+i),Name:'LOCAL '+i,FullName:'Local '+i,AccentColor:'#BCA9DC',ProfileFields:i===0?{aliases:'["local-heredado"]'}:{}
}));
doc.Id=documentId;doc.Title='Copia sintética de compatibilidad editorial';doc.Identity.ProjectId=projectId;
doc.Characters=local;doc.ImportWarnings=Array.from({length:140},(_,i)=>'Acotación a cotejar en el documento de prueba '+i);
doc.Scenes=[
 {Id:randomUUID(),Heading:'INT. PRUEBA',Blocks:[first,mergeA,mergeB,retired,embedded,missing,
  block('Biblia',bible),block('Local',local[0].Id),block('Alias','local-heredado'),
  block('Referencia reproducible del importador',legacy,{SpeakerCue:'PERSONA DE PRUEBA (O.S.)'})]},
 {Id:randomUUID(),Heading:'EXT. PRUEBA',Blocks:bulk}
];
const native={Authorization:'Bearer '+'a'.repeat(64)};
const editor={Authorization:'Bearer mcp_'+'b'.repeat(64),'Content-Type':'application/json'};
const reader={Authorization:'Bearer mcp_'+'c'.repeat(64),'Content-Type':'application/json'};
const endpoint='/v1/projects/'+projectId+'/documents/'+documentId;
const post=(path,body)=>fetch(origin+path,{method:'POST',body:JSON.stringify(body)});
const migrations=new URL('../migrations/',import.meta.url);
const schema=readdirSync(migrations).filter(n=>n.endsWith('.sql')).sort().map(n=>readFileSync(new URL(n,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
assert.ok((await post('/__seed',{schema,project:projectId,document:documentId})).ok);
assert.ok((await post('/__seed-work',doc)).ok);
async function call(name,args={},headers=editor){
 const res=await fetch(origin+'/mcp',{method:'POST',headers,
  body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:{...ids,...args}}})});
 assert.equal(res.status,200);
 const data=await res.json(),value=JSON.parse(data.result.content[0].text);
 if(data.result.isError)throw Object.assign(Error(value.error),value);
 return value;
}
const read=()=>call('read_script');
async function basis(){
 const {hash,fingerprint,workflow}=await read();
 return {expectedHash:hash,expectedFingerprint:fingerprint,expectedWorkflowVersion:workflow.workflow?.version??null};
}
async function fragments(tool,args,page){
 let text=page.jsonFragment;
 while(page.nextOffset!==null){
  page=await call(tool,{...args,offset:page.nextOffset});
  text+=page.jsonFragment;
 }
 return JSON.parse(text);
}
const results=[];
const initial=await read();
const batch=(args={})=>call('batch_save_status',{documentId:undefined,documentIds:[documentId],...args});
let audit=await call('validate_script',{format:'entries'}),findings=[];
assert.deepEqual(Object.keys(audit.summary.references),['local','global','bible','legacy','incidental','missing']);
assert.equal(audit.summary.references.local,1);
assert.ok(audit.summary.references.global>=100);
assert.ok(audit.summary.references.bible>0);
assert.equal(audit.summary.references.legacy,2);
assert.equal(audit.summary.references.missing,1);
assert.ok(audit.nextCursor);
const totalFindings=audit.totalFindings;
for(;;){
 findings.push(...audit.findings);
 if(!audit.nextCursor)break;
 audit=await call('validate_script',{format:'entries',cursor:audit.nextCursor});
}
assert.equal(findings.length,totalFindings);
assert.equal(findings.filter(f=>f.code==='import_warning').length,140);
const missingReport=findings.find(f=>f.code==='character_reference_missing');
assert.equal(missingReport.evidence.characterId,missing.CharacterId);
assert.deepEqual(missingReport.evidence.examples,[{sceneId:doc.Scenes[0].Id,blockId:missing.Id,position:[0,5]}]);
assert.ok(findings.some(f=>f.code==='import_warning'));
const catalogPage=await call('manage_script_characters');
const catalog=await fragments('manage_script_characters',{expectedFingerprint:catalogPage.fingerprint},catalogPage);
assert.ok(catalog.some(c=>c.Id==='akane'&&c.catalogSource==='global'));
assert.ok(catalog.some(c=>c.Id===bible&&c.catalogSource==='bible'));
assert.equal(catalog.filter(c=>c.catalogSource==='local').length,9);
results.push('PASS project, Bible, local and legacy references are resolved and missing IDs are grouped');

const edit={requestId:randomUUID(),changes:[{key:'block:'+first.Id,base:initial.scenes[0].Blocks[0].base,fields:{Text:'Primera línea aprobada'}}]};
await assert.rejects(call('edit_script_blocks',edit,reader),/editor_required/);
assert.equal((await call('edit_script_blocks',edit)).guardadoDrive,true);
const history=await call('get_script_history',{changeId:edit.requestId});
const detail=await fragments('get_script_history',{changeId:edit.requestId},history);
assert.equal(detail.author,'work-editor');
assert.deepEqual(JSON.parse(detail.entries[0].before).SourceLines,first.SourceLines);
const updated=JSON.parse(detail.entries[0].after);
assert.deepEqual(updated.SourceLines.slice(0,2),first.SourceLines.slice(0,2));
assert.equal(updated.SourceLines[2].Text,'Primera línea aprobada');
assert.equal(updated.CharacterId,'akane');
assert.equal((await batch()).documents[0].status,'saved');
results.push('PASS direct edit retains compatible Word lines and full durable author history');

const base=await basis();
const spoof=importedId('NO REGISTRADO');
await assert.rejects(call('preview_script_patch',{...base,operations:[{op:'editBlock',blockId:first.Id,fields:{CharacterId:spoof,SpeakerCue:'NO REGISTRADO'}}]}),
 e=>e.error==='dialogue_missing_character'&&e.details.errorCount===1&&e.details.legacyCount===1);
await assert.rejects(call('manage_script_characters',{...base,operations:[{op:'createCharacter',characterId:'akane',fields:{Name:'Duplicado'}}]}),/identifier_already_used/);
await assert.rejects(call('preview_script_patch',{...base,format:'entries',cursor:'arbitrary',operations:[{op:'deleteBlocks',blockIds:[retired.Id]}]}),/invalid_pagination/);

async function wrapper(tool,operation){
 const opened=await call(tool,{...await basis(),operation});
 await fragments('preview_script_patch',{previewId:opened.previewId},opened);
 const applied=await call('apply_script_patch',{previewId:opened.previewId,requestId:randomUUID()});
 assert.equal(applied.guardadoDrive,true);
}
await wrapper('delete_script_blocks',{blockIds:[retired.Id]});
await wrapper('merge_script_blocks',{blockIds:[mergeA.Id,mergeB.Id],primaryId:mergeA.Id,separator:' '});
await wrapper('split_script_block',{blockId:embedded.Id,parts:[
 {fields:{Text:'Cierra la carpeta.',Kind:'Action'},clear:['CharacterId']},{fields:{Text:'Respuesta.'}}
]});
await wrapper('insert_script_blocks',{anchorId:mergeA.Id,position:'after',blocks:[{Kind:'Dialogue',Text:'Línea explícita',CharacterId:bible}]});
await wrapper('edit_block_properties',{blockId:first.Id,fields:{Parenthetical:'en voz baja'}});
results.push('PASS delete, merge, split, insert and edit wrappers operate against an existing legacy script');
await post('/__reset-throttle',{}); // Start a new rate-limit window for the independent bulk and recovery scenario.

const before=await basis();
const operations=bulk.map((b,i)=>({op:'editBlock',blockId:b.Id,fields:{Text:'Revisión simulada '+i+' '.repeat(80)}}));
operations.push({op:'updateCharacter',characterId:local[0].Id,dossier:{
 voice:'Voz del capítulo.',humor:'Humor del capítulo.',relationships:'Relación local.',notes:'Notas sintéticas'
}});
let page=await call('preview_script_patch',{...before,operations,format:'entries'});
const previewId=page.previewId,requestId=randomUUID();
assert.equal(page.section,'entries');
assert.ok(page.nextCursor);
await assert.rejects(call('apply_script_patch',{previewId,requestId}),/preview_review_incomplete/);
let operationsCount=0,legacyWarning=false;
for(;;){
 if(page.section==='operations')operationsCount+=page.items.length;
 if(page.section==='warnings')legacyWarning||=page.items.some(s=>s.includes('"kind":"legacy"')&&s.includes('invalid-fixture-speaker'));
 if(page.nextCursor===null)break;
 page=await call('preview_script_patch',{format:'entries',previewId,cursor:page.nextCursor});
}
assert.equal(operationsCount,126);assert.ok(legacyWarning);assert.ok(page.reviewReceipt);
await assert.rejects(call('apply_script_patch',{previewId,requestId}),/preview_review_receipt_required/);
const apply={previewId,requestId,reviewReceipt:page.reviewReceipt};
await post('/__fail',{});
const registered=await call('apply_script_patch',apply);
assert.equal(registered.changeRegistered,true);
assert.equal(registered.guardadoDrive,false);
assert.equal((await batch()).documents[0].status,'pending');
const metricsBefore=await (await fetch(origin+'/__metrics')).json();
assert.ok((await call('apply_script_patch',apply)).duplicate);
assert.equal((await (await fetch(origin+'/__metrics')).json()).uploads,metricsBefore.uploads);
const saved=await call('save_script');assert.equal(saved.guardadoDrive,true);
assert.ok(saved.editable);assert.ok(saved.word);
assert.equal((await batch()).documents[0].status,'saved');
const repeated=await call('save_script');assert.ok(repeated.alreadySaved);assert.equal(repeated.hash,saved.hash);
const raw=await (await fetch(origin+endpoint+'/cgs',{headers:native})).text();
assert.equal(createHash('sha256').update(raw).digest('hex'),saved.hash);
const actual=JSON.parse(raw),savedBlocks=actual.Scenes.flatMap(scene=>scene.Blocks);
assert.deepEqual(actual.Characters.map(c=>c.Id),local.map(c=>c.Id));
const updatedProfile=actual.Characters.find(c=>c.Id===local[0].Id);
assert.deepEqual(updatedProfile.ProfileFields,{...local[0].ProfileFields,voice:'Voz del capítulo.',
 humor:'Humor del capítulo.',relationships:'Relación local.'});
assert.equal(updatedProfile.Notes,'Notas sintéticas');
assert.deepEqual(actual.Scenes.map(s=>s.Id),doc.Scenes.map(s=>s.Id));
assert.ok(!savedBlocks.some(b=>b.Id===retired.Id||b.Id===mergeB.Id));
assert.ok(savedBlocks.some(b=>b.Id===mergeA.Id&&b.Text==='Parte A Parte B'&&b.CharacterId==='rika'));
assert.ok(savedBlocks.some(b=>b.Id===embedded.Id&&b.Kind==='Action'&&b.CharacterId===null));
assert.ok(savedBlocks.some(b=>b.Text==='Respuesta.'&&b.CharacterId==='momo'));
for(const original of bulk)assert.equal(savedBlocks.find(b=>b.Id===original.Id).CharacterId,original.CharacterId);
assert.equal(savedBlocks.find(b=>b.Id===missing.Id).CharacterId,missing.CharacterId);
const word=await fetch(origin+endpoint+'/word',{headers:native});assert.equal(word.status,200);
const xml=strFromU8(unzipSync(new Uint8Array(await word.arrayBuffer()))['word/document.xml']);
assert.match(xml,/en voz baja/);assert.match(xml,/Primera línea aprobada/);assert.match(xml,/AKANE \(O\.S\.\)/);
assert.match(xml,/Parte A Parte B/);assert.doesNotMatch(xml,/Primera línea original|Acción duplicada/);
assert.equal((await read()).history.filter(h=>h.id===requestId&&h.author==='work-editor').length,1);
results.push('PASS 126 operations paginated with a receipt; failed Drive publication recovered once and verified CGS and Word');
await post('/__reset-throttle',{});
const incidentalId='incidental:guardia-1';
const convert=(await read()).scenes[0].Blocks.find(b=>b.Text==='Respuesta.');
const assign={key:convert.key,base:convert.base,characterId:incidentalId,speakerCue:'GUARDIA 1',requestId:randomUUID()};
await assert.rejects(call('assign_speaker',{...assign,speakerCue:undefined}),/invalid_incidental_speaker/);
await assert.rejects(call('assign_speaker',assign,reader),/editor_required/);
assert.equal((await call('assign_speaker',assign)).guardadoDrive,true);
assert.ok((await call('assign_speaker',assign)).alreadySaved);
const incidentalPreview=await call('preview_script_patch',{...await basis(),format:'entries',
 operations:[{op:'insertBlocks',anchorId:convert.Id,position:'after',blocks:[
  {Kind:'Dialogue',CharacterId:incidentalId,SpeakerCue:'GUARDIA 1 (O.S.)',Mode:'OffScreen',Text:'Continúe, por favor.'}
 ]}]});
let incidentalPage=incidentalPreview;
while(incidentalPage.nextCursor!==null)
 incidentalPage=await call('preview_script_patch',{format:'entries',previewId:incidentalPreview.previewId,cursor:incidentalPage.nextCursor});
assert.ok(incidentalPage.reviewReceipt);
assert.equal((await call('apply_script_patch',{previewId:incidentalPreview.previewId,reviewReceipt:incidentalPage.reviewReceipt,requestId:randomUUID()})).guardadoDrive,true);
const afterIncidental=await call('validate_script',{format:'entries'});
assert.equal(afterIncidental.summary.references.incidental,2);
assert.equal(afterIncidental.summary.references.missing,1);
const cgsWithIncidental=await (await fetch(origin+endpoint+'/cgs',{headers:native})).json();
assert.deepEqual(cgsWithIncidental.Characters.map(c=>c.Id),local.map(c=>c.Id));
assert.equal(cgsWithIncidental.Scenes[0].Blocks.filter(b=>b.CharacterId===incidentalId).length,2);
const wordWithIncidental=await fetch(origin+endpoint+'/word',{headers:native});
const incidentalXml=strFromU8(unzipSync(new Uint8Array(await wordWithIncidental.arrayBuffer()))['word/document.xml']);
assert.match(incidentalXml,/GUARDIA 1<\/w:t>/);
assert.match(incidentalXml,/GUARDIA 1 \(O\.S\.\)<\/w:t>/);
assert.equal((await read()).history.filter(h=>h.id===assign.requestId).length,1);
results.push('PASS incidental assignment and structural insert publish CGS and Word without creating profiles');
console.log(results.join('\n'));writeFileSync(process.argv[2],results.join('\n')+'\n');
