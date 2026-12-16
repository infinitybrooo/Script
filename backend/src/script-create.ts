import {ApiError,hash,type Role,projectRole,canEdit} from './security';
import {catalogSeedProfiles,catalogSeedStatements,projectSpeakerProfiles} from './project-characters';
import {validateImportedRevision} from './script-import';
import type {Script} from './mcp-documents';
import type {User} from './administration';
const uuid=/^(?!00000000-0000-0000-0000-000000000000$)[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/;
export function parseCreation(raw:unknown,project:string,author:string,shared:ReadonlySet<string>=new Set()){
 if(typeof raw!=='string'||new TextEncoder().encode(raw).length>1800000)throw new ApiError(400,'invalid_script');
 let d:Script;try{d=JSON.parse(raw);}catch{throw new ApiError(400,'invalid_script');}
 requestCanonical(d);
 if(!d||d.SchemaVersion!==5||d.Identity?.ProjectId!==project||!['Episode','Minisode','Special','Unnumbered','Film'].includes(d.Identity.Category)||typeof d.Title!=='string'||!d.Title.trim()||d.Title.length>250||!Number.isInteger(d.Season)||d.Season<1||d.Season>99||d.Identity.Season!=null&&d.Identity.Season!==d.Season||typeof d.Episode!=='string'||d.Episode.length>80||d.Episode!==d.Identity.Episode||!Array.isArray(d.Scenes)||!Array.isArray(d.Characters??[]))throw new ApiError(400,'invalid_identity');
 if(d.Id==null||d.Id==='')d.Id=crypto.randomUUID();if(!uuid.test(d.Id))throw new ApiError(400,'invalid_document_id');
 d.Authors??=author;d.Status??='Borrador · Pendiente de aprobación';d.SceneNumberOffset??=0;d.Revision??=0;d.UpdatedAt??=new Date().toISOString();d.Characters??=[];d.ImportWarnings??=[];d.SourceFileName??=null;d.SourceSha256??=null;d.SourceParagraphs??=0;
 if(typeof d.Authors!=='string'||d.Authors.length>250||!Number.isSafeInteger(d.SceneNumberOffset)||d.SceneNumberOffset<0||d.SceneNumberOffset>10000||!Number.isSafeInteger(d.Revision)||d.Revision<0||typeof d.UpdatedAt!=='string'||!Number.isFinite(Date.parse(d.UpdatedAt))||!Number.isSafeInteger(d.SourceParagraphs)||d.SourceParagraphs<0)throw new ApiError(400,'invalid_metadata');
 for(const c of d.Characters){if(!c||typeof c!=='object'||typeof c.Name!=='string'||!c.Name.trim()||c.ProfileFields&&Object.keys(c.ProfileFields).length>100)throw new ApiError(400,'invalid_characters');for(const key of ['VoiceT1','SourceUrl','BibleProfile','WorkingProfile','Notes'])if(c[key]!=null&&typeof c[key]!=='string')throw new ApiError(400,'invalid_characters');if(c.Favorite!=null&&typeof c.Favorite!=='boolean')throw new ApiError(400,'invalid_characters');c.Id??='local:'+crypto.randomUUID();c.FullName??=c.Name;c.AccentColor??='#BCA9DC';c.ProfileFields??={};}
 for(const scene of d.Scenes){if(!scene||!Array.isArray(scene.Blocks))throw new ApiError(400,'invalid_scenes');if(scene.Id==null||scene.Id==='')scene.Id=crypto.randomUUID();scene.SourceHeading??=null;
  for(const b of scene.Blocks){if(!b||typeof b!=='object'||Object.keys(b).some(key=>!['Id','Kind','CharacterId','Mode','Parenthetical','Text','Cue','SpeakerCue','ExportStyle','SourceLines'].includes(key)))throw new ApiError(400,'invalid_blocks');if(b.Id==null||b.Id==='')b.Id=crypto.randomUUID();if('Mode' in b&&b.Mode==null)throw new ApiError(400,'invalid_voice_mode');b.Mode??='Spoken';b.CharacterId??=null;b.Text??='';b.Cue??='';b.Parenthetical??='';b.SpeakerCue??=null;b.ExportStyle??='Action';b.SourceLines??=null;if((b.Kind==='Dialogue'||b.Kind==='Subjective')&&!b.CharacterId)throw new ApiError(400,'character_required');}
 }
 return validateImportedRevision(JSON.stringify(d),{...d,Characters:[]},project,d.Id,true,shared).document;
}
export function requestCanonical(raw:unknown,depth=0):string{if(depth>32)throw new ApiError(400,'script_too_deep');if(Array.isArray(raw))return '['+raw.map(v=>requestCanonical(v,depth+1)).join(',')+']';if(raw&&typeof raw==='object')return '{'+Object.entries(raw).sort(([a],[b])=>a<b?-1:a>b?1:0).map(([k,v])=>JSON.stringify(k)+':'+requestCanonical(v,depth+1)).join(',')+'}';return JSON.stringify(raw);}
export function episodeKey(value:string){const s=value.trim();return /^\d+$/.test(s)?BigInt(s).toString():s.replace(/[A-Z]/g,c=>c.toLowerCase());}
export type Creation={project_id:string;request_id:string;document_id:string;actor_sub:string;actor_name:string;request_hash:string;draft:string;draft_hash:string;season:number;category:string;episode_key:string;created_at:number;workflow_generation:number};
export async function pendingCreation(env:Env,project:string,document:string){return env.DB.prepare('SELECT * FROM mcp_script_creations WHERE project_id=? AND document_id=?').bind(project,document).first<Creation>();}
export function pendingRow(c:Creation){const d=JSON.parse(c.draft);return {project_id:c.project_id,document_id:c.document_id,hash:c.draft_hash,cgs_id:null,word_id:null,title:d.Title,season:c.season,episode:d.Episode,category:c.category,updated_at:Math.floor(c.created_at/1000),guardadoDrive:false};}
export async function reserveCreation(env:Env,user:User,project:string,request:unknown,raw:unknown){
 if(typeof request!=='string'||!uuid.test(request))throw new ApiError(400,'invalid_request_id');
 const p=await env.DB.prepare('SELECT p.drive_folder_id,pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?').bind(user.sub,project).first<{drive_folder_id:string;role:Role|null}>();const role=p?projectRole(user.role,p.role):null;if(!role)throw new ApiError(403,'project_not_authorized');if(!canEdit(role))throw new ApiError(403,'editor_required');if(!p!.drive_folder_id)throw new ApiError(409,'project_storage_missing');
 if(typeof raw!=='string'||new TextEncoder().encode(raw).length>1800000)throw new ApiError(400,'invalid_script');let parsed:unknown;try{parsed=JSON.parse(raw);}catch{throw new ApiError(400,'invalid_script');}const digest=await hash(requestCanonical(parsed));
 const lookup=()=>env.DB.prepare('SELECT * FROM mcp_script_creations WHERE project_id=? AND request_id=?').bind(project,request).first<Creation>();
 const retry=(old:Creation)=>{if(old.actor_sub!==user.sub||old.request_hash!==digest)throw new ApiError(409,'operation_id_reused');return old;};const previous=await lookup();if(previous)return retry(previous);
 const roster=await projectSpeakerProfiles(env,project);
 const active=new Set(roster.filter(c=>!c.archived&&!c.incidental).map(c=>c.Id));
 const archived=new Set(roster.filter(c=>c.archived).map(c=>c.Id));
 const d=parseCreation(raw,project,user.display_name,active);
 if(d.Characters.some((c:any)=>archived.has(c.Id)))throw new ApiError(409,'character_archived');
 const seed=catalogSeedProfiles(project,d.Characters);
 d.Characters=d.Characters.filter((c:any)=>!seed.has(c.Id));
 if(await env.DB.prepare('SELECT 1 FROM api_documents d LEFT JOIN document_details m ON m.project_id=d.project_id AND m.document_id=d.document_id AND m.hash=d.hash WHERE d.project_id=? AND d.season=? AND m.episode IS NULL').bind(project,d.Season).first())throw new ApiError(409,'project_catalog_incomplete');
 const draft=JSON.stringify(d),draftHash=await hash(draft),at=Date.now();
 const managed=(await env.DB.prepare('SELECT new_documents FROM workflow_project_rollout WHERE project_id=?').bind(project).first<{new_documents:number}>())?.new_documents??0;
 try{const reserve=env.DB.prepare('INSERT INTO mcp_script_creations(project_id,request_id,document_id,actor_sub,actor_name,request_hash,draft,draft_hash,season,category,episode_key,created_at,workflow_generation) VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)').bind(project,request,d.Id,user.sub,user.display_name,digest,draft,draftHash,d.Season,d.Identity.Category,episodeKey(d.Episode),at,managed);
  if(seed.size)await env.DB.batch([reserve,...catalogSeedStatements(env,project,user.sub,seed)]);
  else await reserve.run();}
 catch(error){const concurrent=await lookup();if(concurrent)return retry(concurrent);if(/episode_number_busy/.test(String(error)))throw new ApiError(409,'episode_number_busy');if(/UNIQUE constraint|script_identity_exists/.test(String(error)))throw new ApiError(409,'script_identity_exists');throw error;}
 return (await lookup())!;
}
