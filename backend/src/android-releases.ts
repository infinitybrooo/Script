import {ApiError,jsonBody} from './security';
import {auditStatement,now,response,type User} from './administration';
import {driveAccess} from './drive';

export const apkFolder='1Izyob6wbgn5okvizeSNhSiz-0TMPqJjV';
export const apkPackage='studio.infinitybrothers.script';
export const apkCertificate='5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218';
const maxApk=160*1024*1024;
type Release={id:string;channel:string;version:string;version_code:number;package:string;size:number;sha256:string;certificate_sha256:string;min_sdk:number;notes:string;provider:string;artifact_id:string;artifact_version:string;published_at:number;published_by:string;revoked_at:number|null};
type Artifact={size:number;sha256:string;version:string};
export interface ArtifactStore {head(id:string):Promise<Artifact>;read(id:string,version:string):Promise<ReadableStream<Uint8Array>>;}

// R2 stays private: no r2.dev, public domain or signed URL carrying a session.
// Supply this adapter after the owner enables R2 and adds a binding to this Worker.
export class R2ApkStore implements ArtifactStore {
 constructor(readonly bucket:R2Bucket){}
 async head(id:string){const o=await this.bucket.head(id);if(!o)throw new ApiError(404,'artifact_unavailable');const declared=/^android\/sha256\/([a-f0-9]{64})\.apk$/.exec(id)?.[1];return {size:o.size,sha256:o.customMetadata?.sha256??declared??'',version:o.etag};}
 async read(id:string,version:string){const o=await this.bucket.get(id);if(!o||o.etag!==version)throw new ApiError(409,'artifact_changed');return o.body;}
}
class DriveApkStore implements ArtifactStore {
 constructor(readonly env:Env,readonly http:typeof fetch){}
 async head(id:string){
  if(!/^[A-Za-z0-9_-]{10,160}$/.test(id))throw new ApiError(400,'invalid_artifact');
  const access=await driveAccess(this.env,this.http);
  const request=this.http;const r=await request('https://www.googleapis.com/drive/v3/files/'+id+'?fields=id,name,size,version,sha256Checksum,parents,trashed,mimeType',{headers:{Authorization:'Bearer '+access},redirect:'manual',signal:AbortSignal.timeout(15000)});
  if(!r.ok)throw new ApiError(502,'artifact_unavailable');
  const f=await r.json() as {name?:string;size?:string;version?:string;sha256Checksum?:string;parents?:string[];trashed?:boolean;mimeType?:string};
  if(f.trashed||!f.parents?.includes(apkFolder)||!f.name?.endsWith('.apk')||!f.version||!f.sha256Checksum)throw new ApiError(409,'artifact_not_verified');
  return {size:Number(f.size),sha256:f.sha256Checksum.toLowerCase(),version:f.version};
 }
 async read(id:string,version:string){
  const current=await this.head(id);if(current.version!==version)throw new ApiError(409,'artifact_changed');
  const access=await driveAccess(this.env,this.http);
  const request=this.http;const r=await request('https://www.googleapis.com/drive/v3/files/'+id+'?alt=media',{headers:{Authorization:'Bearer '+access},redirect:'manual',signal:AbortSignal.timeout(300000)});
  if(!r.ok||!r.body)throw new ApiError(502,'artifact_unavailable');return r.body;
 }
}
function channel(value:unknown){if(value!=='stable'&&value!=='beta')throw new ApiError(400,'invalid_channel');return value;}
function manifest(r:Release){return {id:r.id,channel:r.channel,version:r.version,versionCode:r.version_code,package:r.package,size:r.size,sha256:r.sha256,certificateSha256:r.certificate_sha256,minSdk:r.min_sdk,notes:r.notes,publishedAt:r.published_at};}
export async function androidReleases(request:Request,env:Env,user:User,path:string,http:typeof fetch,r2?:ArtifactStore):Promise<Response|null>{
 if(!path.startsWith('/v1/android/releases')&&!path.startsWith('/v1/admin/android/releases'))return null;
 const store=(provider:string):ArtifactStore=>{if(provider==='drive')return new DriveApkStore(env,http);if(provider==='r2'&&r2)return r2;throw new ApiError(503,'update_storage_unavailable');};
 if(request.method==='GET'&&path==='/v1/android/releases/latest'){
  const selected=channel(new URL(request.url).searchParams.get('channel')??'stable');
  if(selected==='beta'&&user.role!=='administrator')throw new ApiError(403,'administrator_required');
  const latest=await env.DB.prepare('SELECT * FROM android_releases WHERE channel=? ORDER BY version_code DESC LIMIT 1').bind(selected).first<Release>();
  // Never fall back silently to an older build if the latest release was withdrawn.
  return response({release:latest&&!latest.revoked_at?manifest(latest):null});
 }
 const download=/^\/v1\/android\/releases\/([a-f0-9-]{36})\/apk$/.exec(path);
 if(download&&request.method==='GET'){
  const r=await env.DB.prepare('SELECT * FROM android_releases WHERE id=? AND revoked_at IS NULL').bind(download[1]).first<Release>();
  if(!r)throw new ApiError(404,'release_unavailable');if(r.channel==='beta'&&user.role!=='administrator')throw new ApiError(403,'administrator_required');
  if(request.headers.has('Range'))throw new ApiError(416,'restart_download');
  const artifact=store(r.provider),head=await artifact.head(r.artifact_id);
  if(head.size!==r.size||head.sha256!==r.sha256||head.version!==r.artifact_version)throw new ApiError(409,'artifact_changed');
  return new Response(await artifact.read(r.artifact_id,r.artifact_version),{headers:{'Content-Type':'application/vnd.android.package-archive','Content-Length':String(r.size),'Content-Disposition':`attachment; filename="Infinity-Script-Android-${r.version}.apk"`,'Cache-Control':'private, no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer'}});
 }
 if(!path.startsWith('/v1/admin/'))throw new ApiError(405,'method_not_allowed');
 if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
 if(request.method==='GET'&&path==='/v1/admin/android/releases')return response((await env.DB.prepare('SELECT id,channel,version,version_code,sha256,size,published_at,revoked_at FROM android_releases ORDER BY version_code DESC LIMIT 100').all()).results);
 if(request.method==='POST'&&path==='/v1/admin/android/releases'){
  const b=await jsonBody(request),selected=channel(b.channel);
  if(typeof b.version!=='string'||!/^\d{1,3}\.\d{1,3}\.\d{1,3}$/.test(b.version)||!Number.isSafeInteger(b.versionCode)||Number(b.versionCode)<1||Number(b.versionCode)>2100000000||b.package!==apkPackage||b.certificateSha256!==apkCertificate||!Number.isSafeInteger(b.size)||Number(b.size)<1||Number(b.size)>maxApk||typeof b.sha256!=='string'||!(/^[a-f0-9]{64}$/).test(b.sha256)||!Number.isInteger(b.minSdk)||Number(b.minSdk)<29||Number(b.minSdk)>100||typeof b.notes!=='string'||b.notes.length>4000||typeof b.artifactId!=='string'||!(/^[A-Za-z0-9_./-]{10,250}$/).test(b.artifactId)||b.artifactId.includes('..')||(b.provider!=='drive'&&b.provider!=='r2'))throw new ApiError(400,'invalid_release');
  const object=await store(b.provider).head(b.artifactId);if(object.size!==b.size||object.sha256!==b.sha256)throw new ApiError(409,'artifact_not_verified');
  const id=crypto.randomUUID(),at=now();
  // INSERT..SELECT enforces monotonicity atomically, including revoked builds.
  const inserted=await env.DB.batch([env.DB.prepare('INSERT INTO android_releases SELECT ?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,NULL WHERE NOT EXISTS(SELECT 1 FROM android_releases WHERE channel=? AND version_code>=?)').bind(id,selected,b.version,b.versionCode,apkPackage,b.size,b.sha256,apkCertificate,b.minSdk,b.notes,b.provider,b.artifactId,object.version,at,user.sub,selected,b.versionCode),env.DB.prepare("INSERT INTO admin_events SELECT ?,?,'android.release.published',?,? WHERE EXISTS(SELECT 1 FROM android_releases WHERE id=?)").bind(crypto.randomUUID(),user.sub,id,at,id)]);
  if(!inserted[0]?.meta.changes)throw new ApiError(409,'version_not_newer');return response({id,published:true},201);
 }
 const revoke=/^\/v1\/admin\/android\/releases\/([a-f0-9-]{36})\/revoke$/.exec(path);
 if(revoke&&request.method==='POST'){await env.DB.batch([env.DB.prepare('UPDATE android_releases SET revoked_at=? WHERE id=? AND revoked_at IS NULL').bind(now(),revoke[1]),auditStatement(env,user.sub,'android.release.revoked',revoke[1])]);return response({revoked:true});}
 throw new ApiError(404,'not_found');
}
