
import {fingerprintElements,matchesSharedDocument} from './drive-checkpoint';
import {scriptElements} from './mcp-documents';
import {hash,rpcError} from './security';
import {validateElements,type Elements} from './script-model';
import type {NumberBasis} from './episode-number-model';
import type {WorkflowMember,WorkflowStore} from './workflow-store';
type Locked={operation:string; basis:NumberBasis};

function projection(current:Elements,raw:string):Elements {
 const doc=JSON.parse(raw), values=scriptElements(doc);
 if(!validateElements(values))throw rpcError(400,'invalid_episode_document');
 if(!Object.keys(current).length)return Object.fromEntries(Object.entries(values).map(([key,value])=>[key,{value,revision:1}]));
 const next={...current};
 const metadata=JSON.parse(current.metadata!.value);
 if(metadata.Episode!==doc.Episode)next.metadata={value:JSON.stringify({...metadata,Episode:doc.Episode}),revision:current.metadata!.revision+1};
 for(const scene of doc.Scenes){
  const key='scene:'+scene.Id,currentValue=current[key]!,before=JSON.parse(currentValue.value),after=JSON.parse(values[key]!);
  for(const field of ['Heading','SourceHeading','DisplayNumber']){
   if(Object.hasOwn(after,field))before[field]=after[field];else delete before[field];
  }
  const value=JSON.stringify(before);
  if(value!==currentValue.value)next[key]={value,revision:currentValue.revision+1};
 }
 return next;
}

