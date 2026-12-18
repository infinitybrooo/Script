import {productionDelivery} from './production-delivery';
import {productionBoard} from './production-board';
import {productionWorkflow} from './workflow';
import {serveCharacterCatalog} from './project-characters';
import {projectCover} from './project-covers';
import {limitAuthentication} from './auth-throttle';
import {issueSession} from "./session";
import {mobileAuth,mobileCallback} from "./mobile-auth";
import {documentSync} from "./document-sync";
import {profile,nativeScript} from './profiles';
import { createRemoteJWKSet, jwtVerify, type JWTPayload } from "jose";
import { ApiError, asApiError, foundersReady, hash, jsonBody, randomToken, validRole, type Role } from "./security";
import {usagePage,type UsageArgs} from './season-usage';
import {seasonQuery,type SeasonArgs} from './editorial-search';
import {reviewAssignments,administration,auditStatement,now,response,type User} from "./administration";
import {driveAdministration,driveCallback} from "./drive";
import {projectStorage} from "./project-storage";
import {windowsReleases} from './windows-releases';
import {androidReleases,R2ApkStore} from './android-releases';
import {mcpOAuth,mcpGoogleCallback} from './mcp-oauth';
import {forwardMcp} from './mcp-router';
import {publicPages} from './public-pages';

