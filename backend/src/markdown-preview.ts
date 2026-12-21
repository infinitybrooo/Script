import {createHash} from 'node:crypto';
import {ApiError} from './security';
import type {convertMarkdownRevision} from './markdown-import';
import type {ProjectSpeaker} from './script-characters';

type Owner={sub:string;project:string;document:string};
export type PreviewData={
 markdown:string;sourceFileName:string;sourceSha256:string;seed:string;speakerMap:Record<string,string>;
 hash:string;fingerprint:string;workflowVersion:number|null;catalog:string;
 converted:ReturnType<typeof convertMarkdownRevision>;
};
export const lifetime=30*60*1000;
const owner=(m:Owner)=>JSON.stringify([m.sub,m.project,m.document]);
const digest=(s:string)=>createHash('sha256').update(s).digest('hex');
export function catalogDigest(profiles:readonly ProjectSpeaker[]){
 return digest(JSON.stringify(profiles.map(p=>[p.Id,p.Name,p.FullName,p.ProfileFields?.aliases,p.archived,p.incidental])
  .sort(([a],[b])=>String(a)<String(b)?-1:String(a)>String(b)?1:0)));
}
export function setupMarkdown(sql:SqlStorage){
 sql.exec('CREATE TABLE IF NOT EXISTS markdown_previews(id TEXT PRIMARY KEY,owner TEXT NOT NULL,expires INTEGER NOT NULL,digest TEXT NOT NULL,request TEXT,signature TEXT,UNIQUE(owner,request))');
 sql.exec('CREATE TABLE IF NOT EXISTS markdown_preview_chunks(id TEXT NOT NULL,ordinal INTEGER NOT NULL,body TEXT NOT NULL,PRIMARY KEY(id,ordinal))');
 sql.exec('CREATE INDEX IF NOT EXISTS markdown_expiry ON markdown_previews(expires)');
}
function discard(sql:SqlStorage,id:string){
 sql.exec('DELETE FROM markdown_preview_chunks WHERE id=?',id);
 sql.exec('DELETE FROM markdown_previews WHERE id=?',id);
}
export function expireMarkdown(sql:SqlStorage,now=Date.now()){
 for(const row of sql.exec<{id:string}>('SELECT id FROM markdown_previews WHERE expires<=?',now).toArray())discard(sql,row.id);
 return sql.exec<{expires:number}>('SELECT expires FROM markdown_previews ORDER BY expires LIMIT 1').toArray()[0]?.expires;
}
export function loadMarkdown(sql:SqlStorage,m:Owner,id:string){
 const row=sql.exec<{digest:string;expires:number}>('SELECT digest,expires FROM markdown_previews WHERE id=? AND owner=?',id,owner(m)).toArray()[0];
 if(!row||row.expires<=Date.now())throw new ApiError(404,'preview_missing_or_expired');
 const body=sql.exec<{body:string}>('SELECT body FROM markdown_preview_chunks WHERE id=? ORDER BY ordinal',id).toArray().map(r=>r.body).join('');
 if(digest(JSON.stringify([id,owner(m),row.expires])+body)!==row.digest)throw new ApiError(409,'preview_integrity_failed');
 return {data:JSON.parse(body) as PreviewData,digest:row.digest};
}
export type PreviewRequest={request:string;signature:string};
export function replayMarkdown(sql:SqlStorage,m:Owner,key?:PreviewRequest){
 if(!key)return;
 const row=sql.exec<{id:string;signature:string;expires:number}>('SELECT id,signature,expires FROM markdown_previews WHERE owner=? AND request=? AND expires>?',owner(m),key.request,Date.now()).toArray()[0];
 if(row&&row.signature!==key.signature)throw new ApiError(409,'operation_id_reused');
 return row;
}
// Call within the room transaction, including replacement of an ambiguous preview.
export function saveMarkdown(sql:SqlStorage,m:Owner,data:PreviewData,replace?:string,key?:PreviewRequest){
 const now=Date.now(),expires=now+lifetime,id=crypto.randomUUID(),actor=owner(m);
 expireMarkdown(sql,now);
 const prior=replayMarkdown(sql,m,key);
 if(prior){
  const original=loadMarkdown(sql,m,prior.id).data;
  if(JSON.stringify(original)!==JSON.stringify(data))throw new ApiError(409,'preview_basis_changed');
  return {previewId:prior.id,expiresAt:new Date(prior.expires).toISOString(),expiresIn:Math.ceil((prior.expires-now)/1000),readyToImport:!original.converted.ambiguities.length};
 }
 if(replace){loadMarkdown(sql,m,replace);discard(sql,replace);}
 if(sql.exec<{n:number}>('SELECT count(*) n FROM markdown_previews WHERE owner=?',actor).one().n>=4)throw new ApiError(429,'too_many_active_previews');
 const body=JSON.stringify(data);
 if(new TextEncoder().encode(body).length>8*1024*1024)throw new ApiError(413,'preview_too_large');
 sql.exec('INSERT INTO markdown_previews VALUES(?,?,?,?,?,?)',id,actor,expires,digest(JSON.stringify([id,actor,expires])+body),key?.request??null,key?.signature??null);
 for(let start=0;start<body.length;){
  let end=Math.min(start+64000,body.length);
  if(end<body.length&&/[\uDC00-\uDFFF]/.test(body[end]))end--;
  sql.exec('INSERT INTO markdown_preview_chunks VALUES(?,?,?)',id,start,body.slice(start,end));
  start=end;
 }
 return {previewId:id,expiresAt:new Date(expires).toISOString(),expiresIn:lifetime/1000,readyToImport:!data.converted.ambiguities.length};
}
export const previewReceipt=(m:Owner,id:string)=>'markdown:'+owner(m)+':'+id;
export function consumedBy(sql:SqlStorage,m:Owner,id:string){
 return sql.exec<{result:string}>('SELECT result FROM receipts WHERE id=?',previewReceipt(m,id)).toArray()[0]?.result;
}
export function consumeMarkdown(sql:SqlStorage,m:Owner,id:string,expected:string,operation:string){
 const stored=loadMarkdown(sql,m,id);
 if(stored.digest!==expected||stored.data.converted.ambiguities.length)throw new ApiError(409,'preview_not_ready');
 sql.exec('INSERT INTO receipts VALUES(?,?)',previewReceipt(m,id),operation);
 discard(sql,id);
}
