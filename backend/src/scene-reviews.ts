import {activeElements,fingerprintElements} from './drive-checkpoint';
import {hash,rpcError,type Role} from './security';
import {capabilities} from './workflow-policy';
import type {WorkflowStore} from './workflow-store';
import type {Elements} from './script-model';

type Actor={sessionHash:string;sub:string;name:string;project:string;document:string};
type Scene={Id:string;Blocks:string[]};
type Location={scene:string;index:number;block:Record<string,unknown>};
function index(values:Elements){
 const layout=JSON.parse(values.layout!.value) as Scene[],meta=JSON.parse(values.metadata!.value);
 const scenes=new Map<string,{heading:string;number:string;index:number}>(),blocks=new Map<string,Location>();
 layout.forEach(({Id,Blocks},index)=>{
  const scene=JSON.parse(values['scene:'+Id]!.value);
  scenes.set(Id,{heading:scene.Heading,number:String(scene.DisplayNumber??(index+1+(meta.SceneNumberOffset??0))),index});
  Blocks.forEach((key,i)=>blocks.set(key,{scene:Id,index:i,block:JSON.parse(values['block:'+key]!.value)}));
 });
 return {scenes,blocks};
}

export function compareScenes(before:Elements,after:Elements){
 const a=index(before),b=index(after);
 const affected=new Map<string,Set<string>>();
 function mark(id:string,label:string){
  if(!affected.has(id))affected.set(id,new Set());
  affected.get(id)!.add(label);
 }
 for(const [id,old] of a.scenes){
  const next=b.scenes.get(id);
  if(!next){mark(id,'Escena retirada');continue;}
  if(old.heading!==next.heading)mark(id,'Encabezado');
  if(old.number!==next.number)mark(id,'Numeración');
  if(old.index!==next.index)mark(id,'Posición de escena');
 }
 for(const id of b.scenes.keys())if(!a.scenes.has(id))mark(id,'Escena nueva');
 // Compare relative order only among surviving blocks in the same scene.
 const last=new Map<string,number>();
 for(const [id,next] of b.blocks){
  const old=a.blocks.get(id);
  if(!old){mark(next.scene,'Bloque nuevo');continue;}
  if(old.scene!==next.scene){mark(old.scene,'Bloque trasladado');mark(next.scene,'Bloque trasladado');}
  else {
   if((last.get(next.scene)??-1)>old.index)mark(next.scene,'Orden de bloques');
   last.set(next.scene,old.index);
  }
  if(['CharacterId','SpeakerCue'].some(k=>old.block[k]!==next.block[k]))mark(next.scene,'Hablante');
  if(['Text','Parenthetical','Cue'].some(k=>old.block[k]!==next.block[k]))mark(next.scene,'Texto');
  if(['Kind','Mode','ExportStyle','VisualHeader','VisualEnd','VisualLabel'].some(k=>old.block[k]!==next.block[k]))mark(next.scene,'Formato');
 }
 for(const [id,old] of a.blocks)if(!b.blocks.has(id))mark(old.scene,'Bloque retirado');
 return Array.from(affected,([sceneId,labels])=>{
  const old=a.scenes.get(sceneId),next=b.scenes.get(sceneId);
  return {sceneId,heading:(next??old)!.heading,before:old?.number??null,after:next?.number??null,changes:[...labels]};
 });
}

