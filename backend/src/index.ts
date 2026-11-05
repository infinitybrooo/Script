import {documentSync} from "./document-sync";
import {profile,nativeScript} from './profiles';
import { createRemoteJWKSet, jwtVerify, type JWTPayload } from "jose";
import { ApiError, foundersReady, hash, jsonBody, randomToken, validRole, type Role } from "./security";
import {administration,auditStatement,now,response,type User} from "./administration";
import {driveAdministration,driveCallback} from "./drive";
import {projectStorage} from "./project-storage";

// Public Google keys may be cached; no user/session data is held in module globals.
const googleKeys = createRemoteJWKSet(new URL("https://www.googleapis.com/oauth2/v3/certs"));
async function userFor(request: Request, env: Env): Promise<User> {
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
      if(request.method==="GET"&&path==="/v1/drive/oauth/callback")return await driveCallback(request,env,verify,googleFetch);
      if (request.method === "GET" && path === "/health") return response({service:"infinity-script-api",stage:"staging",googleConfigured:!!env.GOOGLE_CLIENT_ID,centralSync:true,collaboration:false});
      if (request.method === "POST" && path === "/v1/auth/challenge") {
        if (!env.GOOGLE_CLIENT_ID) throw new ApiError(503,"google_not_configured");
        const count = await env.DB.prepare("SELECT COUNT(*) n FROM login_challenges WHERE expires_at>?").bind(now()).first<{n:number}>();
        if ((count?.n ?? 0) >= 500) throw new ApiError(429,"try_later");
        const id=crypto.randomUUID(), nonce=randomToken();
        await env.DB.batch([env.DB.prepare("DELETE FROM login_challenges WHERE expires_at<=?").bind(now()),env.DB.prepare("INSERT INTO login_challenges VALUES(?,?,?,0)").bind(id,await hash(nonce),now()+300)]);
        return response({challengeId:id,nonce,clientId:env.GOOGLE_CLIENT_ID,expiresIn:300});
      }
      if (request.method === "POST" && path === "/v1/session") {
        if (!env.GOOGLE_CLIENT_ID) throw new ApiError(503,"google_not_configured");
        const body=await jsonBody(request);
        if(typeof body.idToken!=="string"||typeof body.nonce!=="string"||typeof body.challengeId!=="string")throw new ApiError(400,"invalid_login");
        let payload;
        try { payload=await verify(body.idToken,env.GOOGLE_CLIENT_ID); }
        catch {throw new ApiError(401,"invalid_google_identity");}
        if(!payload.sub||payload.email_verified!==true||typeof payload.email!=="string"||payload.nonce!==body.nonce)throw new ApiError(401,"identity_not_verified");
        const challenge=await env.DB.prepare("UPDATE login_challenges SET consumed=1 WHERE id=? AND nonce_hash=? AND expires_at>? AND consumed=0 RETURNING id").bind(body.challengeId,await hash(body.nonce),now()).first();
        if(!challenge)throw new ApiError(401,"login_challenge_invalid");
        const email=payload.email.toLowerCase();
        const founder=await env.DB.prepare("SELECT email,verified_sub FROM founder_candidates WHERE email=?").bind(email).first<{email:string;verified_sub:string|null}>();
        if(founder&&founder.verified_sub!==null&&founder.verified_sub!==payload.sub)throw new ApiError(403,"founder_identity_mismatch");
        let user=await env.DB.prepare("SELECT * FROM users WHERE sub=?").bind(payload.sub).first<User>();
        if(founder&&!user){
          await env.DB.batch([
            env.DB.prepare("INSERT INTO users(sub,email,display_name,role,active,verified_at) SELECT ?,?,?,'administrator',1,? WHERE EXISTS(SELECT 1 FROM founder_candidates WHERE email=? AND (verified_sub IS NULL OR verified_sub=?))").bind(payload.sub,email,String(payload.name??email),now(),email,payload.sub),
            env.DB.prepare("UPDATE founder_candidates SET verified_sub=?,verified_at=? WHERE email=? AND (verified_sub IS NULL OR verified_sub=?)").bind(payload.sub,now(),email,payload.sub)
          ]);
          user=await env.DB.prepare("SELECT * FROM users WHERE sub=?").bind(payload.sub).first<User>();
        }
        if(!founder&&!user){
          await env.DB.batch([
            env.DB.prepare("INSERT INTO users(sub,email,display_name,role,active,verified_at) SELECT ?,?,?,role,1,? FROM invitations WHERE email=? AND status='pending' AND expires_at>? ON CONFLICT DO NOTHING").bind(payload.sub,email,String(payload.name??email),now(),email,now()),
            env.DB.prepare("UPDATE invitations SET status='accepted',accepted_sub=? WHERE email=? AND status='pending' AND expires_at>? AND EXISTS(SELECT 1 FROM users WHERE sub=? AND email=?)").bind(payload.sub,email,now(),payload.sub,email)
          ]);
          user=await env.DB.prepare("SELECT * FROM users WHERE sub=?").bind(payload.sub).first<User>();
        }
        if(!user||!user.active)throw new ApiError(403,"user_not_authorized");
        const picture=typeof payload.picture==='string'&&/^https:\/\/[^/]*googleusercontent\.com\//.test(payload.picture)&&payload.picture.length<2048?payload.picture:'';
        await env.DB.prepare("INSERT INTO user_profiles(user_sub,picture_url) VALUES(?,?) ON CONFLICT(user_sub) DO UPDATE SET picture_url=excluded.picture_url").bind(user.sub,picture).run();
        const session=randomToken(),expiresAt=now()+8*3600;
        await env.DB.batch([env.DB.prepare("DELETE FROM sessions WHERE expires_at<=?").bind(now()),env.DB.prepare("INSERT INTO sessions VALUES(?,?,?)").bind(await hash(session),user.sub,expiresAt)]);
        return response({session,expiresAt,user:{sub:user.sub,displayName:user.display_name,role:user.role},foundersReady:await readiness(env)});
      }
      const user=await userFor(request,env);
      const lab=/^\/v1\/collaboration\/lab\/([a-f0-9-]{36})$/.exec(path);
      if(lab){if(user.role!=='administrator')throw new ApiError(403,'administrator_required');if(request.method!=='GET')throw new ApiError(405,'method_not_allowed');const headers=new Headers({Upgrade:request.headers.get('Upgrade')??'', 'x-lab-member':JSON.stringify({sub:user.sub,name:user.display_name,sessionHash:await hash(request.headers.get('Authorization')!.slice(7))})});return await env.COLLAB_LAB.getByName(lab[1]!).fetch(new Request('https://lab/socket',{headers}));}
      if(request.method==="GET"&&path==="/v1/me")return response({...await profile(user,env),foundersReady:await readiness(env)});
      const native=await nativeScript(request,env,user,path);if(native)return native;
      if(request.method==="POST"&&path==="/v1/logout"){
        await env.DB.prepare("DELETE FROM sessions WHERE token_hash=?").bind(await hash(request.headers.get("Authorization")!.slice(7))).run();return response({signedOut:true});
      }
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
      // Never log request bodies, identity tokens or opaque sessions.
      if(error instanceof ApiError)return response({error:error.code},error.status);
      console.error("sync_failure",error instanceof Error?{name:error.name,frames:error.stack?.split("\n").slice(1,5)}:{type:typeof error});return response({error:"operation_failed"},500);
    }
  }
}; }
export default createApi();
