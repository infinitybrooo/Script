import {ApiError,hash} from './security';
// CF supplies the connecting IP. Retain only a hashed minute bucket, never raw IPs.
export async function limitAuthentication(request:Request,env:Env,group:string){
 const ip=request.headers.get('CF-Connecting-IP')??'local';
 return limitBucket(env,group+':'+ip,'too_many_login_attempts');
}
export function limitToolInvocation(env:Env,sub:string){
 return limitBucket(env,'work-tools:'+sub,'tool_rate_limited');
}
async function limitBucket(env:Env,key:string,code:string,random:()=>number=Math.random){
 const now=Math.floor(Date.now()/1000),bucket=await hash(key);
 if(random()<0.02)await env.DB.prepare('DELETE FROM auth_throttle WHERE expires_at<=?').bind(now).run();
 const admitted=await env.DB.prepare(`INSERT INTO auth_throttle VALUES(?,1,?)
  ON CONFLICT(bucket) DO UPDATE SET
   attempts=CASE WHEN expires_at<=? THEN 1 ELSE attempts+1 END,
   expires_at=CASE WHEN expires_at<=? THEN excluded.expires_at ELSE expires_at END
  WHERE attempts<30 OR expires_at<=? RETURNING attempts`).bind(bucket,now+60,now,now,now).first();
 if(!admitted)throw new ApiError(429,code);
}
