import {ApiError,jsonBody} from './security';
import {auditStatement,now,response,type User} from './administration';
import {windowsUpdateKey} from './windows-update-key';
export type WindowsManifest={schema:number;package:string;channel:string;version:string;versionCode:number;architecture:string;size:number;sha256:string;artifactId:string;notes:string;issuedAt:number;minUpdaterVersion:number};
type Envelope={payload:string;signature:string};
type Release={id:string;channel:string;version:string;version_code:number;size:number;sha256:string;artifact_id:string;artifact_version:string;envelope_json:string;revoked_at:number|null};
function bytes(text:string){try{return Uint8Array.from(atob(text),c=>c.charCodeAt(0));}catch{throw new ApiError(400,'invalid_release_signature');}}
export async function verifyWindowsRelease(input:unknown,key=windowsUpdateKey):Promise<{envelope:Envelope;manifest:WindowsManifest}>{
 const e=input as Envelope;if(!e||typeof e.payload!=='string'||e.payload.length>16000||typeof e.signature!=='string'||e.signature.length>1024)throw new ApiError(400,'invalid_release');
 const publicKey=await crypto.subtle.importKey('spki',bytes(key),{name:'RSASSA-PKCS1-v1_5',hash:'SHA-256'},false,['verify']);
 if(!await crypto.subtle.verify('RSASSA-PKCS1-v1_5',publicKey,bytes(e.signature),new TextEncoder().encode(e.payload)))throw new ApiError(400,'invalid_release_signature');
 let m:WindowsManifest;try{m=JSON.parse(new TextDecoder('utf-8',{fatal:true,ignoreBOM:true}).decode(bytes(e.payload))) as WindowsManifest;}catch{throw new ApiError(400,'invalid_release');}
 if(!m||typeof m!=='object'||Array.isArray(m))throw new ApiError(400,'invalid_release');
 const parts=typeof m.version==='string'&&/^\d{1,3}\.\d{1,3}\.\d{1,3}$/.test(m.version)?m.version.split('.').map(Number):[];
 if(m.versionCode<1||m.schema!==1||m.package!=='studio.infinitybrothers.script.windows'||m.architecture!=='x64'||!['stable','beta'].includes(m.channel)||parts.length!==3||m.versionCode!==parts[0]!*1000000+parts[1]!*1000+parts[2]!||!Number.isSafeInteger(m.size)||m.size<1||m.size>200*1024*1024||typeof m.sha256!=='string'||!/^[a-f0-9]{64}$/.test(m.sha256)||m.artifactId!==`windows/sha256/${m.sha256}.exe`||typeof m.notes!=='string'||m.notes.length>4000||!Number.isSafeInteger(m.issuedAt)||m.issuedAt<1||m.issuedAt>now()+300||m.minUpdaterVersion!==1)throw new ApiError(400,'invalid_release');
 return {envelope:{payload:e.payload,signature:e.signature},manifest:m};
}
export async function windowsReleases(request:Request,env:Env,user:User,path:string,verify:typeof verifyWindowsRelease=verifyWindowsRelease):Promise<Response|null>{
 if(!path.startsWith('/v1/windows/releases')&&!path.startsWith('/v1/admin/windows/releases'))return null;
 const bucket=env.SCRIPT_UPDATES;
 if(path.startsWith('/v1/admin/')&&user.role!=='administrator')throw new ApiError(403,'administrator_required');
 if(request.method==='GET'&&path==='/v1/windows/releases/latest'){
  const selected=new URL(request.url).searchParams.get('channel')??'stable';if(!['stable','beta'].includes(selected))throw new ApiError(400,'invalid_channel');if(selected==='beta'&&user.role!=='administrator')throw new ApiError(403,'administrator_required');
  const r=await env.DB.prepare('SELECT * FROM windows_releases WHERE channel=? ORDER BY version_code DESC LIMIT 1').bind(selected).first<Release>();return response({release:r&&!r.revoked_at?{id:r.id,envelope:JSON.parse(r.envelope_json)}:null});
 }
 if(request.method==='POST'&&path==='/v1/admin/windows/releases'){
  const {envelope,manifest:m}=await verify(await jsonBody(request));if(!bucket)throw new ApiError(503,'update_storage_unavailable');const object=await bucket.head(m.artifactId);if(!object||object.size!==m.size)throw new ApiError(409,'artifact_not_verified');
  const existing=await env.DB.prepare('SELECT * FROM windows_releases WHERE channel=? AND version_code=?').bind(m.channel,m.versionCode).first<Release>();if(existing&&existing.envelope_json===JSON.stringify(envelope)&&!existing.revoked_at&&existing.artifact_version===object.etag)return response({id:existing.id,published:true,alreadyPublished:true});
  const id=crypto.randomUUID(),at=now();const inserted=await env.DB.batch([env.DB.prepare('INSERT INTO windows_releases SELECT ?,?,?,?,?,?,?,?,?,?,?,NULL WHERE NOT EXISTS(SELECT 1 FROM windows_releases WHERE channel=? AND version_code>=?)').bind(id,m.channel,m.version,m.versionCode,m.size,m.sha256,m.artifactId,object.etag,JSON.stringify(envelope),at,user.sub,m.channel,m.versionCode),env.DB.prepare("INSERT INTO admin_events SELECT ?,?,'windows.release.published',?,? WHERE EXISTS(SELECT 1 FROM windows_releases WHERE id=?)").bind(crypto.randomUUID(),user.sub,id,at,id)]);if(!inserted[0]?.meta.changes)throw new ApiError(409,'version_not_newer');return response({id,published:true},201);
 }
 const download=/^\/v1\/windows\/releases\/([a-f0-9-]{36})\/installer$/.exec(path);
 if(download&&request.method==='GET'){
  const r=await env.DB.prepare('SELECT * FROM windows_releases WHERE id=? AND revoked_at IS NULL').bind(download[1]).first<Release>();if(!r)throw new ApiError(404,'release_unavailable');if(r.channel==='beta'&&user.role!=='administrator')throw new ApiError(403,'administrator_required');if(!bucket)throw new ApiError(503,'update_storage_unavailable');if(request.headers.has('Range'))throw new ApiError(416,'restart_download');
  const object=await bucket.get(r.artifact_id);if(!object||object.size!==r.size||object.etag!==r.artifact_version)throw new ApiError(409,'artifact_changed');return new Response(object.body,{headers:{'Content-Type':'application/octet-stream','Content-Length':String(r.size),'Content-Disposition':`attachment; filename="Infinity-Script-Windows-${r.version}-Setup.exe"`,'Cache-Control':'private, no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer'}});
 }
 const revoke=/^\/v1\/admin\/windows\/releases\/([a-f0-9-]{36})\/revoke$/.exec(path);if(revoke&&request.method==='POST'){await env.DB.batch([env.DB.prepare('UPDATE windows_releases SET revoked_at=? WHERE id=? AND revoked_at IS NULL').bind(now(),revoke[1]),auditStatement(env,user.sub,'windows.release.revoked',revoke[1])]);return response({revoked:true});}
 throw new ApiError(404,'not_found');
}
