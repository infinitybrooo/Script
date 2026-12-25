import {createHash} from 'node:crypto';
import {ApiError} from './security';
import {activeElements} from './drive-checkpoint';
import {applyScript,type Script} from './mcp-documents';
import {checkPatchSize,patchLimits,planValues,sceneNumbers,validatePatchBlocks,sequenceProblems,type PatchPlan} from './script-patch';
import type {Elements} from './script-model';

export function setupPatchStorage(sql:SqlStorage){
 sql.exec(`CREATE TABLE IF NOT EXISTS patch_plans(
  id TEXT PRIMARY KEY, actor TEXT NOT NULL, expires INTEGER NOT NULL, hash TEXT NOT NULL,
  fingerprint TEXT NOT NULL, basis TEXT NOT NULL, workflow_version INTEGER, request TEXT UNIQUE,
  result_fingerprint TEXT, saved_hash TEXT, save_error TEXT)`);
 sql.exec('CREATE TABLE IF NOT EXISTS patch_summary_review(id TEXT PRIMARY KEY,digest TEXT NOT NULL)');
 sql.exec('CREATE TABLE IF NOT EXISTS patch_scene_index(id TEXT PRIMARY KEY,scenes TEXT NOT NULL)');
 sql.exec('CREATE TABLE IF NOT EXISTS patch_review_receipts(id TEXT PRIMARY KEY, receipt TEXT NOT NULL)');
 sql.exec('CREATE TABLE IF NOT EXISTS patch_review(id TEXT PRIMARY KEY, fragment_next INTEGER NOT NULL DEFAULT 0, record_next INTEGER NOT NULL DEFAULT 0)');
 sql.exec('CREATE TABLE IF NOT EXISTS patch_record_pages(id TEXT NOT NULL, page INTEGER NOT NULL, section TEXT NOT NULL, first_item INTEGER NOT NULL, start INTEGER NOT NULL, end INTEGER NOT NULL, PRIMARY KEY(id,page))');
 sql.exec('CREATE INDEX IF NOT EXISTS patch_expiration ON patch_plans(expires) WHERE request IS NULL');
 sql.exec('CREATE INDEX IF NOT EXISTS patch_result ON patch_plans(result_fingerprint) WHERE saved_hash IS NULL');
 sql.exec('CREATE TABLE IF NOT EXISTS patch_chunks(id TEXT NOT NULL, offset INTEGER NOT NULL, body TEXT NOT NULL, PRIMARY KEY(id,offset))');
 sql.exec('CREATE TABLE IF NOT EXISTS connector_change_chunks(id TEXT NOT NULL, offset INTEGER NOT NULL, body TEXT NOT NULL, PRIMARY KEY(id,offset))');
 sql.exec('CREATE TABLE IF NOT EXISTS patch_attempts(id TEXT PRIMARY KEY, actor TEXT NOT NULL, plan TEXT NOT NULL, status TEXT NOT NULL)');
}
export type StoredPlan={id:string;actor:string;expires:number;hash:string;fingerprint:string;basis:string;
 workflow_version:number|null;request:string|null;result_fingerprint:string|null;saved_hash:string|null;save_error:string|null};
