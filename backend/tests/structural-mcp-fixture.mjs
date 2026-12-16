import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {unzipSync,strFromU8} from 'fflate';

export async function structuralChecks({call,origin,catalog,projectId,fresh,results,secondToken}){
 const reset=()=>fetch(origin+'/__reset-throttle',{method:'POST'});
 await reset();
 for(const name of ['get_script_schema','edit_block_properties','insert_script_blocks','delete_script_blocks',
  'merge_script_blocks','split_script_block','move_script_blocks','edit_script_scenes','manage_script_characters',
  'preview_script_patch','apply_script_patch','validate_script','preview_import_normalization','get_script_history',
  'restore_script_change','batch_operation_status'])assert.ok(catalog.some(t=>t.name===name),name);
 const schema=(await call('get_script_schema')).value;
 assert.equal(schema.schemaVersion,5);assert.ok(schema.blockKinds.includes('Hud'));assert.ok(schema.voiceModes.includes('Written'));
 const model=structuredClone(fresh);
 model.Episode='95';model.Identity.Episode='95';model.Title='Ensayo aislado de recursos';
 model.SourceFileName='ensayo-original.docx';model.SourceSha256='a'.repeat(64);
 const make=(Kind,Text,props={})=>({Id:randomUUID(),Kind,Text,ExportStyle:'Action',Mode:'Spoken',Cue:'',Parenthetical:'',SourceLines:null,...props});
 const imported=(ExportStyle,Text)=>make('Imported',Text,{ExportStyle,SourceLines:[{Style:ExportStyle,Text}]});
 model.Characters=[{Id:'actor-fixture',Name:'PERSONAJE',FullName:'Personaje de ensayo',AccentColor:'#BCA9DC',ProfileFields:{}}];
 const dialogue=make('Dialogue','Entendido.',{CharacterId:model.Characters[0].Id,Mode:'OffScreen'});
 const hud=Array.from({length:40},(_,i)=>[
  imported('ScreenHeader','HUD DE AKANE — SOBREIMPRESIÓN SUBJETIVA'),
  ...Array.from({length:i===0?3:2},(_,j)=>[
   imported('VisibleLabel','TEXTO VISIBLE:'),imported('VisibleText',`Pantalla ${i}. Línea ${j} 🛰️\nSiguiente línea`)
  ]).flat(),imported('ScreenEnd','FIN DEL HUD')]).flat();
 assert.equal(hud.length,242);
 const screen=imported('ScreenHeader','INSERTO DE PANTALLA — MATERIAL DE ARCHIVO');
 const open=imported('ScreenHeader','RECURSO SUBJETIVO — ARCHIVO');
 const ambiguous=imported('ScreenHeader','HUD DE AKANE');
 model.Scenes=[
  {Id:randomUUID(),Heading:'INT. PRUEBA — DÍA',Blocks:[...hud.slice(0,8),dialogue,...hud.slice(8)]},
  {Id:randomUUID(),Heading:'EXT. PRUEBA — NOCHE',Blocks:[
   screen,imported('VisibleLabel','TEXTO VISIBLE:'),imported('VisibleText','Archivo técnico'),imported('ScreenEnd','FIN DEL INSERTO'),
   open,make('Action','Un movimiento visible.'),imported('VisibleLabel','TEXTO VISIBLE:'),
   imported('VisibleText','Subjetiva en pantalla'),imported('ScreenEnd','REGRESO A LA ESCENA'),ambiguous]}
 ];
 const created=await call('create_script',{projectId,requestId:randomUUID(),scriptJson:JSON.stringify(model)});
 assert.equal(created.value.guardadoDrive,true,JSON.stringify(created));
 const documentId=created.value.documentId,doc={projectId,documentId};
 const ctx=async()=>{
  const reply=await call('read_script',doc);assert.ok(!reply.error,JSON.stringify(reply));
  return {...doc,expectedHash:reply.value.hash,expectedFingerprint:reply.value.fingerprint};
 };
 async function pages(first,get){
  let combined=first.jsonFragment,next=first.nextOffset,count=1;
  while(next!==null){
   const page=await get(next);
   assert.ok(!page.error,JSON.stringify(page));combined+=page.value.jsonFragment;next=page.value.nextOffset;count++;
  }
  return {value:JSON.parse(combined),count};
 }
 const base=await ctx();
 const badWorkflow=await call('preview_script_patch',{...base,expectedWorkflowVersion:1,operations:[{op:'editBlock',blockId:dialogue.Id,fields:{Text:'Prueba'}}]});
 assert.equal(badWorkflow.value.error,'workflow_changed');
 const audit=await call('validate_script',doc);assert.ok(!audit.error,JSON.stringify(audit));
 let findingsText=audit.value.jsonFragment,auditCursor=audit.value.nextCursor;
 while(auditCursor){
  const next=await call('validate_script',{...doc,cursor:auditCursor});
  assert.ok(!next.error,JSON.stringify(next));findingsText+=next.value.jsonFragment;auditCursor=next.value.nextCursor;
 }
 const findings=JSON.parse(findingsText);
 assert.equal(findings.filter(f=>f.code==='fragmented_visual_resource').length,42);
 const seasonAudit=await call('validate_script',{projectId,season:1});assert.ok(!seasonAudit.error,JSON.stringify(seasonAudit));assert.ok(seasonAudit.value.totalDocuments>=2);
 await reset();
 const preview=await call('preview_import_normalization',{...base,labels:'remove'});
 assert.ok(!preview.error,JSON.stringify(preview));assert.ok(preview.value.nextOffset);
 const previewArgs={...doc,previewId:preview.value.previewId,requestId:randomUUID()};
 const complete=await pages(preview.value,offset=>call('preview_script_patch',{...doc,previewId:preview.value.previewId,offset}));
 assert.ok(complete.count>1);assert.equal(complete.value.provenance.length,42);
 assert.ok(complete.value.warnings.some(w=>w.includes(ambiguous.Id)));
 assert.equal((await ctx()).expectedFingerprint,base.expectedFingerprint);
 const forbidden=await call('apply_script_patch',previewArgs,true);assert.equal(forbidden.value.error,'editor_required');

 await reset();
 await fetch(origin+'/__fail',{method:'POST',body:'{}'});
 const applied=await call('apply_script_patch',previewArgs);
 assert.equal(applied.value.changeRegistered,true,JSON.stringify(applied));
 assert.equal(applied.value.guardadoDrive,false,JSON.stringify(applied));
 const query=()=>call('batch_operation_status',{requests:[{...doc,requestId:previewArgs.requestId},{...doc,requestId:randomUUID()}]});
 await fetch(origin+'/__fail-download',{method:'POST',body:'true'});
 const timedOut=await query();assert.equal(timedOut.value.results[0].state,'retryable_error');assert.equal(timedOut.value.results[1].state,'not_registered');
 const duplicate=await call('apply_script_patch',previewArgs);assert.equal(duplicate.value.duplicate,true,JSON.stringify(duplicate));
 await fetch(origin+'/__fail-download',{method:'POST',body:'false'});
 const saved=await call('save_script',doc);
 assert.equal(saved.value.guardadoDrive,true,JSON.stringify(saved));
 await reset();
 assert.equal((await query()).value.results[0].state,'saved_verified');
 const native=await (await fetch(origin+`/v1/projects/${projectId}/documents/${documentId}/cgs`,{headers:{Authorization:'Bearer '+'a'.repeat(64)}})).json();
 assert.equal(native.SourceSha256,model.SourceSha256);assert.equal(native.Scenes[0].Blocks.filter(b=>b.Kind==='Hud').length,40);
 assert.equal(native.Scenes[0].Blocks[1].Id,dialogue.Id);assert.equal(native.Scenes[0].Blocks[1].Mode,'OffScreen');
 assert.equal(native.Scenes[0].Blocks[0].Text,model.Scenes[0].Blocks.filter(b=>b.ExportStyle==='VisibleText').slice(0,3).map(b=>b.Text).join('\n'));
 assert.equal(native.Scenes[1].Blocks[0].VisualHeader,screen.Text);
 assert.deepEqual(native.Scenes[1].Blocks.slice(1,5).map(b=>b.Kind),['SequenceStart','Action','Screen','SequenceEnd']);
 assert.equal(native.Scenes[1].Blocks.at(-1).Id,ambiguous.Id);
 const wordResponse=await fetch(origin+`/v1/projects/${projectId}/documents/${documentId}/word`,{headers:{Authorization:'Bearer '+'a'.repeat(64)}});
 const xml=strFromU8(unzipSync(new Uint8Array(await wordResponse.arrayBuffer()))['word/document.xml']);
 assert.match(xml,/MATERIAL DE ARCHIVO/);assert.match(xml,/w:br/);assert.doesNotMatch(xml,/TEXTO VISIBLE:/);
 results.push('PASS 16 new tools exposed over MCP; 242 HUD fragments plus visual variants audited, paginated, normalized, reopened and exported');
 results.push('PASS registered patch survives Drive outage and timeout recovery; same request replays once and save verifies the immutable pair');
 await reset();
 const original=(await call('get_script_history',{...doc,changeId:previewArgs.requestId})).value;
 const hist=await pages(original,offset=>call('get_script_history',{...doc,changeId:previewArgs.requestId,offset}));
 assert.equal(hist.value.provenance.length,42);
 assert.ok(hist.value.entries.some(e=>e.before?.includes('TEXTO VISIBLE:')&&e.after===null));
 assert.equal((await call('get_script_history',doc)).value.entries[0].recoverable,1);

 await reset();
 const current=await ctx(),newSceneId=randomUUID(),newBlockId=randomUUID(),fragmentId=randomUUID(),updated=dialogue.Id;
 const sharedId='personaje-fixture-dos';
 const shared=await call('put_project_character',{projectId,expectedRevision:0,
  profile:{Id:sharedId,Name:'PERSONAJE DOS',ProfileFields:{aliases:'["DOS"]'}}});
 assert.equal(shared.value.profile.Id,sharedId,JSON.stringify(shared));
 const reviewBefore=randomUUID(),noteKey=randomUUID();
 const originalScene=model.Scenes.find(s=>s.Blocks.some(b=>b.Id===updated)).Id;
 const boardBase={...doc,expectedFingerprint:current.expectedFingerprint};
 assert.equal((await call('name_script_revision',{...boardBase,requestId:reviewBefore,name:'Antes del traslado'})).value.id,reviewBefore);
 assert.equal((await call('add_scene_note',{...boardBase,sceneId:originalScene,blockId:updated,requestId:noteKey,text:'Revisar hablante'})).value.id,noteKey);
 const findNote=async()=> (await call('script_review_board',doc)).value.notes.find(n=>n.id===noteKey);
 const compound=[{op:'createScene',sceneId:newSceneId,anchorSceneId:model.Scenes[0].Id,position:'after',heading:'INT. LAB — DÍA',displayNumber:'95.A'},
  {op:'insertBlocks',sceneId:newSceneId,position:'start',blocks:[{Id:newBlockId,Kind:'Action',Text:'Primera. Segunda.'}]},
  {op:'splitBlock',blockId:newBlockId,parts:[{fields:{Text:'Primera.'}},{Id:fragmentId,fields:{Text:' Segunda.'}}]},
  {op:'mergeBlocks',blockIds:[newBlockId,fragmentId],primaryId:newBlockId,separator:''},
  {op:'moveBlocks',blockIds:[updated],sceneId:newSceneId,position:'end'},
  {op:'reassignCharacter',fromId:model.Characters[0].Id,toId:'personaje-fixture-dos',blockIds:[updated]},
  {op:'editBlock',blockId:updated,fields:{Text:'Texto técnico editado'}}];
 const failed=await call('preview_script_patch',{...current,operations:[...compound,{op:'deleteScene',sceneId:model.Scenes[1].Id}]});
 assert.equal(failed.value.error,'explicit_scene_block_deletion_required');assert.equal((await ctx()).expectedHash,current.expectedHash);
 const together=await call('preview_script_patch',{...current,operations:compound});
 const stale=await call('edit_block_properties',{...current,operation:{blockId:updated,fields:{Text:'Cambio stale'}}});
 assert.ok(!together.error,JSON.stringify(together));assert.ok(!stale.error,JSON.stringify(stale));
 await pages(together.value,offset=>call('preview_script_patch',{...doc,previewId:together.value.previewId,offset}));
 const write={...doc,previewId:together.value.previewId,requestId:randomUUID()};
 const changed=await call('apply_script_patch',write);
 assert.equal(changed.value.guardadoDrive,true,JSON.stringify(changed));
 assert.equal((await findNote()).currentSceneId,newSceneId);
 const reviewAfter=randomUUID();
 assert.equal((await call('name_script_revision',{...doc,expectedFingerprint:(await ctx()).expectedFingerprint,requestId:reviewAfter,name:'Traslado'})).value.id,reviewAfter);
 const affected=(await call('compare_script_revisions',{...doc,from:reviewBefore,to:reviewAfter})).value.changes;
 const targetScene=affected.find(s=>s.sceneId===newSceneId);
 assert.equal(targetScene.after,'95.A');
 for(const field of ['Hablante','Texto','Bloque trasladado'])assert.ok(targetScene.changes.includes(field));
 assert.ok(affected.some(s=>s.sceneId===originalScene&&s.changes.includes('Bloque trasladado')));
 results.push('PASS comparison tracks moved dialogue by stable ID, speaker, text and displayed numbering');
 const staleWrite={...doc,previewId:stale.value.previewId,requestId:randomUUID()};
 assert.equal((await call('apply_script_patch',staleWrite)).value.error,'patch_conflict_read_again');
 assert.equal((await call('batch_operation_status',{requests:[staleWrite].map(({previewId,...rest})=>rest)})).value.results[0].state,'conflict');
 assert.equal((await call('apply_script_patch',{...write,previewId:staleWrite.previewId})).value.error,'operation_id_reused');
 const catalogRead=await call('manage_script_characters',doc);
 assert.equal(JSON.parse(catalogRead.value.jsonFragment).find(c=>c.Id==='personaje-fixture-dos').ProfileFields.aliases,'["DOS"]');
 const latest=await ctx();
 const later=await call('edit_block_properties',{...latest,operation:{blockId:updated,fields:{Text:'Edición posterior'}}});
 assert.equal((await call('apply_script_patch',{...doc,previewId:later.value.previewId,requestId:randomUUID()})).value.guardadoDrive,true);
 const cannotRestore=await call('restore_script_change',{...await ctx(),changeId:write.requestId});
 assert.equal(cannotRestore.value.error,'restore_conflict_later_change');
 const canRestore=await call('restore_script_change',{...await ctx(),changeId:previewArgs.requestId});
 assert.equal(canRestore.value.error,'restore_conflict_later_change','layout changed later');
 results.push('PASS combined structural and text patch is atomic; durable request IDs reject reuse; stale proposals and conflicting restores are rejected');

 await reset();
 const removable=await call('delete_script_blocks',{...await ctx(),operation:{blockIds:[updated]}});
 await pages(removable.value,offset=>call('preview_script_patch',{...doc,previewId:removable.value.previewId,offset}));
 const removeId=randomUUID();
 assert.equal((await call('apply_script_patch',{...doc,previewId:removable.value.previewId,requestId:removeId})).value.guardadoDrive,true);
 const historical=await findNote();
 assert.equal(historical.currentSceneId,null);assert.equal(historical.sceneId,originalScene);assert.ok(historical.anchor);
 const unrelated=await call('edit_block_properties',{...await ctx(),operation:{blockId:newBlockId,fields:{Text:'Otro elemento actualizado'}}});
 assert.equal((await call('apply_script_patch',{...doc,previewId:unrelated.value.previewId,requestId:randomUUID()})).value.guardadoDrive,true);
 const restore=await call('restore_script_change',{...await ctx(),changeId:removeId});
 await pages(restore.value,offset=>call('preview_script_patch',{...doc,previewId:restore.value.previewId,offset}));
 assert.ok(!restore.error,JSON.stringify(restore));
 const restoredId=randomUUID();
 assert.equal((await call('apply_script_patch',{...doc,previewId:restore.value.previewId,requestId:restoredId})).value.guardadoDrive,true);
 const after=await call('read_script',{...doc,sceneCount:5});
 assert.equal(after.value.scenes.find(s=>s.Id===newSceneId).Blocks.find(b=>b.Id===updated).Text,'Edición posterior');
 assert.equal((await findNote()).currentSceneId,newSceneId);
 results.push('PASS a removed block keeps its historical anchor and a restoration reattaches the same note');
 assert.ok(after.value.history.some(h=>h.id===restoredId&&h.target===removeId));
 assert.equal(after.value.scenes.find(s=>s.Id===newSceneId).Blocks.find(b=>b.Id===newBlockId).Text,'Otro elemento actualizado');
 const timeoutPreview=await call('edit_block_properties',{...await ctx(),operation:{blockId:updated,fields:{Text:'Registro con respuesta perdida'}}});
 const timeoutArgs={...doc,previewId:timeoutPreview.value.previewId,requestId:randomUUID()};
 const abort=new AbortController();
 const unavailable=fetch(origin+'/mcp',{
  method:'POST',headers:{Authorization:'Bearer mcp_'+'b'.repeat(64),'Content-Type':'application/json','X-Fixture-Delay-Reply':'true'},
  body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name:'apply_script_patch',arguments:timeoutArgs}}),signal:abort.signal
 }).then(()=>false,e=>e.name==='TimeoutError');
 let registered=false;
 for(let i=0;i<14&&!registered;i++){
  await new Promise(resolve=>setTimeout(resolve,60));
  const found=await call('batch_operation_status',{requests:[{...doc,requestId:timeoutArgs.requestId}]});
  registered=found.value.results?.[0]?.registered===true;
 }
 assert.ok(registered);
 abort.abort(new DOMException('Client timed out','TimeoutError'));assert.equal(await unavailable,true);
 const recovered=await call('apply_script_patch',timeoutArgs);assert.equal(recovered.value.duplicate,true,JSON.stringify(recovered));
 assert.equal((await call('get_script_history',doc)).value.entries.filter(e=>e.id===timeoutArgs.requestId).length,1);
 results.push('PASS HTTP client timeout after commit recovers from a durable receipt without repeating the patch');
 await reset();
 const raceBase=await ctx();
 const p1=await call('edit_block_properties',{...raceBase,operation:{blockId:updated,fields:{Text:'Primera base'}}});
 const p2=await call('edit_block_properties',{...raceBase,operation:{blockId:updated,fields:{Text:'Segunda base'}}});
 const raceArgs=[p1,p2].map(p=>({...doc,previewId:p.value.previewId,requestId:randomUUID()}));
 const parallelSession=secondToken;
 const parallel=await Promise.all([call('apply_script_patch',raceArgs[0]),call('apply_script_patch',raceArgs[1],false,parallelSession)]);
 assert.equal(parallel.filter(r=>r.value.changeRegistered===true).length,1);
 const failedIndex=parallel.findIndex(r=>r.value.changeRegistered!==true);
 const rejected=await call('apply_script_patch',raceArgs[failedIndex]);
 assert.equal(rejected.value.error,'patch_conflict_read_again');
 const chosen=parallel[1-failedIndex].value;
 if(!chosen.guardadoDrive)assert.equal((await call('save_script',doc)).value.guardadoDrive,true);
 results.push('PASS simultaneous sessions based on the same revision commit only one structural patch');
 await reset();
 const workflowUrl=origin+`/v1/projects/${projectId}/documents/${documentId}/workflow`;
 const adminHeaders={Authorization:'Bearer '+'a'.repeat(64),'Content-Type':'application/json'};
 async function transition(action,stage,editors=[]){
  const existing=await (await fetch(workflowUrl,{headers:adminHeaders})).json();
  const response=await fetch(workflowUrl+'/'+action,{method:'POST',headers:adminHeaders,body:JSON.stringify({
   requestId:randomUUID(),expectedWorkflowVersion:existing.workflow?.version??0,expectedRevision:existing.revision,
   expectedHash:existing.hash,stage,editors
  })});
  assert.equal(response.status,200,await response.clone().text());return response.json();
 }
 assert.equal((await transition('enroll','draft')).workflow.version,1);
 const managed=await ctx();
 const op={blockId:updated,fields:{Text:'Prueba de flujo de aprobación'}};
 assert.equal((await call('edit_block_properties',{...managed,operation:op})).value.error,'workflow_protocol_required');
 const draft=(await call('edit_block_properties',{...managed,operation:op,expectedWorkflowVersion:1})).value;
 assert.equal(draft.workflowVersion,1,JSON.stringify(draft));
 assert.equal((await transition('transition','preliminary')).workflow.version,2);
 assert.equal((await call('apply_script_patch',{...doc,previewId:draft.previewId,requestId:randomUUID()})).value.error,'workflow_edit_forbidden');
 assert.equal((await call('edit_block_properties',{...await ctx(),operation:op,expectedWorkflowVersion:2})).value.error,'workflow_edit_forbidden');
 const named={...doc,requestId:randomUUID(),expectedFingerprint:(await ctx()).expectedFingerprint,name:'Ensayo de permisos',expectedWorkflowVersion:2};
 assert.equal((await call('name_script_revision',named)).value.error,'workflow_edit_forbidden');
 assert.equal((await transition('transition','preliminary',['work-editor'])).workflow.version,3);
 assert.equal((await call('name_script_revision',named)).value.error,'workflow_changed');
 assert.equal((await call('name_script_revision',{...named,expectedWorkflowVersion:3})).value.id,named.requestId);
 results.push('PASS named revisions respect the assigned editors and the current production stage version');
 assert.equal((await call('apply_script_patch',{...doc,previewId:draft.previewId,requestId:randomUUID()})).value.error,'workflow_changed');
 const allowed=await call('edit_block_properties',{...await ctx(),operation:op,expectedWorkflowVersion:3});
 const managedApply=await call('apply_script_patch',{...doc,previewId:allowed.value.previewId,requestId:randomUUID()});
 assert.equal(managedApply.value.guardadoDrive,true,JSON.stringify(managedApply));
 const finalState=await (await fetch(workflowUrl,{headers:adminHeaders})).json();
 assert.equal(finalState.workflow.stage,'preliminary');
 assert.equal(finalState.workflow.version,3);
 await reset();
 const beforeReorder=(await call('read_script',{...doc,sceneCount:5})).value;
 const [firstScene,nextScene]=beforeReorder.scenes;
 const editorialBasis=async()=>({...await ctx(),expectedWorkflowVersion:3});
 async function applyEditorial(previewId,requestId=randomUUID()){
  let page=(await call('preview_script_patch',{...doc,previewId,format:'entries'})).value;
  while(page.nextCursor)page=(await call('preview_script_patch',{...doc,previewId,format:'entries',cursor:page.nextCursor})).value;
  assert.ok(page.reviewReceipt,JSON.stringify(page));
  const result=await call('apply_script_patch',{...doc,previewId,reviewReceipt:page.reviewReceipt,requestId});
  assert.equal(result.value.guardadoDrive,true,JSON.stringify(result.value));
  return {previewId,reviewReceipt:page.reviewReceipt,requestId};
 }
 const moved=await call('edit_script_scenes',{...await editorialBasis(),operations:[{op:'moveScene',sceneId:nextScene.Id,anchorSceneId:firstScene.Id,position:'before'}]});
 assert.ok(!moved.error,JSON.stringify(moved.value));
 await applyEditorial(moved.value.previewId);
 const profileId=randomUUID(),character=await call('put_project_character',{projectId,expectedRevision:0,
  profile:{Id:profileId,Name:'TESTIGO',FullName:'Testigo de ensayo',WorkingProfile:'Ficha de ensayo'}});
 assert.equal(character.value.profile.Id,profileId,JSON.stringify(character));
 const characterId=randomUUID(),args={...await editorialBasis(),sceneId:nextScene.Id,characterId,name:'Recepcionista',dialogue:'El estudio ya está abierto.'};
 assert.equal((await call('add_script_incidental',args,true)).value.error,'editor_required');
 const incidental=await call('add_script_incidental',args);
 assert.ok(!incidental.error,JSON.stringify(incidental.value));
 const incidentalReceipt=await applyEditorial(incidental.value.previewId);
 assert.equal((await call('apply_script_patch',{...doc,...incidentalReceipt})).value.guardadoDrive,true);
 const revised=(await call('read_script',{...doc,sceneCount:5})).value;
 assert.equal(revised.scenes[0].Id,nextScene.Id);
 assert.equal(revised.scenes[0].Blocks.filter(b=>b.CharacterId==="incidental:"+characterId&&b.SpeakerCue===args.name).length,1);
 assert.ok(revised.characters.some(c=>c.Id===profileId&&c.FullName==='Testigo de ensayo'));
 assert.ok(!revised.characters.some(c=>c.Id===characterId||c.Id==="incidental:"+characterId));
 const cast=await call('manage_script_characters',doc);
 assert.ok(!cast.value.jsonFragment.includes(characterId));
 results.push('PASS MCP moves scenes, creates a character dossier and adds an incidental with dialogue and idempotent Drive publication');
 results.push('PASS enrolled documents honor authoritative stage assignments and invalidate stale previews on transition');
 results.push('PASS removal is recoverable with original ID and full content; restoration creates a new native history entry');
}
