
import {ApiError} from './security';
import {episodeKey} from './script-create';
import type {Script} from './mcp-documents';

export type EpisodeRow = {
 project_id:string; document_id:string; season:number; title:string; hash:string;
 cgs_id:string|null; word_id:string|null; episode:string|null; category:string|null; pending:number;
};
export type Mapping = {documentId:string; from:string; to:string; category:string; season:number;
 title:string; hash:string; cgs:string; word:string; expectedFingerprint?:string; expectedWorkflowVersion?:number};
export type NumberBasis = Mapping & {fingerprint:string; version:number; revision:number; stage:string|null; shared:boolean};
export const UUID = /^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/;
const label = /^[A-Za-z0-9]+(?:[.-][A-Za-z0-9]+)*$/;
export const digest = /^[a-f0-9]{64}$/;
export const numberKey = (value:string) => episodeKey(value).toUpperCase();
const extra = /^(.+?)(-EXTRA(?:[.-][A-Z0-9]+)?)$/i;

export function numberingPlan(rows:EpisodeRow[], args:Record<string,unknown>) {
 const byId=new Map(rows.map(r=>[r.document_id,r]));
 const proposed=new Map<string,string>();
 const preconditions=new Map<string,Record<string,unknown>>();
 const warnings:{code:string; documentId?:string}[]=[];
 const errors:{code:string; documentId?:string; episode?:string}[]=[];
 if(args.mappings!==undefined&&!Array.isArray(args.mappings))throw new ApiError(400,'invalid_episode_mapping');
 if(Array.isArray(args.mappings)&&args.mappings.length>500)throw new ApiError(400,'episode_mapping_limit');
 function add(id:unknown, destination:unknown, condition?:Record<string,unknown>) {
  if(typeof id!=='string'||!UUID.test(id)||typeof destination!=='string'||destination.length>32||!label.test(destination))throw new ApiError(400,'invalid_episode_mapping');
  const row=byId.get(id);
  if(proposed.has(id))throw new ApiError(400,'duplicate_episode_mapping');
  if(!row?.episode||!row.category||row.pending||!row.cgs_id||!row.word_id){errors.push({code:'episode_not_published',documentId:id});return;}
  if(condition&&(condition.expectedEpisode!==row.episode
      ||condition.expectedHash!==undefined&&condition.expectedHash!==row.hash)){
   errors.push({code:'episode_basis_changed',documentId:id});return;
  }
  if(condition?.expectedFingerprint!==undefined&&!digest.test(String(condition.expectedFingerprint)))throw new ApiError(400,'invalid_episode_mapping');
  if(condition?.expectedWorkflowVersion!==undefined&&(!Number.isSafeInteger(condition.expectedWorkflowVersion)||Number(condition.expectedWorkflowVersion)<0))throw new ApiError(400,'invalid_episode_mapping');
  proposed.set(id,destination);
  if(condition)preconditions.set(id,condition);
 }
 if(args.shift!==undefined){
  if(!args.shift||typeof args.shift!=='object'||Array.isArray(args.shift))throw new ApiError(400,'invalid_episode_interval');
  const {start,end,by}=args.shift as {start:number;end:number;by:number};
  if(![start,end,by].every(Number.isSafeInteger)||start<1||end<start||end>9999||by===0||start+by<1||end+by>9999)throw new ApiError(400,'invalid_episode_interval');
  for(const row of rows){
   if(row.category!=='Episode'||!row.episode)continue;
   const match=/^(\d+)([A-Z]?)$/i.exec(row.episode);
   if(!match||Number(match[1])<start||Number(match[1])>end)continue;
   add(row.document_id,String(Number(match[1])+by).padStart(match[1]!.length,'0')+match[2]);
  }
 }
 for(const m of (args.mappings??[]) as Record<string,unknown>[]){
  if(!m||typeof m!=='object'||typeof m.expectedEpisode!=='string')throw new ApiError(400,'invalid_episode_mapping');
  add(m.documentId,m.newEpisode,m);
 }
 const main=new Map<string,string>();
 for(const row of rows)if(row.category==='Episode'&&row.episode&&proposed.has(row.document_id)){
  const k=numberKey(row.episode);
  if(main.has(k))errors.push({code:'ambiguous_extra_parent',episode:row.episode});else main.set(k,proposed.get(row.document_id)!);
 }
 for(const row of rows){
  if(!row.episode)continue;
  const match=extra.exec(row.episode);
  if(row.category!=='Minisode'&&!(row.category==='Special'&&match))continue;
  const target=main.get(numberKey(match?.[1]??row.episode));
  if(!target)continue;
  const linked=target+(match?.[2]??''),explicit=proposed.get(row.document_id);
  if(args.updateExtras===false){warnings.push({code:'extra_link_left_unchanged',documentId:row.document_id});continue;}
  if(explicit&&numberKey(explicit)!==numberKey(linked))errors.push({code:'extra_parent_mismatch',documentId:row.document_id});
  else if(!explicit)add(row.document_id,linked);
 }
 const occupied=new Map<string,EpisodeRow>();
 for(const row of rows){
  if(!row.category||!row.episode)continue;
  const destination=proposed.get(row.document_id)??row.episode;
  const key=row.category.toLowerCase()+':'+numberKey(destination);
  const prior=occupied.get(key);
  if(prior&&(proposed.has(prior.document_id)||proposed.has(row.document_id)))errors.push({code:'episode_collision',documentId:row.document_id,episode:destination});
  occupied.set(key,row);
 }
 const mappings:Mapping[]=[];
 for(const [id,to] of proposed){
  const row=byId.get(id)!;
  if(to===row.episode)continue;
  const supplied=preconditions.get(id);
  mappings.push({documentId:id,from:row.episode!,to,category:row.category!,title:row.title,season:row.season,
   hash:row.hash,cgs:row.cgs_id!,word:row.word_id!,expectedFingerprint:supplied?.expectedFingerprint as string|undefined,
   expectedWorkflowVersion:supplied?.expectedWorkflowVersion as number|undefined});
 }
 if(!mappings.length&&!errors.length)errors.push({code:'nothing_to_renumber'});
 return {mappings,warnings,errors};
}

