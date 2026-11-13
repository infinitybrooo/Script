import {DurableObject} from 'cloudflare:workers';
import {mcp} from './mcp';
import {ApiError} from './security';
import {response} from './administration';

/** SQLite-backed DOs are available on Free. Existing script rooms keep authority
 * over edits; this processor owns parsing, projection, hashing and CGS/Word I/O.
 * It stores no sessions, snapshots or in-flight responses in instance fields. */
export class McpGateway extends DurableObject<Env>{
 protected async handle(request:Request,http:typeof fetch=fetch):Promise<Response>{
  if(new URL(request.url).pathname!=='/mcp')return response({error:'not_found'},404);
  try{return await mcp(request,this.env,http);}
  catch(error){
   if(error instanceof ApiError)return response({error:error.code},error.status);
   console.error('mcp_gateway_failure',{name:error instanceof Error?error.name:'unknown'});
   return response({error:'operation_failed',changeRegistered:null,nextAction:'script_request_status_before_retry'},500);
  }
 }
 async fetch(request:Request):Promise<Response>{return this.handle(request);}
}
