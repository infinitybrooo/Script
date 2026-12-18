import {scriptElements} from '../src/mcp-documents';
// Local-only integration fixture. Never imported by src/worker.ts or deployed.
import {createHash} from 'node:crypto';
import {createApi} from '../src/index';
import {hash} from '../src/security';
import {seal} from '../src/drive';
import {ScriptRoom as ProductionScriptRoom} from '../src/script-room';
import {McpGateway as ProductionMcpGateway} from '../src/mcp-gateway';
export {MockDrive} from './mock-drive';
export class ScriptRoom extends ProductionScriptRoom {
 async fixtureExpire(id:string){this.ctx.storage.sql.exec('UPDATE patch_plans SET expires=0 WHERE id=?',id);}
 async fixtureForgetCheckpoint(){this.ctx.storage.sql.exec('DELETE FROM drive_checkpoint');}
 async fixtureHistory(sub:string){for(let i=0;i<110;i++)this.ctx.storage.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',crypto.randomUUID(),Date.now()+i,'Fixture',sub,'note',null,'Technical fixture');}
}

const mockFor=(env:Env):typeof fetch=>(input,init)=>(env as Env&{FIXTURE_DRIVE:DurableObjectNamespace}).FIXTURE_DRIVE.getByName('shared').fetch(new Request(input,init));
export class McpGateway extends ProductionMcpGateway {
 protected override driveTransport():typeof fetch{return mockFor(this.env);}
 override async fetch(request:Request){
  const result=await this.handle(request,mockFor(this.env));
  if(request.headers.get('X-Fixture-Delay-Reply')==='true')await new Promise(resolve=>setTimeout(resolve,3000));
  const headers=new Headers(result.headers);headers.set('X-Fixture-Mcp-Execution','durable-object');
  return new Response(result.body,{status:result.status,headers});
 }
}
export default {async fetch(request:Request,env:Env&{LOCAL_FIXTURE?:string},ctx:ExecutionContext){
 if(env.LOCAL_FIXTURE!=='only-localhost'||!['localhost','127.0.0.1'].includes(new URL(request.url).hostname))return new Response('Local fixture only',{status:403});
 const path=new URL(request.url).pathname,mock=mockFor(env),api=createApi(undefined,mock);
 if(path==='/__auth-counts'){
  const rows=await env.DB.prepare('SELECT kind,total FROM fixture_auth_counts').all();
  return Response.json(Object.fromEntries(rows.results.map(row=>[row.kind,row.total])));
 }
 if(path==='/oauth/token'||path==='/oauth/authorize'||path==='/v1/drive/oauth/callback'){
  const form=path==='/oauth/token'?new URLSearchParams(await request.clone().text()):null;
  const kind=form?.get('grant_type')==='refresh_token'?'renewals':path==='/oauth/authorize'?'logins':'exchanges';
  await env.DB.prepare('UPDATE fixture_auth_counts SET total=total+1 WHERE kind=?').bind(kind).run();
 }
 if(path==='/__expire-preview'){
  const {projectId,documentId,previewId}=await request.json() as Record<string,string>;
  await (env.SCRIPT_ROOMS.getByName(projectId+':'+documentId) as unknown as ScriptRoom).fixtureExpire(previewId!);
  return Response.json({ok:true});
 }
 if(path==='/mcp'&&request.headers.get('X-Fixture-Interrupt')==='once')
  return new Response(null,{status:429,headers:{'Retry-After':'1'}});
 if(path==='/__second-token'){
  const token='mcp_'+'d'.repeat(64),digest=await hash(token),expires=Math.floor(Date.now()/1000)+3600;
  await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(digest,'work-editor',expires).run();
  await env.DB.prepare('INSERT INTO mcp_grants SELECT ?,client_id,user_sub,resource,scope,?,?,?,expires_at,0 FROM mcp_grants WHERE user_sub=? LIMIT 1').bind(crypto.randomUUID(),digest,await hash('second-refresh'),expires,'work-editor').run();
  return Response.json({token});
 }
 if(path==='/__reset-throttle'){await env.DB.prepare('DELETE FROM auth_throttle').run();return Response.json({ok:true});}
 if(path==='/__throttle'){await env.DB.prepare('UPDATE auth_throttle SET attempts=30').run();return Response.json({ok:true});}
 if(path==='/__metrics')return mock('https://fixture.test/metrics');
 if(path==='/__fail-download')return mock('https://fixture.test/fail-download',{method:'POST',body:await request.text()});
 if(path==='/__forget-checkpoint'||path==='/__history'){
  const b=await request.json() as any,room=env.SCRIPT_ROOMS.getByName(b.projectId+':'+b.documentId) as unknown as ScriptRoom;
  if(path==='/__forget-checkpoint')await room.fixtureForgetCheckpoint();else await room.fixtureHistory('work-editor');
  return Response.json({ok:true});
 }
 if(path==='/__diagnose'){
  try{return Response.json(await env.SCRIPT_ROOMS.getByName(new URL(request.url).searchParams.get('room')!).connectorSnapshot({sub:'fixture',name:'Fixture',sessionHash:await hash('a'.repeat(64)),project:'acab6bdf-f0dd-4790-a586-5f6a9a06e8ca',document:'931a8f3c-4006-4cb9-adad-16790bea77b7'}));}
  catch(error){return Response.json({name:(error as Error).name,message:(error as Error).message,stack:(error as Error).stack});}
 }
 if(path==='/__seed'){
  await env.DB.exec("CREATE TABLE fixture_auth_counts(kind TEXT PRIMARY KEY,total INTEGER); INSERT INTO fixture_auth_counts VALUES('renewals',0),('logins',0),('exchanges',0)");
  const body=await request.json() as {schema:string[];project:string;document:string};for(const sql of body.schema)await env.DB.exec(sql);
  await env.DB.prepare("INSERT INTO users VALUES('fixture','fixture@example.test','Technical tester','administrator',1,1)").run();
  await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(await hash('a'.repeat(64)),'fixture',Math.floor(Date.now()/1000)+3600).run();
  await env.DB.prepare("INSERT INTO projects(id,name,provider,drive_folder_id) VALUES(?,'Technical fixture','GoogleDrive','fixture-root')").bind(body.project).run();
  await env.DB.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').bind(body.project,body.document,'old-base','old-cgs','old-word','Technical fixture',1,1).run();
  await env.DB.prepare('INSERT INTO drive_connection VALUES(?,?,?,?,?,?)').bind('studio','fixture','fixture@example.test',await seal('fake-refresh',env.DRIVE_TOKEN_KEY,'drive-refresh'),'fixture',1).run();return Response.json({ok:true});
 }
 if(path==='/__numbering-limit')return mock('https://fixture.test/rate-limit',{method:'POST'});
 if(path==='/__numbering-expire'){
  const {previewId}=await request.json() as {previewId:string};
  await env.DB.prepare('UPDATE episode_number_previews SET expires=0 WHERE id=?').bind(previewId).run();
  return Response.json({ok:true});
 }
 if(path==='/__usage-seed'){
  const {docs}=await request.json() as {docs:any[]};
  for(const [i,doc] of docs.entries()){
   const project=doc.Identity.ProjectId,raw=JSON.stringify(doc),digest=await hash(raw);
   const media=await mock('https://fixture.test/seed-numbering',{method:'POST',body:raw});
   if(!media.ok)throw Error('seed Drive');
   if(i!==1)await mock('https://www.googleapis.com/drive/v3/files',{method:'POST',body:JSON.stringify({id:'word-'+doc.Id})});
   await env.DB.batch([
    env.DB.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').bind(project,doc.Id,digest,'cgs-'+doc.Id,i===1?'missing-'+doc.Id:'word-'+doc.Id,doc.Title,doc.Season,1),
    env.DB.prepare('INSERT INTO document_details VALUES(?,?,?,?,?)').bind(project,doc.Id,digest,doc.Episode,doc.Identity.Category)
   ]);
   if(i===2){
    const room=env.SCRIPT_ROOMS.getByName(project+':'+doc.Id);
    const member={sub:'fixture',name:'Technical tester',project,document:doc.Id,sessionHash:await hash('a'.repeat(64))};
    doc.Scenes[0].Blocks[0].Text='Cambio en sala';
    await room.connectorCreate(member,crypto.randomUUID(),scriptElements(doc),'Technical tester','fixture',1);
   }
  }
  return Response.json({ok:true});
 }
 if(path==='/__numbering-seed'){
  const {docs,managed}=await request.json() as {docs:any[];managed?:string};
  const token='mcp_'+'e'.repeat(64),digest=await hash(token),expires=Math.floor(Date.now()/1000)+3600;
  await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(digest,'fixture',expires).run();
  await env.DB.prepare("INSERT INTO mcp_clients VALUES('fixture','Fixture','[]',1)").run();
  await env.DB.prepare('INSERT INTO mcp_grants VALUES(?,?,?,?,?,?,?,?,?,0)').bind(crypto.randomUUID(),'fixture','fixture','https://infinity-script-api-staging.ramonhern11.workers.dev/mcp','scripts:read scripts:write scripts:comment',digest,await hash('fixture-refresh'),expires,expires).run();
  for(const doc of docs){
   const raw=JSON.stringify(doc),project=doc.Identity.ProjectId,digest=await hash(raw);
   const media=await mock('https://fixture.test/seed-numbering',{method:'POST',body:raw});if(!media.ok)throw Error('seed Drive');
   await env.DB.batch([
    env.DB.prepare('INSERT INTO mcp_script_creations VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)').bind(project,crypto.randomUUID(),doc.Id,'fixture','Technical tester',digest,raw,digest,doc.Season,doc.Identity.Category,/^\\d+$/.test(doc.Episode)?String(Number(doc.Episode)):doc.Episode.toLowerCase(),1,0),
    env.DB.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').bind(project,doc.Id,digest,'cgs-'+doc.Id,'word-'+doc.Id,doc.Title,doc.Season,1),
    env.DB.prepare('INSERT INTO document_details VALUES(?,?,?,?,?)').bind(project,doc.Id,digest,doc.Episode,doc.Identity.Category)
   ]);
   if(managed===doc.Id){
    const room=env.SCRIPT_ROOMS.getByName(project+':'+doc.Id),member={sub:'fixture',name:'Technical tester',project,document:doc.Id,sessionHash:await hash('a'.repeat(64)),workflowVersion:1};
    const created=crypto.randomUUID();
    await room.connectorCreate(member,created,scriptElements(doc),'Technical tester','fixture',1,true);
    await room.connectorComment(member,crypto.randomUUID(),created,'Persistent note','note');
    await room.workflowCommand(member,'transition',{requestId:crypto.randomUUID(),expectedWorkflowVersion:1,expectedRevision:1,expectedHash:digest,stage:'final',editors:[]});
   }
  }
  return Response.json({token});
 }
 if(path==='/__fail')return mock('https://fixture.test/fail',{method:'POST'});
 if(path==='/__fixture-admin-mcp'){
  const token='mcp_'+'e'.repeat(64),digest=await hash(token),expires=Math.floor(Date.now()/1000)+3600;
  await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(digest,'fixture',expires).run();
  await env.DB.prepare('INSERT INTO mcp_grants VALUES(?,?,?,?,?,?,?,?,?,0)').bind(crypto.randomUUID(),'local-fixture-client','fixture','https://infinity-script-api-staging.ramonhern11.workers.dev/mcp','scripts:read scripts:write',digest,await hash('fixture-admin-refresh'),expires,expires).run();
  return Response.json({token});
 }
 if(path==='/__workflow-projection-failure'){
  const enabled=(await request.json() as {enabled:boolean}).enabled;
  if(enabled)await env.DB.exec("CREATE TRIGGER fixture_projection_failure BEFORE INSERT ON workflow_events BEGIN SELECT RAISE(ABORT,'fixture_projection_unavailable'); END");else await env.DB.exec('DROP TRIGGER IF EXISTS fixture_projection_failure');
  return Response.json({ok:true});
 }
 if(path==='/__workflow-lease'||path==='/__workflow-release'){
  const b=await request.json() as {projectId:string;documentId:string;version:number;token:string};const room=env.SCRIPT_ROOMS.getByName(b.projectId+':'+b.documentId);const member={sub:'fixture',name:'Fixture',sessionHash:await hash('a'.repeat(64)),project:b.projectId,document:b.documentId,workflowVersion:b.version};
  if(path==='/__workflow-release'){await room.endWorkflowPublish(member,b.token,false);return Response.json({ok:true});}
  return Response.json(await room.beginWorkflowPublish(member,'f'.repeat(64)));
 }
 if(path==='/__workflow-native-tokens'){for(const [sub,token] of [['work-editor','d'.repeat(64)],['work-reader','e'.repeat(64)]])await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(await hash(token!),sub,Math.floor(Date.now()/1000)+3600).run();const token='mcp_'+'f'.repeat(64),digest=await hash(token),expires=Math.floor(Date.now()/1000)+3600;
 await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(digest,'fixture',expires).run();
 await env.DB.prepare('INSERT INTO mcp_grants SELECT ?,client_id,?,resource,scope,?,?,?,expires_at,0 FROM mcp_grants LIMIT 1').bind(crypto.randomUUID(),'fixture',digest,await hash('admin-refresh'),expires).run();
 return Response.json({ok:true});}
 if(path==='/__workflow-revoke'){const b=await request.json() as {projectId:string;sub:string};await env.DB.prepare('DELETE FROM project_permissions WHERE project_id=? AND user_sub=?').bind(b.projectId,b.sub).run();return Response.json({ok:true});}
 if(path==='/__seed-work'){
  const doc=await request.json() as any,raw=JSON.stringify(doc);await mock('https://fixture.test/seed',{method:'POST',body:raw});
  const digest=createHash('sha256').update(raw).digest('hex');
  await env.DB.batch([
   env.DB.prepare('UPDATE api_documents SET hash=? WHERE project_id=? AND document_id=?').bind(digest,doc.Identity.ProjectId,doc.Id),
   env.DB.prepare('INSERT OR REPLACE INTO document_details VALUES(?,?,?,?,?)').bind(doc.Identity.ProjectId,doc.Id,digest,doc.Episode,doc.Identity.Category)
  ]);
  for(const [sub,role,token,scope] of [['work-editor','editor','mcp_'+('b'.repeat(64)),'scripts:read scripts:write scripts:comment'],['work-reader','reader','mcp_'+('c'.repeat(64)),'scripts:read scripts:write scripts:comment'],['work-commenter','commenter','mcp_'+('9'.repeat(64)),'scripts:read scripts:comment']]){
   await env.DB.prepare('INSERT INTO users VALUES(?,?,?,?,1,1)').bind(sub,sub+'@example.test',sub,role).run();
   await env.DB.prepare('INSERT INTO project_permissions VALUES(?,?,?)').bind(doc.Identity.ProjectId,sub,role).run();
   await env.DB.prepare('INSERT OR IGNORE INTO mcp_clients VALUES(?,?,?,1)').bind('local-fixture-client','Work local test','[]').run();
   const digest=await hash(token!);await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(digest,sub,Math.floor(Date.now()/1000)+3600).run();
   await env.DB.prepare('INSERT INTO mcp_grants VALUES(?,?,?,?,?,?,?,?,?,0)').bind(crypto.randomUUID(),'local-fixture-client',sub,'https://infinity-script-api-staging.ramonhern11.workers.dev/mcp',scope,digest,await hash('refresh-'+sub),Math.floor(Date.now()/1000)+3600,Math.floor(Date.now()/1000)+86400).run();
  }
  await env.DB.prepare('INSERT INTO sessions VALUES(?,?,?)').bind(await hash('9'.repeat(64)),'work-commenter',Math.floor(Date.now()/1000)+3600).run();
  return Response.json({ok:true});
 }
 return api.fetch!(request as Request<unknown,IncomingRequestCfProperties>,env,ctx);
}};
