
import {auditStatement,type User} from './administration';
import {ApiError,asApiError,hash,projectRole} from './security';
import {auditNumbering,numberingPlan,transformEpisode,validIdentity,UUID,digest,sceneNumber,episodeFileStem,type EpisodeRow,type Mapping,type NumberBasis} from './episode-number-model';
import {episodeDrive,NumberDriveError,wordNumberingProblems} from './episode-drive';

type Original={hash:string;cgs:string};
type Plan=ReturnType<typeof numberingPlan>&{updateScenes:boolean;original?:Record<string,Original>};
type Preview={id:string; actor:string; season:number; expires:number; catalog:string; plan:string; reviewed:number; receipt:string|null; restore_of:string|null};
type Operation={id:string; preview:string; actor:string; actor_name:string; created:number; state:string; retry_at:number|null; error:string|null};
type Item={document:string; position:number; basis:string; staged:string|null; finished:number};
const prefix='episode_number_';
export const episodeNumberActions=['preview_episode_renumber','apply_episode_renumber','episode_renumber_status','restore_episode_renumber','validate_season_numbering','resume_episode_renumber','cancel_episode_renumber'] as const;

function id(value:unknown,code='invalid_identifier'){
 if(typeof value!=='string'||!UUID.test(value))throw new ApiError(400,code);
 return value;
}
function season(value:unknown){
 if(!Number.isSafeInteger(value)||Number(value)<1||Number(value)>99)throw new ApiError(400,'invalid_season');
 return value as number;
}
function index(value:unknown){
 if(value===undefined)return 0;
 if(!Number.isSafeInteger(value)||Number(value)<0)throw new ApiError(400,'invalid_cursor');
 return value as number;
}
function problem(error:unknown,documentId?:string) {
 const known=asApiError(error);
 const code=known?.code??'episode_operation_transport_or_storage';
 const category=code.includes('drive')?'publication':known?.status===403?'authorization':
  known?.status===409?'concurrency':known?.status===400?'validation':'transport';
 return {documentId,code,category};
}
export const mutatesNumbering=(name:string)=>['apply_episode_renumber','resume_episode_renumber','cancel_episode_renumber'].includes(name);
export const episodeNumberTools=episodeNumberActions.map((name,i)=>{
 const projectId={type:'string',pattern:UUID.source}, requestId=projectId, previewId=projectId, integer={type:'integer',minimum:0};
 const mappings={type:'array',maxItems:500,items:{type:'object',properties:{documentId:projectId,expectedEpisode:{type:'string'},newEpisode:{type:'string'},expectedHash:{type:'string',pattern:digest.source},expectedFingerprint:{type:'string',pattern:digest.source},expectedWorkflowVersion:integer},required:['documentId','expectedEpisode','newEpisode'],additionalProperties:false}};
 const common={projectId}, flags={updateExtras:{type:'boolean'},updateSceneNumbers:{type:'boolean'},updateDriveMetadata:{type:'boolean',const:true},dryRun:{type:'boolean',const:true}};
 const specs=[
  ['Prepara un plan sin editar guiones. Indica temporada y mappings o shift. Para revisar, envía previewId y cada nextCursor en orden. Aplica solo con el reviewReceipt final.',{...common,season:integer,mappings,shift:{type:'object',properties:{start:integer,end:integer,by:{type:'integer'}},required:['start','end','by']},previewId,cursor:integer,...flags},['projectId']],
  ['Confirma un plan revisado. Usa un UUID único. Si devuelve canResume, avanza con resume_episode_renumber. No vuelvas a crear la operación al perder la respuesta.',{...common,previewId,reviewReceipt:{type:'string'},requestId},['projectId','previewId','reviewReceipt','requestId']],
  ['Consulta una operación por requestId, o el historial reciente por temporada. No descarga guiones.',{...common,requestId,season:integer,cursor:integer},['projectId']],
  ['Prepara la reversión de una operación completa. Requiere que las revisiones no hayan cambiado. Revisa con preview_episode_renumber y confirma con una solicitud nueva.',{...common,requestId},['projectId','requestId']],
  ['Audita la numeración. Usa verifyPublished y nextCursor para cotejar los archivos de cada capítulo.',{...common,season:integer,intentionalGaps:{type:'array',items:integer},verifyPublished:{type:'boolean'},cursor:integer},['projectId','season']],
  ['Avanza un paso de una operación durable existente. Consulta estado y respeta retryAt. Reutiliza requestId.',{...common,requestId},['projectId','requestId']],
  ['Cancela antes del cambio de catálogo y libera las salas por pasos. Tras el cambio, termina la publicación y prepara una reversión.',{...common,requestId},['projectId','requestId']]
 ] as const;
 const [description,properties,required]=specs[i]!;
 return {name,description,inputSchema:{type:'object',properties,required,additionalProperties:false},
  annotations:{readOnlyHint:!mutatesNumbering(name),destructiveHint:mutatesNumbering(name),idempotentHint:mutatesNumbering(name)}};
});

