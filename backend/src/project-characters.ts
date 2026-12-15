import {ApiError,canEdit,jsonBody,projectRole,type Role} from './security';
import {now,response,type User} from './administration';
import {incidentalReference,incidentalProfile} from './incidental-speaker';
import {projectCharacters,type ProjectSpeaker} from './script-characters';
import {editDossier} from './character-dossier';

export const protectedCast='c4ea7001-11f1-4111-8111-000000000001';
const studioTemplateIds=new Set(projectCharacters(protectedCast).map(c=>c.Id));
const maxProfile=2_050_000;
const charactersPath=/^\/v1\/projects\/([a-f0-9-]{36})\/catalog\/characters(\/recovery)?$/;
const object=(v:unknown):v is Record<string,unknown>=>!!v&&typeof v==='object'&&!Array.isArray(v);
const text=(v:unknown,n:number)=>typeof v==='string'&&v.length<=n;
type Row={character_id:string;revision:number;profile:string;archived:0|1;actor_sub?:string};
export const projectCharacterClassifications=['Protagonista','Principal','Secundario','Antagonista','Recurrente','Terciario','Incidental','Sin clasificar'] as const;
const hierarchyStarts=['protagon','principal','secundari','antagon','recurrent','terciari','incidental'];
const classificationSql='CASE '+hierarchyStarts.map((prefix,index)=>
 "WHEN lower(ltrim(json_extract(profile,'$.ProfileFields.hierarchy'))) LIKE '"+prefix+"%' THEN '"+projectCharacterClassifications[index]+"'")
 .join(' ')+" WHEN json_type(profile,'$.ProfileFields.hierarchy') IS NULL AND "+
 "instr(lower(json_extract(profile,'$.BibleProfile')),'jerarquía: incidental')>0 THEN 'Incidental' ELSE 'Sin clasificar' END";
function validClassification(value:unknown):value is typeof projectCharacterClassifications[number]{
 return projectCharacterClassifications.some(type=>type===value);
}
type Profile=Record<string,unknown>&{Id:string;Name:string};

