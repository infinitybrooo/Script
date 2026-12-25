import {activeElements,fingerprintElements} from './drive-checkpoint';
import {projectMembers} from './administration';
import {canComment,hash,rpcError,type Role} from './security';
import {capabilities} from './workflow-policy';
import type {WorkflowStore} from './workflow-store';
import type {Elements} from './script-model';
import {castBefore} from './patch-storage';

type Actor={sessionHash:string;sub:string;name:string;project:string;document:string};
import {index,type Scene} from './scene-index';
import {impactRows,projectImpact} from './production-impact';
export {index};
// A milestone never renumbers a chapter: the studio locks season and episode outside the restore.
function keepIdentity(cut:Elements,current:Elements){
 const before=JSON.parse(cut.metadata!.value),now=JSON.parse(current.metadata!.value);
 if(before.Season===now.Season&&before.Episode===now.Episode)return;
 cut.metadata={value:JSON.stringify({...before,Season:now.Season,Episode:now.Episode}),revision:0};
 if(typeof before.Episode!=='string'||!before.Episode||typeof now.Episode!=='string'||!now.Episode||before.Episode===now.Episode)return;
 const prefix=before.Episode+'.',numbered=(v:unknown)=>typeof v==='string'&&v.trimStart().startsWith(prefix);
 const fields=['DisplayNumber','SourceHeading','Heading'];
 const scenes=(values:Elements)=>Object.keys(values).filter(k=>k.startsWith('scene:')).map(k=>[k,JSON.parse(values[k]!.value)] as const);
 // Renumbering may deliberately leave the scene numbers alone.
 if(scenes(activeElements(current)).some(([,s])=>fields.some(f=>numbered(s[f]))))return;
 for(const [key,scene] of scenes(cut)){
  for(const f of fields)if(numbered(scene[f]))scene[f]=scene[f].replace(prefix,now.Episode+'.');
  cut[key]={value:JSON.stringify(scene),revision:0};
 }
}
export function restoredElements(current:Elements,milestone:Elements,sceneIds:readonly string[]|null):Elements{
 const cut=activeElements(milestone),next=sceneIds===null?cut:activeElements(current);
 keepIdentity(cut,current);
 if(sceneIds!==null){
  const scenes:Scene[]=JSON.parse(cut.layout!.value),wanted=new Set(sceneIds);
  const selected=new Map(scenes.filter(s=>wanted.has(s.Id)).map(s=>[s.Id,s]));
  if(!wanted.size||selected.size!==wanted.size)throw rpcError(422,'restore_scene_missing');
  const moved=new Set([...selected.values()].flatMap(s=>s.Blocks));
  const origin=new Map(scenes.flatMap(s=>s.Blocks.map(b=>[b,s] as const)));
  // Blocks moved here after the milestone belong to a scene that is not being restored.
  const strays=(JSON.parse(next.layout!.value) as Scene[]).filter(s=>wanted.has(s.Id))
   .flatMap(s=>s.Blocks.filter(b=>origin.has(b)&&!moved.has(b)).map(b=>({block:b,scene:s.Id})));
  const layout=(JSON.parse(next.layout!.value) as Scene[]).map(s=>selected.get(s.Id)??{...s,Blocks:s.Blocks.filter(b=>!moved.has(b))});
  let previous=-1;
  for(const scene of scenes){
   const at=layout.findIndex(s=>s.Id===scene.Id);
   if(at>=0)previous=at;
   if(!wanted.has(scene.Id))continue;
   if(at<0)layout.splice(++previous,0,scene);
   for(const key of ['scene:'+scene.Id,...scene.Blocks.map(b=>'block:'+b)])next[key]=cut[key]!;
  }
  for(const {block,scene} of strays){
   const from=origin.get(block)!,home=layout.find(s=>s.Id===from.Id);
   if(!home){const stay=layout.find(s=>s.Id===scene)!;stay.Blocks=[...stay.Blocks,block];continue;}
   let at=0;
   for(const earlier of from.Blocks.slice(0,from.Blocks.indexOf(block)))at=Math.max(at,home.Blocks.indexOf(earlier)+1);
   home.Blocks=[...home.Blocks.slice(0,at),block,...home.Blocks.slice(at)];
  }
  next.layout={value:JSON.stringify(layout),revision:0};
 }
 const result=activeElements(next);
 for(const [key,entry] of Object.entries(result)){
  const old=current[key];
  result[key]=old?.value===entry.value?old:{value:entry.value,revision:(old?.revision??0)+1};
 }
 return result;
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
 // scene_notes keeps its ten columns so the 1.16 Worker can still write it after a rollback.
 // An account only counts while its name is the one on the note: 1.16 reassigns by name.
 sql.exec('CREATE TABLE IF NOT EXISTS scene_note_owners(id TEXT PRIMARY KEY,sub TEXT,name TEXT,mirrored INTEGER NOT NULL DEFAULT 0)');
 sql.exec('CREATE VIEW IF NOT EXISTS owned_notes AS SELECT n.rowid AS position,n.*,CASE WHEN o.name=n.assignee THEN o.sub END AS assignee_sub,COALESCE(o.mirrored,0) AS mirrored FROM scene_notes n LEFT JOIN scene_note_owners o ON o.id=n.id');
 sql.exec('CREATE TABLE IF NOT EXISTS review_events(id TEXT PRIMARY KEY,actor TEXT,digest TEXT,target TEXT,at INTEGER,details TEXT)');
}
function setOwner(sql:SqlStorage,note:string,sub:string|null,name:string){
 sql.exec('INSERT INTO scene_note_owners(id,sub,name) VALUES(?,?,?) ON CONFLICT(id) DO UPDATE SET sub=excluded.sub,name=excluded.name',note,sub,name);
}
// D1 only indexes which documents hold my notes. A failed copy stays marked here and the next board visit repairs it.
async function mirrorAssignments(sql:SqlStorage,db:D1Database,actor:Actor){
 const rows=sql.exec<{id:string;assignee_sub:string|null;status:string;version:number}>(
  'SELECT id,assignee_sub,status,version FROM owned_notes WHERE mirrored<version AND (assignee_sub IS NOT NULL OR mirrored>0) LIMIT 20').toArray();
 try{
  for(const row of rows){
   await db.prepare('INSERT INTO review_assignments VALUES(?,?,?,?,?,?) ON CONFLICT(project_id,document_id,note_id) DO UPDATE SET assignee_sub=excluded.assignee_sub,status=excluded.status,version=excluded.version WHERE excluded.version>=version')
    .bind(actor.project,actor.document,row.id,row.assignee_sub,row.status,row.version).run();
   sql.exec('UPDATE scene_note_owners SET mirrored=? WHERE id=? AND mirrored<?',row.version,row.id,row.version);
  }
 }catch{console.warn('review_assignment_sync_pending');}
}
function load(sql:SqlStorage,key:string){
 const decoder=new TextDecoder();let source='';
 for(const part of sql.exec<{data:ArrayBuffer}>('SELECT data FROM milestone_parts WHERE id=? ORDER BY part',key))source+=decoder.decode(part.data,{stream:true});
 if(!source)throw rpcError(404,'milestone_missing');
 return JSON.parse(source+decoder.decode()) as Elements;
}
export type ImpactBudget=500000|9900;
type ImpactPage={
 from:string;to:string;sources:{id:string;fingerprint:string}[];
 changes:(ReturnType<typeof projectImpact>|{fragment:string;last:boolean})[];characters:string[];next:string|null;
};
export async function impactSummary(sql:SqlStorage,from:string,to:string,characterId?:string){
 const before=load(sql,from),after=load(sql,to);
 const sources=[{id:from,fingerprint:await fingerprintElements(before)},{id:to,fingerprint:await fingerprintElements(after)}];
 const facts:Record<string,number>={},suggestions:Record<string,number>={};
 const actors=new Map<string,number>(),affected=new Map<string,{number:string;count:number}>();
 let total=0;
 for(const change of impactRows(before,after,characterId)){
  total++;
  for(const fact of change.facts)facts[fact]=(facts[fact]??0)+1;
  suggestions[change.suggestion]=(suggestions[change.suggestion]??0)+1;
  for(const key of change.characters)actors.set(key,(actors.get(key)??0)+1);
  // A transfer affects both scenes. In-place edits count only once.
  for(const side of [change.after,change.before]){
   if(!side||side===change.before&&side.scene===change.after?.scene)continue;
   const row=affected.get(side.scene)??{number:side.number||String((side.sceneIndex??0)+1),count:0};
   row.count++;affected.set(side.scene,row);
  }
 }
 const characters=Array.from(actors,([characterId,count])=>({characterId,count}));
 const scenes=[...affected.values()].sort((a,b)=>b.count-a.count);
 const page=(n:number)=>({from,to,sources,total,facts,suggestions,characters,scenes:scenes.slice(0,n),omittedScenes:scenes.length-n,next:null});
 const encoder=new TextEncoder();
 const fits=(n:number)=>encoder.encode(JSON.stringify(JSON.stringify(page(n)))).length<=9900;
 let low=0,high=scenes.length;
 if(!fits(0))throw rpcError(413,'summary_too_large');
 while(low<high){
  const middle=Math.ceil((low+high)/2);
  if(fits(middle))low=middle;
  else high=middle-1;
 }
 return page(low);
}
export async function impactPage(sql:SqlStorage,from:string,to:string,cursor?:string,budget:ImpactBudget=500000,characterId?:string):Promise<ImpactPage>{
 const before=load(sql,from),after=load(sql,to);
 const sources=[{id:from,fingerprint:await fingerprintElements(before)},{id:to,fingerprint:await fingerprintElements(after)}];
 const binding=await hash(JSON.stringify([sources,budget,characterId]));
 const parts=typeof cursor==='string'?cursor.split(':'):[];
 let row=cursor===undefined?0:Number(parts[1]),start=cursor===undefined?0:Number(parts[2]);
 const invalid=()=>rpcError(400,'invalid_cursor');
 if(cursor!==undefined&&(cursor!==binding+':'+row+':'+start||!Number.isSafeInteger(row)||row<0||!Number.isSafeInteger(start)||start<0))throw invalid();
 const rows=impactRows(before,after,characterId);
 for(let i=0;i<row;i++)if(rows.next().done)throw invalid();
 let item=rows.next();
 if(item.done&&cursor!==undefined)throw invalid();
 const compact=budget===9900,encoder=new TextEncoder();
 const page:ImpactPage={from,to,sources,changes:[],characters:[],next:null};
 // La envoltura incluye los corchetes de ambas listas. Contar las comillas
 // exteriores del segundo JSON una sola vez y reservar espacio para next.
 function bytes(value:unknown){
  const json=JSON.stringify(value);
  return compact?encoder.encode(JSON.stringify(json)).length-2:encoder.encode(json).length;
 }
 let used=bytes(page)+(compact?2:0)-bytes(null)+bytes(binding+':9999999999:9999999999');
 const seen=new Set<string>();
 while(!item.done){
  const change=projectImpact(item.value,compact);
  const added=change.characters.filter(id=>!seen.has(id));
  let size=used+(page.changes.length?1:0);
  for(const [i,id] of added.entries())size+=bytes(id)+(seen.size+i?1:0);
  const whole=start?Infinity:size+bytes(change);
  if(whole>budget&&page.changes.length){
   page.next=binding+':'+row+':0';
   break;
  }
  for(const id of added){seen.add(id);page.characters.push(id);}
  if(whole<=budget){
   page.changes.push(change);
   used=whole;
   row++;
   item=rows.next();
   continue;
  }
  const raw=JSON.stringify(change);
  if(start>=raw.length||/[\uDC00-\uDFFF]/.test(raw[start]!))throw invalid();
  let end=Math.min(raw.length,start+budget-size);
  for(;;){
   if(end<raw.length&&/[\uDC00-\uDFFF]/.test(raw[end]!))end--;
   if(end<=start)throw invalid();
   const fragment={fragment:raw.slice(start,end),last:end===raw.length};
   const length=bytes(fragment);
   if(size+length<=budget){
    page.changes.push(fragment);
    if(!fragment.last)page.next=binding+':'+row+':'+end;
    else if(!rows.next().done)page.next=binding+':'+(row+1)+':0';
    break;
   }
   end=start+Math.floor((end-start)*(budget-size)/length);
  }
  break;
 }
 return page;
}
export async function reviewBoard(ctx:DurableObjectState,workflow:WorkflowStore,actor:Actor,role:Role|null,
 args:Record<string,unknown>,read:()=>Elements,db:D1Database,budget:ImpactBudget=500000){
 if(!role)throw rpcError(403,'project_not_authorized');
 const sql=ctx.storage.sql;setup(sql);
 const action=args.action,offset=args.offset??0;
 if(typeof offset!=='number'||!Number.isSafeInteger(offset)||offset<0)throw rpcError(400,'invalid_offset');
 if(action==='impact'&&budget===9900&&args.summary===true){
  if(args.cursor!==undefined)throw rpcError(400,'invalid_arguments');
  return impactSummary(sql,id(args.from),id(args.to),args.characterId as string|undefined);
 }
 if(action==='impact')return impactPage(sql,id(args.from),id(args.to),args.cursor==null?undefined:args.cursor as string,
  budget,budget===9900?args.characterId as string|undefined:undefined);
 if(action==='compare'){
  const rows=compareScenes(load(sql,id(args.from)),load(sql,id(args.to)));
  return {changes:rows.slice(offset,offset+40),total:rows.length,next:offset+40<rows.length?offset+40:null};
 }
 const values=read();
 if(!values.layout)throw rpcError(409,'shared_document_not_ready');
 const active=activeElements(values),fingerprint=await fingerprintElements(active);
 const {scenes,blocks}=index(active);
 if(action==='list'){
  await mirrorAssignments(sql,db,actor);
  const revisions=sql.exec('SELECT * FROM milestones ORDER BY rowid DESC LIMIT 41 OFFSET ?',offset).toArray();
  const mine=canComment(role)?sql.exec("SELECT COUNT(*) n FROM owned_notes WHERE status='open' AND assignee_sub=?",actor.sub).one().n:0;
  const notes=sql.exec('SELECT id,sceneId,blockId,anchor,text,assignee,author,at,status,version,assignee_sub AS assigneeSub FROM owned_notes ORDER BY position DESC LIMIT 41 OFFSET ?',offset).toArray();
  const rights=capabilities(role,actor.sub,workflow.state());
  return {mine,fingerprint,workflowVersion:workflow.state()?.version??null,canName:rights.edit,canComment:rights.comment,
   revisions:revisions.slice(0,40),notes:notes.slice(0,40).map(note=>({...note,
    currentSceneId:note.blockId?blocks.get(String(note.blockId))?.scene??null:scenes.has(String(note.sceneId))?note.sceneId:null})),
   next:notes.length>40||revisions.length>40?offset+40:null};
 }
 if(action!=='restore'&&action!=='name'&&action!=='add'&&action!=='update')throw rpcError(400,'invalid_review_action');
 const key=id(args.requestId),digest=await hash(JSON.stringify(args,Object.keys(args).sort()));
 const restore=action==='restore';
 let plan:{name:string;next:Elements;fingerprint:string;count:number;castKept:boolean}|undefined;
 if(restore){
  const receipt=sql.exec('SELECT actor,digest,details FROM review_events WHERE id=?',key).toArray()[0];
  if(receipt){
   if(receipt.actor!==actor.sub||receipt.digest!==digest)throw rpcError(409,'review_request_reused');
   return {...JSON.parse(String(receipt.details)).result,status:'duplicate'};
  }
  // An applied restore stays confirmable even if the stage changed before its answer arrived.
  workflow.assert(role,actor,'edit',args.expectedWorkflowVersion);
  const milestone=id(args.milestoneId),ids=args.sceneIds??null;
  if(ids!==null&&!Array.isArray(ids))throw rpcError(422,'restore_scene_missing');
  const cut=load(sql,milestone),{name,at}=sql.exec<{name:string;at:number}>('SELECT name,at FROM milestones WHERE id=?',milestone).one();
  // Dropping the room's cast would show the published one, which may already hold the later edits.
  let castKept=false;
  if(ids===null&&values.characters&&!cut.characters){
   const original=castBefore(sql,at);castKept=original===null;
   cut.characters=original===null?values.characters:{value:original,revision:0};
  }
  const next=restoredElements(values,cut,ids);
  plan={name,next,castKept,fingerprint:await fingerprintElements(next),count:ids?new Set(ids).size:JSON.parse(next.layout!.value).length};
 }
 const note=action==='add'||action==='update';
 const sub=args.assigneeSub;
 const member=note&&sub!=null?(await projectMembers(db,actor.project)).find(m=>m.sub===sub&&canComment(m.role)):null;
 const result=ctx.storage.transactionSync(()=>{
  workflow.assert(role,actor,restore||action==='name'?'edit':'comment',args.expectedWorkflowVersion);
  const old=sql.exec('SELECT actor,digest,target,details FROM review_events WHERE id=?',key).toArray()[0];
  if(old){
   if(old.actor!==actor.sub||old.digest!==digest)throw rpcError(409,'review_request_reused');
   if(restore)return {...JSON.parse(String(old.details)).result,status:'duplicate'};
   return {id:old.target,duplicate:true};
  }
  if(args.expectedFingerprint!==fingerprint||JSON.stringify(read())!==JSON.stringify(values))throw rpcError(409,'review_base_changed');
  if(note&&sub!=null&&!canComment(role))throw rpcError(403,'commenter_required');
  if(note&&sub!=null&&!member)throw rpcError(422,'review_assignee_invalid');
  const at=Date.now();let target=key;
  let kept=false;
  let assignee=member?.name??(action==='add'&&sub===undefined?label(args.assignee??'',100,true):'');
  if(plan||action==='name'){
   const backup=plan?crypto.randomUUID():key;
   const name=plan?'Antes de restaurar «'+plan.name+'»':label(args.name,100);
   sql.exec('INSERT INTO milestones VALUES(?,?,?,?,?)',backup,name,actor.name,at,fingerprint);
   const raw=new TextEncoder().encode(JSON.stringify(active));
   for(let i=0;i<raw.length;i+=500000)sql.exec('INSERT INTO milestone_parts VALUES(?,?,?)',backup,i,raw.slice(i,i+500000).buffer);
   if(plan){
    for(const [k,v] of Object.entries(plan.next))if(values[k]?.value!==v.value)
     sql.exec('INSERT OR REPLACE INTO elements VALUES(?,?,?)',k,v.value,v.revision);
    sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',key,at,actor.name,actor.sub,'change',args.milestoneId as string,
     JSON.stringify([{key:'layout',before:'',after:'Restauración de «'+plan.name+'» · '+plan.count+' escenas'+(plan.castKept?' · fichas sin cambios':'')}]));
    workflow.changed();
    const result={status:'accepted',fingerprint:plan.fingerprint,backupMilestoneId:backup,restoredScenes:plan.count};
    sql.exec('INSERT INTO review_events VALUES(?,?,?,?,?,?)',key,actor.sub,digest,backup,at,JSON.stringify({action,result}));
    return result;
   }
  }else if(action==='add'){
   const scene=id(args.sceneId),block=args.blockId==null?null:id(args.blockId),header=scenes.get(scene);
   if(!header||block&&blocks.get(block)?.scene!==scene)throw rpcError(409,'review_anchor_missing');
   const anchor=header.number+' · '+header.heading+(block?' · Bloque '+(blocks.get(block)!.index+1):'');
   sql.exec('INSERT INTO scene_notes VALUES(?,?,?,?,?,?,?,?,?,?)',key,scene,block,anchor,label(args.text,1500),assignee,actor.name,at,'open',1);
   if(member)setOwner(sql,key,member.sub,assignee);
  }else{
   target=id(args.noteId);
   if(!Number.isSafeInteger(args.expectedVersion)||Number(args.expectedVersion)<1||!['open','resolved'].includes(String(args.status))||typeof args.status!=='string')throw rpcError(400,'invalid_review_update');
   const stored=sql.exec<{assignee:string;assignee_sub:string|null}>('SELECT assignee,assignee_sub FROM owned_notes WHERE id=?',target).toArray()[0];
   if(!stored)throw rpcError(409,'review_version_changed');
   // App 1.10 only knows names: resending the same one keeps the account, another one replaces it.
   const name=sub===undefined&&args.assignee!==undefined?label(args.assignee,100,true):null;
   const keep=sub===undefined&&(name===null||name===stored.assignee);
   if(!keep&&stored.assignee_sub&&!canComment(role))throw rpcError(403,'commenter_required');
   if(name!==null&&!keep)assignee=name;
   kept=keep;
   const result=keep
    ?sql.exec('UPDATE scene_notes SET status=?,version=version+1 WHERE id=? AND version=?',args.status,target,Number(args.expectedVersion))
    :sql.exec('UPDATE scene_notes SET status=?,assignee=?,version=version+1 WHERE id=? AND version=?',args.status,assignee,target,Number(args.expectedVersion));
   if(!result.rowsWritten)throw rpcError(409,'review_version_changed');
   if(!keep)setOwner(sql,target,member?.sub??null,assignee);
  }
  sql.exec('INSERT INTO review_events VALUES(?,?,?,?,?,?)',key,actor.sub,digest,target,at,JSON.stringify({action,assigneeSub:sub,assignee:kept?undefined:assignee,status:args.status}));
  return {id:target,duplicate:false};
 });
 if(note)await mirrorAssignments(sql,db,actor);
 return result;
}