export function planRow(sql:SqlStorage,id:string){
 return sql.exec<StoredPlan>('SELECT * FROM patch_plans WHERE id=?',id).toArray()[0];
}
export function savePlan(sql:SqlStorage,actor:string,id:string,plan:PatchPlan,records=false,summary=false,layout?:string){
 const now=Date.now(),expires=now+patchLimits.previewMinutes*60000;
 const data=JSON.stringify({entries:plan.entries,operations:plan.operations,warnings:plan.warnings,provenance:plan.provenance,generatedIds:plan.generatedIds});
 if(new TextEncoder().encode(data).length>12*1024*1024)throw new ApiError(413,'preview_too_large');
 for(const table of ['patch_summary_review','patch_scene_index','patch_review','patch_record_pages','patch_review_receipts'])
  sql.exec('DELETE FROM '+table+' WHERE id IN (SELECT id FROM patch_plans WHERE request IS NULL AND expires<=?)',now);
 sql.exec('DELETE FROM patch_chunks WHERE id IN (SELECT id FROM patch_plans WHERE request IS NULL AND expires<=?)',now);
 sql.exec('DELETE FROM patch_plans WHERE request IS NULL AND expires<=?',now);
 const total=sql.exec<{count:number}>('SELECT COUNT(*) count FROM patch_plans WHERE request IS NULL AND actor=?',actor).one().count;
 if(total>=patchLimits.previewsPerAccount)throw new ApiError(429,'too_many_active_previews');
 sql.exec('INSERT INTO patch_plans(id,actor,expires,hash,fingerprint,basis,workflow_version) VALUES(?,?,?,?,?,?,?)',id,actor,expires,plan.hash,plan.fingerprint,plan.basis,plan.workflowVersion);
 writeChunks(sql,'patch_chunks',id,data);
 if(layout)sql.exec('INSERT INTO patch_scene_index VALUES(?,?)',id,JSON.stringify(JSON.parse(layout).map((s:any)=>s.Id)));
 return {previewId:id,expiresAt:new Date(expires).toISOString(),hash:plan.hash,fingerprint:plan.fingerprint,workflowVersion:plan.workflowVersion,
  ...(summary?summaryPage(sql,id):{summary:counts(plan),...reviewPage(sql,id,0,records)})};
}
function counts(plan:ReturnType<typeof planData>){
 return {changedElements:plan.entries.filter(e=>e.before!==e.after).length,
    added:plan.entries.filter(e=>e.before===null&&e.after!==null).length,
    removed:plan.entries.filter(e=>e.before!==null&&e.after===null).length,
    positionChanges:plan.entries.filter(e=>e.beforePosition&&e.afterPosition&&e.beforePosition.join()!==e.afterPosition.join()).length,generatedIds:plan.generatedIds,warningCount:plan.warnings.length};
}
function planBody(sql:SqlStorage,id:string){
 return sql.exec<{body:string}>('SELECT body FROM patch_chunks WHERE id=? ORDER BY offset',id).toArray().map(x=>x.body).join('');
}
const digest=(body:string)=>createHash('sha256').update(body).digest('hex');
export function summaryReviewed(sql:SqlStorage,id:string){
 const row=sql.exec<{digest:string}>('SELECT digest FROM patch_summary_review WHERE id=?',id).toArray()[0];
 return !!row&&row.digest===digest(planBody(sql,id));
}
export function summaryPage(sql:SqlStorage,id:string){
 const body=planBody(sql,id),plan:ReturnType<typeof planData>=JSON.parse(body);
 const layout=plan.entries.find(e=>e.key==='layout');
 const original=sql.exec<{scenes:string}>('SELECT scenes FROM patch_scene_index WHERE id=?',id).toArray()[0];
 const sceneIds=(value:string|null|undefined):string[]=>value?JSON.parse(value).map((s:any)=>s.Id):JSON.parse(original?.scenes??'[]');
 const old=sceneIds(layout?.before),next=sceneIds(layout?.after),affected=new Map<string,number>();
 for(const e of plan.entries){
  const scenes=new Set([e.beforePosition&&old[e.beforePosition[0]],e.afterPosition&&next[e.afterPosition[0]]]);
  if(e.key.startsWith('scene:'))scenes.add(e.key.slice(6));
  for(const scene of scenes)if(scene)affected.set(scene,(affected.get(scene)??0)+1);
 }
 const warningsGrouped=JSON.stringify(plan.warnings).length>patchLimits.pageCharacters;
 const groups=new Map<string,number>();
 if(warningsGrouped)for(const warning of plan.warnings){
  let code='editorial_warning';
  try{const issue=JSON.parse(warning);code=issue.code??issue.kind??code;}catch{
   if(warning.startsWith('Bloques retirados'))code='blocks_removed';
   else if(warning.startsWith('Escena retirada'))code='scene_removed';
   else if(warning.includes('puede dejar de aparecer'))code='hidden_in_word';
   else if(warning.includes('líneas de origen'))code='source_lines';
  }
  groups.set(code,(groups.get(code)??0)+1);
 }
 sql.exec('INSERT OR IGNORE INTO patch_review_receipts VALUES(?,?)',id,crypto.randomUUID());
 sql.exec('INSERT OR IGNORE INTO patch_summary_review VALUES(?,?)',id,digest(body));
 const {receipt}=sql.exec<{receipt:string}>('SELECT receipt FROM patch_review_receipts WHERE id=?',id).one();
 return {reviewReceipt:receipt,summary:counts(plan),warningsGrouped,
  warnings:warningsGrouped?[...groups].map(([code,count])=>({code,count})):plan.warnings,
  affectedScenes:[...affected].slice(0,100).map(([sceneId,count])=>({sceneId,count})),affectedScenesTotal:affected.size,
  audit:{previewId:id,format:'entries'}};
}
type ChunkTable='patch_chunks'|'connector_change_chunks';
function writeChunks(sql:SqlStorage,table:ChunkTable,id:string,data:string){
 for(let start=0;start<data.length;){
  let end=Math.min(start+patchLimits.pageCharacters,data.length);
  if(end<data.length&&/[\uDC00-\uDFFF]/.test(data[end]!))end--;
  sql.exec('INSERT INTO '+table+' VALUES(?,?,?)',id,start,data.slice(start,end));
  start=end;
 }
}
export function saveConnectorChange(sql:SqlStorage,id:string,data:unknown){
 writeChunks(sql,'connector_change_chunks',id,JSON.stringify(data));
}
export function connectorChangePage(sql:SqlStorage,id:string,offset:number){
 if(!sql.exec('SELECT 1 FROM connector_change_chunks WHERE id=? LIMIT 1',id).toArray().length)return null;
 return planPage(sql,id,offset,'connector_change_chunks');
}
export function planPage(sql:SqlStorage,id:string,offset:number,table:ChunkTable='patch_chunks'){
 if(!Number.isSafeInteger(offset)||offset<0)throw new ApiError(400,'invalid_pagination');
 const rows=sql.exec<{offset:number;body:string}>('SELECT offset,body FROM '+table+' WHERE id=? AND offset>=? ORDER BY offset LIMIT 2',id,offset).toArray();
 if(rows[0]?.offset!==offset)throw new ApiError(400,'invalid_pagination');
 return {offset,jsonFragment:rows[0].body,nextOffset:rows[1]?.offset??null};
}
export function planData(sql:SqlStorage,id:string):Pick<PatchPlan,'entries'|'operations'|'warnings'|'generatedIds'|'provenance'>{
 return JSON.parse(planBody(sql,id));
}
// The cast a chapter had at a moment when its room did not hold one yet: the first later cast edit recorded it.
export function castBefore(sql:SqlStorage,at:number):string|null{
 const edits=sql.exec<{id:string}>('SELECT p.id FROM patch_plans p JOIN history h ON h.id=p.request WHERE h.at>=? ORDER BY h.rowid',at).toArray();
 for(const {id} of edits){
  const body=planBody(sql,id);
  if(!body.includes('"key":"characters"'))continue;
  const change=(JSON.parse(body) as ReturnType<typeof planData>).entries.find(e=>e.key==='characters');
  if(change)return change.before;
 }
 return null;
}
// The index is built once, on demand, from the immutable legacy payload. Empty
// sections also have a page so clients can reconstruct the exact object.
function indexRecordPages(sql:SqlStorage,id:string){
 let page=0,offset=1; // Opening brace of the stored JSON object.
 for(const [section,items] of Object.entries(planData(sql,id))){
  offset+=JSON.stringify(section).length+2; // Property name, colon and opening bracket.
  let start=offset,first=0;
  const flush=(end:number)=>{
   sql.exec('INSERT INTO patch_record_pages VALUES(?,?,?,?,?,?)',id,page++,section,first,start,end);
  };
  for(let i=0;i<items.length;i++){
   const size=JSON.stringify(items[i]).length;
   if(i>first&&offset-start+size>patchLimits.pageCharacters){
    flush(offset-1);first=i;start=offset;
   }
   offset+=size+1; // Comma between items (or closing bracket on the last item).
  }
  flush(items.length?offset-1:offset);
  offset+=items.length?1:2; // Separator before the next property.
 }

}
export function reviewPage(sql:SqlStorage,id:string,page:number,records:boolean){
 sql.exec('INSERT OR IGNORE INTO patch_review(id) VALUES(?)',id);
 if(!records){
  const result=planPage(sql,id,page);
  sql.exec('UPDATE patch_review SET fragment_next=? WHERE id=? AND fragment_next=?',result.nextOffset??-1,id,page);
  return result;
 }
 if(page===0)sql.exec('INSERT OR IGNORE INTO patch_review_receipts VALUES(?,?)',id,crypto.randomUUID());
 if(!sql.exec('SELECT 1 FROM patch_record_pages WHERE id=? LIMIT 1',id).toArray().length)indexRecordPages(sql,id);
 const row=sql.exec<{section:string;first_item:number;start:number;end:number}>('SELECT section,first_item,start,end FROM patch_record_pages WHERE id=? AND page=?',id,page).toArray()[0];
 if(!row)throw new ApiError(400,'invalid_pagination');
 const chunks=sql.exec<{offset:number;body:string}>(`SELECT offset,body FROM patch_chunks WHERE id=?
  AND offset >= (SELECT MAX(offset) FROM patch_chunks WHERE id=? AND offset<=?)
  AND offset<? ORDER BY offset`,id,id,row.start,row.end).toArray();
 const items=JSON.parse('['+chunks.map(chunk=>chunk.body.slice(Math.max(0,row.start-chunk.offset),row.end-chunk.offset)).join('')+']');
 const more=sql.exec('SELECT 1 FROM patch_record_pages WHERE id=? AND page=?',id,page+1).toArray().length>0;
 sql.exec('UPDATE patch_review SET record_next=? WHERE id=? AND record_next=?',more?page+1:-1,id,page);
 const reviewReceipt=more?undefined:sql.exec<{receipt:string}>(`SELECT receipt FROM patch_review_receipts
  JOIN patch_review USING(id) WHERE id=? AND record_next=-1`,id).toArray()[0]?.receipt;
 return {reviewReceipt,section:row.section,firstIndex:row.first_item,items,nextCursor:more?id+':'+(page+1):null};
}
export function revisionBasis(values:Elements){
 const active=activeElements(values);
 return JSON.stringify(Object.keys(active).sort().map(key=>[key,active[key]!.revision]));
}
export function nextValues(current:Elements,entries:PatchPlan['entries']):Elements{
 const next={...current};
 for(const e of entries){
  if(e.after===e.before)continue;
  // A retired node remains in storage for legacy clients and stale-base rejection.
  // Its absence from the active layout, not SQL deletion, removes it from the guion.
  if(e.after===null){if(next[e.key])next[e.key]={...next[e.key]!,revision:e.afterRevision};}
  else next[e.key]={value:e.after,revision:e.afterRevision};
 }
 return next;
}