export class EpisodeRoom {
 constructor(private ctx:DurableObjectState,private env:Env,private workflow:WorkflowStore) {
  this.sql.exec('CREATE TABLE IF NOT EXISTS episode_number_identity(slot INTEGER PRIMARY KEY,season INTEGER NOT NULL,episode TEXT NOT NULL)');
 }
 private get sql(){return this.ctx.storage.sql;}
 private lock():Locked|null{
  const row=this.sql.exec<{value:string}>('SELECT value FROM episode_number_lock WHERE slot=1').toArray()[0];
  return row?JSON.parse(row.value):null;
 }
 assertIdentity(raw:string|undefined){
  const row=this.sql.exec<{season:number;episode:string}>('SELECT season,episode FROM episode_number_identity WHERE slot=1').toArray()[0];
  if(!row)return;
  let m;try{m=JSON.parse(raw??'');}catch{throw rpcError(400,'invalid_episode_document');}
  if(m.Season!==row.season||m.Episode!==row.episode)throw rpcError(409,'episode_number_identity_locked');
 }
 async requireReadable(m:WorkflowMember){
  const lock=this.lock();
  if(lock&&await this.env.DB.prepare("SELECT 1 FROM episode_number_operations WHERE project_id=? AND id=? AND state='committed'").bind(m.project,lock.operation).first())
   throw rpcError(409,'episode_number_checkpoint_pending');
 }
 private matches(raw:string, current:Elements, m:WorkflowMember) {
  if(!Object.keys(current).length)return true;
  return matchesSharedDocument(raw,current,m.project,m.document);
 }
 async probe(m:WorkflowMember,current:Elements,raw:string) {
  const shared=!!Object.keys(current).length;
  if(!this.matches(raw,current,m))throw rpcError(409,'episode_unpublished_changes');
  const version=this.workflow.state()?.version??0, revision=this.workflow.revision();
  const fingerprint=await fingerprintElements(shared?current:projection({},raw));
  const imported=this.sql.exec<{value:string}>('SELECT value FROM import_metadata WHERE slot=1').toArray()[0];
  if(imported&&JSON.parse(imported.value).SourceSha256!==JSON.parse(raw).SourceSha256)
   throw rpcError(409,'episode_unpublished_changes');
  return {version,revision,fingerprint,stage:this.workflow.state()?.stage??null,shared};
 }
 async prepare(m:WorkflowMember,operation:string,basis:NumberBasis,oldRaw:string,newRaw:string,read:()=>Elements) {
  const active=await this.env.DB.prepare("SELECT 1 FROM episode_number_operations WHERE project_id=? AND id=? AND state='staging'").bind(m.project,operation).first();
  if(!active||await hash(oldRaw)!==basis.hash)throw rpcError(409,'episode_number_basis_changed');
  const current=read(), check=await this.probe(m,current,oldRaw);
  if(check.fingerprint!==basis.fingerprint||check.stage!==basis.stage||check.revision!==basis.revision||check.version!==basis.version||check.shared!==basis.shared)
   throw rpcError(409,'episode_number_basis_changed');
  this.ctx.storage.transactionSync(()=>{
   const prior=this.lock();
   if(prior?.operation===operation)return;
   this.workflow.ensureNoPublication();
   if(this.workflow.revision()!==basis.revision||this.workflow.state()?.version!==(basis.version||undefined)
      ||!!Object.keys(read()).length!==basis.shared)
    throw rpcError(409,'episode_number_basis_changed');
   this.sql.exec('INSERT INTO episode_number_lock VALUES(1,?)',JSON.stringify({operation,basis}));
  });
  return fingerprintElements(projection(current,newRaw));
 }
 async complete(m:WorkflowMember,operation:string,raw:string,read:()=>Elements){
  const id='episode-number:'+operation;
  const row=await this.env.DB.prepare("SELECT i.staged,o.actor,o.actor_name,o.created FROM episode_number_items i JOIN episode_number_operations o ON o.project_id=i.project_id AND o.id=i.operation WHERE i.project_id=? AND i.operation=? AND i.document=? AND o.state='committed'").bind(m.project,operation,m.document).first<{staged:string;actor:string;actor_name:string;created:number}>();
  if(!row)throw rpcError(409,'episode_number_not_committed');
  const stage=JSON.parse(row.staged);
  if(await hash(raw)!==stage.hash)throw rpcError(409,'episode_number_basis_changed');
  const lock=this.lock();
  if(!this.sql.exec('SELECT 1 FROM receipts WHERE id=?',id).toArray().length){
   if(lock?.operation!==operation)throw rpcError(409,'episode_number_lock_missing');
   const current=read(),next=projection(current,raw);
   if(await fingerprintElements(next)!==stage.fingerprint)throw rpcError(409,'episode_number_basis_changed');
   this.ctx.storage.transactionSync(()=>{
    if(this.sql.exec('SELECT 1 FROM receipts WHERE id=?',id).toArray().length)return;
    if(this.lock()?.operation!==operation)throw rpcError(409,'episode_number_lock_missing');
    const basis=lock.basis;
    for(const [key,value] of Object.entries(next))if(current[key]?.value!==value.value)
     this.sql.exec('INSERT INTO elements VALUES(?,?,?) ON CONFLICT(key) DO UPDATE SET value=excluded.value,revision=excluded.revision',key,value.value,value.revision);
    this.sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',stage.historyId,row.created,row.actor_name,row.actor,'change',null,
     JSON.stringify([{key:'metadata',before:basis.from,after:basis.to,source:'Renumeración de temporada',requestId:operation}]));
    this.sql.exec('INSERT INTO episode_number_identity VALUES(1,?,?) ON CONFLICT(slot) DO UPDATE SET season=excluded.season,episode=excluded.episode',basis.season,basis.to);
    this.workflow.numberingChanged(m,row.actor,row.actor_name);
    this.sql.exec('INSERT INTO drive_checkpoint VALUES(1,?,?,?) ON CONFLICT(slot) DO UPDATE SET hash=excluded.hash,fingerprint=excluded.fingerprint,at=excluded.at',stage.hash,stage.fingerprint,Math.floor(row.created/1000));
    this.sql.exec('INSERT INTO receipts VALUES(?,?)',id,stage.hash);
    this.sql.exec('DELETE FROM episode_number_lock');
   });
  }
  await this.workflow.flush();
 }
 async cancel(m:WorkflowMember,operation:string){
  if(!await this.env.DB.prepare("SELECT 1 FROM episode_number_operations WHERE project_id=? AND id=? AND state='canceling'").bind(m.project,operation).first())
   throw rpcError(409,'episode_number_not_canceling');
  if(this.lock()?.operation===operation)this.sql.exec('DELETE FROM episode_number_lock');
 }
}
