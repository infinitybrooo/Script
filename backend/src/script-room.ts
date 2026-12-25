import {consumeMarkdown,consumedBy,expireMarkdown,replayMarkdown,type PreviewRequest,lifetime,loadMarkdown,saveMarkdown,setupMarkdown,type PreviewData} from './markdown-preview';
import {reviewBoard,type ImpactBudget} from './scene-reviews';
import {projectSpeakerProfiles} from './project-characters';
import {scriptForRendering} from './script-characters';
import {EpisodeRoom} from './episode-room';
import type {NumberBasis} from './episode-number-model';
import {speakerChange} from './mcp-editorial';
import {productionFiles} from './production-export';
import {DurableObject} from 'cloudflare:workers';
import {activeElements,fingerprintElements,matchesSharedDocument,publicationFingerprint} from './drive-checkpoint';
import {applyElements,validateElements,type Elements} from './script-model';
import {buildPatch,patchLimits,requirePatchBase,validatePatchBlocks} from './script-patch';
import {fragmentPage} from './mcp-structural-tools';
import {normalizeVisuals} from './script-visuals';
import {connectorChangePage,nextValues,planData,planPage,planRow,restorationPlan,revisionBasis,reviewPage,summaryPage,summaryReviewed,saveConnectorChange,savePlan,setupPatchStorage,type StoredPlan} from './patch-storage';
import type {Script} from './mcp-documents';
import {applyScript,blockChanges,headingChanges,patchIdentity} from './mcp-documents';
function managedValue(key:string,raw:string|undefined){
 if(key==='characters')return true;
 if(!raw||!key.startsWith('scene:')&&!key.startsWith('block:'))return false;
 try{const v=JSON.parse(raw);return ['DisplayNumber','VisualHeader','VisualEnd','VisualLabel'].some(name=>v[name]!=null);}
 catch{return false;}
}
function preview(value:string){try{const v=JSON.parse(value);return String(v.Text??v.Heading??v.Title??'Estructura del guion actualizada').slice(0,1600);}catch{return 'Elemento actualizado';}}
import {projectRole,canEdit,canComment,type Role} from './security';
import {ApiError,hash,rpcError,asApiError} from './security';
import {reserveCreation,pendingCreation} from './script-create';
import {scriptElements} from './mcp-documents';
import type {User} from './administration';
import {WorkflowStore,type WorkflowCommand} from './workflow-store';
import {capabilities,type WorkflowAction} from './workflow-policy';
type Member={sub:string;name:string;sessionHash:string;project:string;document:string;workflowVersion?:number};
export class ScriptRoom extends DurableObject<Env> {
 private workflow:WorkflowStore;
 private numbering:EpisodeRoom;
 private async numberingAdmin(m:Member){if(await this.role(m)!=='administrator')throw rpcError(403,'administrator_required');}
 async numberingProbe(m:Member,raw:string){await this.numberingAdmin(m);return this.numbering.probe(m,this.snapshot().values,raw);}
 async numberingPrepare(m:Member,id:string,basis:NumberBasis,oldRaw:string,newRaw:string){await this.numberingAdmin(m);return this.numbering.prepare(m,id,basis,oldRaw,newRaw,()=>this.snapshot().values);}
 async numberingComplete(m:Member,id:string,raw:string){await this.numberingAdmin(m);await this.numbering.complete(m,id,raw,()=>this.snapshot().values);await this.sendAll({type:'snapshot',...this.snapshot()});}
 async numberingCancel(m:Member,id:string){await this.numberingAdmin(m);await this.numbering.cancel(m,id);}

