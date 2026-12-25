import {limitAuthentication} from './auth-throttle';
import type {JWTPayload} from 'jose';
import {ApiError,hash,jsonBody,randomToken} from './security';
import {now,response} from './administration';
import {seal,unseal} from './drive';
import {issueSession} from './session';
import {googleCallbackUrl} from './service-origin';
import {resultPage,icon,policy} from './web-frame';
type Login={id:string;verifier_encrypted:string;nonce_hash:string;result_encrypted:string|null;error:string|null};
const hex=/^[a-f0-9]{64}$/;
export async function mobileAuth(request:Request,env:Env,path:string):Promise<Response|null>{
 if(!['/v1/mobile/start','/v1/mobile/poll','/v1/mobile/ack'].includes(path))return null;
 if(request.method!=='POST')throw new ApiError(405,'method_not_allowed');
 if(!env.DRIVE_WEB_CLIENT_ID||!env.DRIVE_CLIENT_SECRET||!env.DRIVE_TOKEN_KEY)throw new ApiError(503,'google_not_configured');
 const body=await jsonBody(request);
 if(path.endsWith('/start')){
  await limitAuthentication(request,env,'mobile-start');
  if(typeof body.proofHash!=='string'||!hex.test(body.proofHash))throw new ApiError(400,'invalid_proof');
  const count=await env.DB.prepare('SELECT COUNT(*) n FROM mobile_logins WHERE expires_at>?').bind(now()).first<{n:number}>();if((count?.n??0)>=200)throw new ApiError(429,'try_later');
  if(body.returnToAdmin===true&&body.returnToApp===true)throw new ApiError(400,'invalid_login_destination');
  const port=body.returnToWindows;
  if(port!==undefined&&(typeof port!=='number'||!Number.isInteger(port)||port<1024||port>65535||body.returnToAdmin===true||body.returnToApp===true))throw new ApiError(400,'invalid_login_destination');
  // El puerto viaja dentro del estado: como se guarda su hash, no puede alterarse.
  const destination=port!==undefined?`windows.${port}.`:body.returnToAdmin===true?'admin.':body.returnToApp===true?'app.':'';
  const id=crypto.randomUUID(),state='mobile.'+destination+randomToken(),nonce=randomToken(),verifier=randomToken();
  const digest=new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(verifier)));
  const challenge=btoa(String.fromCharCode(...digest)).replace(/\+/g,'-').replace(/\//g,'_').replace(/=+$/,'');
  await env.DB.batch([env.DB.prepare('DELETE FROM mobile_logins WHERE expires_at<=?').bind(now()),env.DB.prepare('INSERT INTO mobile_logins(id,state_hash,proof_hash,verifier_encrypted,nonce_hash,expires_at) VALUES(?,?,?,?,?,?)').bind(id,await hash(state),body.proofHash,await seal(verifier,env.DRIVE_TOKEN_KEY,'mobile-pkce'),await hash(nonce),now()+300)]);
  const params=new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,redirect_uri:googleCallbackUrl(env),response_type:'code',scope:'openid email profile',state,nonce,code_challenge:challenge,code_challenge_method:'S256',prompt:'select_account'});
  return response({id,url:'https://accounts.google.com/o/oauth2/v2/auth?'+params,expiresIn:300});
 }
 if(typeof body.id!=='string'||body.id.length>40||typeof body.proof!=='string'||!hex.test(body.proof))throw new ApiError(400,'invalid_proof');
 const proofHash=await hash(body.proof);
 const row=await env.DB.prepare('SELECT * FROM mobile_logins WHERE id=? AND proof_hash=? AND expires_at>?').bind(body.id,proofHash,now()).first<Login>();
 if(!row)throw new ApiError(401,'login_expired');
 if(path.endsWith('/ack')){await env.DB.prepare('DELETE FROM mobile_logins WHERE id=? AND proof_hash=?').bind(body.id,proofHash).run();return response({completed:true});}
 if(row.error){await env.DB.prepare('DELETE FROM mobile_logins WHERE id=? AND proof_hash=?').bind(body.id,proofHash).run();throw new ApiError(403,row.error);}
 if(!row.result_encrypted)return response({pending:true},202);
 // Los resultados de Windows exigen además el ticket del retorno local, antes de entregar o borrar.
 const {ticketHash,...result}=JSON.parse(await unseal(row.result_encrypted,env.DRIVE_TOKEN_KEY,'mobile-session:'+body.id));
 if(ticketHash&&(typeof body.ticket!=='string'||!hex.test(body.ticket)||await hash(body.ticket)!==ticketHash))throw new ApiError(401,'invalid_ticket');
 if(body.retainResult===true)return response(result);
 const taken=await env.DB.prepare('DELETE FROM mobile_logins WHERE id=? AND proof_hash=? AND result_encrypted IS NOT NULL RETURNING result_encrypted').bind(body.id,proofHash).first<{result_encrypted:string}>();
 if(!taken)throw new ApiError(401,'login_already_used');
 return response(result);
}
export async function mobileCallback(request:Request,env:Env,verify:(token:string,client:string)=>Promise<JWTPayload>,http:typeof fetch){
 const url=new URL(request.url),state=url.searchParams.get('state')??'';
 const match=/^mobile\.(?:app\.|admin\.|windows\.(\d{4,5})\.)?[a-f0-9]{64}$/.exec(state);
 if(!match)throw new ApiError(400,'invalid_oauth_return');
 const row=await env.DB.prepare('UPDATE mobile_logins SET claimed=1 WHERE state_hash=? AND expires_at>? AND claimed=0 RETURNING *').bind(await hash(state),now()).first<Login>();
 const admin=state.startsWith('mobile.admin.'),port=match[1];
 // Sin solicitud vigente no se redirige a ningún puerto.
 if(!row)return admin?adminReturn():page(false,undefined,state.startsWith('mobile.app.'),port!==undefined);
 const finish=(ok:boolean,ticket?:string)=>port!==undefined?windowsReturn(port,row.id,ticket):admin?adminReturn():page(ok,state.startsWith('mobile.app.')?row.id:undefined);
 try{
  const code=url.searchParams.get('code');if(!code||code.length>4096||url.searchParams.has('error'))throw new ApiError(401,'login_cancelled');
  const token=await http('https://oauth2.googleapis.com/token',{method:'POST',signal:AbortSignal.timeout(15000),body:new URLSearchParams({client_id:env.DRIVE_WEB_CLIENT_ID,client_secret:env.DRIVE_CLIENT_SECRET,code,redirect_uri:googleCallbackUrl(env),grant_type:'authorization_code',code_verifier:await unseal(row.verifier_encrypted,env.DRIVE_TOKEN_KEY,'mobile-pkce')})});
  if(!token.ok)throw new ApiError(401,'google_exchange_failed');
  const data=await token.json() as {id_token?:string};if(!data.id_token)throw new ApiError(401,'invalid_google_identity');
  const identity=await verify(data.id_token,env.DRIVE_WEB_CLIENT_ID);
  if(!identity.sub||typeof identity.email!=='string'||identity.email_verified!==true||typeof identity.nonce!=='string'||await hash(identity.nonce)!==row.nonce_hash)throw new ApiError(401,'identity_not_verified');
  if(admin&&!await env.DB.prepare("SELECT 1 FROM users WHERE sub=? AND role='administrator' AND active=1").bind(identity.sub).first())
   throw new ApiError(403,'administrator_required');
  const session=await issueSession(identity,env);
  const ticket=port===undefined?undefined:randomToken();
  const sealed=await seal(JSON.stringify({...await session.json() as object,...(ticket?{ticketHash:await hash(ticket)}:{})}),env.DRIVE_TOKEN_KEY,'mobile-session:'+row.id);
  await env.DB.prepare('UPDATE mobile_logins SET result_encrypted=? WHERE id=?').bind(sealed,row.id).run();return finish(true,ticket);
 }catch(error){await env.DB.prepare('UPDATE mobile_logins SET error=? WHERE id=?').bind(error instanceof ApiError?error.code:'google_login_failed',row.id).run();return finish(false);}
}
function adminReturn(){
 return new Response(null,{status:302,headers:{Location:'/admin?login=return','Cache-Control':'no-store','Referrer-Policy':'no-referrer'}});
}
// Solo el receptor local de Windows; la sesión nunca viaja en la dirección.
function windowsReturn(port:string,id:string,ticket?:string){
 const query=new URLSearchParams({login_id:id,status:ticket?'complete':'failed',...(ticket?{ticket}:{})});
 return new Response(null,{status:302,headers:{Location:`http://127.0.0.1:${port}/?${query}`,'Cache-Control':'no-store','Referrer-Policy':'no-referrer'}});
}
// opensApp: la app que inició el acceso admite el enlace de retorno, aunque la solicitud ya caducara.
function page(ok:boolean,id?:string,opensApp=false,windows=false){
 const nonce=crypto.randomUUID();
 const destination=id?'studio.infinitybrothers.script.auth://complete?'+new URLSearchParams({login_id:id,status:ok?'complete':'failed'}):null;
 if(destination)return new Response(null,{status:302,headers:{Location:destination,'Cache-Control':'no-store','Referrer-Policy':'no-referrer'}});
 const html=resultPage(windows
  ?{origin:'GOOGLE EN WINDOWS',title:'No se completó el acceso',lead:'La solicitud de acceso caducó o ya se había usado.',after:'Vuelve a Infinity Script en Windows y pulsa Iniciar con Google para intentarlo otra vez.',tone:'bad',glyph:icon.userBad(36)}
  :ok
  ?{origin:'GOOGLE EN EL MÓVIL',title:'Acceso completado',lead:'Ya iniciaste sesión con tu cuenta de Google.',after:'Vuelve a Infinity Script en tu teléfono; la app continúa sola.',tone:'ok',glyph:icon.userOk(36),head:''}
  :{origin:'GOOGLE EN EL MÓVIL',title:'No se completó el acceso',lead:'No pudimos confirmar tu cuenta de Google.',after:'Vuelve a Infinity Script y toca Iniciar sesión para intentarlo otra vez.',tone:'bad',glyph:icon.userBad(36),action:opensApp?{href:'studio.infinitybrothers.script.auth://complete?status=failed',label:'Volver a la app',glyph:icon.back()}:undefined}).replace('</body>',`<script nonce="${nonce}">window.close()</script></body>`);
 return new Response(html,{status:ok?200:400,headers:{'Content-Type':'text/html; charset=utf-8','Cache-Control':'no-store','Referrer-Policy':'no-referrer','Content-Security-Policy':policy(`script-src 'nonce-${nonce}'; frame-ancestors 'none'`),'X-Content-Type-Options':'nosniff'}});
}
