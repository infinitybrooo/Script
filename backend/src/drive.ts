import {limitAuthentication} from './auth-throttle';
import type {JWTPayload} from "jose";
import {ApiError,hash,jsonBody,randomToken} from "./security";
import {now,response,type User} from "./administration";
import {googleCallbackUrl} from './service-origin';
import {resultPage,icon,policy} from './web-frame';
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
  // A transient Google outage must not turn into a revoked connection or a user logout.
  for(let attempt=0;attempt<3;attempt++){
    let result:Response;
    try{
      const refresh=await unseal(stored.refresh_encrypted,env.DRIVE_TOKEN_KEY,'drive-refresh');
      result=await googleFetch('https://oauth2.googleapis.com/token',{method:'POST',redirect:'manual',signal:AbortSignal.timeout(10000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,grant_type:'refresh_token',refresh_token:refresh})});
    }catch{if(attempt<2){await new Promise(r=>setTimeout(r,200*(attempt+1)));continue;}throw new ApiError(503,'drive_temporarily_unavailable');}
    if(result.status===429||result.status>=500){
      await result.body?.cancel();
      const retryAfter=result.headers.get('Retry-After');
      const seconds=retryAfter===null?NaN:Number(retryAfter);
      const delay=Number.isFinite(seconds)?seconds*1000:Date.parse(retryAfter??'')-Date.now();
      // Long provider cooldowns outlive this request. Let the caller retry later.
      if(attempt===2||delay>2000)throw new ApiError(503,'drive_temporarily_unavailable');
      const backoff=200*(attempt+1);
      await new Promise(resolve=>setTimeout(resolve,Number.isFinite(delay)?Math.max(delay,backoff):backoff));
      continue;
    }
    if(Number(result.headers.get('Content-Length'))>16384){await result.body?.cancel();throw new ApiError(502,'drive_unavailable');}
    const reader=result.body?.getReader(),parts:Uint8Array[]=[];let size=0;
    if(reader)while(true){const chunk=await reader.read();if(chunk.done)break;size+=chunk.value.length;if(size>16384){await reader.cancel();throw new ApiError(502,'drive_unavailable');}parts.push(chunk.value);}
    const bytes=new Uint8Array(size);let offset=0;for(const part of parts){bytes.set(part,offset);offset+=part.length;}const raw=new TextDecoder().decode(bytes);
    let body:{error?:string;access_token?:string;refresh_token?:string};try{body=JSON.parse(raw);if(!body||typeof body!=='object'||Array.isArray(body))throw Error();}catch{throw new ApiError(502,'drive_unavailable');}
    if(!result.ok){
      if(result.status===400&&body.error==='invalid_grant'){
        // A late refresh failure cannot invalidate a connection just renewed by another admin.
        const latest=await env.DB.prepare("SELECT refresh_encrypted FROM drive_connection WHERE id='studio'").first<{refresh_encrypted:string}>();
        if(latest&&latest.refresh_encrypted!==stored.refresh_encrypted&&attempt<2){stored.refresh_encrypted=latest.refresh_encrypted;continue;}
        throw new ApiError(409,'drive_reauthorization_required');
      }
      if(body.error==='invalid_client'||body.error==='unauthorized_client')throw new ApiError(503,'drive_configuration_required');
      throw new ApiError(503,'drive_temporarily_unavailable');
    }
    if(typeof body.access_token!=='string'||!body.access_token)throw new ApiError(502,'drive_unavailable');
    if(typeof body.refresh_token==='string'&&body.refresh_token){
      const rotated=await seal(body.refresh_token,env.DRIVE_TOKEN_KEY,'drive-refresh');
      await env.DB.prepare("UPDATE drive_connection SET refresh_encrypted=? WHERE id='studio' AND refresh_encrypted=?").bind(rotated,stored.refresh_encrypted).run();
    }
    return body.access_token;
  }
  throw new ApiError(503,'drive_temporarily_unavailable');
}

