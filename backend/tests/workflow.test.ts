import test from 'node:test';
import {URL as NodeURL} from 'node:url';
import assert from 'node:assert/strict';
import {DatabaseSync,type SQLInputValue} from 'node:sqlite';
import {readFileSync,readdirSync} from 'node:fs';
import {capabilities,authorizeWorkflow,stages} from '../src/workflow-policy';
import {WorkflowStore,type WorkflowCommand} from '../src/workflow-store';
import {ApiError,type Role} from '../src/security';
const roles:Role[]=['administrator','editor','commenter','reader'];
test('additive migration keeps existing published and reserved chapters unclassified',()=>{
 const db=new DatabaseSync(':memory:');try{
  const folder=new NodeURL('../migrations/',import.meta.url),files=readdirSync(folder).filter(n=>n.endsWith('.sql')).sort();
  for(const name of files.filter(n=>n<'0015'))db.exec(readFileSync(new NodeURL(name,folder),'utf8'));
  db.exec("INSERT INTO users VALUES('a','a@example.test','Admin','administrator',1,1); INSERT INTO projects(id,name) VALUES('p','Existing production'); INSERT INTO api_documents VALUES('p','d','old-hash','cgs','word','Existing',4,1); INSERT INTO mcp_script_creations VALUES('p','request','reserved','a','Author','request-hash','{\"Status\":\"Final\"}','draft-hash',4,'Episode','12',1)");
  const before=db.prepare('SELECT * FROM api_documents').get();db.exec(readFileSync(new NodeURL('0015_production_workflow.sql',folder),'utf8'));
  assert.deepEqual(db.prepare('SELECT * FROM api_documents').get(),before);
  assert.equal(db.prepare('SELECT workflow_generation FROM mcp_script_creations').get()!.workflow_generation,0);
  assert.equal(db.prepare('SELECT COUNT(*) n FROM workflow_documents').get()!.n,0);
  assert.equal(db.prepare('SELECT COUNT(*) n FROM workflow_project_rollout').get()!.n,0);
 }finally{db.close();}
});
test('exact production policy matrix, null membership, legacy and permanent identity',()=>{
 for(const stage of stages)for(const role of roles)for(const assigned of [false,true]){
  const c=capabilities(role,'me',{stage,version:1,editors:assigned?['me']:['other']});
  assert.equal(c.edit,role==='administrator'||role==='editor'&&stage!=='final'&&(stage!=='preliminary'||assigned));
  assert.equal(c.comment,role==='administrator'||stage!=='final'&&(stage==='preliminary'||role!=='reader'));
  assert.equal(c.admin,role==='administrator');assert.equal(c.request,role==='administrator'||role==='editor');
 }
 assert.deepEqual(capabilities(null,'me',{stage:'draft',version:1,editors:['me']}),{read:false,edit:false,comment:false,request:false,admin:false});
 assert.equal(capabilities('editor','me',null).edit,true);assert.equal(capabilities('reader','me',null).comment,false);
 assert.throws(()=>authorizeWorkflow('editor','me',{stage:'draft',version:2,editors:[]},'edit',undefined),{code:'workflow_protocol_required'});
 assert.throws(()=>authorizeWorkflow('editor','me',{stage:'draft',version:2,editors:[]},'edit',1),{code:'workflow_changed'});
 assert.doesNotThrow(()=>authorizeWorkflow('administrator','me',{stage:'final',version:2,editors:[]},'publish',2));
});
class Statement{
 args:SQLInputValue[]=[];constructor(private db:DatabaseSync,private sql:string){}bind(...args:SQLInputValue[]){this.args=args;return this;}
 async first(){return this.db.prepare(this.sql).get(...this.args)??null;}async run(){return {meta:{changes:this.db.prepare(this.sql).run(...this.args).changes}};}
}
function fixture(){
 const local=new DatabaseSync(':memory:'),remote=new DatabaseSync(':memory:');
 const folder=new NodeURL('../migrations/',import.meta.url);for(const name of readdirSync(folder).filter(n=>n.endsWith('.sql')).sort())remote.exec(readFileSync(new NodeURL(name,folder),'utf8'));
 let fail=false;
 const env={DB:{prepare:(sql:string)=>new Statement(remote,sql),batch:async(statements:Statement[])=>{if(fail)throw Error('projection unavailable');remote.exec('BEGIN');try{for(const s of statements)await s.run();remote.exec('COMMIT');}catch(e){remote.exec('ROLLBACK');throw e;}}}} as unknown as Env;
 const ctx={storage:{sql:{exec(sql:string,...args:SQLInputValue[]){const statement=local.prepare(sql);const rows=statement.all(...args);return {toArray:()=>rows,one:()=>{if(rows.length!==1)throw Error('Expected one row');return rows[0]},[Symbol.iterator]:()=>rows[Symbol.iterator]()};}},transactionSync<T>(callback:()=>T){local.exec('BEGIN');try{const result=callback();local.exec('COMMIT');return result;}catch(e){local.exec('ROLLBACK');throw e;}}}} as unknown as DurableObjectState;
 const store=new WorkflowStore(ctx,env),member={sub:'editor',name:'Editor',sessionHash:'hash',project:'p',document:'d'};
 const admin={...member,sub:'admin'},basis=()=>({requestId:crypto.randomUUID(),expectedWorkflowVersion:store.state()?.version??0,expectedRevision:store.revision(),expectedHash:'base'}),command=(kind:Parameters<WorkflowStore['command']>[2],body:Partial<WorkflowCommand>={})=>store.command(admin,'administrator',kind,{...basis(),stage:'draft',editors:[],...body},'base');
 return {store,local,remote,ctx,env,member,admin,basis,command,fail:(v:boolean)=>fail=v,close:()=>{local.close();remote.close();}};
}
test('existing scripts are unmanaged; enrollment is explicit, draft only and admin only',async()=>{
 const f=fixture();try{
  assert.equal(f.store.state(),null);assert.equal(f.remote.prepare('SELECT COUNT(*) n FROM workflow_documents').get()!.n,0);
  await assert.rejects(f.store.command(f.member,'editor','enroll',{...f.basis(),stage:'draft',editors:[]},'base'),{code:'administrator_required'});
  await assert.rejects(f.command('enroll',{stage:'final'}),{code:'invalid_workflow_enrollment'});
  await f.command('enroll');assert.deepEqual(f.store.state(),{stage:'draft',version:1,editors:[]});
  assert.equal(f.remote.prepare('SELECT workflow_version FROM workflow_documents').get()!.workflow_version,1);
 }finally{f.close();}
});
test('durable command idempotency and recovery of failed D1 projection after a reconstructed store',async()=>{
 const f=fixture();try{
  const b={...f.basis(),stage:'draft',editors:[]};f.fail(true);
  await assert.rejects(f.store.command(f.admin,'administrator','enroll',b,'base'),{code:'workflow_projection_pending'});
  assert.equal(f.store.state()!.version,1);assert.equal(f.remote.prepare('SELECT COUNT(*) n FROM workflow_documents').get()!.n,0);
  f.fail(false);const recovered=new WorkflowStore(f.ctx,f.env);
  await recovered.command(f.admin,'administrator','enroll',b,'base');await recovered.command(f.admin,'administrator','enroll',b,'base');
  await recovered.command(f.admin,'administrator','enroll',{editors:[],stage:'draft',expectedHash:b.expectedHash,expectedRevision:b.expectedRevision,requestId:b.requestId,expectedWorkflowVersion:b.expectedWorkflowVersion},'base');
  assert.equal(recovered.state()!.version,1);assert.equal(f.remote.prepare('SELECT COUNT(*) n FROM workflow_events').get()!.n,1);
  await assert.rejects(recovered.command(f.admin,'administrator','enroll',{...b,stage:'final'},'base'),{code:'operation_id_reused'});
 }finally{f.close();}
});
test('requests can be made from Final; stale approvals never apply; decisions retain private reasons',async()=>{
 const f=fixture();try{
  await f.command('enroll');await f.command('transition',{stage:'final'});
  const b={...f.basis(),stage:'review',reason:'Revisar continuidad'};
  await f.store.command(f.member,'editor','request',b,'base');
  assert.equal(f.store.list('reader',{...f.member,sub:'stranger'}).length,0);
  assert.throws(()=>f.store.audit('editor'),{code:'administrator_required'});
  await assert.rejects(f.store.command(f.member,'editor','approve',{...f.basis(),request:b.requestId,stage:'review',editors:[]},'base'),{code:'administrator_required'});
  f.store.changed();await assert.rejects(f.command('approve',{request:b.requestId,stage:'review'}),{code:'workflow_request_stale'});
  await f.command('reject',{request:b.requestId,reason:'Revisar versión actual'});
  const entry=f.store.list('editor',f.member)[0]!;assert.equal(entry.status,'rejected');assert.equal(entry.decision,'Revisar versión actual');
 }finally{f.close();}
});
test('approval changes version once and supersedes other pending requests, with permanent audit',async()=>{
 const f=fixture();try{
  await f.command('enroll');const r={...f.basis(),stage:'review',reason:'Lista para revisar'};
  await f.store.command(f.member,'editor','request',r,'base');
  await f.store.command({...f.member,sub:'other'},'editor','request',{...f.basis(),stage:'preliminary',reason:'Otro destino'},'base');
  const decision={...f.basis(),request:r.requestId,stage:'review',editors:[]};
  await f.store.command(f.admin,'administrator','approve',decision,'base');await f.store.command(f.admin,'administrator','approve',decision,'base');
  assert.equal(f.store.state()!.version,2);assert.deepEqual(f.store.list('administrator',f.admin).map(r=>r.status).sort(),['approved','superseded']);
 }finally{f.close();}
});
test('publication holds transition/edit fence, expires safely, and D1 rejects an obsolete uploader',async()=>{
 const f=fixture();try{
  await f.command('enroll');const member={...f.member};const permit=await f.store.beginPublish(member,'editor',1,'a'.repeat(64));
  await assert.rejects(f.command('transition',{stage:'final'}),{code:'workflow_publication_busy'});
  assert.throws(()=>f.store.assert('editor',member,'edit',1),{code:'workflow_publication_busy'});
  f.store.validatePublish(member,'editor',permit.token,1);
  f.local.exec("UPDATE workflow_publication SET value=json_set(value,'$.expires',0)");
  assert.throws(()=>f.store.validatePublish(member,'editor',permit.token,1),{code:'workflow_publication_expired'});
  await f.command('transition',{stage:'final'});
  // Same hash cannot pass after the version changes, even if the old lease still exists in D1.
  assert.throws(()=>f.remote.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').run('p','d','a'.repeat(64),'cgs','word','Title',1,1),/workflow_publish_fence/);
  await f.store.endPublish(member,permit.token,false);
 }finally{f.close();}
});

test('D1 commit fence rechecks active session, project permission and lease expiry inside the publication transaction',async()=>{
 const f=fixture();try{
  f.remote.exec("INSERT INTO users VALUES('admin','admin@example.test','Admin','administrator',1,1); INSERT INTO users VALUES('editor','editor@example.test','Editor','editor',1,1); INSERT INTO projects(id,name) VALUES('p','Fixture'); INSERT INTO project_permissions VALUES('p','editor','editor'); INSERT INTO sessions VALUES('hash','editor',unixepoch()+3600)");
  await f.command('enroll');const permit=await f.store.beginPublish(f.member,'editor',1,'a'.repeat(64));
  f.remote.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').run('p','d','a'.repeat(64),'cgs','word','Title',1,1);
  f.remote.exec("UPDATE users SET active=0 WHERE sub='editor'");
  assert.throws(()=>f.remote.exec("UPDATE api_documents SET title='revoked upload'"),/workflow_publish_fence/);
  f.remote.exec("UPDATE users SET active=1 WHERE sub='editor'; UPDATE sessions SET expires_at=0");
  assert.throws(()=>f.remote.exec("UPDATE api_documents SET title='expired session'"),/workflow_publish_fence/);
  f.remote.exec("UPDATE sessions SET expires_at=unixepoch()+3600; DELETE FROM project_permissions");
  assert.throws(()=>f.remote.exec("UPDATE api_documents SET title='no project access'"),/workflow_publish_fence/);
  f.remote.exec("INSERT INTO project_permissions VALUES('p','editor','editor'); UPDATE workflow_publish_permits SET expires_at=0");
  assert.throws(()=>f.remote.exec("UPDATE api_documents SET title='expired uploader'"),/workflow_publish_fence/);
  assert.equal(f.remote.prepare('SELECT title FROM api_documents').get()!.title,'Title');
  await f.store.endPublish(f.member,permit.token,false);
 }finally{f.close();}
});

test('request owner can cancel; equivalent pending requests and reused command IDs do not duplicate history',async()=>{
 const f=fixture();try{
  await f.command('enroll');const request={...f.basis(),stage:'review',reason:'Review'};
  await f.store.command(f.member,'editor','request',request,'base');
  await assert.rejects(f.store.command(f.member,'editor','request',{...request,requestId:crypto.randomUUID()},'base'),{code:'workflow_request_pending'});
  await assert.rejects(f.store.command({...f.member,sub:'other'},'editor','cancel',{...f.basis(),request:request.requestId},'base'),{code:'request_owner_required'});
  const cancel={...f.basis(),request:request.requestId};await f.store.command(f.member,'editor','cancel',cancel,'base');await f.store.command(f.member,'editor','cancel',cancel,'base');
  assert.equal(f.store.list('editor',f.member)[0]!.status,'canceled');assert.equal(f.store.audit('administrator').length,3);
 }finally{f.close();}
});

test('Final publication cannot commit a forged Word without the server profile receipt',async()=>{
 const f=fixture();try{
  f.remote.exec("INSERT INTO users VALUES('admin','a@example.test','Admin','administrator',1,1);INSERT INTO sessions VALUES('hash','admin',9999999999);INSERT INTO users VALUES('backup-admin','b@example.test','Backup admin','administrator',1,1);INSERT INTO projects(id,name) VALUES('p','Production fixture')");
  await f.command('enroll');await f.command('transition',{stage:'final'});f.store.changed();
  const permit=await f.store.beginPublish(f.admin,'administrator',2,'cgs-hash');
  assert.equal(permit.profile,'production-clean-v1');assert.equal(permit.revision,1);
  assert.equal(f.remote.prepare('SELECT content_revision FROM workflow_documents').get()!.content_revision,1);
  assert.throws(()=>f.remote.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').run('p','d','cgs-hash','cgs','forged-word','Forged',1,1),/workflow_publish_fence/);
  const row=['p','d','key',2,1,'cgs-hash','fingerprint','production-clean-v1','infinity-export-1','cgs','word','pdf','md','wh','ph','mh','admin',1,permit.token];
  const insert=f.remote.prepare('INSERT INTO production_deliveries VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)');
  const stale=[...row];stale[4]=0;assert.throws(()=>insert.run(...stale),/workflow_publish_fence/);
  f.remote.exec("UPDATE users SET active=0 WHERE sub='admin'");assert.throws(()=>insert.run(...row),/workflow_publish_fence/);f.remote.exec("UPDATE users SET active=1 WHERE sub='admin'");
  f.remote.exec('UPDATE workflow_publish_permits SET expires_at=0');assert.throws(()=>insert.run(...row),/workflow_publish_fence/);f.remote.prepare('UPDATE workflow_publish_permits SET expires_at=?').run(permit.expires);
  insert.run(...row);f.remote.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').run('p','d','cgs-hash','cgs','word','Approved',1,1);
  assert.throws(()=>f.remote.prepare("UPDATE api_documents SET word_id='another-word' WHERE document_id='d'").run(),/workflow_publish_fence/);
  await f.store.endPublish(f.admin,permit.token,true);assert.equal(f.store.revision(),1,'publishing bytes must not fabricate a content revision');
 }finally{f.close();}
});
