import {projectSpeakerProfiles} from './project-characters';
import {scriptForRendering} from './script-characters';

import {createHash} from 'node:crypto';
import {strFromU8,unzipSync} from 'fflate';
import {DriveFolders} from './project-storage';
import {driveAccess} from './drive';
import {ApiError,hash} from './security';
import {episodeFileStem,sceneNumber,type NumberBasis} from './episode-number-model';
import {scriptLines,wordSnapshot,type Script} from './mcp-documents';
import {cleanScript,DELIVERY_EXPORTER,DELIVERY_PROFILE,productionFiles} from './production-export';

const root='https://www.googleapis.com/drive/v3/files/';
const wordMime='application/vnd.openxmlformats-officedocument.wordprocessingml.document';
export class NumberDriveError extends ApiError {
 constructor(code:string,readonly retryAt:number|null=null){super(502,code);}
}
function rateLimit(result:Response){
 if(result.status!==429&&result.status!==503)return;
 const header=result.headers.get('Retry-After');
 const delay=header===null?1000:/^\d+$/.test(header)?Number(header)*1000:Date.parse(header)-Date.now();
 throw new NumberDriveError('episode_drive_retry',Date.now()+Math.max(1000,Number.isFinite(delay)?delay:1000));
}
export async function episodeDrive(env:Env,transport:typeof fetch){
 let oauthRetry:NumberDriveError|null=null;
 const oauth:typeof fetch=async (input,init)=>{
  if(oauthRetry)return new Response(null,{status:429,headers:{'Retry-After':String(Math.max(1,Math.ceil(((oauthRetry.retryAt??Date.now())-Date.now())/1000)))}});
  const result=await transport(input,init);
  try{rateLimit(result);}catch(error){oauthRetry=error as NumberDriveError;}
  return result;
 };
 let token:string;
 try{token=await driveAccess(env,oauth);}catch(error){throw oauthRetry??error;}
 const headers={Authorization:'Bearer '+token};
 const http:typeof fetch=async (input,init)=>{
  const result=await transport(input,init);
  rateLimit(result);
  return result;
 };
 async function download(id:string){
  const result=await http(root+encodeURIComponent(id)+'?alt=media',{headers,signal:AbortSignal.timeout(15000)});
  rateLimit(result);
  if(!result.ok)throw new NumberDriveError('episode_drive_read_failed');
  const reader=result.body?.getReader();
  if(!reader)throw new NumberDriveError('episode_drive_read_failed');
  const chunks:Uint8Array[]=[];let size=0;
  while(true){const part=await reader.read();if(part.done)break;
   size+=part.value.length;if(size>8*1024*1024){await reader.cancel();throw new NumberDriveError('episode_drive_file_too_large');}chunks.push(part.value);}
  const bytes=new Uint8Array(size);let offset=0;
  for(const chunk of chunks){bytes.set(chunk,offset);offset+=chunk.length;}
  return bytes;
 }
 async function read(id:string,expected:string){
  const data=await download(id);
  if(createHash('sha256').update(data).digest('hex')!==expected)throw new ApiError(409,'episode_drive_hash_mismatch');
  const raw=new TextDecoder('utf-8',{fatal:true,ignoreBOM:false}).decode(data);
  return {raw,doc:JSON.parse(raw) as Script};
 }
 async function files(project:string,folderRoot:string,basis:NumberBasis,doc:Script,raw:string,at:number,fingerprint:string){
  const sha=await hash(raw),final=basis.stage==='final',id=basis.documentId;
  const key=final?await hash([DELIVERY_PROFILE,DELIVERY_EXPORTER,basis.version,basis.revision+1,sha].join(':')):sha;
  const drive=new DriveFolders(headers.Authorization.slice(7),http);
  const table=final?'production_delivery_attempts':'api_document_attempts',column=final?'delivery_key':'hash';
  type Attempt={folder_id:string;cgs_id:string;word_id:string;pdf_id?:string;markdown_id?:string};
  const get=()=>env.DB.prepare('SELECT * FROM '+table+' WHERE project_id=? AND document_id=? AND '+column+'=?').bind(project,id,key).first<Attempt>();
  let attempt=await get();
  if(!attempt){
   const lease=crypto.randomUUID(),now=Math.floor(Date.now()/1000);
   await env.DB.prepare("INSERT INTO api_document_locks VALUES(?,?,?,?) ON CONFLICT(project_id,document_id) DO UPDATE SET owner=excluded.owner,expires_at=excluded.expires_at WHERE expires_at<=?").bind(project,'__folders__',lease,now+300,now).run();
   if(!await env.DB.prepare("SELECT 1 FROM api_document_locks WHERE project_id=? AND document_id='__folders__' AND owner=?").bind(project,lease).first())
    throw new NumberDriveError('episode_drive_folders_busy',Date.now()+1000);
   try {
   const folder=async (parent:string,name:string)=>(await drive.match(parent,name))?.id??(await drive.create(await drive.generate(),parent,name)).id;
   const production=await folder(folderRoot,'Producción Script Editor');
   const season=await folder(production,'Temporada '+String(basis.season).padStart(2,'0'));
   const scripts=await folder(season,'Guiones editables');
   const revision=await folder(scripts,id+'__'+(final?'entrega_':'')+key.slice(0,16));
   const ids=[await drive.generate(),await drive.generate()];
   if(final)ids.push(await drive.generate(),await drive.generate());
   await env.DB.prepare('INSERT INTO '+table+' VALUES('+Array.from({length:4+ids.length},()=>'?').join(',')+') ON CONFLICT DO NOTHING').bind(project,id,key,revision,...ids).run();
   attempt=await get();
   }finally{await env.DB.prepare("DELETE FROM api_document_locks WHERE project_id=? AND document_id='__folders__' AND owner=?").bind(project,lease).run();}
  }
  if(!attempt)throw new NumberDriveError('episode_drive_attempt_missing');
  const folder=attempt.folder_id,stem=episodeFileStem(basis.season,basis.to,basis.title);
  const rendered=scriptForRendering(doc,await projectSpeakerProfiles(env,project));
  const release=final?await productionFiles(rendered,{workflowVersion:basis.version,revision:basis.revision+1,at}):null;
  const word=new Uint8Array(release?.word??wordSnapshot(rendered));
  const props={infinityDocument:id,infinitySeason:String(basis.season),infinityEpisode:basis.to,infinityCategory:basis.category,infinityHash:sha};
  async function upload(fileId:string,name:string,mime:string,bytes:Uint8Array<ArrayBuffer>){
   const url=root+encodeURIComponent(fileId)+'?fields=id,name,md5Checksum,size,appProperties';
   const expected=createHash('md5').update(bytes).digest('hex');
   let meta=await http(url,{headers,signal:AbortSignal.timeout(15000)});
   rateLimit(meta);
   if(meta.status===404){
    const boundary='infinity'+crypto.randomUUID();
    const payload=new Blob(['--'+boundary+'\r\nContent-Type: application/json; charset=UTF-8\r\n\r\n'+
     JSON.stringify({id:fileId,name,parents:[folder],mimeType:mime,appProperties:props})+
     '\r\n--'+boundary+'\r\nContent-Type: '+mime+'\r\n\r\n',bytes,'\r\n--'+boundary+'--']);
    const written=await http('https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id',{method:'POST',headers:{...headers,'Content-Type':'multipart/related; boundary='+boundary},body:payload,signal:AbortSignal.timeout(20000)});
    rateLimit(written);await written.body?.cancel();
    if(!written.ok&&written.status!==409)throw new NumberDriveError('episode_drive_write_failed');
    meta=await http(url,{headers,signal:AbortSignal.timeout(15000)});rateLimit(meta);
   }
   if(!meta.ok)throw new NumberDriveError('episode_drive_verification_pending');
   const stored=await meta.json() as {name:string;md5Checksum:string;size:string;appProperties:Record<string,string>};
   if(stored.md5Checksum!==expected||Number(stored.size)!==bytes.length||stored.name!==name||
      Object.entries(props).some(([k,v])=>stored.appProperties?.[k]!==v))throw new ApiError(409,'episode_drive_verification_mismatch');
   return createHash('sha256').update(bytes).digest('hex');
  }
  await upload(attempt.cgs_id,stem+'.cgs.json','application/json',new Uint8Array(new TextEncoder().encode(raw)));
  const wordHash=await upload(attempt.word_id,stem+'.docx',wordMime,word);
  let delivery=null;
  if(release){
   const pdfHash=await upload(attempt.pdf_id!,stem+'.pdf','application/pdf',new Uint8Array(release.pdf));
   const markdownHash=await upload(attempt.markdown_id!,stem+'.md','text/markdown',new Uint8Array(new TextEncoder().encode(release.markdown)));
   delivery={key,profile:DELIVERY_PROFILE,exporter:DELIVERY_EXPORTER,pdf:attempt.pdf_id,markdown:attempt.markdown_id,wordHash,pdfHash,markdownHash};
  }
  return {hash:sha,fingerprint,cgs:attempt.cgs_id,word:attempt.word_id,delivery,historyId:crypto.randomUUID()};
 }
 return {read,download,files};
}
export function wordNumberingProblems(doc:Script,word:Uint8Array,clean=false){
 const file=unzipSync(word,{filter:f=>f.name==='word/document.xml'&&f.originalSize<=16*1024*1024})['word/document.xml'];
 if(!file)return ['invalid_word_document'];
 const xml=strFromU8(file),entities:Record<string,string>={amp:'&',lt:'<',gt:'>',quot:'"',apos:"'"};
 const paras=[...xml.matchAll(/<w:p(?:\s[^>]*)?>[\s\S]*?<\/w:p>/g)].map(([p])=>({
  style:/<w:pStyle\s+w:val="([^"]+)"/.exec(p)?.[1],
  text:[...p.matchAll(/<w:t(?: [^>]*)?>([\s\S]*?)<\/w:t>|<w:br\s*\/>/g)].map(m=>m[1]??'\n').join('').replace(/&(amp|lt|gt|quot|apos);/g,(_,v:string)=>entities[v]!)
 }));
 const errors:string[]=[];
 if(doc.Episode&&!paras.some(p=>p.style==='CoverInfo'&&p.text.startsWith('Temporada '+doc.Season+' · ')&&p.text.endsWith(' · '+doc.Episode)))errors.push('word_episode_mismatch');
 const expected=scriptLines(clean?cleanScript(doc):doc);
 const headings=paras.filter(p=>p.style==='Scene');
 if(expected.filter(l=>l.Style==='Scene').length!==headings.length||headings.some((p,i)=>{
  const scene=doc.Scenes[i];if(!scene)return true;
  const n=sceneNumber(doc,scene,i);
  return p.text!==n&&!p.text.startsWith(n+' ')&&!p.text.startsWith(n+'·');
 }))errors.push('word_scene_numbers_mismatch');
 const sceneStyles=new Set(['Cover','CoverInfo','Scene']);
 const actualBody=paras.filter(p=>p.style&&!sceneStyles.has(p.style));
 const expectedBody=expected.filter(p=>!sceneStyles.has(p.Style));
 if(actualBody.length!==expectedBody.length||actualBody.some((p,i)=>p.style!==expectedBody[i]?.Style||p.text!==expectedBody[i]?.Text.replace(/\r\n?/g,'\n')))
  errors.push('word_body_differs_from_cgs_export');
 return errors;
}
