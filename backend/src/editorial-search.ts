import type {User} from './administration';
import {driveAccess} from './drive';
import {documentSync} from './document-sync';
import {eligible,scan,offset,validLabel} from './mcp-editorial';
import {projectSpeakerProfiles} from './project-characters';
import {scriptCharacterResolver} from './script-characters';
import {ApiError,asApiError,hash,projectRole} from './security';
import {serviceOrigin} from './service-origin';
import {mergeImportMetadata,applyScript,scriptElements,type Script} from './mcp-documents';
import {pendingCreation,pendingRow} from './script-create';

export async function getDocument(env:Env,user:User,token:string,project:string,document:string,http:typeof fetch){
 let row=await env.DB.prepare('SELECT d.*,pp.role assigned FROM api_documents d LEFT JOIN project_permissions pp ON pp.project_id=d.project_id AND pp.user_sub=? WHERE d.project_id=? AND d.document_id=?').bind(user.sub,project,document).first<any>();
 let creation=row?null:await pendingCreation(env,project,document);if(!row&&creation){const access=await env.DB.prepare('SELECT role FROM project_permissions WHERE project_id=? AND user_sub=?').bind(project,user.sub).first<{role:any}>();row={...pendingRow(creation),assigned:access?.role};}if(!row)throw new ApiError(404,'document_missing');const role=projectRole(user.role,row.assigned);if(!role)throw new ApiError(403,'project_not_authorized');
 const headers={Authorization:'Bearer '+token},path=`/v1/projects/${project}/documents/${document}`,r=await documentSync(new Request(serviceOrigin(env)+path+'/cgs?hash='+row.hash,{headers}),env,user,path+'/cgs',http);
 if(!r?.ok||!r.body)throw new ApiError(r?.status&&!r.ok?r.status:502,'document_download_failed');
 const reader=r.body!.getReader();let length=0,text='';const decoder=new TextDecoder();while(true){const next=await reader.read();if(next.done)break;length+=next.value.length;if(length>5*1024*1024){await reader.cancel();throw new ApiError(413,'file_too_large');}text+=decoder.decode(next.value,{stream:true});}text+=decoder.decode();
 if(await hash(text)!==row.hash)throw new ApiError(409,'snapshot_changed');
 const source=JSON.parse(text) as Script;if(source.Id!==document||source.Identity?.ProjectId!==project||!Array.isArray(source.Scenes)||!source.Characters)throw new ApiError(409,'invalid_document');
 const member:{sub:string;name:string;sessionHash:string;project:string;document:string;workflowVersion?:number}={sub:user.sub,name:user.display_name,sessionHash:await hash(token),project,document};
 const room=env.SCRIPT_ROOMS.getByName(project+':'+document);let snapshot=await room.connectorSnapshot(member);
 if(!Object.keys(snapshot.values).length){creation??=await pendingCreation(env,project,document);if(creation){await room.connectorCreate(member,creation.request_id,scriptElements(JSON.parse(creation.draft)),creation.actor_name,creation.actor_sub,creation.created_at,creation.workflow_generation===1);snapshot=await room.connectorSnapshot(member);}}
 const sourceSha256=source.SourceSha256;
 if(snapshot.importMetadata)mergeImportMetadata(source,JSON.parse(snapshot.importMetadata));
 const values=Object.keys(snapshot.values).length?snapshot.values:Object.fromEntries(Object.entries(scriptElements(source)).map(([key,value])=>[key,{value,revision:0}]));
 return {row,role,source,raw:text,sourceSha256,member,room,snapshot,values,headers,path};
}

type Cursor={documentOffset:number;matchOffset:number};
export type SeasonArgs={mode:'search'|'continuity';season:number;query?:string;characterId?:string;throughEpisode?:number;cursor?:Cursor};
type Hit={documentId:string;season:number;episode:string;title:string;sceneId:string;blockId:string;anchor:string;speaker:string|null;text:string;modality:string|null};
export type SeasonPage={hits:Hit[];skipped:{documentId:string;reason:string}[];next:Cursor|null};
type Fetcher=typeof fetch;

export async function seasonQuery(env:Env,user:User,token:string,project:string,args:SeasonArgs,http:Fetcher):Promise<SeasonPage>{
 // The apps serialize absent options as null.
 args=Object.fromEntries(Object.entries(args).filter(([,v])=>v!==null)) as SeasonArgs;
 if(Object.keys(args).some(k=>!['mode','season','query','characterId','throughEpisode','cursor'].includes(k))||
  args.mode==='search'&&(typeof args.query!=='string'||!args.query.trim())||
  args.mode==='continuity'&&(typeof args.characterId!=='string'||!args.characterId.trim()||args.throughEpisode==null))
  throw new ApiError(400,'invalid_arguments');
 if(!['search','continuity'].includes(args.mode)||args.cursor!=null&&(!Number.isSafeInteger(args.cursor.documentOffset)||!Number.isSafeInteger(args.cursor.matchOffset)))throw new ApiError(400,'invalid_filter');
 const name=args.mode==='search'?'search_season':'character_continuity';
 const {hits,skipped,next}=await seasonScan(env,user,token,project,name,{season:args.season,query:args.query,characterId:args.characterId,
  throughEpisode:args.throughEpisode,documentOffset:args.cursor?.documentOffset,matchOffset:args.cursor?.matchOffset},http);
 return {hits:hits.map(h=>h.native),skipped,next};
}