 async assignedNotes(m:Member){
  const role=await this.role(m);
  if(!role||role==='reader')return [];
  await this.numbering.requireReadable(m);
  return this.ctx.storage.sql.exec<{noteId:string;anchor:string;text:string;status:string;updatedAt:number}>(
   "SELECT id noteId,anchor,text,status,(SELECT at FROM review_events WHERE target=owned_notes.id ORDER BY rowid DESC LIMIT 1) updatedAt FROM owned_notes WHERE assignee_sub=? AND status='open'",m.sub).toArray();
 }
 async sceneReviews(m:Member,args:Record<string,unknown>,budget:ImpactBudget=500000):Promise<unknown>{
  const role=await this.role(m);
  if(!role)throw rpcError(403,'project_not_authorized');
  await this.numbering.requireReadable(m);
  const result=await reviewBoard(this.ctx,this.workflow,m,role,args,()=>{
   const values:Elements={};
   for(const row of this.ctx.storage.sql.exec<{key:string;value:string;revision:number}>('SELECT * FROM elements'))values[row.key]={value:row.value,revision:row.revision};
   return values;
  },this.env.DB,budget);
  if('status' in result&&result.status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});
  return result;
 }
 async workflowView(m:Member){const role=await this.role(m);const view=this.workflow.view(role,m);try{await this.workflow.flush();return {...this.workflow.view(role,m),projectionPending:false};}catch(error){if(asApiError(error)?.code!=='workflow_projection_pending')throw error;return {...view,projectionPending:true};}}
 async workflowList(m:Member){return this.workflow.list(await this.role(m),m);}
 async workflowAudit(m:Member){return this.workflow.audit(await this.role(m));}
 async workflowCommand(m:Member,kind:'enroll'|'transition'|'request'|'cancel'|'approve'|'reject',body:WorkflowCommand):Promise<string>{
  if(Array.isArray(body.editors))for(const sub of body.editors){
   if(typeof sub!=='string')throw rpcError(400,'invalid_assignee');
   const row=await this.env.DB.prepare('SELECT u.role,pp.role assigned FROM users u JOIN project_permissions pp ON pp.user_sub=u.sub AND pp.project_id=? WHERE u.sub=? AND u.active=1').bind(m.project,sub).first<{role:Role;assigned:Role}>();
   if(!row||projectRole(row.role,row.assigned)!=='editor')throw rpcError(400,'invalid_assignee');
  }
  const current=await this.env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=?').bind(m.project,m.document).first<{hash:string}>();
  const pending=current?null:await this.env.DB.prepare('SELECT draft_hash hash FROM mcp_script_creations WHERE project_id=? AND document_id=?').bind(m.project,m.document).first<{hash:string}>();
  if(!current&&!pending)throw rpcError(404,'document_missing');
  let result:unknown;try{result=await this.workflow.command(m,await this.role(m),kind,body,(current??pending)!.hash);}catch(error){if(asApiError(error)?.code==='workflow_projection_pending')await this.sendAll({type:'workflow',workflow:this.workflow.state(),workflowRevision:this.workflow.revision(),projectionPending:true});const known=asApiError(error);if(known)throw rpcError(known.status,known.code);throw error;}
  await this.sendAll({type:'workflow',workflow:this.workflow.state(),workflowRevision:this.workflow.revision()});return JSON.stringify(result);
 }
 async workflowAuthorize(m:Member,action:WorkflowAction){this.workflow.assert(await this.role(m),m,action,m.workflowVersion);return this.workflow.view(await this.role(m),m);}
 async initializePublishedSnapshot(m:Member,raw:string){
  const role=await this.role(m);this.workflow.assert(role,m,'publish',m.workflowVersion);
  const published=await this.env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=?').bind(m.project,m.document).first<{hash:string}>();
  if(!published||await hash(raw)!==published.hash)throw rpcError(409,'document_changed_read_again');
  const doc=JSON.parse(raw);if(doc.Id!==m.document||doc.Identity?.ProjectId!==m.project)throw rpcError(400,'invalid_document');const values=scriptElements(doc);if(!validateElements(values))throw rpcError(400,'invalid_document');
  this.ctx.storage.transactionSync(()=>{this.workflow.assert(role,m,'edit',m.workflowVersion);if(this.ctx.storage.sql.exec('SELECT key FROM elements LIMIT 1').toArray().length)return;for(const [key,value] of Object.entries(values))this.ctx.storage.sql.exec('INSERT INTO elements VALUES(?,?,?)',key,value,0);});
  await this.sendAll({type:'snapshot',...this.snapshot()});return this.snapshot();
 }
 async beginWorkflowPublish(m:Member,sha256:string,initialRaw?:string){
  const role=await this.role(m);if(!role||!canEdit(role))throw rpcError(403,'editor_required');
  const published=await this.env.DB.prepare('SELECT 1 FROM api_documents WHERE project_id=? AND document_id=?').bind(m.project,m.document).first();
  let creation=published?null:await pendingCreation(this.env,m.project,m.document);
  const rollout=!published&&!creation&&(await this.env.DB.prepare('SELECT new_documents FROM workflow_project_rollout WHERE project_id=?').bind(m.project).first<{new_documents:number}>())?.new_documents;
  if(rollout){
   if(m.workflowVersion!==1)throw rpcError(409,'workflow_protocol_required');
   if(typeof initialRaw!=='string')throw rpcError(400,'invalid_document');
   // Reserve a real, discoverable draft before any external upload. A failed upload can
   // then be reopened over /live; it never leaves an unreachable controlled chapter.
   const user=await this.env.DB.prepare('SELECT * FROM users WHERE sub=? AND active=1').bind(m.sub).first<User>();if(!user)throw rpcError(403,'project_not_authorized');
   let identity:{Id?:string};try{identity=JSON.parse(initialRaw);}catch{throw rpcError(400,'invalid_document');}
   if(identity.Id!==m.document)throw rpcError(400,'invalid_document');
   try{creation=await reserveCreation(this.env,user,m.project,m.document,initialRaw);}catch(error){const known=asApiError(error);if(known)throw rpcError(known.status,known.code);throw error;}
  }
  let bootstrapFingerprint:string|undefined;
  if(!published&&creation?.workflow_generation===1){
   await this.connectorCreate(m,creation.request_id,scriptElements(JSON.parse(creation.draft)),creation.actor_name,creation.actor_sub,creation.created_at,true,'Windows/Android · creación de guion');
   bootstrapFingerprint=await fingerprintElements(this.snapshot().values);
  }
  return {...await this.workflow.beginPublish(m,await this.role(m),m.workflowVersion,sha256),bootstrapFingerprint};
 }
 async renderProductionDelivery(m:Member,token:string,raw:string){this.workflow.validatePublish(m,await this.role(m),token,m.workflowVersion);const permit=this.workflow.publication(token);if(permit.stage!=='final'||permit.profile!=='production-clean-v1'||await hash(raw)!==permit.sha256)throw rpcError(409,'delivery_basis_changed');let doc;try{doc=JSON.parse(raw);}catch{throw rpcError(400,'invalid_document');}const values=this.snapshot().values;if(!matchesSharedDocument(raw,values,m.project,m.document))throw rpcError(409,'shared_document_changed');let files;try{files=await productionFiles(scriptForRendering(doc,await projectSpeakerProfiles(this.env,m.project)),{workflowVersion:permit.version,revision:permit.revision,at:Math.max(Date.parse(doc.UpdatedAt)||Date.UTC(1980,0,1),this.workflow.stageAt())});}catch(error){const known=asApiError(error);if(known)throw rpcError(known.status,known.code);throw error;}this.workflow.validatePublish(m,await this.role(m),token,m.workflowVersion);return {...files,fingerprint:await fingerprintElements(values)};}
 async validateWorkflowPublish(m:Member,token:string){this.workflow.validatePublish(m,await this.role(m),token,m.workflowVersion);}
 async endWorkflowPublish(m:Member,token:string,saved:boolean){await this.workflow.endPublish(m,token,saved);if(saved)await this.sendAll({type:'workflow',workflow:this.workflow.state(),workflowRevision:this.workflow.revision()});}

 // Replays an immutable creation already authorized and reserved in D1, including on read/recovery.
 async connectorCreate(m:Member,opId:string,values:Record<string,string>,author:string,sub:string,at:number,managedNew=false,source='ChatGPT Work · creación de guion'){
  const role=await this.role(m);if(!role)throw rpcError(403,'project_not_authorized');
  if(!validateElements(values)||!/^[a-f0-9-]{36}$/.test(opId))throw rpcError(400,'invalid_creation');
  const digest=await hash(JSON.stringify(values)),receipt='create:'+opId;let status='accepted';
  this.ctx.storage.transactionSync(()=>{
   const old=this.ctx.storage.sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',receipt).toArray()[0];if(old){status=old.result===digest?'duplicate':'invalid';return;}
   this.workflow.ensureNoPublication();
   // Immutable reservation recovery is also allowed on reads. It never replaces existing elements.
   if(managedNew)this.workflow.initializeNew(m);
   if(!this.ctx.storage.sql.exec('SELECT key FROM elements LIMIT 1').toArray().length)for(const [key,value] of Object.entries(values))this.ctx.storage.sql.exec('INSERT INTO elements VALUES(?,?,1)',key,value);
   this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',opId,at,author,sub,'change',null,JSON.stringify([{key:'metadata',before:'Guion inexistente',after:JSON.parse(values.metadata!).Title,source}]));
   this.workflow.changed();this.ctx.storage.sql.exec('INSERT INTO receipts VALUES(?,?)',receipt,digest);
  });if(status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});return {status};
 }
 async alarm(){
  const storage=this.ctx.storage;
  const next=storage.transactionSync(()=>expireMarkdown(storage.sql));
  if(next)await storage.setAlarm(next);
 }
 async markdownStore(m:Member,raw:string,replace?:string,key?:PreviewRequest){
  const data:PreviewData=JSON.parse(raw);
  return this.patchResponse(async()=>{
   const role=await this.patchEditor(m),storage=this.ctx.storage;
   if(await storage.getAlarm()===null)await storage.setAlarm(Date.now()+lifetime);
   return storage.transactionSync(()=>{
    this.workflow.assert(role,m,'edit',data.workflowVersion??undefined);
    return saveMarkdown(storage.sql,m,data,replace,key);
   });
  });
 }
 async markdownLoad(m:Member,id:string,operation:string,key?:PreviewRequest){
  return this.patchResponse(async()=>{
   const role=await this.patchEditor(m);
   const sql=this.ctx.storage.sql,prior=consumedBy(sql,m,id);
   if(prior){
    if(prior!==operation)throw new ApiError(409,'preview_already_applied');
    const latest=sql.exec<{id:string}>("SELECT id FROM history WHERE kind='change' ORDER BY at DESC,rowid DESC LIMIT 1").toArray()[0];
    return {duplicate:true as const,current:latest?.id===operation};
   }
   const stored=loadMarkdown(sql,m,replayMarkdown(sql,m,key)?.id??id);
   this.workflow.assert(role,m,'edit',stored.data.workflowVersion??undefined);
   return {duplicate:false as const,digest:stored.digest,raw:JSON.stringify(stored.data)};
  });
 }
 async connectorImport(m:Member,opId:string,expected:string,values:Record<string,string>,metadata:Record<string,unknown>,initial:Record<string,string>,source="ChatGPT Work · importación Word",previewRef?:{id:string;digest:string}){
  const role=await this.role(m);if(!role||!canEdit(role))throw rpcError(403,'editor_required');
  if(!/^[a-f0-9-]{36}$/.test(opId)||!validateElements(values)||!validateElements(initial)||!(/^[a-f0-9]{64}$/.test(expected)))throw rpcError(400,'invalid_revision');
  const digest=await hash(JSON.stringify({values,metadata})),receipt=m.sub+':work-import:'+opId;
  const before=this.snapshot().values,current=Object.keys(before).length?before:Object.fromEntries(Object.entries(initial).map(([key,value])=>[key,{value,revision:0}]));
  const basis=JSON.stringify(activeElements(current)),fingerprint=await fingerprintElements(current);let status='invalid';
  this.ctx.storage.transactionSync(()=>{
   this.workflow.assert(role,m,'edit',m.workflowVersion);
   const seen=this.ctx.storage.sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',receipt).toArray()[0];
   if(seen){status=seen.result===digest&&(!previewRef||consumedBy(this.ctx.storage.sql,m,previewRef.id)===opId)?'duplicate':'invalid';return;}
   const latest=this.snapshot().values;if(Object.keys(latest).length&&JSON.stringify(activeElements(latest))!==basis){status='conflict';return;}
   if(this.ctx.storage.sql.exec('SELECT id FROM history WHERE id=? UNION SELECT id FROM patch_attempts WHERE id=?',opId,opId).toArray().length){status='invalid';return;}
   if(fingerprint!==expected){status='conflict';return;}
   this.numbering.assertIdentity(values.metadata);
   if(previewRef){
    try{consumeMarkdown(this.ctx.storage.sql,m,previewRef.id,previewRef.digest,opId);}
    catch(error){if(error instanceof ApiError)throw rpcError(error.status,error.code);throw error;}
   }
   // Preserve unreferenced elements for native clients and history, but replace layout atomically.
   for(const [key,entry] of Object.entries(current))this.ctx.storage.sql.exec('INSERT OR IGNORE INTO elements VALUES(?,?,?)',key,entry.value,entry.revision);
   const changes=[];for(const [key,value] of Object.entries(values))if(current[key]?.value!==value){
    changes.push({key,before:preview(current[key]?.value??''),after:preview(value),source});
    this.ctx.storage.sql.exec('INSERT INTO elements VALUES(?,?,?) ON CONFLICT(key) DO UPDATE SET value=excluded.value,revision=excluded.revision',key,value,(current[key]?.revision??0)+1);
   }
   // Keep the Markdown source label even when only provenance was imported.
   if(!changes.length&&source==='Importación Markdown · MCP')
    changes.push({key:'import_metadata',before:'',after:String(metadata.SourceFileName),source});
   this.ctx.storage.sql.exec('INSERT INTO import_metadata VALUES(1,?) ON CONFLICT(slot) DO UPDATE SET value=excluded.value',JSON.stringify(metadata));
   this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',opId,Date.now(),m.name,m.sub,'change',null,JSON.stringify(changes));
   this.workflow.changed();this.ctx.storage.sql.exec('INSERT INTO receipts VALUES(?,?)',receipt,digest);status='accepted';
  });
  if(status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});return {status,...this.snapshot()};
 }
 async connectorSnapshot(m:Member){if(!await this.role(m))throw rpcError(403,'project_not_authorized');await this.numbering.requireReadable(m);return this.snapshot();}
 async connectorRequestStatus(m:Member,opId:string){
  if(!await this.role(m))throw rpcError(403,'project_not_authorized');
  const entry=this.ctx.storage.sql.exec<{kind:string;at:number}>('SELECT kind,at FROM history WHERE id=? AND sub=?',opId,m.sub).toArray()[0];
  // History pagination must not make an older accepted request appear absent.
  return {requestId:opId,changeRegistered:entry?.kind==='change',registered:!!entry,kind:entry?.kind??null,at:entry?.at??null};
 }
 async connectorPatch(m:Member,opId:string,kind:'blocks'|'scene-heading'|'speaker',patches:unknown,initial:Record<string,string>,expected?:string,initialCharacters?:Script['Characters']){
  const role=await this.role(m);if(!role||!canEdit(role))throw rpcError(403,'editor_required');
  if(!/^[a-f0-9-]{36}$/.test(opId))throw rpcError(400,'invalid_changes');
  const digest='patch-v1:'+await hash(patchIdentity(kind,patches)),receipt=m.sub+':work:'+opId;
  const seen=this.ctx.storage.sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',receipt).toArray()[0];
  if(seen?.result.startsWith('patch-v1:')){this.workflow.assert(role,m,'edit',m.workflowVersion);return {status:seen.result===digest?'duplicate':'invalid',...this.snapshot()};}
  const snapshot=this.snapshot().values,current=Object.keys(snapshot).length?snapshot:Object.fromEntries(Object.entries(initial).map(([key,value])=>[key,{value,revision:0}]));
  let changes;
  try{changes=kind==='speaker'?speakerChange(current,patches):kind==='blocks'?blockChanges(current,patches):headingChanges(current,patches);}
  catch(error){if(error instanceof ApiError)throw rpcError(error.status,error.code);throw error;}
  // Legacy receipts are still compared using their original expanded representation.
  return this.connectorEdit(m,opId,changes,initial,digest,expected,kind==='speaker'?initialCharacters:undefined);
 }
 async connectorEdit(m:Member,opId:string,changes:{key:string;base:number;value:string}[],initial:Record<string,string>,requestDigest?:string,expected?:string,initialCharacters?:Script['Characters']){
  const role=await this.role(m);if(!role||!canEdit(role))throw rpcError(403,'editor_required');
  if(!/^[a-f0-9-]{36}$/.test(opId)||!validateElements(initial))throw rpcError(400,'invalid_changes');
  const legacyDigest=await hash(JSON.stringify(changes)),digest=requestDigest??legacyDigest,receipt=m.sub+':work:'+opId;
  const prior=this.snapshot().values,currentBasis=Object.keys(prior).length?prior:Object.fromEntries(Object.entries(initial).map(([key,value])=>[key,{value,revision:0}]));
  const basis=expected?JSON.stringify(activeElements(currentBasis)):null;
  const matchesExpected=!expected||await fingerprintElements(currentBasis)===expected;
  const speakers=initialCharacters?await projectSpeakerProfiles(this.env,m.project):[];
  let status='invalid';this.ctx.storage.transactionSync(()=>{
   this.workflow.assert(role,m,'edit',m.workflowVersion);
   const seen=this.ctx.storage.sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',receipt).toArray()[0];
   if(seen){status=seen.result===(seen.result.startsWith('patch-v1:')?digest:legacyDigest)?'duplicate':'invalid';return;}
   if(this.ctx.storage.sql.exec('SELECT id FROM history WHERE id=? UNION SELECT id FROM patch_attempts WHERE id=?',opId,opId).toArray().length){status='invalid';return;}
   let current=this.snapshot().values;
   if(!Object.keys(current).length)current=Object.fromEntries(Object.entries(initial).map(([key,value])=>[key,{value,revision:0}]));
   if(!matchesExpected||basis!==null&&JSON.stringify(activeElements(current))!==basis){status='conflict';return;}
   // A native collaborator may have removed this block after Work read it.
   const active=activeElements(current);if(changes.some(c=>!active[c.key])){status='conflict';return;}
   const result=applyElements(current,changes);status=result.status;if(status!=='accepted')return;
   if(initialCharacters){
    const source={Characters:initialCharacters,Identity:{ProjectId:m.project}};
    try{validatePatchBlocks(applyScript(source,current),applyScript(source,result.next),speakers);}
    catch(error){if(error instanceof ApiError)throw rpcError(error.status,error.code);throw error;}
   }
   this.numbering.assertIdentity(result.next.metadata?.value);
   // The initial snapshot and accepted edit commit together; failed edits initialize nothing.
   for(const [key,entry] of Object.entries(current))this.ctx.storage.sql.exec('INSERT OR IGNORE INTO elements VALUES(?,?,?)',key,entry.value,entry.revision);
   for(const c of changes)this.ctx.storage.sql.exec('INSERT INTO elements VALUES(?,?,?) ON CONFLICT(key) DO UPDATE SET value=excluded.value,revision=excluded.revision',c.key,c.value,c.base+1);
   const at=Date.now();
   this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',opId,at,m.name,m.sub,'change',null,JSON.stringify(changes.map(c=>({key:c.key,before:preview(current[c.key]?.value??''),after:preview(c.value),source:'ChatGPT Work'}))));
   saveConnectorChange(this.ctx.storage.sql,opId,{id:opId,at,author:m.name,kind:'change',
    entries:changes.map(c=>({key:c.key,before:current[c.key]?.value??null,after:c.value,beforeRevision:c.base,afterRevision:c.base+1}))});
   this.workflow.changed();this.ctx.storage.sql.exec('INSERT INTO receipts VALUES(?,?)',receipt,digest);
  });
  if(status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});
  return {status,...this.snapshot()};
 }
 async connectorComment(m:Member,id:string,target:string,text:string,kind:string){
  const role=await this.role(m);if(!role)throw rpcError(403,'project_not_authorized');
  if(!/^[a-f0-9-]{36}$/.test(id)||!['comment','note'].includes(kind)||!text.trim()||text.length>3000)throw rpcError(400,'invalid_comment');
  if(!this.ctx.storage.sql.exec('SELECT id FROM history WHERE id=? AND kind=?',target,'change').toArray().length)throw rpcError(404,'change_missing');
  const receipt=m.sub+':work-comment:'+id,digest=await hash(JSON.stringify({target,text,kind}));let status='accepted';
  this.ctx.storage.transactionSync(()=>{this.workflow.assert(role,m,'comment',m.workflowVersion);const old=this.ctx.storage.sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',receipt).toArray()[0];if(old){status=old.result===digest?'duplicate':'invalid';return;}
   this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',id,Date.now(),m.name,m.sub,kind,target,text.trim());this.ctx.storage.sql.exec('INSERT INTO receipts VALUES(?,?)',receipt,digest);
  });if(status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});return {status};
 }
 private async patchResponse<T>(run:()=>Promise<T>){
  try{return {ok:true as const,value:await run()};}
  catch(error){const known=asApiError(error);if(known)return {ok:false as const,error:{code:known.code,status:known.status,details:known.details}};throw error;}
 }
 private patchValues(initial:Record<string,string>){
  const current=this.snapshot().values;
  return Object.keys(current).length?current:Object.fromEntries(Object.entries(initial).map(([key,value])=>[key,{value,revision:0}]));
 }
 private async patchEditor(m:Member){
  const access=await this.role(m);
  if(!access||!canEdit(access))throw new ApiError(403,'editor_required');
  return access;
 }
 async structuralPreview(m:Member,source:Script,initial:Record<string,string>,hash:string,args:Record<string,unknown>,kind:string){return this.patchResponse(()=>this.makeStructuralPreview(m,source,initial,hash,args,kind));}
 private async makeStructuralPreview(m:Member,source:Script,initial:Record<string,string>,hash:string,args:Record<string,unknown>,kind:string){
  const role=await this.patchEditor(m), workflowVersion=this.workflow.state()?.version??null;
  this.workflow.assert(role,m,'edit',args.expectedWorkflowVersion);
  const current=this.patchValues(initial),basis=revisionBasis(current),fingerprint=await fingerprintElements(current);
  requirePatchBase(args,hash,fingerprint,workflowVersion);
  const speakers=await projectSpeakerProfiles(this.env,m.project);
  let result;
  if(kind==='restore')result=restorationPlan(this.ctx.storage.sql,String(args.changeId),source,current,speakers);
  else if(kind==='normalize'){
   const {operations,warnings}=normalizeVisuals(scriptForRendering(applyScript(source,current),speakers),args.labels as 'keep'|'simplify'|'remove',args.sceneId as string|undefined);
   result=operations.length?buildPatch(source,current,operations,true,speakers):{entries:[],operations:[],warnings:[],generatedIds:[],provenance:[]};
   result.warnings.push(...warnings.map(w=>JSON.stringify(w)));
  }else{
   if(speakers.length&&Array.isArray(args.operations)&&args.operations.some(op=>
      op?.op==='updateCharacter'||op?.op==='createCharacter'))
    throw new ApiError(409,'edit_project_character_in_catalog');
   result=buildPatch(source,current,args.operations,false,speakers);
  }
  const plan={...result,basis,hash,fingerprint,workflowVersion};
  return this.ctx.storage.transactionSync(()=>{
   this.workflow.assert(role,m,'edit',args.expectedWorkflowVersion);
   if((this.workflow.state()?.version??null)!==workflowVersion)throw new ApiError(409,'workflow_changed');
   if(revisionBasis(this.patchValues(initial))!==basis)throw new ApiError(409,'patch_conflict_read_again');
   return savePlan(this.ctx.storage.sql,m.sub,crypto.randomUUID(),plan,args.format==='entries',args.format==='summary',current.layout?.value);
  });
 }
 async structuralPreviewPage(m:Member,id:string,offset:number,records=false,summary=false){return this.patchResponse(()=>this.readStructuralPreviewPage(m,id,offset,records,summary));}
 private async readStructuralPreviewPage(m:Member,id:string,offset:number,records:boolean,summary:boolean){
  await this.patchEditor(m);
  const row=planRow(this.ctx.storage.sql,id);
  if(!row||row.actor!==m.sub||row.expires<=Date.now())throw new ApiError(404,'preview_missing_or_expired');
  return this.ctx.storage.transactionSync(()=>({previewId:id,documentId:m.document,hash:row.hash,fingerprint:row.fingerprint,workflowVersion:row.workflow_version,...(summary?summaryPage(this.ctx.storage.sql,id):reviewPage(this.ctx.storage.sql,id,offset,records))}));
 }
 async structuralHistory(m:Member,offset:number,changeId?:string){return this.patchResponse(()=>this.readStructuralHistory(m,offset,changeId));}
 private async readStructuralHistory(m:Member,offset:number,changeId?:string){
  if(!await this.role(m))throw new ApiError(403,'project_not_authorized');
  const sql=this.ctx.storage.sql;
  if(changeId){
   const text=connectorChangePage(sql,changeId,offset);
   if(text)return {changeId,recoverable:false,fullDetails:true,...text};
   const row=sql.exec<StoredPlan>('SELECT * FROM patch_plans WHERE request=?',changeId).toArray()[0];
   if(!row){
    const legacy=sql.exec('SELECT id,at,author,kind,target,text FROM history WHERE id=?',changeId).toArray()[0];
    if(!legacy)throw new ApiError(404,'change_missing');
    return {changeId,recoverable:false,...fragmentPage(legacy,offset)};
   }
   return {changeId,recoverable:true,savedHash:row.saved_hash,fingerprint:row.result_fingerprint,...planPage(sql,row.id,offset)};
  }
  const page=sql.exec<{sequence:number} & Record<string,SqlStorageValue>>(`SELECT h.rowid sequence,h.id,h.author,h.at,h.kind,h.target,
    CASE WHEN p.request IS NOT NULL THEN 1 ELSE 0 END AS recoverable,p.saved_hash
    FROM history h LEFT JOIN patch_plans p ON p.request=h.id WHERE (?=0 OR h.rowid<?) ORDER BY h.rowid DESC LIMIT 21`,offset,offset).toArray();
  return {entries:page.slice(0,20),nextOffset:page.length>20?page[19]!.sequence:null};
 }
 async structuralStatus(m:Member,requestId:string,previewId?:string){return this.patchResponse(()=>this.readStructuralStatus(m,requestId,previewId));}
 private async readStructuralStatus(m:Member,requestId:string,previewId?:string){
  if(!await this.role(m))throw new ApiError(403,'project_not_authorized');
  const published=await this.env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=? UNION ALL SELECT draft_hash AS hash FROM mcp_script_creations WHERE project_id=? AND document_id=? LIMIT 1')
    .bind(m.project,m.document,m.project,m.document).first<{hash:string}>();
  if(!published)throw new ApiError(404,'document_missing');
  const sql=this.ctx.storage.sql,attempt=sql.exec<{actor:string;plan:string;status:string}>('SELECT actor,plan,status FROM patch_attempts WHERE id=?',requestId).toArray()[0];
  if(attempt&&attempt.actor!==m.sub){if(previewId)throw new ApiError(409,'operation_id_reused');return {registered:false,state:'not_registered'};}
  if(attempt&&previewId&&attempt.plan!==previewId)throw new ApiError(409,'operation_id_reused');
  if(attempt?.status==='conflict')return {registered:false,state:'conflict'};
  const row=attempt&&planRow(sql,attempt.plan);
  if(row){
   const checkpoint=sql.exec<{hash:string;fingerprint:string}>('SELECT hash,fingerprint FROM drive_checkpoint WHERE slot=1').toArray()[0];
   const superseded=!row.saved_hash&&checkpoint?.hash===published.hash&&checkpoint.fingerprint!==row.result_fingerprint&&
    await fingerprintElements(this.snapshot().values)===checkpoint.fingerprint;
   return {registered:true,state:row.saved_hash?'saved_verified':superseded?'registered':row.save_error?'retryable_error':'pending_save',
    guardadoDrive:!!row.saved_hash,savedHash:row.saved_hash,fingerprint:row.result_fingerprint,error:row.save_error,
    superseded};
  }
  const legacy=sql.exec<{kind:string}>('SELECT kind FROM history WHERE id=? AND sub=?',requestId,m.sub).toArray()[0];
  if(legacy&&previewId)throw new ApiError(409,'operation_id_reused');
  return {registered:!!legacy,state:legacy?'registered':'not_registered'};
 }
 async structuralSaveError(m:Member,request:string,code:string){
  if(!await this.role(m))return;
  this.ctx.storage.sql.exec('UPDATE patch_plans SET save_error=? WHERE request=? AND actor=? AND saved_hash IS NULL',code,request,m.sub);
 }
 async structuralApply(m:Member,requestId:string,previewId:string,source:Script,initial:Record<string,string>,hash:string,reviewReceipt?:string){return this.patchResponse(()=>this.applyStructuralPreview(m,requestId,previewId,source,initial,hash,reviewReceipt));}
 private async applyStructuralPreview(m:Member,requestId:string,previewId:string,source:Script,initial:Record<string,string>,hash:string,reviewReceipt?:string){
  const role=await this.patchEditor(m);
  const sql=this.ctx.storage.sql,seen=await this.readStructuralStatus(m,requestId,previewId);
  if(seen.state==='conflict')throw new ApiError(409,'patch_conflict_read_again');
  if(seen.registered)return {status:'duplicate',patchWorkflowVersion:null,...this.snapshot()};
  const row=planRow(sql,previewId);
  if(!row||row.actor!==m.sub||row.expires<=Date.now())throw new ApiError(404,'preview_missing_or_expired');
  if(!sql.exec('SELECT 1 FROM patch_review WHERE id=? AND (fragment_next=-1 OR record_next=-1)',previewId).toArray().length&&!summaryReviewed(sql,previewId))
   throw new ApiError(409,'preview_review_incomplete');
  if(row.request)throw new ApiError(409,'preview_already_applied');
  this.workflow.assert(role,m,'edit',row.workflow_version??undefined);
  if((this.workflow.state()?.version??null)!==row.workflow_version)throw new ApiError(409,'workflow_changed');
  const current=this.patchValues(initial),basis=revisionBasis(current),fingerprint=await fingerprintElements(current);
  const plan=planData(sql,previewId);
  if(!plan.entries.some(e=>e.before!==e.after))throw new ApiError(409,'patch_has_no_changes');
  const next=nextValues(current,plan.entries);
  let after:string|null=null;
  if(basis===row.basis&&fingerprint===row.fingerprint&&hash===row.hash&&
     plan.entries.every(e=>(current[e.key]?.revision??0)===e.beforeRevision)){
   if(new TextEncoder().encode(JSON.stringify(next)).length>5.5*1024*1024)throw new ApiError(413,'collaboration_snapshot_too_large');
   const speakers=await projectSpeakerProfiles(this.env,m.project);
   if(speakers.length)validatePatchBlocks(applyScript(source,current),applyScript(source,next),speakers);
   after=await fingerprintElements(next);
  }
  const lock=crypto.randomUUID(),db=this.env.DB;
  await db.prepare(`INSERT INTO api_document_locks VALUES(?,?,?,unixepoch()+300)
   ON CONFLICT(project_id,document_id) DO UPDATE SET owner=excluded.owner,expires_at=excluded.expires_at
   WHERE expires_at<=unixepoch()`).bind(m.project,m.document,lock).run();
  if((await db.prepare('SELECT owner FROM api_document_locks WHERE project_id=? AND document_id=?')
    .bind(m.project,m.document).first<{owner:string}>())?.owner!==lock)throw new ApiError(409,'document_busy_retry_same_request');
  let status:string;
  try{
  const published=await this.env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=?').bind(m.project,m.document).first<{hash:string}>();
  status=this.ctx.storage.transactionSync(()=>{
   const attempt=sql.exec<{actor:string;plan:string;status:string}>('SELECT actor,plan,status FROM patch_attempts WHERE id=?',requestId).toArray()[0];
   if(attempt){
    if(attempt.actor!==m.sub||attempt.plan!==previewId)return 'invalid';
    return attempt.status==='accepted'?'duplicate':attempt.status;
   }
   if(sql.exec('SELECT id FROM history WHERE id=?',requestId).toArray().length)return 'invalid';
   const available=planRow(sql,previewId);
   if(!available||available.expires<=Date.now())return 'expired';
   if(available.request)return 'consumed';
   const ack=sql.exec<{receipt:string}>('SELECT receipt FROM patch_review_receipts WHERE id=?',previewId).toArray()[0];
   if(ack&&ack.receipt!==reviewReceipt)throw new ApiError(409,'preview_review_receipt_required');
   this.workflow.assert(role,m,'edit',row.workflow_version??undefined);
   if((this.workflow.state()?.version??null)!==row.workflow_version)throw new ApiError(409,'workflow_changed');
   const latest=this.patchValues(initial);
   // Active revisions prevent ABA and rebasing over native edits. Retired revisions
   // matter too when a reversal reactivates a tombstone.
   const revisionsMatch=plan.entries.every(e=>(latest[e.key]?.revision??0)===e.beforeRevision);
   if(!after||!revisionsMatch||revisionBasis(latest)!==basis||published&&published.hash!==row.hash){
    sql.exec('INSERT INTO patch_attempts VALUES(?,?,?,?)',requestId,m.sub,previewId,'conflict');return 'conflict';
   }
   if(!sql.exec('SELECT key FROM elements LIMIT 1').toArray().length)
    for(const [key,entry] of Object.entries(latest))sql.exec('INSERT INTO elements VALUES(?,?,?)',key,entry.value,entry.revision);
   for(const entry of plan.entries){
    if(entry.before===entry.after)continue;
    const value=next[entry.key];
    if(value)sql.exec('INSERT INTO elements VALUES(?,?,?) ON CONFLICT(key) DO UPDATE SET value=excluded.value,revision=excluded.revision',
     entry.key,value.value,value.revision);
   }
   const restore=plan.operations[0] as {op:string;requestId?:string}|undefined;
   sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',requestId,Date.now(),m.name,m.sub,'change',restore?.op==='restore'?restore.requestId!:null,
    JSON.stringify([{key:'layout',before:'',after:'Edición estructural · '+plan.entries.length+' elementos',source:'Infinity Script MCP'}]));
   this.workflow.changed();
   sql.exec('INSERT INTO patch_attempts VALUES(?,?,?,?)',requestId,m.sub,previewId,'accepted');
   sql.exec('UPDATE patch_plans SET request=?,result_fingerprint=? WHERE id=?',requestId,after,previewId);
   return 'accepted';
  });
  }finally{
   await db.prepare('DELETE FROM api_document_locks WHERE project_id=? AND document_id=? AND owner=?')
    .bind(m.project,m.document,lock).run();
  }
  if(status==='conflict')throw new ApiError(409,'patch_conflict_read_again');
  if(status==='invalid')throw new ApiError(409,'operation_id_reused');
  if(status==='expired')throw new ApiError(404,'preview_missing_or_expired');
  if(status==='consumed')throw new ApiError(409,'preview_already_applied');
  if(status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});
  return {status,patchWorkflowVersion:row.workflow_version,...this.snapshot()};
 }
 constructor(ctx:DurableObjectState,env:Env){super(ctx,env);this.workflow=new WorkflowStore(ctx,env);this.numbering=new EpisodeRoom(ctx,env,this.workflow);setupPatchStorage(ctx.storage.sql);setupMarkdown(ctx.storage.sql);ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS import_metadata(slot INTEGER PRIMARY KEY,value TEXT NOT NULL)');ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS drive_checkpoint(slot INTEGER PRIMARY KEY,hash TEXT NOT NULL,fingerprint TEXT NOT NULL,at INTEGER NOT NULL)');ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS elements(key TEXT PRIMARY KEY,value TEXT NOT NULL,revision INTEGER NOT NULL)');ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS history(id TEXT PRIMARY KEY,at INTEGER NOT NULL,author TEXT NOT NULL,sub TEXT NOT NULL,kind TEXT NOT NULL,target TEXT,text TEXT NOT NULL)');ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS receipts(id TEXT PRIMARY KEY,result TEXT NOT NULL)');}
 async structuralFingerprintRequired(m:Member){
  if(!await this.role(m))throw new ApiError(403,'project_not_authorized');
  return !!this.ctx.storage.sql.exec('SELECT request FROM patch_plans WHERE request IS NOT NULL LIMIT 1').toArray().length;
 }
 async checkDriveSave(m:Member,fingerprint:string,raw:string):Promise<string|null>{const access=await this.role(m);if(!access||!canEdit(access))return null;const values=this.snapshot().values;return raw.length<=5*1024*1024&&Object.keys(values).length>0?publicationFingerprint(raw,values,m.project,m.document,fingerprint):null;}
 async confirmDriveSave(m:Member,fingerprint:string,hash:string){const access=await this.role(m);if(!access||!canEdit(access)||!/^[a-f0-9]{64}$/.test(fingerprint))return;const row=await this.env.DB.prepare('SELECT hash,updated_at FROM api_documents WHERE project_id=? AND document_id=?').bind(m.project,m.document).first<{hash:string;updated_at:number}>();if(!row||row.hash!==hash)return;this.ctx.storage.sql.exec('INSERT INTO drive_checkpoint VALUES(1,?,?,?) ON CONFLICT(slot) DO UPDATE SET hash=excluded.hash,fingerprint=excluded.fingerprint,at=excluded.at',hash,fingerprint,row.updated_at);this.ctx.storage.sql.exec('UPDATE patch_plans SET saved_hash=?,save_error=NULL WHERE result_fingerprint=? AND saved_hash IS NULL',hash,fingerprint);await this.sendAll({type:'drive',drive:{hash,fingerprint,at:row.updated_at}});}
 async role(m:Member){const u=await this.env.DB.prepare("SELECT u.role,pp.role assigned FROM users u JOIN sessions s ON s.user_sub=u.sub LEFT JOIN project_permissions pp ON pp.project_id=? AND pp.user_sub=u.sub WHERE u.sub=? AND u.active=1 AND s.token_hash=? AND s.expires_at>unixepoch()").bind(m.project,m.sub,m.sessionHash).first<{role:Role;assigned:Role|null}>();return u?projectRole(u.role,u.assigned):null;}
 snapshot(){const values:Elements={};for(const r of this.ctx.storage.sql.exec<{key:string;value:string;revision:number}>('SELECT * FROM elements'))values[r.key]={value:r.value,revision:r.revision};return {values,workflow:this.workflow.state(),workflowRevision:this.workflow.revision(),importMetadata:this.ctx.storage.sql.exec<{value:string}>('SELECT value FROM import_metadata WHERE slot=1').toArray()[0]?.value??null,drive:this.ctx.storage.sql.exec<{hash:string;fingerprint:string;at:number}>('SELECT hash,fingerprint,at FROM drive_checkpoint WHERE slot=1').toArray()[0]??null,history:this.ctx.storage.sql.exec('SELECT * FROM history ORDER BY at DESC,rowid DESC LIMIT 100').toArray()};}
 async sendAll(value:unknown){const text=JSON.stringify(value);for(const s of this.ctx.getWebSockets())try{if(await this.role(s.deserializeAttachment() as Member))s.send(text);else s.close(1008,'Access revoked');}catch{}}
 async presence(){const members=[];for(const s of this.ctx.getWebSockets()){const m=s.deserializeAttachment() as Member;if(await this.role(m))members.push({sub:m.sub,name:m.name});}await this.sendAll({type:'presence',members});}
 async fetch(request:Request){if(request.headers.get('Upgrade')?.toLowerCase()!=='websocket')return new Response('WebSocket required',{status:426});if(this.ctx.getWebSockets().length>=12)return new Response('Full',{status:429});const m:Member=JSON.parse(request.headers.get('x-script-member')!);if(!await this.role(m))return new Response('Denied',{status:403});try{await this.numbering.requireReadable(m);}catch{return new Response('Renumbering checkpoint pending',{status:409});}const pair=new WebSocketPair();this.ctx.acceptWebSocket(pair[1]);pair[1].serializeAttachment(m);pair[1].send(JSON.stringify({type:'snapshot',...this.snapshot()}));await this.presence();return new Response(null,{status:101,webSocket:pair[0]});}
 async webSocketMessage(socket:WebSocket,raw:string|ArrayBuffer){try{await this.receive(socket,raw);}catch(error){error=asApiError(error)??error;if(error instanceof ApiError){let opId:unknown;try{opId=JSON.parse(String(raw)).opId;}catch{}socket.send(JSON.stringify({type:'ack',opId,status:'forbidden',error:error.code,...this.snapshot()}));return;}throw error;}}
 async receive(socket:WebSocket,raw:string|ArrayBuffer){if(typeof raw!=='string'||raw.length>5000000){socket.close(1009,'Too large');return;}const m=socket.deserializeAttachment() as Member,role=await this.role(m);if(!role){socket.close(1008,'Access revoked');return;}let op:any;try{op=JSON.parse(raw);}catch{return;}if(!op||typeof op!=='object'||Array.isArray(op))return;if(op.type==='refresh'){await this.numbering.requireReadable(m);socket.send(JSON.stringify({type:'snapshot',...this.snapshot()}));return;}
  if(typeof op.opId!=='string'||!/^[a-f0-9-]{36}$/.test(op.opId))return;
  const actor={...m,workflowVersion:op.workflowVersion};
  const fingerprint=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(raw)))).map(v=>v.toString(16).padStart(2,'0')).join('');const receipt=m.sub+':'+op.opId;const seen=this.ctx.storage.sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',receipt).toArray()[0];if(seen){if(['init','edit','comment'].includes(op.type))this.workflow.assert(role,actor,op.type==='comment'?'comment':'edit',op.workflowVersion);socket.send(JSON.stringify({type:'ack',opId:op.opId,status:seen.result===fingerprint?'duplicate':'invalid',...this.snapshot()}));return;}
  let status='invalid';this.ctx.storage.transactionSync(()=>{
   const current=this.snapshot().values;
   if(['init','edit','comment'].includes(op.type))this.workflow.assert(role,actor,op.type==='comment'?'comment':'edit',op.workflowVersion);
   if(op.type==='init'&&!canEdit(role))status='forbidden';
   if(op.type==='init'&&canEdit(role)&&validateElements(op.values)){if(Object.keys(current).length===0){for(const [key,value] of Object.entries(op.values))this.ctx.storage.sql.exec('INSERT INTO elements VALUES(?,?,1)',key,value);status='accepted';}else status='exists';}
   if(op.type==='edit'&&canEdit(role)&&!this.ctx.storage.sql.exec('SELECT id FROM patch_attempts WHERE id=?',op.opId).toArray().length){const result=applyElements(current,op.changes);status=result.status;
    if(status==='accepted'&&op.structureVersion!==1&&op.changes.some((c:any)=>managedValue(c.key,current[c.key]?.value)||managedValue(c.key,c.value)))status='client_upgrade_required';
    if(status==='accepted'){this.numbering.assertIdentity(result.next.metadata?.value);for(const c of op.changes)this.ctx.storage.sql.exec('INSERT INTO elements VALUES(?,?,?) ON CONFLICT(key) DO UPDATE SET value=excluded.value,revision=excluded.revision',c.key,c.value,c.base+1);this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',op.opId,Date.now(),m.name,m.sub,'change',null,JSON.stringify(op.changes.map((c:any)=>({key:c.key,before:preview(current[c.key]?.value??''),after:preview(c.value)}))));}}
   if(op.type==='comment'&&capabilities(role,m.sub,this.workflow.state()).comment&&typeof op.target==='string'&&typeof op.text==='string'&&op.text.trim().length>0&&op.text.length<=3000&&['comment','note'].includes(op.kind)&&this.ctx.storage.sql.exec('SELECT id FROM history WHERE id=? AND kind=?',op.target,'change').toArray().length){this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',op.opId,Date.now(),m.name,m.sub,op.kind,op.target,op.text.trim());status='accepted';}
   if(status==='accepted'&&['init','edit'].includes(op.type))this.workflow.changed();
   if(status==='accepted'||status==='exists')this.ctx.storage.sql.exec('INSERT INTO receipts VALUES(?,?)',receipt,fingerprint);
  });socket.send(JSON.stringify({type:'ack',opId:op.opId,status,...this.snapshot()}));if(status==='accepted')await this.sendAll({type:'snapshot',...this.snapshot()});
 }
 async webSocketClose(s:WebSocket,code:number){try{s.close(code);}catch{}await this.presence();}
 async webSocketError(s:WebSocket){try{s.close(1011);}catch{}await this.presence();}
}
