// Local-only integration fixture. Never imported by src/worker.ts or deployed.
import {Buffer} from 'node:buffer';
import {createHash} from 'node:crypto';
import {McpGateway} from '../src/mcp-gateway';
import {createApi} from '../src/index';
import {hash} from '../src/security';
import {seal} from '../src/drive';
export {ScriptRoom} from '../src/script-room';
const folders=new Map<string,any>([['fixture-root',{id:'fixture-root',name:'Technical fixture',parents:[]}]]);
const contents=new Map<string,Uint8Array>();let sequence=0,failUpload=0;
const mock:typeof fetch=async(input,init)=>{
 new Request(input,init); // Exercise workerd Request options even though Google is simulated.
 const url=new URL(String(input));if(url.hostname==='oauth2.googleapis.com')return Response.json({access_token:'local-fixture'});
 if(url.pathname==='/upload/drive/v3/files'){
  if(failUpload>0&&--failUpload===0)return new Response('',{status:502});
  const raw=Buffer.from(await (init!.body as Blob).arrayBuffer()),separator=raw.subarray(0,raw.indexOf('\r\n')).toString();
  const start=raw.indexOf('\r\n\r\n')+4,end=raw.indexOf('\r\n'+separator,start),meta=JSON.parse(raw.subarray(start,end).toString());
  const body=raw.indexOf('\r\n\r\n',end)+4,tail=raw.indexOf('\r\n'+separator,body);contents.set(meta.id,raw.subarray(body,tail));folders.set(meta.id,meta);return Response.json({id:meta.id});
 }
 if(url.pathname.endsWith('/generateIds'))return Response.json({ids:['fixture-'+(++sequence)]});
 if(url.pathname==='/drive/v3/files'&&init?.method==='POST'){const meta=JSON.parse(String(init.body));folders.set(meta.id,meta);return Response.json(meta);}
 if(url.pathname==='/drive/v3/files'){const parent=/'([^']+)' in parents/.exec(url.searchParams.get('q')??'')?.[1];return Response.json({files:[...folders.values()].filter(f=>f.parents?.includes(parent))});}
 const id=url.pathname.split('/').at(-1)!,bytes=contents.get(id);if(bytes&&url.searchParams.get('alt')==='media')return new Response(bytes as BodyInit);
 return folders.has(id)?Response.json({...folders.get(id),...(bytes?{size:String(bytes.length),md5Checksum:createHash('md5').update(bytes).digest('hex')}:{})}):new Response('',{status:404});
};
// Only the local gateway replaces Google; production still uses the native fetch.
export class FixtureMcpGateway extends McpGateway {async fetch(request:Request){return this.handle(request,mock);}}
const api=createApi(undefined,mock);
export default {async fetch(request:Request,env:Env&{LOCAL_FIXTURE?:string},ctx:ExecutionContext){
 if(env.LOCAL_FIXTURE!=='only-localhost'||!['localhost','127.0.0.1'].includes(new URL(request.url).hostname))return new Response('Local fixture only',{status:403});
 const path=new URL(request.url).pathname;
 if(path==='/__diagnose'){
  try{return Response.json(await env.SCRIPT_ROOMS.getByName(new URL(request.url).searchParams.get('room')!).connectorSnapshot({sub:'fixture',name:'Fixture',sessionHash:await hash('a'.repeat(64)),project:'acab6bdf-f0dd-4790-a586-5f6a9a06e8ca',document:'931a8f3c-4006-4cb9-adad-16790bea77b7'}));}
  catch(error){return Response.json({name:(error as Error).name,message:(error as Error).message,stack:(error as Error).stack});}
 }
 if(path==='/__seed'){
  const body=await request.json() as {schema:string[];project:string;document:string};for(const sql of body.schema)await env.DB.exec(sql);
  await env.DB.prepare("INSERT INTO users VALUES('fixture','fixture@example.test','Technical tester','administrator',1,1)").run();
  await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(await hash('a'.repeat(64)),'fixture',Math.floor(Date.now()/1000)+3600).run();
  await env.DB.prepare("INSERT INTO projects(id,name,provider,drive_folder_id) VALUES(?,'Technical fixture','GoogleDrive','fixture-root')").bind(body.project).run();
  await env.DB.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').bind(body.project,body.document,'old-base','old-cgs','old-word','Technical fixture',1,1).run();
  await env.DB.prepare('INSERT INTO drive_connection VALUES(?,?,?,?,?,?)').bind('studio','fixture','fixture@example.test',await seal('fake-refresh',env.DRIVE_TOKEN_KEY,'drive-refresh'),'fixture',1).run();return Response.json({ok:true});
 }
 if(path==='/__fail'){failUpload=2;return Response.json({ok:true});}
 if(path==='/__seed-work'){
  const doc=await request.json() as any;contents.set('old-cgs',new TextEncoder().encode(JSON.stringify(doc)));contents.set('old-word',new TextEncoder().encode('previous Word'));
  const digest=createHash('sha256').update(contents.get('old-cgs')!).digest('hex');
  await env.DB.prepare('UPDATE api_documents SET hash=? WHERE project_id=? AND document_id=?').bind(digest,doc.Identity.ProjectId,doc.Id).run();
  for(const [sub,role,token,scope] of [['work-editor','editor','mcp_'+('b'.repeat(64)),'scripts:read scripts:write scripts:comment'],['work-reader','reader','mcp_'+('c'.repeat(64)),'scripts:read scripts:write scripts:comment']]){
   await env.DB.prepare('INSERT INTO users VALUES(?,?,?,?,1,1)').bind(sub,sub+'@example.test',sub,role).run();
   await env.DB.prepare('INSERT INTO project_permissions VALUES(?,?,?)').bind(doc.Identity.ProjectId,sub,role).run();
   await env.DB.prepare('INSERT OR IGNORE INTO mcp_clients VALUES(?,?,?,1)').bind('local-fixture-client','Work local test','[]').run();
   const digest=await hash(token!);await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(digest,sub,Math.floor(Date.now()/1000)+3600).run();
   await env.DB.prepare('INSERT INTO mcp_grants VALUES(?,?,?,?,?,?,?,?,?,0)').bind(crypto.randomUUID(),'local-fixture-client',sub,'https://infinity-script-api-staging.ramonhern11.workers.dev/mcp',scope,digest,await hash('refresh-'+sub),Math.floor(Date.now()/1000)+3600,Math.floor(Date.now()/1000)+86400).run();
  }
  return Response.json({ok:true});
 }
 return api.fetch!(request as Request<unknown,IncomingRequestCfProperties>,env,ctx);
}};