function completePage(ok:boolean,mobile=false,admin=false):Response {
  if(admin)return new Response(null,{status:303,headers:{Location:'/admin?drive='+(ok?'connected':'failed'),'Cache-Control':'no-store','Referrer-Policy':'no-referrer'}});
  if(mobile)return new Response(null,{status:302,headers:{Location:'studio.infinitybrothers.script.auth://complete?drive_status='+(ok?'connected':'failed'),'Cache-Control':'no-store','Referrer-Policy':'no-referrer'}});
  const html=resultPage(ok
    ?{origin:'DRIVE DEL ESTUDIO',title:'Drive del estudio conectado',lead:'La autorización quedó guardada. No se convirtió ni modificó ningún documento.',after:'Vuelve al editor y pulsa Actualizar para comprobar el estado.',tone:'ok',glyph:icon.cloudOk(36)}
    :{origin:'DRIVE DEL ESTUDIO',title:'No se completó la conexión',lead:'El Drive del estudio sigue sin conectar. No se convirtió ni modificó ningún documento.',after:'Vuelve al editor y pulsa Actualizar, o inténtalo otra vez desde el panel con tu cuenta de administración.',tone:'bad',glyph:icon.cloudBad(36),action:{href:'/admin',label:'Intentar desde el panel',glyph:icon.retry()}});
  return new Response(html,{status:ok?200:400,headers:{"Content-Type":"text/html; charset=utf-8","Cache-Control":"no-store","Referrer-Policy":"no-referrer","Content-Security-Policy":policy("frame-ancestors 'none'"),"X-Content-Type-Options":"nosniff"}});
}
export async function driveCallback(request:Request,env:Env,verify:Verify,googleFetch:typeof fetch):Promise<Response> {
  if(!configured(env))throw new ApiError(503,"drive_not_configured");
  const url=new URL(request.url),state=url.searchParams.get("state"),code=url.searchParams.get("code");
  if(!state||state.length>256)throw new ApiError(400,"invalid_oauth_return");
  const mobile=/^drive\.app\.[a-f0-9]{64}$/.test(state);
  const admin=/^drive\.admin\.[a-f0-9]{64}$/.test(state);
  const complete=(ok:boolean)=>completePage(ok,mobile,admin);
  const challenge=await env.DB.prepare("DELETE FROM drive_oauth_challenges WHERE state_hash=? AND expires_at>? RETURNING *").bind(await hash(state),now()).first<{verifier_encrypted:string;nonce_hash:string;actor_sub:string}>();
  if(!challenge)return complete(false);
  const actor=await env.DB.prepare("SELECT sub FROM users WHERE sub=? AND active=1 AND role='administrator'").bind(challenge.actor_sub).first();
  if(!actor||url.searchParams.has("error")||!code||code.length>4096)return complete(false);
  const verifier=await unseal(challenge.verifier_encrypted,env.DRIVE_TOKEN_KEY,"oauth-pkce");
  const tokens=await googleFetch("https://oauth2.googleapis.com/token",{method:"POST",signal:AbortSignal.timeout(15000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,code,redirect_uri:googleCallbackUrl(env),grant_type:"authorization_code",code_verifier:verifier})});
  if(!tokens.ok)return complete(false);
  const result=await tokens.json() as {id_token?:string;refresh_token?:string;scope?:string};
  if(!result.id_token||!result.scope?.split(" ").includes(fileScope))return complete(false);
  let identity:JWTPayload;try{identity=await verify(result.id_token,env.DRIVE_WEB_CLIENT_ID);}catch{return complete(false);}
  if(!identity.sub||identity.email_verified!==true||typeof identity.email!=="string"||identity.email.toLowerCase()!==env.DRIVE_ACCOUNT_EMAIL.toLowerCase()||typeof identity.nonce!=="string"||await hash(identity.nonce)!==challenge.nonce_hash)return complete(false);
  const prior=await env.DB.prepare("SELECT account_sub,refresh_encrypted FROM drive_connection WHERE id='studio'").first<{account_sub:string;refresh_encrypted:string}>();
  if(prior&&prior.account_sub!==identity.sub)return complete(false);
  if(!result.refresh_token&&!prior)return complete(false);
  const encrypted=result.refresh_token?await seal(result.refresh_token,env.DRIVE_TOKEN_KEY,"drive-refresh"):prior!.refresh_encrypted;
  const committed=await env.DB.batch([
    env.DB.prepare("INSERT INTO drive_connection SELECT 'studio',?,?,?,?,? WHERE EXISTS(SELECT 1 FROM users WHERE sub=? AND active=1 AND role='administrator') ON CONFLICT(id) DO UPDATE SET refresh_encrypted=excluded.refresh_encrypted,scope=excluded.scope,connected_at=excluded.connected_at WHERE drive_connection.account_sub=excluded.account_sub").bind(identity.sub,identity.email.toLowerCase(),encrypted,result.scope,now(),challenge.actor_sub),
    env.DB.prepare("INSERT INTO admin_events SELECT ?,?,?,?,? WHERE EXISTS(SELECT 1 FROM users WHERE sub=? AND active=1 AND role='administrator') AND EXISTS(SELECT 1 FROM drive_connection WHERE id='studio' AND account_sub=? AND refresh_encrypted=?)").bind(crypto.randomUUID(),challenge.actor_sub,'drive.connected',null,now(),challenge.actor_sub,identity.sub,encrypted)
  ]);
  return complete(committed[0].meta.changes>0);
}
export async function driveAdministration(request:Request,env:Env,user:User,path:string,googleFetch:typeof fetch):Promise<Response|null> {
  if(!path.startsWith("/v1/admin/drive/"))return null;
  if(user.role!=="administrator")throw new ApiError(403,"administrator_required");
  if(request.method==="GET"&&path==="/v1/admin/drive/status") {
    const connection=await env.DB.prepare("SELECT email,scope,connected_at FROM drive_connection WHERE id='studio'").first();
    let error:string|null=null;if(connection)try{await driveAccess(env,googleFetch);}catch(e){if(e instanceof ApiError)error=e.code;else error='drive_temporarily_unavailable';}
    return response({configured:configured(env),connected:!!connection&&!error,connection,error,expectedAccount:env.DRIVE_ACCOUNT_EMAIL,reauthorizationRequired:error==='drive_reauthorization_required'||!connection,retryable:error==='drive_temporarily_unavailable'});
  }
  if(!configured(env))throw new ApiError(503,"drive_not_configured");
  if(request.method==="POST"&&path==="/v1/admin/drive/authorize") {
    const body=await jsonBody(request);if(typeof body.legacyRead!=="boolean")throw new ApiError(400,"choose_drive_scope");
    await limitAuthentication(request,env,'studio-drive-authorize');
    if(body.returnToApp!=null&&typeof body.returnToApp!=='boolean')throw new ApiError(400,'invalid_return');
    if(body.returnToAdmin!=null&&(typeof body.returnToAdmin!=='boolean'||(body.returnToAdmin&&body.returnToApp)))throw new ApiError(400,'invalid_return');
    const state=(body.returnToAdmin===true?'drive.admin.':body.returnToApp===true?'drive.app.':'')+randomToken(),nonce=randomToken(),verifier=randomToken();
    const encrypted=await seal(verifier,env.DRIVE_TOKEN_KEY,"oauth-pkce");
    await env.DB.batch([env.DB.prepare("DELETE FROM drive_oauth_challenges WHERE expires_at<=? OR actor_sub=?").bind(now(),user.sub),env.DB.prepare("INSERT INTO drive_oauth_challenges VALUES(?,?,?,?,?)").bind(await hash(state),encrypted,await hash(nonce),user.sub,now()+300)]);
    const digest=await crypto.subtle.digest("SHA-256",new TextEncoder().encode(verifier));
    const values=new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,redirect_uri:googleCallbackUrl(env),response_type:"code",scope:"openid email "+fileScope+(body.legacyRead?" "+readScope:""),state,nonce,code_challenge:b64(new Uint8Array(digest)).replace(/\+/g,"-").replace(/\//g,"_").replace(/=+$/,""),code_challenge_method:"S256",access_type:"offline",prompt:"consent select_account",login_hint:env.DRIVE_ACCOUNT_EMAIL});
    return response({url:"https://accounts.google.com/o/oauth2/v2/auth?"+values.toString()});
  }
  if(request.method==="GET"&&path==="/v1/admin/drive/files") {
    const url=new URL(request.url),parent=url.searchParams.get("parent")??"root",page=url.searchParams.get("pageToken")??"";
    if(!/^[a-zA-Z0-9_-]{1,160}$/.test(parent)||page.length>2048)throw new ApiError(400,"invalid_drive_folder");
    const access=await driveAccess(env,googleFetch);
    const query=new URLSearchParams({q:"'"+parent+"' in parents and trashed=false",pageSize:"100",fields:"nextPageToken,files(id,name,mimeType,modifiedTime,version)",orderBy:"folder,name",...(page?{pageToken:page}:{})});
    const files=await googleFetch("https://www.googleapis.com/drive/v3/files?"+query,{headers:{Authorization:"Bearer "+access},signal:AbortSignal.timeout(15000)});
    if(!files.ok)throw new ApiError(502,"drive_unavailable");
    return response(await files.json());
  }
  return null;
}