// Public Google keys may be cached; no user/session data is held in module globals.
const googleKeys = createRemoteJWKSet(new URL("https://www.googleapis.com/oauth2/v3/certs"));
export async function userFor(request: Request, env: Env): Promise<User> {
  const bearer = request.headers.get("Authorization") ?? "";
  if (!/^Bearer [a-f0-9]{64}$/.test(bearer)) throw new ApiError(401, "session_required");
  const user = await env.DB.prepare("SELECT u.* FROM users u JOIN sessions s ON s.user_sub=u.sub WHERE s.token_hash=? AND s.expires_at>? AND u.active=1")
    .bind(await hash(bearer.slice(7)), now()).first<User>();
  if (!user) throw new ApiError(401, "session_expired_or_revoked"); return user;
}
async function readiness(env: Env): Promise<boolean> {
  const result = await env.DB.prepare("SELECT f.verified_sub,COALESCE(u.active,0) active,COALESCE(u.role,'') role FROM founder_candidates f LEFT JOIN users u ON u.sub=f.verified_sub").all<{verified_sub: string | null; active: number; role: string}>();
  return foundersReady(result.results);
}
async function verifyGoogle(idToken:string,clientId:string):Promise<JWTPayload> {
  const {payload}=await jwtVerify(idToken,googleKeys,{issuer:["https://accounts.google.com","accounts.google.com"],audience:clientId,algorithms:["RS256"],maxTokenAge:"10 minutes",clockTolerance:30});return payload;
}
// Dependency injection is only for isolated tests. The deployed handler uses Google JWKS.
export function createApi(verify:typeof verifyGoogle=verifyGoogle,googleFetch:typeof fetch=fetch):ExportedHandler<Env> { return {
  async fetch(request: Request, env: Env): Promise<Response> {
    try {
      const path = new URL(request.url).pathname;
      const information=publicPages(request);if(information)return information;
      if(path==='/mcp'||path==='/mcp/claude')return await forwardMcp(request,env);
      const connector=await mcpOAuth(request,env,path,verify,googleFetch);if(connector)return connector;
      if(request.method==='GET'&&path==='/v1/drive/oauth/callback'&&new URL(request.url).searchParams.get('state')?.startsWith('mcp.'))return await mcpGoogleCallback(request,env,verify,googleFetch);
      if(request.method==="GET"&&path==="/v1/drive/oauth/callback"){if(new URL(request.url).searchParams.get("state")?.startsWith("mobile."))return await mobileCallback(request,env,verify,googleFetch);return await driveCallback(request,env,verify,googleFetch);}
      const mobile=await mobileAuth(request,env,path);if(mobile)return mobile;
      if (request.method === "GET" && path === "/health") return response({service:"infinity-script-api",stage:"staging",googleConfigured:!!env.GOOGLE_CLIENT_ID,centralSync:true,collaboration:false});
      if (request.method === "POST" && path === "/v1/auth/challenge") {
        await limitAuthentication(request,env,"desktop-challenge");
        if (!env.GOOGLE_CLIENT_ID) throw new ApiError(503,"google_not_configured");
        const count = await env.DB.prepare("SELECT COUNT(*) n FROM login_challenges WHERE expires_at>?").bind(now()).first<{n:number}>();
        if ((count?.n ?? 0) >= 500) throw new ApiError(429,"try_later");
        const id=crypto.randomUUID(), nonce=randomToken();
        await env.DB.batch([env.DB.prepare("DELETE FROM login_challenges WHERE expires_at<=?").bind(now()),env.DB.prepare("INSERT INTO login_challenges VALUES(?,?,?,0)").bind(id,await hash(nonce),now()+300)]);
        return response({challengeId:id,nonce,clientId:env.GOOGLE_CLIENT_ID,expiresIn:300});
      }
      if (request.method === "POST" && path === "/v1/session") {
        await limitAuthentication(request,env,"desktop-exchange");
        if (!env.GOOGLE_CLIENT_ID) throw new ApiError(503,"google_not_configured");
        const body=await jsonBody(request);
        if(typeof body.idToken!=="string"||typeof body.nonce!=="string"||typeof body.challengeId!=="string")throw new ApiError(400,"invalid_login");
        let payload;
        try { payload=await verify(body.idToken,env.GOOGLE_CLIENT_ID); }
        catch {throw new ApiError(401,"invalid_google_identity");}
        if(!payload.sub||payload.email_verified!==true||typeof payload.email!=="string"||payload.nonce!==body.nonce)throw new ApiError(401,"identity_not_verified");
        const challenge=await env.DB.prepare("UPDATE login_challenges SET consumed=1 WHERE id=? AND nonce_hash=? AND expires_at>? AND consumed=0 RETURNING id").bind(body.challengeId,await hash(body.nonce),now()).first();
        if(!challenge)throw new ApiError(401,"login_challenge_invalid");
        return await issueSession(payload,env);
      }
      const user=await userFor(request,env);
      const usage=/^\/v1\/projects\/([a-f0-9-]{36})\/season\/usage$/.exec(path);
      if(usage&&request.method==='POST')return response(await usagePage(env,user,request.headers.get('Authorization')!.slice(7),usage[1]!,await jsonBody(request,16384) as UsageArgs,googleFetch));
      const search=/^\/v1\/projects\/([a-f0-9-]{36})\/season\/search$/.exec(path);
      if(search&&request.method==='POST')return response(await seasonQuery(env,user,request.headers.get('Authorization')!.slice(7),search[1]!,await jsonBody(request,16384) as SeasonArgs,googleFetch));
      const inbox=/^\/v1\/projects\/([a-f0-9-]{36})\/assignments$/.exec(path);
      if(inbox&&request.method==='GET')return response(await reviewAssignments(env,user,request.headers.get('Authorization')!.slice(7),inbox[1]!));
      const numbering=/^\/v1\/projects\/([a-f0-9-]{36})\/episode-numbering\/([a-z_]+)$/.exec(path);
      if(numbering){
        if(request.method!=='POST')throw new ApiError(405,'method_not_allowed');
        const args=await jsonBody(request,220000),projectId=numbering[1]!;
        const result=await env.MCP_GATEWAYS.getByName('numbering:'+projectId).episodeNumbering(await hash(request.headers.get('Authorization')!.slice(7)),numbering[2]!,{...args,projectId});
        return response(JSON.parse(result));
      }
      const windowsUpdate=await windowsReleases(request,env,user,path);if(windowsUpdate)return windowsUpdate;
      const update=await androidReleases(request,env,user,path,googleFetch,env.SCRIPT_UPDATES?new R2ApkStore(env.SCRIPT_UPDATES):undefined);if(update)return update;
      const lab=/^\/v1\/collaboration\/lab\/([a-f0-9-]{36})$/.exec(path);
      if(lab){if(user.role!=='administrator')throw new ApiError(403,'administrator_required');if(request.method!=='GET')throw new ApiError(405,'method_not_allowed');const headers=new Headers({Upgrade:request.headers.get('Upgrade')??'', 'x-lab-member':JSON.stringify({sub:user.sub,name:user.display_name,sessionHash:await hash(request.headers.get('Authorization')!.slice(7))})});return await env.COLLAB_LAB.getByName(lab[1]!).fetch(new Request('https://lab/socket',{headers}));}
      if(request.method==="GET"&&path==="/v1/me")return response({...await profile(user,env),foundersReady:await readiness(env)});
      const board=await productionBoard(request,env,user,path);if(board)return board;
      const delivery=await productionDelivery(request,env,user,path,googleFetch);if(delivery)return delivery;
      const workflow=await productionWorkflow(request,env,user,path);if(workflow)return workflow;
      const native=await nativeScript(request,env,user,path);if(native)return native;
      if(request.method==="POST"&&path==="/v1/logout"){
        await env.DB.prepare("DELETE FROM sessions WHERE token_hash=?").bind(await hash(request.headers.get("Authorization")!.slice(7))).run();return response({signedOut:true});
      }
      const characters=await serveCharacterCatalog(request,env,user,path,(project,document,digest)=>{
        const sourcePath='/v1/projects/'+project+'/documents/'+document+'/cgs',source=new URL(sourcePath,request.url);
        source.searchParams.set('hash',digest);
        return documentSync(new Request(source,{headers:request.headers}),env,user,sourcePath,googleFetch);
      });if(characters)return characters;
      const cover=await projectCover(request,env,user,path);if(cover)return cover;
      const synced=await documentSync(request,env,user,path,googleFetch);if(synced)return synced;
      const storage=await projectStorage(request,env,user,path,googleFetch);if(storage)return storage;
      const drive=await driveAdministration(request,env,user,path,googleFetch);if(drive)return drive;
      const handled=await administration(request,env,user,path);if(handled)return handled;
      if(!path.startsWith("/v1/admin/"))throw new ApiError(404,"not_found");
      if(user.role!=="administrator")throw new ApiError(403,"administrator_required");
      if(request.method==="GET"&&path==="/v1/admin/users")return response((await env.DB.prepare("SELECT sub,email,display_name,role,active,verified_at FROM users ORDER BY display_name").all()).results);
      if(request.method==="GET"&&path==="/v1/admin/events")return response((await env.DB.prepare("SELECT * FROM admin_events ORDER BY at DESC LIMIT 100").all()).results);
      if(request.method==="GET"&&path==="/v1/admin/readiness")return response({foundersReady:await readiness(env),enforcementRequested:String(env.ENFORCE_ACCESS)==="true",enforcementAllowed:await readiness(env)});
      if(request.method==="PATCH"&&path==="/v1/admin/user"){
        const body=await jsonBody(request);if(typeof body.sub!=="string"||!validRole(body.role)||typeof body.active!=="boolean")throw new ApiError(400,"invalid_user_update");
        if(!await env.DB.prepare("SELECT sub FROM users WHERE sub=?").bind(body.sub).first())throw new ApiError(404,"user_not_found");
        try{await env.DB.batch([env.DB.prepare("UPDATE users SET role=?,active=? WHERE sub=?").bind(body.role,body.active?1:0,body.sub),env.DB.prepare("DELETE FROM sessions WHERE user_sub=?").bind(body.sub),auditStatement(env,user.sub,"user.updated",body.sub)]);}
        catch {throw new ApiError(409,"administrator_protected_or_update_failed");}
        return response({updated:true});
      }
      throw new ApiError(404,"not_found");
    } catch(error) {
      error=asApiError(error)??error;
      // Never log request bodies, identity tokens or opaque sessions.
      if(error instanceof ApiError){const result=response({error:error.code},error.status);if(error.status===429)result.headers.set("Retry-After","60");return result;}
      console.error("sync_failure",error instanceof Error?{name:error.name,frames:error.stack?.split("\n").slice(1,5)}:{type:typeof error});return response({error:"operation_failed"},500);
    }
  }
}; }
export default createApi();