const categoryNames=['Episode','Minisode','Special','Unnumbered','Film'];
export function validIdentity(doc:Script, project:string, m:Mapping) {
 if(doc.SchemaVersion!==5||doc.Id!==m.documentId||doc.Identity?.ProjectId!==project
    ||doc.Season!==m.season||doc.Identity.Season!==m.season||doc.Episode!==m.from||doc.Identity.Episode!==m.from
    ||(categoryNames[doc.Identity.Category]??doc.Identity.Category)!==m.category||!Array.isArray(doc.Scenes))
  throw new ApiError(409,'episode_document_identity_mismatch');
}
const sceneFields=['DisplayNumber','SourceHeading','Heading'] as const;
const prefix=/^(\s*)([A-Za-z0-9]+(?:-[A-Za-z0-9]+)*)\.(\d+[A-Za-z]*(?:[.-][A-Za-z0-9]+)*)(?=$|\s|[·:])/;
export function sceneNumber(doc:Script, scene:Script, index:number) {
 return scene.DisplayNumber??(doc.Identity?.Episode===''?'':doc.Episode+'.')+String(index+1+(doc.SceneNumberOffset??0)).padStart(2,'0');
}
export function transformEpisode(source:Script,m:Mapping,updateScenes:boolean,at:number,original?:Script) {
 const doc=structuredClone(source), changes:Record<string,unknown>[]=[];
 doc.Episode=m.to;doc.Identity.Episode=m.to;
 doc.Revision=(doc.Revision??0)+1;doc.UpdatedAt=new Date(at).toISOString();
 const prior=new Map<string,Script>(original?.Scenes.map((s:Script)=>[s.Id,s]));
 const aliases=new Set([numberKey(m.from),numberKey(extra.exec(m.from)?.[1]??m.from)]);
 const observed=new Set<string>();
 for(const scene of source.Scenes)for(const key of sceneFields){
  const match=typeof scene[key]==='string'?prefix.exec(scene[key]):null;
  if(match)observed.add(numberKey(match[2]!));
 }
 // Imported provisional episodes may use a mnemonic scene prefix, e.g. CL.
 const imported=[...observed].filter(p=>/^[A-Z]{1,6}$/.test(p)&&p!=='EX');
 if(/^\d+[A-Z]+$/i.test(m.from)&&imported.length===1)aliases.add(imported[0]!);
 for(const [index,scene] of doc.Scenes.entries()){
  const old=source.Scenes[index],before=sceneNumber(source,old,index);
  if(!updateScenes&&!original&&old.DisplayNumber==null)scene.DisplayNumber=before;
  const fields:Record<string,{before:unknown;after:unknown}>={};
  for(const key of sceneFields){
   if(original){
    const restore=prior.get(scene.Id);
    if(!restore)throw new ApiError(409,'episode_restore_structure_changed');
    if(Object.hasOwn(restore,key))scene[key]=restore[key];else delete scene[key];
   }else if(updateScenes&&typeof scene[key]==='string'){
    scene[key]=scene[key].replace(prefix,(whole:string,spaces:string,oldPrefix:string,suffix:string)=>
     aliases.has(numberKey(oldPrefix))?spaces+m.to+'.'+suffix:whole);
   }
   if(old[key]!==scene[key])fields[key]={before:old[key]??null,after:scene[key]??null};
  }
  const after=sceneNumber(doc,scene,index);
  if(before!==after||Object.keys(fields).length)changes.push({sceneId:scene.Id,before,after,fields});
 }
 return {doc,changes};
}

export function auditNumbering(rows:EpisodeRow[], intentionalGaps:number[]) {
 const found=new Set<string>(), primary=new Set<string>(), duplicates:EpisodeRow[]=[];
 const pending:EpisodeRow[]=[],provisional:EpisodeRow[]=[],unlinked:EpisodeRow[]=[],unclassified:EpisodeRow[]=[];
 for(const row of rows){
  if(!row.episode||!row.category){if(!row.category||row.category==='Episode'||row.category==='Minisode')unclassified.push(row);continue;}
  const key=numberKey(row.episode), slot=row.category.toLowerCase()+':'+key;
  if(found.has(slot))duplicates.push(row);
  found.add(slot);
  if(row.pending)pending.push(row);
  if(row.category==='Episode'){primary.add(key);if(!/^\d+$/.test(key))provisional.push(row);}
 }
 for(const row of rows)if(row.category==='Minisode'&&row.episode){
  const base=extra.exec(row.episode)?.[1]??row.episode;
  if(!primary.has(numberKey(base)))unlinked.push(row);
 }
 const end=Math.max(0,...[...primary].filter(k=>/^\d{1,4}$/.test(k)).map(Number));
 const gaps:number[]=[], declared:number[]=[];
 for(let i=1;i<=end;i++)if(!primary.has(String(i)))(intentionalGaps.includes(i)?declared:gaps).push(i);
 return {duplicates,unclassified,numberingGaps:gaps,intentionalGaps:declared,unlinkedMinisodes:unlinked,provisional,pending};
}
export function episodeFileStem(season:number,episode:string,title:string) {
 const safe=title.normalize('NFC').replace(/[^\p{L}\p{N}_-]+/gu,'_').replace(/^_+|_+$/g,'').slice(0,80);
 return 'T'+String(season).padStart(2,'0')+'_E'+episode+'_'+(safe||'Guion');
}
