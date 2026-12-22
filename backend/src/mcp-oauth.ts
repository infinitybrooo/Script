import type {JWTPayload} from 'jose';
import {ApiError,hash,jsonBody,randomToken} from './security';
import {response,now,type User} from './administration';
import {seal,unseal} from './drive';
import {issueSession} from './session';
import {limitAuthentication} from './auth-throttle';

import {frame,card,icon,policy,esc} from './web-frame';
import {STUDIO_ORIGIN, serviceOrigin, googleCallbackUrl} from './service-origin';
export const MCP_ORIGIN=STUDIO_ORIGIN;
export const MCP_RESOURCE=MCP_ORIGIN+'/mcp';
export const CLAUDE_RESOURCE=MCP_RESOURCE+'/claude';
const claudeCallback='https://claude.ai/api/mcp/auth_callback';
function knownResource(resource:string|null,origin:string):resource is string {
 return resource===origin+'/mcp'||resource===origin+'/mcp/claude';
}
export const MCP_SCOPES=['scripts:read','scripts:write','scripts:comment'];

const hex=/^[a-f0-9]{64}$/;
const base64=(bytes:Uint8Array)=>btoa(String.fromCharCode(...bytes)).replace(/\+/g,'-').replace(/\//g,'_').replace(/=+$/,'');
export async function pkce(value:string){return base64(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(value))));}
export function allowedRedirect(value:unknown):value is string {
 if(value===claudeCallback)return true;
 if(typeof value!=='string'||value.length>2048)return false;
 try{const u=new URL(value);if(u.username||u.password||u.hash||u.search)return false;
  return u.protocol==='https:'&&u.hostname==='chatgpt.com'&&!u.port&&
   (u.pathname==='/connector_platform_oauth_redirect'||/^\/connector\/oauth\/[a-zA-Z0-9_-]+$/.test(u.pathname))||
   u.protocol==='http:'&&['127.0.0.1','localhost','[::1]'].includes(u.hostname)&&/^\/callback(?:\/[a-zA-Z0-9_-]+)?$/.test(u.pathname);
 }catch{return false;}
}
const escape=esc;
function page(title:string,body:string,status=200,continueTo?:string,waiting=false){
 const handoff=continueTo?`<meta http-equiv="refresh" content="0;url=${escape(continueTo)}">`:'';
 const badge=waiting?`<div class="badge tone-wait" style="margin:0 0 16px">${icon.clock(28)}</div>`:'';
 const inner=badge+(waiting?'':'<p class="kicker">INFINITY BROTHERS STUDIOS</p>')+`<h1>${escape(title)}</h1>${body}`;
 return new Response(frame({title,head:handoff,body:card(inner,false,waiting?'alert':undefined)}),{status,headers:{'Content-Type':'text/html; charset=utf-8','Cache-Control':'no-store','Referrer-Policy':'no-referrer','X-Content-Type-Options':'nosniff','Content-Security-Policy':policy("form-action 'self'; frame-ancestors 'none'; base-uri 'none'")}});}