export async function runEpisodeNumbering(env:Env,user:User,sessionHash:string,action:string,args:Record<string,unknown>,http:typeof fetch){
 const project=id(args.projectId),db=env.DB;
 const projectRow=await db.prepare('SELECT p.drive_folder_id,pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?').bind(user.sub,project).first<{drive_folder_id:string|null;role:User['role']|null}>();
 const role=projectRow?projectRole(user.role,projectRow.role):null;
 if(!role)throw new ApiError(403,'project_not_authorized');
 if(action!=='validate_season_numbering'&&role!=='administrator')throw new ApiError(403,'administrator_required');
 const folder=projectRow!.drive_folder_id;
 if(!folder)throw new ApiError(409,'project_storage_missing');
 const q=(s:string,...params:unknown[])=>db.prepare(s).bind(...params);
 const catalog=async (s:number)=>(await q('SELECT * FROM episode_number_catalog WHERE project_id=? AND season=? ORDER BY document_id',project,s).all<EpisodeRow>()).results;
 const findPreview=(key:string)=>q('SELECT * FROM '+prefix+'previews WHERE project_id=? AND id=?',project,key).first<Preview>();
 const findOp=(key:string)=>q('SELECT * FROM '+prefix+'operations WHERE project_id=? AND id=?',project,key).first<Operation>();
 const items=async (key:string)=>(await q('SELECT document,position,basis,staged,finished FROM '+prefix+'items WHERE project_id=? AND operation=? ORDER BY position',project,key).all<Item>()).results;
 const room=(doc:string)=>env.SCRIPT_ROOMS.getByName(project+':'+doc);
 const member=(doc:string)=>({sub:user.sub,name:user.display_name,sessionHash,project,document:doc});
 const checkSession=()=>q("SELECT 1 FROM users u JOIN sessions s ON u.sub=s.user_sub WHERE u.sub=? AND u.active=1 AND u.role='administrator' AND s.token_hash=? AND s.expires_at>unixepoch()",user.sub,sessionHash).first();
 async function recordPreview(rows:EpisodeRow[],s:number,plan:Plan,restore:string|null){
  const key=crypto.randomUUID(),expires=Date.now()+30*60000;
  await db.batch([
   q('DELETE FROM episode_number_reviewed WHERE project_id=? AND preview IN (SELECT id FROM episode_number_previews p WHERE p.project_id=? AND p.expires<? AND NOT EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=p.project_id AND o.preview=p.id))',project,project,Date.now()),
   q('DELETE FROM episode_number_previews WHERE project_id=? AND expires<? AND NOT EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=? AND o.preview=episode_number_previews.id)',project,Date.now(),project),
   q('INSERT INTO episode_number_previews(project_id,id,actor,season,expires,catalog,plan,restore_of) VALUES(?,?,?,?,?,?,?,?)',project,key,user.sub,s,expires,JSON.stringify(rows),JSON.stringify(plan),restore)
  ]);
  return {previewId:key,expiresAt:expires,affected:plan.mappings.length,
   mappings:plan.mappings.map(m=>({documentId:m.documentId,title:m.title,category:m.category,from:m.from,to:m.to,baseHash:m.hash})),
   collisions:plan.errors.filter(e=>e.code==='episode_collision'),warnings:plan.warnings,errors:plan.errors,nextCursor:plan.errors.length?null:0};
 }
 async function review(key:string,cursor:number){
  const p=await findPreview(key);
  if(!p||p.actor!==user.sub)throw new ApiError(404,'episode_preview_missing');
  if(p.expires<=Date.now())throw new ApiError(409,'episode_preview_expired');
  const plan=JSON.parse(p.plan) as Plan;
  if(plan.errors.length)throw new ApiError(409,'episode_preview_has_errors');
  const position=Math.floor(cursor/10000), offset=cursor%10000,m=plan.mappings[position];
  if(!m)throw new ApiError(400,'invalid_cursor');
  const progress=p.reviewed;
  if(cursor>progress)throw new ApiError(409,'episode_review_out_of_order');
  const current=(await catalog(p.season)).find(r=>r.document_id===m.documentId);
  if(current?.hash!==m.hash||current.episode!==m.from)throw new ApiError(409,'episode_number_basis_changed');
  const drive=await episodeDrive(env,http),old=await drive.read(m.cgs,m.hash);
  validIdentity(old.doc,project,m);
  const basis=await room(m.documentId).numberingProbe(member(m.documentId),old.raw);
  if(m.expectedFingerprint!==undefined&&basis.fingerprint!==m.expectedFingerprint||
     m.expectedWorkflowVersion!==undefined&&basis.version!==m.expectedWorkflowVersion)throw new ApiError(409,'episode_number_basis_changed');
  const reviewed=await q('SELECT basis FROM episode_number_reviewed WHERE project_id=? AND preview=? AND position=?',project,key,position).first<{basis:string}>();
  const base: NumberBasis={...m,...basis};
  if(reviewed&&reviewed.basis!==JSON.stringify(base))throw new ApiError(409,'episode_number_basis_changed');
  const original=plan.original?.[m.documentId];
  const {changes}=transformEpisode(old.doc,m,plan.updateScenes,p.expires,original?(await drive.read(original.cgs,original.hash)).doc:undefined);
  const specialNumbers=old.doc.Scenes.flatMap((s:Record<string,unknown>,i:number)=>{
   const fixed=typeof s.DisplayNumber==='string'&&s.DisplayNumber.includes('.')&&!changes.some(c=>c.sceneId===s.Id);
   return fixed?[{sceneId:s.Id,number:sceneNumber(old.doc,s,i)}]:[];
  });
  const page=changes.slice(offset,offset+20),lastInDoc=offset+20>=changes.length,last=lastInDoc&&position+1===plan.mappings.length;
  const next=last?null:lastInDoc?(position+1)*10000:cursor+20;
  const receipt=last?p.receipt??crypto.randomUUID():null;
  if(cursor===progress&&!p.receipt)await db.batch([
   q('INSERT OR IGNORE INTO episode_number_reviewed VALUES(?,?,?,?)',project,key,position,JSON.stringify(base)),
   q('UPDATE episode_number_previews SET reviewed=?,receipt=? WHERE project_id=? AND id=? AND reviewed=? AND receipt IS NULL',next??cursor,receipt,project,key,cursor)
  ]);
  const stem=episodeFileStem(m.season,m.to,m.title);
  return {previewId:key,expiresAt:p.expires,document:{...base,sceneCount:old.doc.Scenes.length,
   blockCount:old.doc.Scenes.reduce((n:number,s:{Blocks:unknown[]})=>n+s.Blocks.length,0)},sceneChanges:page,
   referencesAffected:changes.length,drive:{priorCgsId:m.cgs,priorWordId:m.word,revisionPolicy:'immutable',editable:stem+'.cgs.json',word:stem+'.docx',
    ...(basis.stage==='final'?{pdf:stem+'.pdf',markdown:stem+'.md'}:{})},
   nextCursor:next,reviewReceipt:receipt,warnings:plan.warnings,retainedSpecialNumbers:offset===0?specialNumbers.slice(0,100):[],errors:[]};
 }
 async function status(op:Operation){
  const all=await items(op.id),error=op.error?JSON.parse(op.error):null;
  const advanced=op.state==='committed'||op.state==='complete',complete=op.state==='complete';
  const canResume=!['complete','canceled'].includes(op.state),cursor=index(args.cursor);
  return {requestId:op.id,correlationId:op.id,previewId:op.preview,state:op.state,createdAt:op.created,
   changesRegistered:advanced,guardadoDrive:complete,retryAt:op.retry_at,
   canResume,canCancel:op.state==='staging',nextAction:canResume?'resume_episode_renumber':complete?'validate_season_numbering':null,
   staged:all.filter(i=>i.staged).length,processed:all.filter(i=>i.finished).length,pending:all.filter(i=>!i.finished).length,errors:error?[error]:[],
   nextCursor:cursor+50<all.length?cursor+50:null,
   documents:all.slice(cursor,cursor+50).map(i=>{const b=JSON.parse(i.basis),s=i.staged?JSON.parse(i.staged):null;
    return {documentId:i.document,from:b.from,to:b.to,state:error?.documentId===i.document?'error':op.state==='canceled'?'canceled':i.finished?(advanced?'verified':'released'):s?'staged':'pending',
     ...(advanced&&s?{hash:s.hash,fingerprint:s.fingerprint,editable:'https://drive.google.com/file/d/'+s.cgs+'/view',word:'https://drive.google.com/file/d/'+s.word+'/view'}:{})};})};
 }
 async function commit(op:Operation){
  if(!await checkSession())throw new ApiError(403,'administrator_required');
  // Slots are vacated inside this batch. No reader can observe interim reservation keys.
  const match='i.project_id=? AND i.operation=?';
  const staged=(field:string)=>"json_extract(i.staged,'$."+field+"')";
  const basis=(field:string)=>"json_extract(i.basis,'$."+field+"')";
  const statements=[
   q("UPDATE episode_number_operations SET state='committing' WHERE project_id=? AND id=? AND state='staging' AND EXISTS(SELECT 1 FROM users u JOIN sessions s ON u.sub=s.user_sub WHERE u.sub=? AND u.active=1 AND u.role='administrator' AND s.token_hash=? AND s.expires_at>unixepoch())",project,op.id,user.sub,sessionHash),
   q("UPDATE mcp_script_creations SET episode_key='!renumber:'||document_id WHERE project_id=? AND document_id IN (SELECT document FROM episode_number_commit_items WHERE project_id=? AND operation=?)",project,project,op.id),
   q("INSERT INTO production_deliveries SELECT i.project_id,i.document,"+staged('delivery.key')+','+basis('version')+','+basis('revision')+'+1,'+
    ['hash','fingerprint','delivery.profile','delivery.exporter','cgs','word','delivery.pdf','delivery.markdown','delivery.wordHash','delivery.pdfHash','delivery.markdownHash'].map(staged).join(',')+
    ",i.actor,i.created,i.operation FROM episode_number_commit_items i WHERE "+match+" AND "+staged('delivery.key')+" IS NOT NULL",project,op.id),
   q("UPDATE api_documents AS d SET hash="+staged('hash')+",cgs_id="+staged('cgs')+",word_id="+staged('word')+
    ",updated_at=i.created/1000 FROM episode_number_commit_items i WHERE "+match+" AND d.project_id=i.project_id AND d.document_id=i.document",project,op.id),
   q("UPDATE document_details AS m SET hash="+staged('hash')+",episode="+basis('to')+
    " FROM episode_number_commit_items i WHERE "+match+" AND m.project_id=i.project_id AND m.document_id=i.document",project,op.id),
   q("UPDATE episode_number_operations SET state='committed' WHERE project_id=? AND id=? AND state='committing'",project,op.id),
   auditStatement(env,user.sub,'episode.renumbered',op.id)
  ];
  try{
   const result=await db.batch(statements);
   if(result[0]?.meta.changes!==1)throw new ApiError(409,'episode_operation_state_changed');
  }catch(error){if(/episode_number_basis_changed|script_identity_exists|UNIQUE constraint/.test(String(error)))throw new ApiError(409,'episode_number_basis_changed');throw error;}
 }
 async function advance(op:Operation){
  if(op.state==='complete'||op.state==='canceled'||op.retry_at&&op.retry_at>Date.now())return status(op);
  const all=await items(op.id);
  const item=op.state==='staging'?all.find(i=>!i.staged):all.find(i=>!i.finished);
  try{
   if(!await checkSession())throw new ApiError(403,'administrator_required');
   if(op.state==='canceling'){
    if(item){await room(item.document).numberingCancel(member(item.document),op.id);
     await q('UPDATE episode_number_items SET finished=1 WHERE project_id=? AND operation=? AND document=?',project,op.id,item.document).run();}
    else await q("UPDATE episode_number_operations SET state='canceled' WHERE project_id=? AND id=?",project,op.id).run();
   }else if(op.state==='staging'){
    if(!item)await commit(op);
    else{
     const p=(await findPreview(op.preview))!,plan=JSON.parse(p.plan) as Plan,b=JSON.parse(item.basis) as NumberBasis;
     const drive=await episodeDrive(env,http),old=await drive.read(b.cgs,b.hash),original=plan.original?.[b.documentId];
     validIdentity(old.doc,project,b);
     const {doc}=transformEpisode(old.doc,b,plan.updateScenes,op.created,original?(await drive.read(original.cgs,original.hash)).doc:undefined);
     const raw=JSON.stringify(doc,null,2);
     const fingerprint=await room(item.document).numberingPrepare(member(item.document),op.id,b,old.raw,raw);
     const staged=await drive.files(project,folder!,b,doc,raw,op.created,fingerprint);
     await q('UPDATE episode_number_items SET staged=? WHERE project_id=? AND operation=? AND document=?',JSON.stringify(staged),project,op.id,item.document).run();
    }
   }else if(op.state==='committed'){
    if(!item)await q("UPDATE episode_number_operations SET state='complete' WHERE project_id=? AND id=?",project,op.id).run();
    else{
     const s=JSON.parse(item.staged!),drive=await episodeDrive(env,http);
     const {raw}=await drive.read(s.cgs,s.hash);
     await room(item.document).numberingComplete(member(item.document),op.id,raw);
     await q('UPDATE episode_number_items SET finished=1 WHERE project_id=? AND operation=? AND document=?',project,op.id,item.document).run();
    }
   }
   if(op.error||op.retry_at)await q('UPDATE episode_number_operations SET error=NULL,retry_at=NULL WHERE project_id=? AND id=?',project,op.id).run();
  }catch(error){
   const retry=error instanceof NumberDriveError?error.retryAt:null;
   const info=problem(error,item?.document);
   await q('UPDATE episode_number_operations SET error=?,retry_at=? WHERE project_id=? AND id=?',JSON.stringify(info),retry,project,op.id).run();
  }
  return status((await findOp(op.id))!);
 }
 if(action==='validate_season_numbering'){
  const rows=await catalog(season(args.season)),gaps=Array.isArray(args.intentionalGaps)?args.intentionalGaps.map(index):[];
  if(args.verifyPublished!==true)return auditNumbering(rows,gaps);
  const published=rows.filter(r=>!r.pending),offset=index(args.cursor),r=published[offset];
  if(!r)return {checked:null,nextCursor:null};
  const errors:string[]=[];
  let sceneWarnings:unknown[]=[];
  try {
   if(!r.cgs_id||!r.word_id||r.episode===null||r.category===null)throw new ApiError(409,'episode_missing_metadata');
   const drive=await episodeDrive(env,http),current=await drive.read(r.cgs_id,r.hash);
   validIdentity(current.doc,project,{documentId:r.document_id,from:r.episode,season:r.season,category:r.category} as Mapping);
   sceneWarnings=current.doc.Scenes.flatMap((s:Record<string,unknown>,i:number)=>{
    const shown=sceneNumber(current.doc,s,i),expected=current.doc.Episode+'.';
    return typeof shown==='string'&&expected!=='.'&&!shown.startsWith(expected)?[{sceneId:s.Id,number:shown,code:'custom_scene_number_review'}]:[];
   });
   const workflow=await q('SELECT stage FROM workflow_documents WHERE project_id=? AND document_id=?',project,r.document_id).first<{stage:string}>();
   errors.push(...wordNumberingProblems(current.doc,await drive.download(r.word_id),workflow?.stage==='final'));
  }catch(error){errors.push(problem(error).code);}
  return {documentId:r.document_id,episode:r.episode,category:r.category,sceneWarnings,errors,nextCursor:offset+1<published.length?offset+1:null};
 }
 if(action==='preview_episode_renumber'){
  if(args.previewId!==undefined)return review(id(args.previewId),index(args.cursor));
  if(args.updateDriveMetadata===false||args.dryRun===false)throw new ApiError(400,'episode_preview_options_invalid');
  const s=season(args.season),rows=await catalog(s);
  return recordPreview(rows,s,{...numberingPlan(rows,args),updateScenes:args.updateSceneNumbers!==false},null);
 }
 if(action==='episode_renumber_status'&&args.requestId===undefined){
  const s=season(args.season);
  return {operations:(await q('SELECT o.id AS requestId,o.preview AS previewId,o.created AS createdAt,o.state,o.actor_name AS actor,p.restore_of AS restores FROM episode_number_operations o JOIN episode_number_previews p ON p.project_id=o.project_id AND p.id=o.preview WHERE o.project_id=? AND p.season=? ORDER BY o.created DESC LIMIT 50',project,s).all()).results};
 }
 const request=id(args.requestId,'invalid_request_id');
 let op=await findOp(request);
 if(action==='apply_episode_renumber'){
  const key=id(args.previewId);
  if(op){const approved=await findPreview(key);if(op.preview!==key||op.actor!==user.sub||approved?.receipt!==args.reviewReceipt)throw new ApiError(409,'operation_id_reused');return status(op);}
  const p=await findPreview(key);
  if(!p||p.actor!==user.sub)throw new ApiError(404,'episode_preview_missing');
  if(p.expires<=Date.now())throw new ApiError(409,'episode_preview_expired');
  if(!p.receipt||p.receipt!==args.reviewReceipt)throw new ApiError(409,'episode_review_required');
  const plan=JSON.parse(p.plan) as Plan;
  if(JSON.stringify(await catalog(p.season))!==p.catalog)throw new ApiError(409,'episode_number_basis_changed');
  const reviewed=(await q('SELECT position,basis FROM episode_number_reviewed WHERE project_id=? AND preview=? ORDER BY position',project,key).all<{position:number;basis:string}>()).results;
  if(plan.errors.length||reviewed.length!==plan.mappings.length)throw new ApiError(409,'episode_review_required');
  if(!await checkSession())throw new ApiError(403,'administrator_required');
  // One statement for every item would make large seasons hit the D1 statement/bind ceilings.
  try{
   await db.batch([
    q("INSERT INTO episode_number_operations VALUES(?,?,?,?,?,?,'staging',NULL,NULL)",project,request,key,user.sub,user.display_name,Date.now()),
    q("INSERT INTO episode_number_items(project_id,operation,document,position,basis) SELECT project_id,?,json_extract(basis,'$.documentId'),position,basis FROM episode_number_reviewed WHERE project_id=? AND preview=?",request,project,key)
   ]);
  }catch(error){if(/UNIQUE constraint/.test(String(error)))throw new ApiError(409,'episode_number_busy_or_already_started');throw error;}
  op=(await findOp(request))!;
  if(JSON.stringify(await catalog(p.season))!==p.catalog){
   await q("UPDATE episode_number_operations SET state='canceled',error=? WHERE project_id=? AND id=?",JSON.stringify(problem(new ApiError(409,'episode_number_basis_changed'))),project,request).run();
   return status((await findOp(request))!);
  }
  return status(op);
 }
 if(!op)throw new ApiError(404,'episode_operation_missing');
 if(action==='episode_renumber_status')return status(op);
 if(action==='resume_episode_renumber')return advance(op);
 if(action==='cancel_episode_renumber'){
  if(!['staging','canceling','canceled'].includes(op.state))throw new ApiError(409,'episode_already_committed');
  if(op.state==='staging'){
   await q("UPDATE episode_number_operations SET state='canceling',retry_at=NULL,error=NULL WHERE project_id=? AND id=?",project,request).run();
   op=(await findOp(request))!;
  }
  return advance(op);
 }
 if(action==='restore_episode_renumber'){
  if(op.state!=='complete')throw new ApiError(409,'episode_restore_requires_complete');
  const p=(await findPreview(op.preview))!,rows=await catalog(p.season),all=await items(op.id);
  const original:Record<string,Original>={}, errors:Plan['errors']=[];
  const mappings=all.map(i=>{
   const b=JSON.parse(i.basis) as NumberBasis, s=JSON.parse(i.staged!);
   original[i.document]={cgs:b.cgs,hash:b.hash};
   return {documentId:i.document,expectedEpisode:b.to,newEpisode:b.from,expectedHash:s.hash,expectedFingerprint:s.fingerprint,expectedWorkflowVersion:b.version};
  });
  for(const i of all){
   const b=JSON.parse(i.basis) as NumberBasis;
   const w=await q('SELECT workflow_version,content_revision FROM workflow_documents WHERE project_id=? AND document_id=?',project,i.document).first<{workflow_version:number;content_revision:number}>();
   if(w&&(w.workflow_version!==b.version||w.content_revision!==b.revision+1))errors.push({code:'episode_restore_workflow_changed',documentId:i.document});
  }
  const plan=numberingPlan(rows,{mappings,updateExtras:true});
  return recordPreview(rows,p.season,{...plan,errors:[...plan.errors,...errors],updateScenes:true,original},request);
 }
 throw new ApiError(404,'tool_not_found');
}