function id(v:unknown){
 if(typeof v!=='string'||!/^[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}$/.test(v))throw rpcError(400,'invalid_identifier');
 return v;
}
function label(v:unknown,max:number,empty=false){
 if(typeof v!=='string'||(!empty&&!v.trim())||v.length>max||/[\r\n\0]/.test(v))throw rpcError(400,'invalid_review_text');
 return v.trim();
}
function setup(sql:SqlStorage){
 sql.exec('CREATE TABLE IF NOT EXISTS milestones(id TEXT PRIMARY KEY,name TEXT,author TEXT,at INTEGER,fingerprint TEXT)');
 sql.exec('CREATE TABLE IF NOT EXISTS milestone_parts(id TEXT,part INTEGER,data BLOB,PRIMARY KEY(id,part))');
 sql.exec('CREATE TABLE IF NOT EXISTS scene_notes(id TEXT PRIMARY KEY,sceneId TEXT,blockId TEXT,anchor TEXT,text TEXT,assignee TEXT,author TEXT,at INTEGER,status TEXT,version INTEGER)');
 sql.exec('CREATE TABLE IF NOT EXISTS review_events(id TEXT PRIMARY KEY,actor TEXT,digest TEXT,target TEXT,at INTEGER,details TEXT)');
}
function load(sql:SqlStorage,key:string){
 const decoder=new TextDecoder();let source='';
 for(const part of sql.exec<{data:ArrayBuffer}>('SELECT data FROM milestone_parts WHERE id=? ORDER BY part',key))source+=decoder.decode(part.data,{stream:true});
 if(!source)throw rpcError(404,'milestone_missing');
 return JSON.parse(source+decoder.decode()) as Elements;
}
export async function reviewBoard(ctx:DurableObjectState,workflow:WorkflowStore,actor:Actor,role:Role|null,
 args:Record<string,unknown>,read:()=>Elements){
 if(!role)throw rpcError(403,'project_not_authorized');
 const sql=ctx.storage.sql;setup(sql);
 const action=args.action,offset=args.offset??0;
 if(typeof offset!=='number'||!Number.isSafeInteger(offset)||offset<0)throw rpcError(400,'invalid_offset');
 if(action==='compare'){
  const rows=compareScenes(load(sql,id(args.from)),load(sql,id(args.to)));
  return {changes:rows.slice(offset,offset+40),total:rows.length,next:offset+40<rows.length?offset+40:null};
 }
 const values=read();
 if(!values.layout)throw rpcError(409,'shared_document_not_ready');
 const active=activeElements(values),fingerprint=await fingerprintElements(active);
 const {scenes,blocks}=index(active);
 if(action==='list'){
  const revisions=sql.exec('SELECT * FROM milestones ORDER BY rowid DESC LIMIT 41 OFFSET ?',offset).toArray();
  const notes=sql.exec('SELECT * FROM scene_notes ORDER BY rowid DESC LIMIT 41 OFFSET ?',offset).toArray();
  const rights=capabilities(role,actor.sub,workflow.state());
  return {fingerprint,workflowVersion:workflow.state()?.version??null,canName:rights.edit,canComment:rights.comment,
   revisions:revisions.slice(0,40),notes:notes.slice(0,40).map(note=>({...note,
    currentSceneId:note.blockId?blocks.get(String(note.blockId))?.scene??null:scenes.has(String(note.sceneId))?note.sceneId:null})),
   next:notes.length>40||revisions.length>40?offset+40:null};
 }
 if(action!=='name'&&action!=='add'&&action!=='update')throw rpcError(400,'invalid_review_action');
 const key=id(args.requestId),digest=await hash(JSON.stringify(args,Object.keys(args).sort()));
 return ctx.storage.transactionSync(()=>{
  workflow.assert(role,actor,action==='name'?'edit':'comment',args.expectedWorkflowVersion);
  const old=sql.exec('SELECT actor,digest,target FROM review_events WHERE id=?',key).toArray()[0];
  if(old){
   if(old.actor!==actor.sub||old.digest!==digest)throw rpcError(409,'review_request_reused');
   return {id:old.target,duplicate:true};
  }
  if(args.expectedFingerprint!==fingerprint||JSON.stringify(activeElements(read()))!==JSON.stringify(active))throw rpcError(409,'review_base_changed');
  const at=Date.now();let target=key;
  if(action==='name'){
   sql.exec('INSERT INTO milestones VALUES(?,?,?,?,?)',key,label(args.name,100),actor.name,at,fingerprint);
   const raw=new TextEncoder().encode(JSON.stringify(active));
   for(let i=0;i<raw.length;i+=500000)sql.exec('INSERT INTO milestone_parts VALUES(?,?,?)',key,i,raw.slice(i,i+500000).buffer);
  }else if(action==='add'){
   const scene=id(args.sceneId),block=args.blockId==null?null:id(args.blockId),header=scenes.get(scene);
   if(!header||block&&blocks.get(block)?.scene!==scene)throw rpcError(409,'review_anchor_missing');
   const anchor=header.number+' · '+header.heading+(block?' · Bloque '+(blocks.get(block)!.index+1):'');
   sql.exec('INSERT INTO scene_notes VALUES(?,?,?,?,?,?,?,?,?,?)',key,scene,block,anchor,label(args.text,1500),label(args.assignee??'',100,true),actor.name,at,'open',1);
  }else{
   target=id(args.noteId);
   if(!Number.isSafeInteger(args.expectedVersion)||Number(args.expectedVersion)<1||!['open','resolved'].includes(String(args.status))||typeof args.status!=='string')throw rpcError(400,'invalid_review_update');
   const result=sql.exec('UPDATE scene_notes SET status=?,assignee=?,version=version+1 WHERE id=? AND version=?',
    args.status,label(args.assignee,100,true),target,Number(args.expectedVersion));
   if(!result.rowsWritten)throw rpcError(409,'review_version_changed');
  }
  sql.exec('INSERT INTO review_events VALUES(?,?,?,?,?,?)',key,actor.sub,digest,target,at,JSON.stringify({action,assignee:args.assignee,status:args.status}));
  return {id:target,duplicate:false};
 });
}
