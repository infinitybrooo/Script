import {ApiError,hash} from './security';
// CF supplies the connecting IP. Retain only a hashed minute bucket, never raw IPs.
export async function limitAuthentication(request:Request,env:Env,group:string){
 const ip=request.headers.get('CF-Connecting-IP')??'local';
 return limitBucket(env,group+':'+ip,'too_many_login_attempts');
}
export function limitToolInvocation(env:Env,sub:string){
 return limitBucket(env,'work-tools:'+sub,'tool_rate_limited');
}
async function limitBucket(env:Env,key:string,code:string){
 const now=Math.floor(Date.now()/1000),bucket=await hash(key);
 await env.DB.prepare('DELETE FROM auth_throttle WHERE expires_at<=?').bind(now).run();
 const admitted=await env.DB.prepare('INSERT INTO auth_throttle VALUES(?,1,?) ON CONFLICT(bucket) DO UPDATE SET attempts=attempts+1 WHERE attempts<30 RETURNING attempts').bind(bucket,now+60).first();
 if(!admitted)throw new ApiError(429,code);
}
