import {runEpisodeNumbering,episodeNumberActions} from './episode-numbering';
import {asApiError,rpcError} from './security';
import type {User} from './administration';
import {DurableObject} from 'cloudflare:workers';
import {mcp} from './mcp';
import {ApiError} from './security';
import {response} from './administration';

/** SQLite-backed DOs are available on Free. Existing script rooms keep authority
 * over edits; this processor owns parsing, projection, hashing and CGS/Word I/O.
 * It stores no sessions, snapshots or in-flight responses in instance fields. */
export class McpGateway extends DurableObject<Env>{
 private numberingQueue:Promise<unknown>=Promise.resolve();
 protected driveTransport():typeof fetch{return fetch;}
 async episodeNumbering(sessionHash:string,action:string,args:Record<string,unknown>):Promise<string>{
  const task=this.numberingQueue.then(async()=>{
   if(!episodeNumberActions.some(value=>value===action))throw rpcError(404,'tool_not_found');
   const user=await this.env.DB.prepare('SELECT u.* FROM users u JOIN sessions s ON s.user_sub=u.sub WHERE s.token_hash=? AND s.expires_at>unixepoch() AND u.active=1').bind(sessionHash).first<User>();
   if(!user)throw rpcError(403,'studio_session_required');
   try{return JSON.stringify(await runEpisodeNumbering(this.env,user,sessionHash,action,args,this.driveTransport()));}
   catch(error){const known=asApiError(error);if(known)throw rpcError(known.status===502?503:known.status,known.code);throw error;}
  });
  this.numberingQueue=task.catch(()=>undefined);
  return task;
 }
 protected async handle(request:Request,http:typeof fetch=fetch):Promise<Response>{
  if(!['/mcp','/mcp/claude'].includes(new URL(request.url).pathname))return response({error:'not_found'},404);
  try{return await mcp(request,this.env,http);}
  catch(error){
   if(error instanceof ApiError)return response({error:error.code},error.status);
   console.error('mcp_gateway_failure',{name:error instanceof Error?error.name:'unknown'});
   return response({error:'operation_failed',changeRegistered:null,nextAction:'script_request_status_before_retry'},500);
  }
 }
 async fetch(request:Request):Promise<Response>{return this.handle(request);}
}