export function restorationPlan(sql:SqlStorage,request:string,source:Script,current:Elements,shared:readonly import('./script-characters').ProjectSpeaker[]=[]){
 const row=sql.exec<StoredPlan>('SELECT * FROM patch_plans WHERE request=?',request).toArray()[0];
 if(!row)throw new ApiError(404,'recoverable_change_missing');
 const original=planData(sql,row.id),active=activeElements(current);
 const restored=Object.fromEntries(Object.entries(active).map(([k,v])=>[k,v.value]));
 for(const entry of original.entries){
  if(entry.before===entry.after)continue;
  const record=current[entry.key];
  if(!record||record.revision!==entry.afterRevision||
    (active[entry.key]?.value??null)!==entry.after)
   throw new ApiError(409,'restore_conflict_later_change');
  if(entry.before===null)delete restored[entry.key];
  else restored[entry.key]=entry.before;
 }
 const values=Object.fromEntries(Object.entries(restored).map(([k,value])=>[k,{value,revision:current[k]?.revision??0}]));
 let document:Script;
 try{document=applyScript(source,values);}catch{throw new ApiError(409,'restore_conflict_later_change');}
 const before=applyScript(source,current);
 try{validatePatchBlocks(before,document,shared);}catch{throw new ApiError(409,'restore_conflict_later_reference');}
 const previousSequences=sequenceProblems(before);
 if([...sequenceProblems(document).keys()].some(key=>!previousSequences.has(key)))
  throw new ApiError(409,'restore_conflict_later_reference');
 const previousNumbers=sceneNumbers(before);
 for(const [number,ids] of sceneNumbers(document))if(ids.length>1&&JSON.stringify(ids)!==JSON.stringify(previousNumbers.get(number)))
  throw new ApiError(409,'restore_conflict_later_reference');
 checkPatchSize(document,restored);
 return {entries:planValues(current,restored),operations:[{op:'restore',requestId:request}],warnings:[],generatedIds:[],provenance:[{restores:request}]};
}