export async function seasonScan(env:Env,user:User,token:string,project:string,name:string,args:Record<string,unknown>,http:Fetcher){
  const season=offset(args.season),docIndex=offset(args.documentOffset),skip=offset(args.matchOffset);
  if(!season||name==='character_continuity'&&args.throughEpisode===undefined)throw new ApiError(400,'invalid_filter');
  const episode=offset(args.throughEpisode),query=name==='search_season'?validLabel(args.query):'';
  const characterId=name==='character_continuity'||args.characterId!==undefined?validLabel(args.characterId):'';
  const hits:{native:Hit;mcp:ReturnType<typeof scan>['hits'][number]&{documentId:string;title:string;season:number;episode:string;base:number;workflowVersion?:number}}[]=[];
  const result=await visitSeason(env,user,token,project,name,season,episode,docIndex,http,({doc,state,documentId,shared,i})=>{
   const start=i===docIndex?skip:0;
   const page=scan(doc,name,query,characterId,start,shared),resolver=scriptCharacterResolver(doc,shared);
   const slice=page.hits.slice(0,20-hits.length);
   for(const h of slice){
    const block=JSON.parse(state.values[h.key]!.value);
    const native:Hit={documentId,title:doc.Title,season:doc.Season,episode:String(doc.Episode),sceneId:h.sceneId,blockId:h.key.slice(6),
     anchor:h.heading,speaker:resolver.resolveSpeaker(block).character?.Name??null,text:h.text,modality:block.Mode??null};
    hits.push({native,mcp:{...h,documentId,title:doc.Title,season:doc.Season,episode:doc.Episode,base:state.values[h.key]!.revision,workflowVersion:state.snapshot.workflow?.version}});
   }
   if(page.more||slice.length<page.hits.length)return start+slice.length;
   return hits.length>=20?'stop':undefined;
  });
  return {...result,hits};
}

type Visit={doc:Script;state:Awaited<ReturnType<typeof getDocument>>;documentId:string;shared:Awaited<ReturnType<typeof projectSpeakerProfiles>>;i:number};
export async function visitSeason(env:Env,user:User,token:string,project:string,name:string,season:number,episode:number,docIndex:number,http:Fetcher,
 visit:(item:Visit)=>number|'stop'|void|Promise<void>){
  const path='/v1/projects/'+project+'/documents';
  const response=await documentSync(new Request(serviceOrigin(env)+path,{headers:{Authorization:'Bearer '+token}}),env,user,path,http);
  if(!response?.ok)throw new ApiError(response?.status??404,'not_found');
  const rows=(await response.json() as any[]).filter((r:any)=>eligible(r,name,season,episode))
   .sort((a,b)=>Number(a.season)-Number(b.season)||String(a.episode).localeCompare(String(b.episode),'es',{numeric:true})||a.document_id.localeCompare(b.document_id));
  const shared=await projectSpeakerProfiles(env,project);
  let driveToken:string|undefined;
  const skipped=[];let next:Cursor|null=null;
  for(let i=docIndex;i<rows.length&&i<docIndex+3;i++){
   const documentId=rows[i].document_id;
   next=i+1<rows.length?{documentOffset:i+1,matchOffset:0}:null;
   let state;
   try{
    if(rows[i].guardadoDrive!==false){
     const {word_id,cgs_id}=rows[i];
     if(!word_id||!cgs_id)throw new ApiError(404,'document_missing');
     driveToken??=await driveAccess(env,http);
     const word=await http('https://www.googleapis.com/drive/v3/files/'+encodeURIComponent(word_id)+'?fields=size,trashed',{headers:{Authorization:'Bearer '+driveToken}});
     if(word.status===404)throw new ApiError(404,'document_missing');
     if(!word.ok)throw new ApiError(502,'document_download_failed');
     const info=await word.json() as {size:string;trashed?:boolean};
     if(info.trashed)throw new ApiError(404,'document_missing');
     if(Number(info.size)>5*1024*1024)throw new ApiError(413,'file_too_large');
    }
    state=await getDocument(env,user,token,project,documentId,async(input,init)=>{
     const response=await http(input,init);
     // documentSync normaliza los fallos de descarga de Drive a 502.
     if(response.status===404)throw new ApiError(404,'document_missing');
     return response;
    });
   }catch(e){
    const error=e instanceof SyntaxError?new ApiError(409,'invalid_document'):asApiError(e);
    if(!error)throw e;
    const reason=error.code==='invalid_document'?'document_invalid':error.code==='episode_number_checkpoint_pending'?'document_busy':
     error.status===413?'document_too_large':error.status===404?'document_missing':
     ['snapshot_changed','document_conflict'].includes(error.code)?'hash_mismatch':
     error.status===502?'document_download_failed':null;
    if(!reason)throw e;
    skipped.push({documentId,reason});
    continue;
   }
   const cut=await visit({doc:applyScript(state.source,state.values),state,documentId,shared,i});
   if(typeof cut==='number')next={documentOffset:i,matchOffset:cut};
   if(cut!==undefined)break;
  }
  return {totalDocuments:rows.length,skipped,next};
}