function expiredConsent(){
 return page('Enlace caducado','<p>Inicia la conexión de nuevo.</p><p class="soft">Regresa a tu cliente MCP y selecciona Conectar en Infinity Script para iniciar una autorización nueva. Puedes cerrar esta pestaña.</p>',400,undefined,true);
}
type Authorization={id:string;client_id:string;redirect_uri:string;resource:string;scope:string;state:string;challenge:string;google_verifier:string;nonce_hash:string;user_sub:string;code_hash:string};
type Grant={id:string;client_id:string;user_sub:string;resource:string;scope:string;access_hash:string;refresh_hash:string;expires_at:number};
async function form(request:Request){
 if(!request.headers.get('Content-Type')?.startsWith('application/x-www-form-urlencoded'))throw new ApiError(415,'form_required');
 const reader=request.body?.getReader();if(!reader)throw new ApiError(400,'missing_body');let length=0,text='';const decoder=new TextDecoder();
 try{while(true){const chunk=await reader.read();if(chunk.done)break;length+=chunk.value.length;if(length>12000){await reader.cancel();throw new ApiError(413,'body_too_large');}text+=decoder.decode(chunk.value,{stream:true});}}finally{reader.releaseLock();}
 return new URLSearchParams(text+decoder.decode());
}
async function tokens(env:Env,grant:Grant,source:{refreshHash:string}|{authorization:Authorization}){
 const access='mcp_'+randomToken(),refresh='mcr_'+randomToken(),accessHash=await hash(access),refreshHash=await hash(refresh),expiry=now()+3600;
 const db=env.DB;
 const issue='refreshHash' in source
  ? db.prepare('UPDATE mcp_grants SET access_hash=?,refresh_hash=?,access_expires=? WHERE id=? AND refresh_hash=? AND revoked=0 AND expires_at>?').bind(accessHash,refreshHash,expiry,grant.id,source.refreshHash,now())
  : db.prepare('INSERT INTO mcp_grants SELECT ?,?,?,?,?,?,?,?,?,0 WHERE EXISTS(SELECT 1 FROM mcp_authorizations WHERE id=? AND code_hash=? AND expires_at>?)').bind(grant.id,grant.client_id,grant.user_sub,grant.resource,grant.scope,accessHash,refreshHash,expiry,grant.expires_at,source.authorization.id,source.authorization.code_hash,now());
 const issued='EXISTS(SELECT 1 FROM mcp_grants WHERE id=? AND access_hash=?)';
 const consume='refreshHash' in source
  ? db.prepare('DELETE FROM sessions WHERE token_hash=? AND '+issued).bind(grant.access_hash,grant.id,accessHash)
  : db.prepare('DELETE FROM mcp_authorizations WHERE id=? AND '+issued).bind(source.authorization.id,grant.id,accessHash);
 const results=await db.batch([issue,consume,db.prepare('INSERT INTO sessions SELECT ?,?,? WHERE '+issued).bind(accessHash,grant.user_sub,expiry,grant.id,accessHash)]);
 if(!results[0].meta.changes)throw new ApiError(400,'invalid_grant');
 return response({access_token:access,token_type:'Bearer',expires_in:3600,refresh_token:refresh,scope:grant.scope,resource:grant.resource});
}
export async function mcpPrincipal(request:Request,env:Env):Promise<{user:User;scope:string;token:string}>{
 const token=(request.headers.get('Authorization')??'').replace(/^Bearer /,'');
 if(!/^mcp_[a-f0-9]{64}$/.test(token))throw new ApiError(401,'mcp_authorization_required');
 const row=await env.DB.prepare('SELECT u.*,g.scope FROM mcp_grants g JOIN users u ON u.sub=g.user_sub JOIN sessions s ON s.token_hash=g.access_hash AND s.user_sub=u.sub WHERE g.access_hash=? AND g.resource=? AND g.access_expires>? AND g.expires_at>? AND g.revoked=0 AND u.active=1 AND s.expires_at>?').bind(await hash(token),serviceOrigin(env)+(new URL(request.url).pathname==='/mcp/claude'?'/mcp/claude':'/mcp'),now(),now(),now()).first<User&{scope:string}>();
 if(!row)throw new ApiError(401,'mcp_authorization_required');return {user:row,scope:row.scope,token};
}
export async function mcpOAuth(request:Request,env:Env,path:string,verify:(token:string,client:string)=>Promise<JWTPayload>,http:typeof fetch):Promise<Response|null>{
 const origin=serviceOrigin(env),mcpResource=origin+'/mcp',claudeResource=mcpResource+'/claude';
 if(request.method==='GET'&&['/.well-known/oauth-protected-resource','/.well-known/oauth-protected-resource/mcp','/.well-known/oauth-protected-resource/mcp/claude'].includes(path))return response({resource:path.endsWith('/claude')?claudeResource:mcpResource,authorization_servers:[origin],scopes_supported:MCP_SCOPES,bearer_methods_supported:['header'],resource_name:'Infinity Script · Guiones del estudio'});
 if(request.method==='GET'&&path==='/.well-known/oauth-authorization-server')return response({issuer:origin,authorization_endpoint:origin+'/oauth/authorize',token_endpoint:origin+'/oauth/token',registration_endpoint:origin+'/oauth/register',revocation_endpoint:origin+'/oauth/revoke',response_types_supported:['code'],grant_types_supported:['authorization_code','refresh_token'],code_challenge_methods_supported:['S256'],token_endpoint_auth_methods_supported:['none'],authorization_response_iss_parameter_supported:true,scopes_supported:MCP_SCOPES});
 if(!path.startsWith('/oauth/'))return null;
 await limitAuthentication(request,env,'mcp-'+path);
 if(path==='/oauth/register'&&request.method==='POST'){
  const b=await jsonBody(request,12000);if(b.token_endpoint_auth_method!=null&&b.token_endpoint_auth_method!=='none'||!Array.isArray(b.redirect_uris)||b.redirect_uris.length<1||b.redirect_uris.length>5||!b.redirect_uris.every(allowedRedirect))throw new ApiError(400,'invalid_client_metadata');
  const id=crypto.randomUUID(),name=typeof b.client_name==='string'?b.client_name.slice(0,100):'Cliente MCP';
  await env.DB.prepare('INSERT INTO mcp_clients VALUES(?,?,?,?)').bind(id,name,JSON.stringify(b.redirect_uris),now()).run();
  return response({client_id:id,client_name:name,redirect_uris:b.redirect_uris,token_endpoint_auth_method:'none',grant_types:['authorization_code','refresh_token'],response_types:['code']},201);
 }
 if(path==='/oauth/authorize'&&request.method==='GET'){
  const q=new URL(request.url).searchParams,client=q.get('client_id')??'',redirect=q.get('redirect_uri')??'',scope=q.get('scope')||MCP_SCOPES.join(' '),challenge=q.get('code_challenge')??'',state=q.get('state')??'';
  const c=await env.DB.prepare('SELECT name,redirects FROM mcp_clients WHERE id=?').bind(client).first<{name:string;redirects:string}>();
  if(!c||!allowedRedirect(redirect)||!JSON.parse(c.redirects).includes(redirect))
   return page('Enlace no válido','<p>La dirección de retorno de esta solicitud no está registrada, así que no se puede continuar.</p><p class="soft">Regresa a tu cliente y selecciona Conectar en Infinity Script para iniciar una autorización nueva. Puedes cerrar esta pestaña.</p>',400,undefined,true);
  const resource=q.get('resource');
  if(!knownResource(resource,origin)||q.getAll('resource').length!==1||
     (redirect===claudeCallback&&resource!==claudeResource)||
     (resource===claudeResource&&redirect!==claudeCallback&&!redirect.startsWith('http://')))
   throw new ApiError(400,'invalid_target');
  if(q.get('response_type')!=='code'||q.get('code_challenge_method')!=='S256'||!/^[A-Za-z0-9_-]{43}$/.test(challenge)||state.length<1||state.length>2048||scope.split(' ').some(s=>!MCP_SCOPES.includes(s)))throw new ApiError(400,'invalid_authorization_request');
  const id=crypto.randomUUID(),consent=randomToken();
  await env.DB.batch([env.DB.prepare('DELETE FROM mcp_authorizations WHERE expires_at<=?').bind(now()),env.DB.prepare('INSERT INTO mcp_authorizations(id,client_id,redirect_uri,resource,scope,state,challenge,consent_hash,expires_at) VALUES(?,?,?,?,?,?,?,?,?)').bind(id,client,redirect,resource,scope,state,challenge,await hash(consent),now()+600)]);
  const host=escape(new URL(redirect).host),deny=new URL(redirect);
  // OAuth 2.1: Cancelar vuelve al redirect_uri ya validado con access_denied y el state original; no emite código ni escribe nada.
  deny.searchParams.set('error','access_denied');deny.searchParams.set('state',state);deny.searchParams.set('iss',origin);
  const rows={'scripts:read':[icon.eye(20),'Leer los guiones de tus proyectos autorizados.'],'scripts:write':[icon.pen(20),'Editar texto y guardar el editable y su Word con tu nombre.'],'scripts:comment':[icon.chat(20),'Añadir comentarios y notas al historial.']} as Record<string,string[]>;
  return page('Conectar con tus guiones',`<p><strong>${escape(c.name)}</strong> solicita acceso a Infinity Script con tu identidad de Google.</p><p class="dest">${icon.globe()}<span>Destino de la autorización <strong>${host}</strong></span></p><h2>Con este permiso podrá</h2><ul class="scopes">${scope.split(' ').map(x=>`<li><span class="chip">${rows[x]![0]}</span><span class="t">${rows[x]![1]}</span></li>`).join('')}</ul><p class="note">${icon.shield()}<span>Se aplican tus roles del estudio. No permite administrar Cloudflare, usuarios ni tu Drive personal. Puedes revocarlo después.</span></p><div class="actions"><form method="post" action="/oauth/consent"><input type="hidden" name="id" value="${id}"><input type="hidden" name="consent" value="${consent}"><button class="btn primary">${icon.check()}Autorizar e identificarme con Google</button></form><a class="btn ghost" href="${escape(deny.toString())}">${icon.x()}Cancelar</a></div><p class="back">Retorno: ${host}</p>`);
 }
 if(path==='/oauth/consent'&&request.method==='GET')return expiredConsent();
 if(path==='/oauth/consent'&&request.method==='POST'){
  const b=await form(request),id=b.get('id')??'',consent=b.get('consent')??'';if(!hex.test(consent))throw new ApiError(400,'invalid_consent');
  if(!env.DRIVE_WEB_CLIENT_ID||!env.DRIVE_CLIENT_SECRET||!env.DRIVE_TOKEN_KEY)throw new ApiError(503,'google_not_configured');
  const state='mcp.'+randomToken(),verifier=randomToken(),nonce=randomToken();
  const row=await env.DB.prepare('UPDATE mcp_authorizations SET google_state_hash=?,google_verifier=?,nonce_hash=?,consent_hash=? WHERE id=? AND consent_hash=? AND expires_at>? AND google_state_hash IS NULL RETURNING id').bind(await hash(state),await seal(verifier,env.DRIVE_TOKEN_KEY,'mcp-google-pkce'),await hash(nonce),'used',id,await hash(consent),now()).first();
  if(!row)return expiredConsent();
  const google='https://accounts.google.com/o/oauth2/v2/auth?'+new URLSearchParams({
   client_id:env.DRIVE_WEB_CLIENT_ID,redirect_uri:googleCallbackUrl(env),response_type:'code',scope:'openid email profile',
   state,nonce,code_challenge:await pkce(verifier),code_challenge_method:'S256',prompt:'select_account'
  });
  // A new top-level GET leaves the form's same-origin CSP intact in Chromium.
  return page('Continúa con Google',`<p>Si Google tarda en abrir, <a href="${escape(google)}">continúa con Google</a>.</p>`,200,google);
 }
 if(path==='/oauth/token'&&request.method==='POST'){
  const b=await form(request),client=b.get('client_id')??'';
  const resource=b.get('resource');
  if(!knownResource(resource,origin)||b.getAll('resource').length!==1)throw new ApiError(400,'invalid_target');
  if(b.get('grant_type')==='authorization_code'){
   const code=b.get('code')??'',verifier=b.get('code_verifier')??'';if(!hex.test(code)||!/^[A-Za-z0-9._~-]{43,128}$/.test(verifier))throw new ApiError(400,'invalid_grant');
   const row=await env.DB.prepare('SELECT * FROM mcp_authorizations WHERE code_hash=? AND client_id=? AND redirect_uri=? AND resource=? AND expires_at>? AND user_sub IS NOT NULL').bind(await hash(code),client,b.get('redirect_uri')??'',resource,now()).first<Authorization>();
   if(!row||await pkce(verifier)!==row.challenge)throw new ApiError(400,'invalid_grant');
   return tokens(env,{id:crypto.randomUUID(),client_id:client,user_sub:row.user_sub,resource,scope:row.scope,expires_at:now()+30*86400} as Grant,{authorization:row});
  }
  if(b.get('grant_type')==='refresh_token'){
   const refresh=b.get('refresh_token')??'';if(!/^mcr_[a-f0-9]{64}$/.test(refresh))throw new ApiError(400,'invalid_grant');
   const row=await env.DB.prepare('SELECT g.* FROM mcp_grants g JOIN users u ON u.sub=g.user_sub WHERE refresh_hash=? AND client_id=? AND resource=? AND expires_at>? AND revoked=0 AND u.active=1').bind(await hash(refresh),client,resource,now()).first<Grant>();
   if(!row)throw new ApiError(400,'invalid_grant');if(b.has('scope')&&b.get('scope')!==row.scope)throw new ApiError(400,'invalid_scope');return tokens(env,row,{refreshHash:await hash(refresh)});
  }
  throw new ApiError(400,'unsupported_grant_type');
 }
 if(path==='/oauth/revoke'&&request.method==='POST'){
  const b=await form(request);const digest=await hash(b.get('token')??'');
  const row=await env.DB.prepare('UPDATE mcp_grants SET revoked=1 WHERE client_id=? AND (access_hash=? OR refresh_hash=?) RETURNING access_hash').bind(b.get('client_id')??'',digest,digest).first<{access_hash:string}>();
  if(row)await env.DB.prepare('DELETE FROM sessions WHERE token_hash=?').bind(row.access_hash).run();return response({revoked:true});
 }
 throw new ApiError(404,'not_found');
}
export async function mcpGoogleCallback(request:Request,env:Env,verify:(token:string,client:string)=>Promise<JWTPayload>,http:typeof fetch){
 const url=new URL(request.url),state=url.searchParams.get('state')??'';if(!/^mcp\.[a-f0-9]{64}$/.test(state))throw new ApiError(400,'invalid_oauth_return');
 const row=await env.DB.prepare('UPDATE mcp_authorizations SET google_state_hash=NULL WHERE google_state_hash=? AND expires_at>? RETURNING *').bind(await hash(state),now()).first<Authorization>();
 if(!row)return page('Acceso caducado','<p>Vuelve a conectar Infinity Script desde Work.</p>',400,undefined,true);
 const destination=new URL(row.redirect_uri);destination.searchParams.set('state',row.state);destination.searchParams.set('iss',serviceOrigin(env));
 try{
  const code=url.searchParams.get('code');if(!code||code.length>4096||url.searchParams.has('error'))throw new ApiError(401,'access_denied');
  const r=await http('https://oauth2.googleapis.com/token',{method:'POST',signal:AbortSignal.timeout(15000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,redirect_uri:googleCallbackUrl(env),code,grant_type:'authorization_code',code_verifier:await unseal(row.google_verifier,env.DRIVE_TOKEN_KEY,'mcp-google-pkce')})});
  if(!r.ok)throw new ApiError(401,'access_denied');const data=await r.json() as {id_token?:string};if(!data.id_token)throw new ApiError(401,'access_denied');
  const payload=await verify(data.id_token,env.DRIVE_WEB_CLIENT_ID);if(!payload.sub||payload.email_verified!==true||typeof payload.nonce!=='string'||await hash(payload.nonce)!==row.nonce_hash)throw new ApiError(401,'access_denied');
  // Use exactly the desktop/mobile allowlist and invitation checks; discard the transient app session.
  const issued=await issueSession(payload,env),identity=await issued.json() as {session:string;user:{sub:string}};
  await env.DB.prepare('DELETE FROM sessions WHERE token_hash=?').bind(await hash(identity.session)).run();
  const authorizationCode=randomToken();await env.DB.prepare('UPDATE mcp_authorizations SET user_sub=?,code_hash=?,google_verifier=NULL,nonce_hash=NULL,expires_at=? WHERE id=?').bind(identity.user.sub,await hash(authorizationCode),now()+120,row.id).run();
  destination.searchParams.set('code',authorizationCode);
 }catch{destination.searchParams.set('error','access_denied');await env.DB.prepare('DELETE FROM mcp_authorizations WHERE id=?').bind(row.id).run();}
 return new Response(null,{status:302,headers:{Location:destination.toString(),'Cache-Control':'no-store','Referrer-Policy':'no-referrer'}});
}
