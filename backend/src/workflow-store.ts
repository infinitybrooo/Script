import {DELIVERY_PROFILE} from './production-export';
import {rpcError,hash,type Role} from './security';
import {authorizeWorkflow,capabilities,isStage,type WorkflowState,type WorkflowAction} from './workflow-policy';
import {requestCanonical} from './script-create';
export type WorkflowMember={sub:string;name:string;sessionHash:string;project:string;document:string};
type ChangeRequest={id:string;actor:string;actorName?:string;target:string;reason:string;note?:string;version:number;revision:number;hash:string;status:'pending'|'approved'|'rejected'|'canceled'|'superseded';at:number;decision?:string;decidedBy?:string;decidedAt?:number};
type Event={sequence:number;project:string;document:string;actor:string;kind:string;at:number;state:WorkflowState|null;revision:number;request?:ChangeRequest};
type Lease={token:string;sub:string;version:number;sha256:string;expires:number;stage?:string;revision:number;profile:string|null};
export type WorkflowCommand={requestId:unknown;expectedWorkflowVersion:unknown;expectedRevision:unknown;expectedHash:unknown;stage?:unknown;editors?:unknown;reason?:unknown;note?:unknown;request?:unknown};
const uuid=/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/;
export class WorkflowStore {
 constructor(private ctx:DurableObjectState,private env:Env){
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS workflow_state(slot INTEGER PRIMARY KEY,value TEXT NOT NULL)');
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS workflow_clock(slot INTEGER PRIMARY KEY,revision INTEGER NOT NULL)');
  ctx.storage.sql.exec('INSERT OR IGNORE INTO workflow_clock VALUES(1,0)');
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS workflow_requests(id TEXT PRIMARY KEY,value TEXT NOT NULL)');
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS workflow_commands(id TEXT PRIMARY KEY,actor TEXT NOT NULL,digest TEXT NOT NULL,result TEXT NOT NULL)');
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS workflow_events(sequence INTEGER PRIMARY KEY AUTOINCREMENT,value TEXT NOT NULL,mirrored INTEGER NOT NULL DEFAULT 0)');
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS episode_number_lock(slot INTEGER PRIMARY KEY,value TEXT NOT NULL)');
  ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS workflow_publication(slot INTEGER PRIMARY KEY,value TEXT NOT NULL)');
 }
 state():WorkflowState|null{return this.json<WorkflowState>('workflow_state');}
 stageAt(){const row=this.ctx.storage.sql.exec<{at:number}>("SELECT json_extract(value,'$.at') at FROM workflow_events WHERE json_extract(value,'$.kind') IN ('enroll','transition','approve','created_draft') ORDER BY sequence DESC LIMIT 1").toArray()[0];return row?.at??Date.UTC(1980,0,1);}
 revision(){return this.ctx.storage.sql.exec<{revision:number}>('SELECT revision FROM workflow_clock WHERE slot=1').one().revision;}
 changed(){this.ctx.storage.sql.exec('UPDATE workflow_clock SET revision=revision+1 WHERE slot=1');}
 numberingChanged(m:WorkflowMember,actor:string,name:string){this.changed();if(this.state())this.event({...m,sub:actor,name},'episode_renumbered');}
 initializeNew(m:WorkflowMember){if(!this.state()){this.ctx.storage.sql.exec('INSERT INTO workflow_state VALUES(1,?)',JSON.stringify({stage:'draft',version:1,editors:[]}));this.event(m,'created_draft');}}
 private json<T>(table:string):T|null{const row=this.ctx.storage.sql.exec<{value:string}>(`SELECT value FROM ${table} WHERE slot=1`).toArray()[0];return row?JSON.parse(row.value):null;}
 private lease(){return this.json<Lease>('workflow_publication');}
 assert(role:Role|null,m:WorkflowMember,action:WorkflowAction,expected:unknown){authorizeWorkflow(role,m.sub,this.state(),action,expected);if(action==='edit'||action==='publish')this.ensureNoPublication(action==='publish');}
 view(role:Role|null,m:WorkflowMember){if(!role)throw rpcError(403,'project_not_authorized');return {managed:!!this.state(),workflow:this.state(),revision:this.revision(),capabilities:capabilities(role,m.sub,this.state()),minimumProtocol:this.state()?1:0,effectiveRole:role};}
 list(role:Role|null,m:WorkflowMember){
  if(!role)throw rpcError(403,'project_not_authorized');
  // Pending entries must remain visible even when many newer requests are closed.
  return this.ctx.storage.sql.exec<{value:string}>("SELECT value FROM workflow_requests WHERE ?=1 OR json_extract(value,'$.actor')=? ORDER BY (json_extract(value,'$.status')='pending') DESC,rowid DESC LIMIT 200",role==='administrator'?1:0,m.sub).toArray().map(row=>JSON.parse(row.value) as ChangeRequest);
 }
 audit(role:Role|null){if(role!=='administrator')throw rpcError(403,'administrator_required');return this.ctx.storage.sql.exec<{value:string}>('SELECT value FROM workflow_events ORDER BY sequence DESC LIMIT 200').toArray().map(row=>JSON.parse(row.value) as Event);}
 private event(m:WorkflowMember,kind:string,request?:ChangeRequest,reason?:string){
  const event={project:m.project,document:m.document,actor:m.sub,actorName:m.name,kind,at:Date.now(),state:this.state(),revision:this.revision(),request,reason};
  const sequence=this.ctx.storage.sql.exec<{sequence:number}>('INSERT INTO workflow_events(value) VALUES(?) RETURNING sequence',JSON.stringify(event)).one().sequence;
  this.ctx.storage.sql.exec('UPDATE workflow_events SET value=? WHERE sequence=?',JSON.stringify({...event,sequence}),sequence);
 }
 private saveRequest(m:WorkflowMember,r:ChangeRequest,kind:string){this.ctx.storage.sql.exec('INSERT INTO workflow_requests VALUES(?,?) ON CONFLICT(id) DO UPDATE SET value=excluded.value',r.id,JSON.stringify(r));this.event(m,kind,r);}
 private basis(b:WorkflowCommand,currentHash:string){
  if(b.expectedWorkflowVersion!==(this.state()?.version??0)||b.expectedRevision!==this.revision()||b.expectedHash!==currentHash)throw rpcError(409,'workflow_basis_changed');
 }
 ensureNoPublication(allowLease=false){if(this.ctx.storage.sql.exec('SELECT 1 FROM episode_number_lock WHERE slot=1').toArray().length)throw rpcError(409,'episode_number_busy');if(allowLease)return;const lease=this.lease();if(lease&&lease.expires>Math.floor(Date.now()/1000))throw rpcError(409,'workflow_publication_busy');}
 async command(m:WorkflowMember,role:Role|null,kind:'enroll'|'transition'|'request'|'cancel'|'approve'|'reject',b:WorkflowCommand,currentHash:string){
  if(!role)throw rpcError(403,'project_not_authorized');
  if(typeof b.requestId!=='string'||!uuid.test(b.requestId))throw rpcError(400,'invalid_request_id');
  if(!capabilities(role,m.sub,this.state()).request&&kind==='request')throw rpcError(403,'editor_required');
  if(['enroll','transition','approve','reject'].includes(kind)&&role!=='administrator')throw rpcError(403,'administrator_required');
  const digest=await hash(requestCanonical({kind,b}));let result:unknown;
  this.ctx.storage.transactionSync(()=>{
   const previous=this.ctx.storage.sql.exec<{actor:string;digest:string;result:string}>('SELECT * FROM workflow_commands WHERE id=?',b.requestId as string).toArray()[0];
   if(previous){if(previous.actor!==m.sub||previous.digest!==digest)throw rpcError(409,'operation_id_reused');result=JSON.parse(previous.result);return;}
   this.ensureNoPublication();
   const state=this.state();
   if(kind==='request'){
    this.ensureNoPublication();if(!state)throw rpcError(409,'workflow_not_enrolled');this.basis(b,currentHash);
    if(!isStage(b.stage)||b.stage===state.stage||typeof b.reason!=='string'||!b.reason.trim()||b.reason.length>3000)throw rpcError(400,'invalid_workflow_request');
    if(b.note!==undefined&&(typeof b.note!=='string'||b.note.length>3000))throw rpcError(400,'invalid_workflow_request');
    if(this.ctx.storage.sql.exec("SELECT id FROM workflow_requests WHERE json_extract(value,'$.actor')=? AND json_extract(value,'$.target')=? AND json_extract(value,'$.status')='pending' LIMIT 1",m.sub,b.stage).toArray().length)throw rpcError(409,'workflow_request_pending');
    const pending=this.ctx.storage.sql.exec<{n:number}>('SELECT COUNT(*) n FROM workflow_requests WHERE json_extract(value,\'$.status\')=\'pending\'').one().n;if(pending>=100)throw rpcError(409,'workflow_request_limit');
    const entry:ChangeRequest={id:b.requestId as string,actor:m.sub,actorName:m.name,target:b.stage,reason:b.reason.trim(),version:state.version,revision:this.revision(),hash:currentHash,status:'pending',at:Date.now()};
    if(typeof b.note==='string')entry.note=b.note.trim();
    this.saveRequest(m,entry,'requested');result=entry;
   }else if(kind==='cancel'||kind==='reject'){
    const entry=this.request(b.request);if(kind==='cancel'&&entry.actor!==m.sub)throw rpcError(403,'request_owner_required');
    if(entry.status!=='pending')throw rpcError(409,'workflow_request_closed');
    if(kind==='reject'&&(typeof b.reason!=='string'||!b.reason.trim()||b.reason.length>3000))throw rpcError(400,'decision_reason_required');
    entry.status=kind==='cancel'?'canceled':'rejected';entry.decidedBy=m.sub;entry.decidedAt=Date.now();if(typeof b.reason==='string')entry.decision=b.reason.trim();this.saveRequest(m,entry,entry.status);result=entry;
   }else{
    this.ensureNoPublication();this.basis(b,currentHash);
    if(kind==='enroll'?(state!==null||b.stage!=='draft'):state===null)throw rpcError(409,'invalid_workflow_enrollment');
    let request:ChangeRequest|undefined;
    if(kind==='approve'){
     request=this.request(b.request);if(request.status!=='pending')throw rpcError(409,'workflow_request_closed');
     if(request.version!==state!.version||request.revision!==this.revision()||request.hash!==currentHash)throw rpcError(409,'workflow_request_stale');
     if(b.stage!==request.target)throw rpcError(400,'workflow_target_mismatch');
    }
    if(!isStage(b.stage)||!Array.isArray(b.editors)||b.editors.length>100||b.editors.some(e=>typeof e!=='string'||!e||e.length>200)||new Set(b.editors).size!==b.editors.length)throw rpcError(400,'invalid_workflow_transition');
    const next:WorkflowState={stage:b.stage,version:(state?.version??0)+1,editors:[...b.editors] as string[]};
    this.ctx.storage.sql.exec('INSERT INTO workflow_state VALUES(1,?) ON CONFLICT(slot) DO UPDATE SET value=excluded.value',JSON.stringify(next));
    if(b.reason!=null&&(typeof b.reason!=='string'||b.reason.length>3000))throw rpcError(400,'invalid_workflow_reason');
    this.event(m,kind,undefined,typeof b.reason==='string'?b.reason.trim():undefined);
    // No old permission request is silently applied to a new workflow version.
    for(const entry of this.ctx.storage.sql.exec<{value:string}>('SELECT value FROM workflow_requests').toArray().map(r=>JSON.parse(r.value) as ChangeRequest))if(entry.status==='pending'){
     entry.status=entry.id===request?.id?'approved':'superseded';entry.decidedBy=m.sub;entry.decidedAt=Date.now();this.saveRequest(m,entry,entry.status);
    }
    result=this.view(role,m);
   }
   this.ctx.storage.sql.exec('INSERT INTO workflow_commands VALUES(?,?,?,?)',b.requestId as string,m.sub,digest,JSON.stringify(result));
  });
  // The authoritative transaction is durable even if D1 is temporarily unavailable.
  // A lost response can be retried with the same command ID to drain the outbox.
  await this.flush();return result;
 }
 private request(id:unknown){if(typeof id!=='string'||!uuid.test(id))throw rpcError(400,'invalid_request_id');const row=this.ctx.storage.sql.exec<{value:string}>('SELECT value FROM workflow_requests WHERE id=?',id).toArray()[0];if(!row)throw rpcError(404,'workflow_request_missing');return JSON.parse(row.value) as ChangeRequest;}
 async flush(){
  while(true){const rows=this.ctx.storage.sql.exec<{sequence:number;value:string}>('SELECT sequence,value FROM workflow_events WHERE mirrored=0 ORDER BY sequence LIMIT 250').toArray();if(!rows.length)return;
  for(const row of rows){
   const event=JSON.parse(row.value) as Event,statements=[this.env.DB.prepare('INSERT INTO workflow_events VALUES(?,?,?,?) ON CONFLICT DO NOTHING').bind(event.project,event.document,event.sequence,row.value)];
   if(event.state)statements.push(this.env.DB.prepare('INSERT INTO workflow_documents VALUES(?,?,?,?,?,?,?) ON CONFLICT(project_id,document_id) DO UPDATE SET stage=excluded.stage,workflow_version=excluded.workflow_version,content_revision=excluded.content_revision,editors_json=excluded.editors_json,event_sequence=excluded.event_sequence WHERE excluded.event_sequence>workflow_documents.event_sequence').bind(event.project,event.document,event.state.stage,event.state.version,event.revision,JSON.stringify(event.state.editors),event.sequence));
   if(event.request)statements.push(this.env.DB.prepare('INSERT INTO workflow_requests VALUES(?,?,?,?,?,?,?) ON CONFLICT(project_id,document_id,id) DO UPDATE SET status=excluded.status,payload=excluded.payload,event_sequence=excluded.event_sequence WHERE excluded.event_sequence>workflow_requests.event_sequence').bind(event.project,event.document,event.request.id,event.request.actor,event.request.status,JSON.stringify(event.request),event.sequence));
   try{await this.env.DB.batch(statements);}catch{throw rpcError(503,'workflow_projection_pending');}
   this.ctx.storage.sql.exec('UPDATE workflow_events SET mirrored=1 WHERE sequence=?',row.sequence);
  }}
 }
 async beginPublish(m:WorkflowMember,role:Role|null,expected:unknown,sha256:string){
  let lease:Lease;
  this.ctx.storage.transactionSync(()=>{this.assert(role,m,'publish',expected);this.ensureNoPublication();lease={token:crypto.randomUUID(),sub:m.sub,version:this.state()?.version??0,sha256,expires:Math.floor(Date.now()/1000)+300,stage:this.state()?.stage,revision:this.revision(),profile:this.state()?.stage==='final'?DELIVERY_PROFILE:null};this.ctx.storage.sql.exec('INSERT INTO workflow_publication VALUES(1,?) ON CONFLICT(slot) DO UPDATE SET value=excluded.value',JSON.stringify(lease));if(this.state())this.event(m,'publication_prepared');});
  try{await this.flush();await this.env.DB.prepare('INSERT INTO workflow_publish_permits(project_id,document_id,token,workflow_version,sha256,expires_at,actor_sub,session_hash,content_revision,profile) VALUES(?,?,?,?,?,?,?,?,?,?) ON CONFLICT(project_id,document_id) DO UPDATE SET token=excluded.token,workflow_version=excluded.workflow_version,sha256=excluded.sha256,expires_at=excluded.expires_at,actor_sub=excluded.actor_sub,session_hash=excluded.session_hash,content_revision=excluded.content_revision,profile=excluded.profile WHERE workflow_publish_permits.expires_at<=unixepoch()').bind(m.project,m.document,lease!.token,lease!.version,sha256,lease!.expires,m.sub,m.sessionHash,lease!.revision,lease!.profile).run();
   const stored=await this.env.DB.prepare('SELECT token FROM workflow_publish_permits WHERE project_id=? AND document_id=?').bind(m.project,m.document).first<{token:string}>();if(stored?.token!==lease!.token)throw rpcError(409,'workflow_publication_busy');return lease!;}
  catch(error){this.endLease(lease!.token);throw error;}
 }
 validatePublish(m:WorkflowMember,role:Role|null,token:string,expected:unknown){
  this.assert(role,m,'publish',expected);const lease=this.lease();if(!lease||lease.token!==token||lease.sub!==m.sub||lease.expires<=Math.floor(Date.now()/1000)||lease.version!==(this.state()?.version??0)||lease.revision!==this.revision())throw rpcError(409,'workflow_publication_expired');
 }
 publication(token:string){const lease=this.lease();if(!lease||lease.token!==token)throw rpcError(409,'workflow_publication_expired');return lease;}
 private endLease(token:string){if(this.lease()?.token===token)this.ctx.storage.sql.exec('DELETE FROM workflow_publication WHERE slot=1');}
 async endPublish(m:WorkflowMember,token:string,saved:boolean){
  this.ctx.storage.transactionSync(()=>{if(this.lease()?.token===token){if(saved){if(this.state())this.event(m,'published');}this.endLease(token);}});
  await this.env.DB.prepare('DELETE FROM workflow_publish_permits WHERE project_id=? AND document_id=? AND token=?').bind(m.project,m.document,token).run();await this.flush();
 }
}