function eligibleId(value:unknown):value is string{
 return typeof value==='string'&&value.length<=100&&value.trim()===value&&!!value&&!/[\p{Cc}\p{Zl}\p{Zp}]/u.test(value)&&!incidentalReference(value);
}
export function explicitCatalogId(value:unknown):value is string{
 return eligibleId(value)&&!/^imported:/i.test(value);
}
function validImage(value:string){
 const end=value.endsWith('==')?2:value.endsWith('=')?1:0;
 return value.length%4===0&&!/[^A-Za-z0-9+/]/.test(value.slice(0,value.length-end));
}
function normalize(value:unknown):Profile{
 if(!object(value)||!eligibleId(value.Id)||typeof value.Name!=='string'||!value.Name.trim()||value.Name.length>100)
  throw new ApiError(400,'invalid_character_profile');
 const profile={...value,Id:value.Id,Name:value.Name};
 for(const key of ['FullName','VoiceT1','SourceUrl','BibleProfile','WorkingProfile','Notes']){
  if(value[key]!==undefined&&!text(value[key],key==='FullName'?250:1_000_000))throw new ApiError(400,'invalid_character_profile');
 }
 if(value.AccentColor!==undefined&&(typeof value.AccentColor!=='string'||!/^#[a-f0-9]{6}$/i.test(value.AccentColor))||
    value.Favorite!==undefined&&typeof value.Favorite!=='boolean'||
    value.ReferenceImageBase64!=null&&(!text(value.ReferenceImageBase64,2_000_000)||!validImage(value.ReferenceImageBase64 as string)))
  throw new ApiError(400,'invalid_character_profile');
 if(value.ProfileFields!==undefined&&(!object(value.ProfileFields)||Object.keys(value.ProfileFields).length>100||
   Object.entries(value.ProfileFields).some(([k,v])=>!k||k.length>100||!text(v,1_000_000))))throw new ApiError(400,'invalid_character_profile');
 const completed={FullName:profile.Name,AccentColor:'#BCA9DC',ProfileFields:{},...profile};
 if(new TextEncoder().encode(JSON.stringify(completed)).length>maxProfile)throw new ApiError(413,'character_profile_too_large');
 return completed;
}

async function access(env:Env,user:User,project:string,write=false){
 const row=await env.DB.prepare('SELECT p.id,pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?')
  .bind(user.sub,project).first<{id:string;role:Role|null}>();
 const role=row&&projectRole(user.role,row.role);
 if(!role)throw new ApiError(403,'project_not_authorized');
 if(write&&!canEdit(role))throw new ApiError(403,'editor_required');
}
const archiveSql='COALESCE((SELECT s.archived FROM project_character_status s WHERE s.project_id=project_characters.project_id AND s.character_id=project_characters.character_id ORDER BY s.revision DESC LIMIT 1),0)';
const read=(env:Env,project:string,id:string)=>env.DB.prepare(`SELECT character_id,revision,profile,actor_sub,${archiveSql} archived
 FROM project_characters WHERE project_id=? AND character_id=?`).bind(project,id).first<Row>();
const entry=(row:Row)=>({id:row.character_id,revision:row.revision,archived:row.archived===1,profile:JSON.parse(row.profile) as Profile});

export async function catalogCharacters(env:Env,user:User,project:string,id?:unknown,cursor?:unknown,
 status:unknown='active',classification?:unknown){
 await access(env,user,project);
 if(id!==undefined){
  if(!eligibleId(id)||cursor!==undefined||status!=='active'||classification!==undefined)throw new ApiError(400,'invalid_character_id');
  const row=await read(env,project,id);
  if(!row)throw new ApiError(404,'character_missing');
  return entry(row);
 }
 if(cursor!==undefined&&!eligibleId(cursor))throw new ApiError(400,'invalid_pagination');
 if((status!=='all'&&status!=='active'&&status!=='archived')||classification!==undefined&&!validClassification(classification))
  throw new ApiError(400,'invalid_character_filter');
 const rows=(await env.DB.prepare(`SELECT character_id id, revision, json_extract(profile,'$.Name') name,
  json_extract(profile,'$.FullName') fullName, ${archiveSql} archived, ${classificationSql} classification
  FROM project_characters WHERE project_id=? AND character_id>? AND (? IS NULL OR ${archiveSql}=?)
  AND (? IS NULL OR (${classificationSql})=?)
  AND (? OR (${classificationSql})<>'Incidental') ORDER BY character_id LIMIT 101`)
  .bind(project,cursor??'',status==='all'?null:status,status==='archived'?1:0,classification??null,classification??null,status!=='active'||classification!==undefined?1:0)
  .all<{id:string;revision:number;name:string;fullName:string;archived:0|1;classification:string}>()).results;
 const items=rows.slice(0,100).map(row=>({...row,archived:row.archived===1}));
 return {items,next:rows.length>100?items.at(-1)!.id:null};
}

function validRevision(value:unknown):value is number{
 return typeof value==='number'&&Number.isSafeInteger(value)&&value>=0;
}
async function saveProfile(env:Env,user:User,project:string,revision:number,old:Row|null,profile:Profile,archived:0|1){
 if((old?.revision??0)!==revision){
  if(old?.revision===revision+1&&old.actor_sub===user.sub&&old.archived===archived&&
     canonical(entry(old).profile)===canonical(profile))return entry(old);
  throw new ApiError(409,'character_revision_changed');
 }
 const serialized=JSON.stringify(profile);
 const write=revision===0
  ?env.DB.prepare('INSERT INTO project_characters(project_id,character_id,revision,profile,actor_sub,updated_at) VALUES(?,?,1,?,?,?) ON CONFLICT DO NOTHING RETURNING revision')
    .bind(project,profile.Id,serialized,user.sub,now())
  :env.DB.prepare('UPDATE project_characters SET revision=revision+1,profile=?,actor_sub=?,updated_at=? WHERE project_id=? AND character_id=? AND revision=? RETURNING revision')
    .bind(serialized,user.sub,now(),project,profile.Id,revision);
 // The UPDATE trigger creates the parent history revision. A lost CAS may not write a status.
 const result=old&&old.archived!==archived
  ?(await env.DB.batch<{revision:number}>([write,
    env.DB.prepare('INSERT INTO project_character_status SELECT ?,?,?,? WHERE changes()=1')
      .bind(project,profile.Id,revision+1,archived)
   ]))[0]?.results[0]
  :await write.first<{revision:number}>();
 if(!result)throw new ApiError(409,'character_revision_changed');
 return {id:profile.Id,revision:result.revision,archived:archived===1,profile};
}

export async function putCatalogCharacter(env:Env,user:User,project:string,revision:unknown,value:unknown,patch=false,dossier?:unknown){
 await access(env,user,project,true);
 if(!validRevision(revision)||!object(value)||!eligibleId(value.Id))throw new ApiError(400,'invalid_character_revision');
 const old=await read(env,project,value.Id);
 if(old?.archived)throw new ApiError(409,'character_archived');
 const before=old&&entry(old).profile;
 if(before&&incidentalProfile(before))throw new ApiError(409,'incidental_without_profile');
 const profile=normalize(editDossier(
  patch&&before?{...before,...value,
   ...(object(value.ProfileFields)?{ProfileFields:{...before.ProfileFields as Record<string,string>,...value.ProfileFields}}:{})}:value,
  dossier,value));
 if(incidentalProfile(profile))throw new ApiError(400,'incidental_without_profile');
 return saveProfile(env,user,project,revision,old,profile,0);
}

export async function manageCatalogCharacter(env:Env,user:User,project:string,id:unknown,revision:unknown,
 action:unknown,classification:unknown){
 await access(env,user,project,true);
 if(!eligibleId(id)||!validRevision(revision)||revision===0)throw new ApiError(400,'invalid_character_revision');
 if(action==='classify'?!validClassification(classification):
   (action!=='delete'&&action!=='restore')||classification!==undefined)throw new ApiError(400,'invalid_character_action');
 const old=await read(env,project,id);
 if(!old)throw new ApiError(404,'character_missing');
 if(action==='classify'&&old.archived)throw new ApiError(409,'character_archived');
 const profile=entry(old).profile;
 const updated=action==='classify'?normalize({...profile,ProfileFields:{...profile.ProfileFields as Record<string,string>,
  hierarchy:classification}}):profile;
 const archived=action==='delete'?1:0;
 if(old.revision===revision&&old.archived===archived&&canonical(profile)===canonical(updated))return entry(old);
 return saveProfile(env,user,project,revision,old,updated,archived);
}

export async function serveCharacterCatalog(request:Request,env:Env,user:User,path:string,
 loadPublished:(project:string,document:string,digest:string)=>Promise<Response|null>){
 const match=charactersPath.exec(path);
 if(!match)return null;
 if(match[2]){
  if(request.method!=='POST')throw new ApiError(405,'method_not_allowed');
  if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
  const args=await jsonBody(request,32_000),document=args.documentId;
  if(typeof document!=='string'||!/^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/.test(document)||
    Object.keys(args).some(key=>!['documentId','expectedHash','characterIds','apply'].includes(key)))throw new ApiError(400,'invalid_arguments');
  return response(await recoverCatalogCharacters(env,user,match[1]!,document,args.expectedHash,args.characterIds,args.apply,async()=>{
   const source=await loadPublished(match[1]!,document,String(args.expectedHash));
   if(!source)throw new ApiError(404,'document_missing');
   return source;
  }));
 }
 if(request.method==='GET'){
  const query=new URL(request.url).searchParams;
  return response(await catalogCharacters(env,user,match[1]!,query.get('id')??undefined,query.get('after')??undefined,
   query.get('status')??undefined,query.get('classification')??undefined));
 }
 if(request.method==='PUT'){
  const body=await jsonBody(request,maxProfile+4096);
  return response(await putCatalogCharacter(env,user,match[1]!,body.expectedRevision,body.profile,false,body.dossier));
 }
 throw new ApiError(405,'method_not_allowed');
}

// An episode supplies explicit snapshot profiles only. Existing project revisions always win.
function insertProfile(env:Env,project:string,actor:string,id:string,profile:string,basis?:{document:string;hash:string}){
 const fence=basis?' WHERE EXISTS (SELECT 1 FROM api_documents WHERE project_id=? AND document_id=? AND hash=?)':' WHERE true';
 const stmt=env.DB.prepare('INSERT INTO project_characters(project_id,character_id,revision,profile,actor_sub,updated_at) SELECT ?,?,1,?,?,?'+fence+' ON CONFLICT DO NOTHING RETURNING character_id');
 const values=[project,id,profile,actor,now()];
 return basis?stmt.bind(...values,project,basis.document,basis.hash):stmt.bind(...values);
}

export function catalogSeedProfiles(project:string,raw:unknown){
 const rows=new Map<string,string>();
 if(project===protectedCast||!Array.isArray(raw))return rows;
 for(const candidate of raw){
  if(!object(candidate)||!explicitCatalogId(candidate.Id)||studioTemplateIds.has(candidate.Id)||incidentalProfile(candidate)||rows.has(candidate.Id))continue;
  try{rows.set(candidate.Id,JSON.stringify(normalize(candidate)));}
  catch(error){if(!(error instanceof ApiError))throw error;}
 }
 return rows;
}
export function catalogSeed(env:Env,project:string,actor:string,raw:unknown):D1PreparedStatement[]{
 return catalogSeedStatements(env,project,actor,catalogSeedProfiles(project,raw));
}
export function catalogSeedStatements(env:Env,project:string,actor:string,rows:Map<string,string>){
 const statements:D1PreparedStatement[]=[];
 let packed:[string,string][]=[];let bytes=0;
 function flush(){
  if(!packed.length)return;
  statements.push(env.DB.prepare(`INSERT INTO project_characters(project_id,character_id,revision,profile,actor_sub,updated_at)
  SELECT ?,key,1,value,?,? FROM json_each(?) WHERE true ON CONFLICT DO NOTHING`).bind(project,actor,now(),JSON.stringify(Object.fromEntries(packed))));
  packed=[];bytes=0;
 }
 for(const [id,profile] of rows){
  const size=new TextEncoder().encode(JSON.stringify([id,profile])).length;
  if(size>1_500_000){flush();statements.push(insertProfile(env,project,actor,id,profile));continue;}
  if(bytes+size>1_500_000)flush();
  packed.push([id,profile]);bytes+=size;
 }
 flush();
 return statements;
}

const canonical=(profile:unknown):string=>{
 if(Array.isArray(profile))return JSON.stringify(profile.map(item=>JSON.parse(canonical(item))));
 if(object(profile))return '{'+Object.keys(profile).sort().map(key=>JSON.stringify(key)+':'+canonical(profile[key])).join(',')+'}';
 return JSON.stringify(profile);
};
export async function recoverCatalogCharacters(env:Env,user:User,project:string,document:string,digest:unknown,ids:unknown,apply:unknown,
 load:()=>Promise<Response>){
 if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
 if(project===protectedCast||typeof digest!=='string'||!/^[a-f0-9]{64}$/.test(digest)||
    !Array.isArray(ids)||ids.length<1||ids.length>100||!ids.every(explicitCatalogId)||new Set(ids).size!==ids.length||
    (apply!==undefined&&typeof apply!=='boolean'))throw new ApiError(400,'invalid_character_recovery');
 const current=()=>env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=? AND cgs_id IS NOT NULL AND word_id IS NOT NULL')
  .bind(project,document).first<{hash:string}>();
 if((await current())?.hash!==digest)throw new ApiError(409,'character_recovery_basis_changed');
 const source=await load();if(!source.ok)throw new ApiError(502,'character_recovery_source_unavailable');
 const bytes=await source.arrayBuffer();
 if(bytes.byteLength>5*1024*1024)throw new ApiError(413,'document_too_large');
 const actual=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',bytes)),v=>v.toString(16).padStart(2,'0')).join('');
 if(actual!==digest)throw new ApiError(409,'character_recovery_basis_changed');
 const snapshot=JSON.parse(new TextDecoder().decode(bytes));
 if(snapshot?.Id!==document||snapshot?.Identity?.ProjectId!==project||!Array.isArray(snapshot.Characters))
  throw new ApiError(400,'invalid_character_recovery_source');
 const selected=new Set(ids);
 const profiles=new Map<string,Profile>();
 for(const candidate of snapshot.Characters)if(selected.has(candidate?.Id)){
  if(profiles.has(candidate.Id)||incidentalProfile(candidate))throw new ApiError(400,'invalid_character_recovery_source');
  profiles.set(candidate.Id,normalize(candidate));
 }
 if(profiles.size!==ids.length)throw new ApiError(400,'character_not_in_source');
 const existing=()=>env.DB.prepare(`SELECT character_id,revision,profile,${archiveSql} archived FROM project_characters
  WHERE project_id=? AND character_id IN (SELECT value FROM json_each(?))`).bind(project,JSON.stringify(ids)).all<Row>();
 const before=new Map((await existing()).results.map(r=>[r.character_id,r]));
 const missing=[...profiles.keys()].filter(id=>!before.has(id));
 const inserts=new Set<string>();
 if(apply&&missing.length){
  const writes=await env.DB.batch(missing.map(id=>insertProfile(env,project,user.sub,id,JSON.stringify(profiles.get(id)),{document,hash:digest})));
  writes.forEach((result,index)=>{if(result.results.length===1)inserts.add(missing[index]!);});
 }
 if(!inserts.size&&(await current())?.hash!==digest)throw new ApiError(409,'character_recovery_basis_changed');
 const after=apply?new Map((await existing()).results.map(r=>[r.character_id,r])):before;
 const items=ids.map(id=>{
  const old=after.get(id);
  return {id,state:inserts.has(id)?'created':!old?'missing':old.archived?'archived':canonical(entry(old).profile)===canonical(profiles.get(id))?'present':'different_revision',
   revision:old?.revision??0};
 });
 return {projectId:project,documentId:document,hash:digest,applied:apply===true,items};
}

export async function projectSpeakerProfiles(env:Env,project:string){
 const rows=(await env.DB.prepare(`SELECT character_id id, json_extract(profile,'$.Name') name,
  json_extract(profile,'$.FullName') fullName, json_extract(profile,'$.ProfileFields.aliases') aliases, (${classificationSql})='Incidental' incidental,
  ${archiveSql} archived FROM project_characters WHERE project_id=? ORDER BY character_id`).bind(project)
  .all<{id:string;name:string;fullName:string;aliases:string|null;archived:number;incidental:number}>()).results;
 return rows.map<ProjectSpeaker>(row=>({Id:row.id,Name:row.name,FullName:row.fullName,
  ProfileFields:row.aliases==null?undefined:{aliases:row.aliases},archived:row.archived===1,incidental:row.incidental===1}));
}
