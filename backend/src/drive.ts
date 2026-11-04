import type {JWTPayload} from "jose";
import {ApiError,hash,jsonBody,randomToken} from "./security";
import {auditStatement,now,response,type User} from "./administration";
const origin="https://infinity-script-api-staging.ramonhern11.workers.dev";
const callback=origin+"/v1/drive/oauth/callback";
const fileScope="https://www.googleapis.com/auth/drive.file";
const readScope="https://www.googleapis.com/auth/drive.readonly";
type Verify=(token:string,clientId:string)=>Promise<JWTPayload>;
const b64=(bytes:Uint8Array)=>btoa(String.fromCharCode(...bytes));
function bytes(value:string):Uint8Array<ArrayBuffer> {return Uint8Array.from(atob(value),c=>c.charCodeAt(0));}
async function key(value:string){const material=bytes(value);if(material.length!==32)throw new ApiError(503,"drive_key_not_configured");return await crypto.subtle.importKey("raw",material,{name:"AES-GCM"},false,["encrypt","decrypt"]);}
export async function seal(value:string,secret:string,purpose:string):Promise<string> {
  const iv=crypto.getRandomValues(new Uint8Array(12));
  const cipher=await crypto.subtle.encrypt({name:"AES-GCM",iv,additionalData:new TextEncoder().encode(purpose)},await key(secret),new TextEncoder().encode(value));
  return b64(iv)+"."+b64(new Uint8Array(cipher));
}
export async function unseal(value:string,secret:string,purpose:string):Promise<string> {
  const [iv,cipher]=value.split(".");const plain=await crypto.subtle.decrypt({name:"AES-GCM",iv:bytes(iv),additionalData:new TextEncoder().encode(purpose)},await key(secret),bytes(cipher));
  return new TextDecoder().decode(plain);
}
function configured(env:Env){return !!env.DRIVE_WEB_CLIENT_ID&&!!env.DRIVE_CLIENT_SECRET&&!!env.DRIVE_TOKEN_KEY&&!!env.DRIVE_ACCOUNT_EMAIL;}
export async function driveAccess(env:Env,googleFetch:typeof fetch):Promise<string> {
  if(!configured(env))throw new ApiError(503,"drive_not_configured");
  const stored=await env.DB.prepare("SELECT refresh_encrypted FROM drive_connection WHERE id='studio'").first<{refresh_encrypted:string}>();
  if(!stored)throw new ApiError(409,"drive_not_connected");
  const refresh=await unseal(stored.refresh_encrypted,env.DRIVE_TOKEN_KEY,"drive-refresh");
  const result=await googleFetch("https://oauth2.googleapis.com/token",{method:"POST",signal:AbortSignal.timeout(15000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,grant_type:"refresh_token",refresh_token:refresh})});
  if(!result.ok)throw new ApiError(409,"drive_reauthorization_required");
  const token=await result.json() as {access_token?:string};if(!token.access_token)throw new ApiError(502,"drive_unavailable");return token.access_token;
}
function completePage(ok:boolean):Response {
  return new Response("<!doctype html><meta charset='utf-8'><title>Drive del estudio · Infinity Brothers</title><h1>"+(ok?"Drive autorizado":"No se completó la conexión")+"</h1><p>Vuelve al editor y pulsa Actualizar para comprobar el estado. No se ha convertido ni modificado ningún documento.</p>",{status:ok?200:400,headers:{"Content-Type":"text/html; charset=utf-8","Cache-Control":"no-store","Referrer-Policy":"no-referrer","Content-Security-Policy":"default-src 'none'; frame-ancestors 'none'","X-Content-Type-Options":"nosniff"}});
}
export async function driveCallback(request:Request,env:Env,verify:Verify,googleFetch:typeof fetch):Promise<Response> {
  if(!configured(env))throw new ApiError(503,"drive_not_configured");
  const url=new URL(request.url),state=url.searchParams.get("state"),code=url.searchParams.get("code");
  if(!state||state.length>256)throw new ApiError(400,"invalid_oauth_return");
  const challenge=await env.DB.prepare("DELETE FROM drive_oauth_challenges WHERE state_hash=? AND expires_at>? RETURNING *").bind(await hash(state),now()).first<{verifier_encrypted:string;nonce_hash:string;actor_sub:string}>();
  if(!challenge)return completePage(false);
  const actor=await env.DB.prepare("SELECT sub FROM users WHERE sub=? AND active=1 AND role='administrator'").bind(challenge.actor_sub).first();
  if(!actor||url.searchParams.has("error")||!code||code.length>4096)return completePage(false);
  const verifier=await unseal(challenge.verifier_encrypted,env.DRIVE_TOKEN_KEY,"oauth-pkce");
  const tokens=await googleFetch("https://oauth2.googleapis.com/token",{method:"POST",signal:AbortSignal.timeout(15000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,code,redirect_uri:callback,grant_type:"authorization_code",code_verifier:verifier})});
  if(!tokens.ok)return completePage(false);
  const result=await tokens.json() as {id_token?:string;refresh_token?:string;scope?:string};
  if(!result.id_token||!result.refresh_token||!result.scope?.split(" ").includes(fileScope))return completePage(false);
  let identity:JWTPayload;try{identity=await verify(result.id_token,env.DRIVE_WEB_CLIENT_ID);}catch{return completePage(false);}
  if(!identity.sub||identity.email_verified!==true||typeof identity.email!=="string"||identity.email.toLowerCase()!==env.DRIVE_ACCOUNT_EMAIL.toLowerCase()||typeof identity.nonce!=="string"||await hash(identity.nonce)!==challenge.nonce_hash)return completePage(false);
  const prior=await env.DB.prepare("SELECT account_sub FROM drive_connection WHERE id='studio'").first<{account_sub:string}>();
  if(prior&&prior.account_sub!==identity.sub)return completePage(false);
  const encrypted=await seal(result.refresh_token,env.DRIVE_TOKEN_KEY,"drive-refresh");
  await env.DB.batch([
    env.DB.prepare("INSERT INTO drive_connection VALUES('studio',?,?,?,?,?) ON CONFLICT(id) DO UPDATE SET refresh_encrypted=excluded.refresh_encrypted,scope=excluded.scope,connected_at=excluded.connected_at WHERE drive_connection.account_sub=excluded.account_sub").bind(identity.sub,identity.email.toLowerCase(),encrypted,result.scope,now()),
    auditStatement(env,challenge.actor_sub,"drive.connected",null)
  ]);
  return completePage(true);
}
export async function driveAdministration(request:Request,env:Env,user:User,path:string,googleFetch:typeof fetch):Promise<Response|null> {
  if(!path.startsWith("/v1/admin/drive/"))return null;
  if(user.role!=="administrator")throw new ApiError(403,"administrator_required");
  if(request.method==="GET"&&path==="/v1/admin/drive/status") {
    const connection=await env.DB.prepare("SELECT email,scope,connected_at FROM drive_connection WHERE id='studio'").first();
    return response({configured:configured(env),connected:!!connection,connection});
  }
  if(!configured(env))throw new ApiError(503,"drive_not_configured");
  if(request.method==="POST"&&path==="/v1/admin/drive/authorize") {
    const body=await jsonBody(request);if(typeof body.legacyRead!=="boolean")throw new ApiError(400,"choose_drive_scope");
    const state=randomToken(),nonce=randomToken(),verifier=randomToken();
    const encrypted=await seal(verifier,env.DRIVE_TOKEN_KEY,"oauth-pkce");
    await env.DB.batch([env.DB.prepare("DELETE FROM drive_oauth_challenges WHERE expires_at<=? OR actor_sub=?").bind(now(),user.sub),env.DB.prepare("INSERT INTO drive_oauth_challenges VALUES(?,?,?,?,?)").bind(await hash(state),encrypted,await hash(nonce),user.sub,now()+300)]);
    const digest=await crypto.subtle.digest("SHA-256",new TextEncoder().encode(verifier));
    const values=new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,redirect_uri:callback,response_type:"code",scope:"openid email "+fileScope+(body.legacyRead?" "+readScope:""),state,nonce,code_challenge:b64(new Uint8Array(digest)).replace(/\+/g,"-").replace(/\//g,"_").replace(/=+$/,""),code_challenge_method:"S256",access_type:"offline",prompt:"consent select_account",login_hint:env.DRIVE_ACCOUNT_EMAIL});
    return response({url:"https://accounts.google.com/o/oauth2/v2/auth?"+values.toString()});
  }
  if(request.method==="GET"&&path==="/v1/admin/drive/files") {
    const url=new URL(request.url),parent=url.searchParams.get("parent")??"root",page=url.searchParams.get("pageToken")??"";
    if(!/^[a-zA-Z0-9_-]{1,160}$/.test(parent)||page.length>2048)throw new ApiError(400,"invalid_drive_folder");
    const stored=await env.DB.prepare("SELECT refresh_encrypted FROM drive_connection WHERE id='studio'").first<{refresh_encrypted:string}>();
    if(!stored)throw new ApiError(409,"drive_not_connected");
    const refresh=await unseal(stored.refresh_encrypted,env.DRIVE_TOKEN_KEY,"drive-refresh");
    const tokenResponse=await googleFetch("https://oauth2.googleapis.com/token",{method:"POST",signal:AbortSignal.timeout(15000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,grant_type:"refresh_token",refresh_token:refresh})});
    if(!tokenResponse.ok)throw new ApiError(409,"drive_reauthorization_required");
    const token=await tokenResponse.json() as {access_token?:string};if(!token.access_token)throw new ApiError(502,"drive_unavailable");
    const query=new URLSearchParams({q:"'"+parent+"' in parents and trashed=false",pageSize:"100",fields:"nextPageToken,files(id,name,mimeType,modifiedTime,version)",orderBy:"folder,name",...(page?{pageToken:page}:{})});
    const files=await googleFetch("https://www.googleapis.com/drive/v3/files?"+query,{headers:{Authorization:"Bearer "+token.access_token},signal:AbortSignal.timeout(15000)});
    if(!files.ok)throw new ApiError(502,"drive_unavailable");
    return response(await files.json());
  }
  return null;
}
