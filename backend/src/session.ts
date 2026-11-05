import type {JWTPayload} from "jose";
import {ApiError,foundersReady,hash,randomToken} from "./security";
import {now,response,type User} from "./administration";
async function readiness(env: Env): Promise<boolean> {
  const result = await env.DB.prepare("SELECT f.verified_sub,COALESCE(u.active,0) active,COALESCE(u.role,'') role FROM founder_candidates f LEFT JOIN users u ON u.sub=f.verified_sub").all<{verified_sub: string | null; active: number; role: string}>();
  return foundersReady(result.results);
}
export async function issueSession(payload:JWTPayload,env:Env):Promise<Response>{
        if(!payload.sub||payload.email_verified!==true||typeof payload.email!=="string")throw new ApiError(401,"identity_not_verified");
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
