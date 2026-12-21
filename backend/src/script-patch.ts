import {editDossier} from './character-dossier';
import {incidentalCue,incidentalReference,incidentalProfile} from './incidental-speaker';
import {ApiError} from './security';
import {availableProjectSpeakers,characterResolver,inheritedCharacters,type ProjectSpeaker} from './script-characters';
import {refreshSourceLines} from './source-lines';
import {activeElements} from './drive-checkpoint';
import {applyScript,patchIdentity,scriptElements,type Script} from './mcp-documents';
import {kinds,modes,styles,uuid} from './script-import';
import {validateElements,type Elements} from './script-model';

export const patchLimits={operations:500,documentsPerBatch:20,pageCharacters:16000,previewMinutes:30,
 previewsPerAccount:4,elementCount:5000,patchBytes:1800000,editableBytes:5*1024*1024};
const hashPattern=/^[a-f0-9]{64}$/;
export const blockFields=['Kind','Text','Mode','CharacterId','Cue','Parenthetical','SpeakerCue','ExportStyle','VisualHeader','VisualEnd','VisualLabel'];
export const profileText=['Name','FullName','VoiceT1','SourceUrl','BibleProfile','WorkingProfile','Notes','AccentColor','ReferenceImageBase64'];
const visualStyles=['ScreenHeader','VisibleLabel','VisibleText','ScreenEnd'];

const same=(a:unknown,b:unknown)=>patchIdentity('',a)===patchIdentity('',b);
const bytes=(v:string)=>new TextEncoder().encode(v).length;
const fail=(code:string,status=400):never=>{throw new ApiError(status,code);};
const object=(v:unknown):v is Record<string,any>=>!!v&&typeof v==='object'&&!Array.isArray(v);
const validId=(v:unknown):v is string=>typeof v==='string'&&uuid.test(v);
const text=(v:unknown,max=40000):v is string=>typeof v==='string'&&v.length<=max&&
 !/[\u0000-\u0008\u000B\u000C\u000E-\u001F\uFFFE\uFFFF\uD800-\uDFFF]/u.test(v);
function needText(v:unknown,max=40000):string{if(!text(v,max))return fail('invalid_text');return v;}
function list(v:unknown,max=patchLimits.operations):any[]{
 if(!Array.isArray(v)||!v.length||v.length>max)return fail('invalid_list');
 return v;
}
function fields(v:unknown,allowed:string[]):Record<string,any>{
 if(!object(v)||Object.keys(v).some(k=>!allowed.includes(k)))return fail('invalid_fields');
 return v;
}
function unique(ids:any[]):string[]{
 if(ids.some(id=>!validId(id))||new Set(ids).size!==ids.length)return fail('invalid_identifiers');
 return ids;
}
function exact<T>(item:T|undefined,code:string):T{if(item===undefined)return fail(code,404);return item;}

export function requirePatchBase(args:Record<string,unknown>,hash:string,fingerprint:string,workflowVersion:number|null){
 if(typeof args.expectedHash!=='string'||!hashPattern.test(args.expectedHash)||
    typeof args.expectedFingerprint!=='string'||!hashPattern.test(args.expectedFingerprint))fail('invalid_revision_base');
 if(args.expectedHash!==hash||args.expectedFingerprint!==fingerprint)fail('patch_conflict_read_again',409);
 if((args.expectedWorkflowVersion??null)!==workflowVersion)fail('workflow_changed',409);
}

export const defaultStyles:Record<string,string>={
 Dialogue:'Dialogue', Hud:'VisibleText', Subjective:'Action', Screen:'VisibleText', ObjectText:'VisibleText',
 Transition:'Transition', SequenceStart:'ScreenHeader', SequenceEnd:'ScreenEnd',
 SecondaryHeading:'ScreenHeader', Intercut:'ScreenHeader', Montage:'ScreenHeader',
 Flashback:'ScreenHeader', ReturnToPresent:'ScreenHeader', InsertShot:'ScreenHeader'
};
export function semanticIssues(b:any,chars:{has(id:unknown):boolean}){
 const issues:string[]=[];
 if(!kinds.includes(b.Kind)||!modes.includes(b.Mode)||!styles.includes(b.ExportStyle))issues.push('unsupported_block_property');
 if(incidentalReference(b.CharacterId)){
  if(!incidentalCue(b))issues.push('invalid_incidental_speaker');
 }else{
  if(b.Kind==='Dialogue'&&!chars.has(b.CharacterId))issues.push('dialogue_missing_character');
  if(b.CharacterId!=null&&!chars.has(b.CharacterId))issues.push('broken_character_reference');
 }
 if(b.Kind!=='Dialogue'&&(b.Mode!=='Spoken'||b.Parenthetical||b.SpeakerCue!=null)||
    b.CharacterId!=null&&!['Dialogue','Subjective','Hud'].includes(b.Kind))
  issues.push('incompatible_block_properties');
 if(b.Kind!=='Imported'&&b.ExportStyle!=='Action'&&b.ExportStyle!==defaultStyles[b.Kind]&&!(b.Kind==='Subjective'&&b.ExportStyle==='VisibleText'))
  issues.push('incompatible_export_style');
 if(!['Hud','Subjective','Screen','ObjectText'].includes(b.Kind)&&['VisualHeader','VisualEnd','VisualLabel'].some(k=>b[k]!=null))issues.push('incompatible_visual_properties');
 return issues;
}
const issueFields:Record<string,string[]>={
 unsupported_block_property:['Kind','Mode','ExportStyle'],
 dialogue_missing_character:['Kind','CharacterId'],
 broken_character_reference:['CharacterId'],
 invalid_incidental_speaker:['Kind','CharacterId','SpeakerCue'],
 incompatible_block_properties:['Kind','Mode','CharacterId','Parenthetical','SpeakerCue'],
 incompatible_export_style:['Kind','ExportStyle'],
 incompatible_visual_properties:['Kind','VisualHeader','VisualEnd','VisualLabel']
};
export function blockIssues(b:any,chars:{has(id:unknown):boolean}){
 const issues=semanticIssues(b,chars).map(code=>({code,values:issueFields[code]!.map(key=>b[key])}));
 for(const key of ['Text','Cue','Parenthetical','SpeakerCue','VisualHeader','VisualEnd','VisualLabel','CharacterId']){
  if(!['Text','Cue','Parenthetical'].includes(key)&&b[key]==null)continue;
  if(!text(b[key],key==='CharacterId'?100:key==='SpeakerCue'?2000:40000)||key==='CharacterId'&&!b[key])
   issues.push({code:'invalid_block',values:[key,b[key]]});
 }
 if(b.SourceLines!=null&&(!Array.isArray(b.SourceLines)||b.SourceLines.some((l:any)=>!object(l)||!styles.includes(l.Style)||!text(l.Text))))
  issues.push({code:'invalid_block',values:['SourceLines',b.SourceLines]});
 return issues;
}

function groupedIssues(issues:{code:string;characterId:string|null;sceneId:string;blockId:string}[]){
 const groups=new Map<string,{code:string;characterId:string|null;count:number;examples:{sceneId:string;blockId:string}[]}>();
 for(const {code,characterId,sceneId,blockId} of issues){
  const key=JSON.stringify([code,characterId]);
  if(!groups.has(key))groups.set(key,{code,characterId,count:0,examples:[]});
  const group=groups.get(key)!;
  group.count++;
  if(group.examples.length<5)group.examples.push({sceneId,blockId});
 }
 return [...groups.values()];
}

export function validatePatchBlocks(before:Script,after:Script,shared:readonly ProjectSpeaker[]=[]){
 const inherited=inheritedCharacters(before);
 const existing=availableProjectSpeakers(before,shared);
 const old=characterResolver(before.Characters,before.Identity?.ProjectId,inherited,existing);
 // A recognized legacy ID may survive edits, but it keeps authoritative or
 // importer evidence. The patch cannot introduce a new hash-only identity.
 const stillProven=new Map([...inheritedCharacters(after)].filter(([id])=>inherited.has(id)));
 const next=characterResolver(after.Characters,after.Identity?.ProjectId,stillProven,existing);
 const archived=new Set(shared.filter(character=>character.archived).map(character=>character.Id));
 const incidental=new Set(shared.filter(character=>character.incidental).map(character=>character.Id));
 const prior=new Map<string,{issues:Set<string>;characterId:unknown;resolvedId:string|undefined}>();
 for(const scene of before.Scenes)for(const block of scene.Blocks)
  prior.set(block.Id,{issues:new Set(blockIssues(block,old).map(issue=>JSON.stringify(issue))),
   characterId:block.CharacterId,resolvedId:old.resolve(block.CharacterId).character?.Id});
 const introduced:Parameters<typeof groupedIssues>[0]=[],legacy:typeof introduced=[];
 for(const scene of after.Scenes)for(const block of scene.Blocks){
  // A missing dialogue speaker also satisfies broken_character_reference. Report it once.
  const previous=prior.get(block.Id),character=next.resolve(block.CharacterId).character,resolved=character?.Id;
  if(previous?.characterId!==block.CharacterId){
   if(archived.has(block.CharacterId))throw new ApiError(409,'character_archived');
   if(incidental.has(block.CharacterId)||(character&&incidentalProfile(character)))
    throw new ApiError(409,'incidental_without_profile');
  }
  if(previous?.characterId===block.CharacterId&&previous?.resolvedId&&resolved&&previous.resolvedId!==resolved)
   introduced.push({code:'character_resolution_changed',characterId:block.CharacterId,sceneId:scene.Id,blockId:block.Id});
  const issues=blockIssues(block,next);
  for(const issue of issues){
   if(issue.code==='broken_character_reference'&&issues.some(i=>i.code==='dialogue_missing_character'))continue;
   const target=previous?.issues.has(JSON.stringify(issue))?legacy:introduced;
   const reference=issue.code==='dialogue_missing_character'||issue.code==='broken_character_reference'||issue.code==='invalid_incidental_speaker';
   const characterId=reference&&typeof block.CharacterId==='string'?block.CharacterId.slice(0,240):null;
   target.push({code:issue.code,characterId,sceneId:scene.Id,blockId:block.Id});
  }
 }
 if(introduced.length){
  const errors=groupedIssues(introduced),referenceErrors=errors.filter(e=>['dialogue_missing_character','broken_character_reference'].includes(e.code));
  throw new ApiError(400,errors[0]!.code,{
   errors:errors.slice(0,30),errorCount:introduced.length,
   legacy:groupedIssues(legacy).slice(0,30),legacyCount:legacy.length,
   speakers:referenceErrors.slice(0,30).map(e=>({characterId:e.characterId,blockIds:e.examples.map(b=>b.blockId),count:e.count}))
  });
 }
 return groupedIssues(legacy);
}

function editedBlock(old:any,changes:unknown,clear:unknown,creating=false){
 const input=fields(changes,blockFields);
 const empty:Record<string,unknown>={CharacterId:null,Mode:'Spoken',Cue:'',Parenthetical:'',SpeakerCue:null,ExportStyle:'Action',SourceLines:null,VisualHeader:undefined,VisualEnd:undefined,VisualLabel:undefined};
 const clears=clear===undefined?[]:list(clear,10);
 if(new Set(clears).size!==clears.length||clears.some(k=>typeof k!=='string'||!Object.hasOwn(empty,k)||Object.hasOwn(input,k)))fail('invalid_clear_fields');
 const b={...old,...input};
 for(const k of clears){if(empty[k]===undefined)delete b[k];else b[k]=empty[k];}
 if(creating){
  if(!Object.hasOwn(input,'Kind')||!Object.hasOwn(input,'Text'))fail('new_block_requires_kind_and_text');
  b.ExportStyle=input.ExportStyle??defaultStyles[b.Kind]??'Action';
 }
 if(!creating&&b.Kind!==old.Kind&&!Object.hasOwn(input,'ExportStyle')&&!clears.includes('ExportStyle'))
  b.ExportStyle=defaultStyles[b.Kind]??'Action';
 if(!creating&&old.SpeakerCue!=null&&b.SpeakerCue===old.SpeakerCue&&
    (b.CharacterId!==old.CharacterId||b.Mode!==old.Mode&&!incidentalCue(b))&&!Object.hasOwn(input,'SpeakerCue'))
  b.SpeakerCue=null;
 return refreshSourceLines(old,b);
}
function newBlock(id:string,input:unknown){
 return editedBlock({Id:id,Kind:'Action',Text:'',Mode:'Spoken',CharacterId:null,Cue:'',Parenthetical:'',
  SpeakerCue:null,ExportStyle:'Action',SourceLines:null},input,undefined,true);
}

export type PatchEntry={key:string;before:string|null;after:string|null;beforeRevision:number;afterRevision:number;
 beforePosition?:number[];afterPosition?:number[]};
export type PatchPlan={entries:PatchEntry[];operations:unknown[];warnings:string[];generatedIds:string[];
 provenance:unknown[];basis:string;hash:string;fingerprint:string;workflowVersion:number|null};
function locations(values:Record<string,string>){
 const result=new Map<string,number[]>();
 JSON.parse(values.layout!).forEach((s:any,i:number)=>{
  result.set('scene:'+s.Id,[i]);s.Blocks.forEach((id:string,j:number)=>result.set('block:'+id,[i,j]));
 });
 return result;
}
export function planValues(current:Elements,next:Record<string,string>){
 const active=activeElements(current),before=Object.fromEntries(Object.entries(active).map(([k,v])=>[k,v.value]));
 const oldPositions=locations(before),newPositions=locations(next);
 const keys=new Set([...Object.keys(before),...Object.keys(next)]);
 const entries:PatchEntry[]=[];
 for(const key of keys){
  const old=before[key]??null,newValue=next[key]??null;
  const beforePosition=oldPositions.get(key),afterPosition=newPositions.get(key);
  const changed=old!==newValue&&!same(old===null?null:JSON.parse(old),newValue===null?null:JSON.parse(newValue));
  if(!changed&&same(beforePosition,afterPosition))continue;
  const rev=current[key]?.revision??0;
  entries.push({key,before:old,after:changed?newValue:old,beforeRevision:rev,afterRevision:rev+Number(changed),
   beforePosition,afterPosition});
 }
 return entries;
}

export const operationFields:Record<string,string[]>={
 editBlock:['blockId','fields','clear'],insertBlocks:['anchorId','sceneId','position','blocks'],deleteBlocks:['blockIds'],
 mergeBlocks:['blockIds','primaryId','text','separator','fields','clear'],
 splitBlock:['blockId','parts','offsets'],moveBlocks:['blockIds','anchorId','sceneId','position'],
 createScene:['sceneId','heading','displayNumber','anchorSceneId','position'],
 editScene:['sceneId','heading','displayNumber'],moveScene:['sceneId','anchorSceneId','position'],
 splitScene:['sceneId','atBlockId','newSceneId','heading','displayNumber'],
 mergeScenes:['sceneIds','primaryId','heading','displayNumber'],deleteScene:['sceneId','deleteBlocks'],
 createCharacter:['characterId','fields','aliases'],updateCharacter:['characterId','fields','aliases','dossier'],
 reassignCharacter:['fromId','toId','blockIds'],mergeCharacters:['fromId','toId'],
};
export const requiredOperationFields:Record<string,string[]>={
 editBlock:['blockId'],insertBlocks:['position','blocks'],deleteBlocks:['blockIds'],
 mergeBlocks:['blockIds','primaryId'],splitBlock:['blockId'],moveBlocks:['blockIds','position'],
 createScene:['heading','anchorSceneId','position'],editScene:['sceneId'],moveScene:['sceneId','anchorSceneId','position'],
 splitScene:['sceneId','atBlockId','heading'],mergeScenes:['sceneIds','primaryId'],deleteScene:['sceneId'],
 createCharacter:['fields'],updateCharacter:['characterId'],reassignCharacter:['fromId','toId','blockIds'],mergeCharacters:['fromId','toId']
};
export type LayoutOperation=Record<string,any>;
function checkedOperation(raw:unknown,normalizer:boolean){
 if(!object(raw)||typeof raw.op!=='string')return fail('invalid_operation');
 const keys=(Object.hasOwn(operationFields,raw.op)?operationFields[raw.op]:undefined)??(normalizer&&raw.op==='normalizeVisual'?['sceneId','blockIds','blocks']:undefined);
 if(!keys)return fail('unknown_patch_operation');
 if(requiredOperationFields[raw.op]?.some(k=>!Object.hasOwn(raw,k)))return fail('missing_operation_fields');
 return fields(raw,['op',...keys]) as LayoutOperation;
}
function heading(v:unknown){const s=needText(v,2000);if(!s.trim())fail('invalid_heading');return s;}
function setNumber(scene:any,number:unknown){
 if(number===null){delete scene.DisplayNumber;return;}
 if(!text(number,40)||!/^[\p{L}\p{N}]+(?:[.-][\p{L}\p{N}]+)*$/u.test(number))fail('invalid_display_number');
 scene.DisplayNumber=number;
}
function anchorIndex(index:number,position:unknown){
 if(position!=='before'&&position!=='after')fail('invalid_position');
 return index+Number(position==='after');
}
function characterFields(old:any,input:unknown,aliases:unknown,dossier?:unknown){
 const props=fields(input??{},[...profileText,'ProfileFields','Favorite']);
 for(const k of profileText)if(Object.hasOwn(props,k)&&!(k==='ReferenceImageBase64'&&props[k]===null))
  needText(props[k],k==='ReferenceImageBase64'?800000:k==='Name'?100:k==='FullName'?250:40000);
 if(Object.hasOwn(props,'Favorite')&&typeof props.Favorite!=='boolean')fail('invalid_character_profile');
 if(Object.hasOwn(props,'AccentColor')&&!/^#[a-fA-F0-9]{6}$/.test(props.AccentColor))fail('invalid_character_color');
 const result=editDossier({...old,...props},dossier,props);
 if(!result.Name.trim())fail('missing_character_name');
 if(!object(result.ProfileFields)||Object.keys(result.ProfileFields).length>100||
    Object.entries(result.ProfileFields).some(([k,v])=>!text(k,100)||!k.trim()||
     !text(v,800000)||['__proto__','prototype','constructor'].includes(k)))fail('invalid_character_profile');
 if(aliases!==undefined){
  if(!Array.isArray(aliases)||aliases.length>50||aliases.some(a=>!text(a,100)||!a.trim())||
     new Set(aliases).size!==aliases.length)fail('invalid_character_aliases');
  result.ProfileFields={...result.ProfileFields,aliases:JSON.stringify(aliases)};
 }
 return result;
}
export function sceneNumbers(doc:Script){
 const result=new Map<string,string[]>();
 for(const [i,s] of doc.Scenes.entries()){
  const n=String(i+1+(doc.SceneNumberOffset??0)).padStart(2,'0');
  const number=s.DisplayNumber??(doc.Identity?.Episode===''?n:`${doc.Episode}.${n}`);
  result.set(number,[...(result.get(number)??[]),s.Id]);
 }
 return result;
}

export function sequenceProblems(doc:Script){
 const problems=new Map<string,{sceneId:string;blockId:string;code:string}>();
 for(const scene of doc.Scenes){
  const starts:any[]=[];
  const record=(block:any,code:string)=>problems.set(block.Id+':'+code,{sceneId:scene.Id,blockId:block.Id,code});
  for(const block of scene.Blocks){
   if(block.Kind==='SequenceStart')starts.push(block);
   if(block.Kind==='SequenceEnd'&&!starts.pop())record(block,'sequence_end_without_start');
  }
  for(const block of starts)record(block,'sequence_start_without_end');
 }
 return problems;
}
export function buildPatch(source:Script,current:Elements,raw:unknown,normalizer=false,shared:readonly ProjectSpeaker[]=[]){
 const operations=list(raw),doc=applyScript(source,current);
 const before={...doc,Characters:[...doc.Characters],Scenes:doc.Scenes.map((scene:any)=>({...scene,Blocks:scene.Blocks.map((block:any)=>({...block}))}))};
 if(bytes(JSON.stringify(operations))>patchLimits.patchBytes)fail('patch_too_large',413);
 const reserved=new Set<string>();
 const activeIds=[doc.Id,...doc.Scenes.flatMap((s:any)=>[s.Id,...s.Blocks.map((b:any)=>b.Id)])];
 if(new Set(activeIds).size!==activeIds.length)fail('duplicate_document_identifiers',409);
 const originalSequenceProblems=sequenceProblems(doc);
 const originalNumbers=sceneNumbers(doc),generatedIds:string[]=[],warnings:string[]=[],provenance:unknown[]=[];
 const inherited=inheritedCharacters(before);
 const resolveCatalog=()=>characterResolver(doc.Characters,doc.Identity?.ProjectId,inherited,shared.filter(c=>!c.archived&&!c.incidental));
 const localIds=new Set<string>(doc.Characters.map((c:any)=>c.Id));
 const scene=(id:unknown)=>exact(doc.Scenes.find((s:any)=>s.Id===id),'scene_missing');
 const locate=(id:unknown)=>{
  for(const s of doc.Scenes){const index=s.Blocks.findIndex((b:any)=>b.Id===id);
   if(index>=0)return {scene:s,index,block:s.Blocks[index]};}
  return fail('block_missing',404);
 };
 const destination=(op:LayoutOperation)=>{
  if(op.anchorId!==undefined&&op.sceneId===undefined){
   const target=locate(op.anchorId);return {scene:target.scene,index:anchorIndex(target.index,op.position)};
  }
  if(op.anchorId===undefined&&op.sceneId!==undefined&&(op.position==='start'||op.position==='end')){
   const target=scene(op.sceneId);return {scene:target,index:op.position==='start'?0:target.Blocks.length};
  }
  return fail('invalid_block_destination');
 };
 const newId=(id:unknown,namespace:'scene'|'block'|'character')=>{
  if(id===undefined){const value=crypto.randomUUID();generatedIds.push(value);reserved.add(namespace+':'+value);return value;}
  if(!(namespace==='character'?text(id,100)&&id.trim()&&!incidentalReference(id):validId(id)))return fail('invalid_identifier');
  const value=id as string;
  if(reserved.has(namespace+':'+value)||(namespace==='character'?resolveCatalog().has(value):value===doc.Id||current['scene:'+value]||current['block:'+value]||
     doc.Scenes.some((s:any)=>s.Id===value||s.Blocks.some((b:any)=>b.Id===value))))fail('identifier_already_used',409);
  reserved.add(namespace+':'+value);return value;
 };
 const gather=(ids:unknown)=>unique(list(ids)).map(locate);
 const contiguous=(items:ReturnType<typeof gather>)=>{
  const first=items[0]!;
  if(items.some((item,i)=>item.scene!==first.scene||item.index!==first.index+i))fail('blocks_must_be_contiguous_and_ordered');
  return first;
 };
 const updateScene=(s:any,op:LayoutOperation)=>{
  if(op.heading!==undefined){s.Heading=heading(op.heading);s.SourceHeading=null;}
  if(Object.hasOwn(op,'displayNumber'))setNumber(s,op.displayNumber);
 };
 const newScene=(id:unknown,op:LayoutOperation,blocks:any[]=[])=>{
  const s={Id:newId(id,'scene'),Heading:heading(op.heading),SourceHeading:null,Blocks:blocks};
  if(Object.hasOwn(op,'displayNumber'))setNumber(s,op.displayNumber);
  return s;
 };
 let characterChange=false;
 for(const rawOperation of operations){
  const op=checkedOperation(rawOperation,normalizer);
  switch(op.op){
   case 'editBlock': {
    const target=locate(op.blockId);
    const updated=editedBlock(target.block,op.fields??{},op.clear);
    if(target.block.SourceLines!=null&&updated.SourceLines==null)
     warnings.push(`El bloque ${target.block.Id} se exportará desde sus propiedades editadas. Sus líneas de origen quedan en el historial.`);
    if(target.block.Kind!=='Note'&&(updated.Kind==='Note'||typeof target.block.Text==='string'&&target.block.Text.trim()&&typeof updated.Text==='string'&&!updated.Text.trim()&&updated.SourceLines==null))
     warnings.push(`El bloque ${target.block.Id} puede dejar de aparecer en Word.`);
    target.scene.Blocks[target.index]=updated;
    break;
   }
   case 'insertBlocks': {
    const target=destination(op),ids=new Set();
    const blocks=list(op.blocks).map(rawBlock=>{
     const b=fields(rawBlock,['Id',...blockFields]),{Id,...props}=b,id=newId(Id,'block');
     if(ids.has(id))fail('duplicate_block_id');ids.add(id);return newBlock(id,props);
    });
    target.scene.Blocks.splice(target.index,0,...blocks);break;
   }
   case 'deleteBlocks': {
    const targets=gather(op.blockIds);
    for(const x of targets)x.scene.Blocks=x.scene.Blocks.filter((b:any)=>b.Id!==x.block.Id);
    warnings.push(`Bloques retirados del guion: ${targets.map(x=>x.block.Id).join(', ')}`);
    break;
   }
   case 'mergeBlocks': {
    const targets=gather(op.blockIds),first=contiguous(targets);
    if(targets.length<2||!targets.some(x=>x.block.Id===op.primaryId)||
      (op.text===undefined)===(op.separator===undefined))fail('invalid_merge');
    const primary=locate(op.primaryId).block;
    if(op.text===undefined&&targets.some(x=>x.block.Kind==='Dialogue')&&
       targets.some(x=>x.block.Kind!==primary.Kind||x.block.CharacterId!==primary.CharacterId||x.block.Mode!==primary.Mode||incidentalReference(primary.CharacterId)&&x.block.SpeakerCue!==primary.SpeakerCue))
     fail('merge_requires_explicit_attribution');
    const mergedText=op.text===undefined?targets.map(x=>needText(x.block.Text)).join(needText(op.separator,2000)):needText(op.text);
    if(targets.some(x=>x.block.SourceLines!=null))warnings.push('La fusión reemplaza líneas de origen. Se conservan en el historial.');
    const merged=editedBlock(primary,{...fields(op.fields??{},blockFields.filter(k=>k!=='Text')),Text:mergedText},op.clear);
    first.scene.Blocks.splice(first.index,targets.length,merged);
    provenance.push({op:op.op,primaryId:op.primaryId,originalIds:op.blockIds});break;
   }
   case 'splitBlock': {
    const target=locate(op.blockId),original=target.block;
    if((op.parts===undefined)===(op.offsets===undefined))fail('invalid_split');
    let parts:any[];
    if(op.offsets!==undefined){
     if(typeof original.Text!=='string')fail('invalid_block');
     const offsets=list(op.offsets);let last=0;
     parts=offsets.map(offset=>{
      if(!Number.isSafeInteger(offset)||offset<=last||offset>=original.Text.length||
         /[\uDC00-\uDFFF]/.test(original.Text[offset]))fail('invalid_split_offset');
      const Text=original.Text.slice(last,offset);last=offset;return {fields:{Text}};
     });
     parts.push({fields:{Text:original.Text.slice(last)}});
    }else parts=list(op.parts);
    if(parts.length<2)fail('invalid_split');
    const ids=new Set<string>();
    const blocks=parts.map((part,i)=>{
     const p=fields(part,['Id','fields','clear']),id=i===0?original.Id:newId(p.Id,'block');
     if(i===0&&p.Id!==undefined&&p.Id!==id||ids.has(id))fail('invalid_split_id');ids.add(id);
     if(!object(p.fields)||!Object.hasOwn(p.fields,'Text'))fail('split_requires_explicit_text');
     return editedBlock({...original,Id:id},p.fields,p.clear);
    });
    target.scene.Blocks.splice(target.index,1,...blocks);
    provenance.push({op:op.op,originalId:original.Id,resultIds:blocks.map(b=>b.Id)});break;
   }
   case 'moveBlocks': {
    const targets=gather(op.blockIds);
    if(op.blockIds.includes(op.anchorId))fail('anchor_in_moved_blocks');
    for(const x of targets)x.scene.Blocks=x.scene.Blocks.filter((b:any)=>b.Id!==x.block.Id);
    const anchor=destination(op);
    anchor.scene.Blocks.splice(anchor.index,0,...targets.map(x=>x.block));break;
   }
   case 'createScene': {
    const index=doc.Scenes.indexOf(scene(op.anchorSceneId));
    doc.Scenes.splice(anchorIndex(index,op.position),0,newScene(op.sceneId,op));break;
   }
   case 'editScene':updateScene(scene(op.sceneId),op);break;
   case 'moveScene': {
    const target=scene(op.sceneId),anchor=scene(op.anchorSceneId);
    if(target===anchor)fail('anchor_is_moved_scene');
    doc.Scenes.splice(doc.Scenes.indexOf(target),1);
    doc.Scenes.splice(anchorIndex(doc.Scenes.indexOf(anchor),op.position),0,target);break;
   }
   case 'splitScene': {
    const target=scene(op.sceneId),block=locate(op.atBlockId);
    if(block.scene!==target||block.index===0)fail('invalid_scene_split');
    const next=newScene(op.newSceneId,op,target.Blocks.splice(block.index));
    doc.Scenes.splice(doc.Scenes.indexOf(target)+1,0,next);
    provenance.push({op:op.op,originalId:target.Id,resultIds:[target.Id,next.Id]});break;
   }
   case 'mergeScenes': {
    const selected=unique(list(op.sceneIds)).map(scene),index=doc.Scenes.indexOf(selected[0]);
    const primary=scene(op.primaryId);
    if(selected.length<2||!selected.includes(primary)||selected.some((s,i)=>s!==doc.Scenes[index+i]))fail('scenes_must_be_contiguous_and_ordered');
    primary.Blocks=selected.flatMap(s=>s.Blocks);updateScene(primary,op);
    doc.Scenes.splice(index,selected.length,primary);
    warnings.push('Se retiran los encabezados secundarios de la estructura activa. El historial conserva su contenido.');
    provenance.push({op:op.op,primaryId:primary.Id,originalIds:op.sceneIds});break;
   }
   case 'deleteScene': {
    const target=scene(op.sceneId);
    if(doc.Scenes.length===1)fail('cannot_delete_last_scene');
    if(target.Blocks.length&&op.deleteBlocks!==true)fail('explicit_scene_block_deletion_required');
    doc.Scenes.splice(doc.Scenes.indexOf(target),1);
    warnings.push(`Escena retirada con ${target.Blocks.length} bloques: ${target.Id}`);break;
   }
   case 'createCharacter': {
    const id=newId(op.characterId,'character');
    const profile=characterFields({Id:id,Name:'',FullName:'',VoiceT1:'',SourceUrl:'',BibleProfile:'',
     WorkingProfile:'',Notes:'',AccentColor:'#BCA9DC',ReferenceImageBase64:null,ProfileFields:{},Favorite:false},op.fields,op.aliases);
    if(incidentalProfile(profile))fail('incidental_without_profile');
    doc.Characters.push(profile);
    localIds.add(id);characterChange=true;break;
   }
   case 'updateCharacter': {
    if(shared.some(c=>c.Id===op.characterId))fail('edit_project_character_in_catalog',409);
    const index=doc.Characters.findIndex((c:any)=>c.Id===op.characterId);
    if(index<0)fail('character_missing',404);
    const profile=characterFields(doc.Characters[index],op.fields,op.aliases,op.dossier);
    if(incidentalProfile(profile))fail('incidental_without_profile');
    doc.Characters[index]=profile;
    const old=JSON.parse(current.characters?.value??JSON.stringify(source.Characters)).find((c:any)=>c.Id===op.characterId);
    if(old?.Name!==doc.Characters[index].Name){
     const affected=doc.Scenes.flatMap((s:any)=>s.Blocks.filter((b:any)=>b.CharacterId===op.characterId)
      .map((b:any)=>({sceneId:s.Id,blockId:b.Id,retainsExplicitCue:b.SpeakerCue!=null||b.SourceLines!=null})));
     provenance.push({op:op.op,characterId:op.characterId,affected});
     if(affected.some((a:any)=>a.retainsExplicitCue))warnings.push('El cambio de nombre conserva indicaciones de hablante y líneas de origen explícitas.');
    }
    characterChange=true;break;
   }
   case 'reassignCharacter':
   case 'mergeCharacters': {
    const {fromId,toId}=op;
    const resolver=resolveCatalog();
    if(fromId===toId||typeof fromId!=='string'||!fromId||!resolver.has(toId)||
       op.op==='mergeCharacters'&&!localIds.has(fromId))fail('invalid_character_reassignment');
    const targets=op.op==='mergeCharacters'?doc.Scenes.flatMap((s:any)=>s.Blocks.filter((b:any)=>b.CharacterId===fromId)):
     gather(op.blockIds).map(x=>x.block);
    if(targets.some((b:any)=>b.CharacterId!==fromId))fail('character_reference_mismatch');
    for(const b of targets){
     b.CharacterId=toId;
     if(b.SpeakerCue!=null||b.SourceLines!=null)warnings.push(`Reasignación elimina indicación o líneas de origen: ${b.Id}`);
     b.SpeakerCue=null;b.SourceLines=null;
    }
    if(op.op==='mergeCharacters'){doc.Characters=doc.Characters.filter((c:any)=>c.Id!==fromId);localIds.delete(fromId);characterChange=true;}
    provenance.push({op:op.op,fromId,toId,blockIds:targets.map((b:any)=>b.Id)});break;
   }
   case 'normalizeVisual': {
    const targets=gather(op.blockIds),first=contiguous(targets);
    if(first.scene.Id!==op.sceneId)fail('scene_mismatch');
    first.scene.Blocks.splice(first.index,targets.length,...op.blocks);
    provenance.push({op:op.op,originalIds:op.blockIds,resultIds:op.blocks.map((b:any)=>b.Id)});break;
   }
  }
 }
 for(const issue of validatePatchBlocks(before,doc,shared))warnings.push(JSON.stringify({kind:'legacy',...issue}));
 const numbers=sceneNumbers(doc);
 for(const [number,ids] of numbers)if(ids.length>1&&ids.some(id=>!originalNumbers.get(number)?.includes(id)))fail('duplicate_visible_scene_number');
 for(const [key,issue] of sequenceProblems(doc))if(!originalSequenceProblems.has(key))
  warnings.push(JSON.stringify(issue));
 const next=scriptElements(doc);
 if(characterChange||current.characters)next.characters=JSON.stringify(doc.Characters);
 checkPatchSize(doc,next);
 const entries=planValues(current,next);
 const catalog=entries.find(e=>e.key==='characters');
 if(catalog&&catalog.before===null)catalog.before=JSON.stringify(source.Characters);
 return {entries,operations,warnings,provenance,generatedIds};
}

export function checkPatchSize(doc:Script,next:Record<string,string>){
 if(!validateElements(next)||bytes(JSON.stringify(doc,null,2))+128>patchLimits.editableBytes)fail('patch_result_too_large',413);
}

export function schemaDescription(){
 return {schemaVersion:5,blockKinds:kinds,voiceModes:modes,exportStyles:styles,
  fields:blockFields,requiredOnInsert:['Kind','Text'],operationFields,requiredOperationFields,limits:patchLimits,
  pagination:{unit:'UTF-16',payload:'jsonFragment',nextOffset:'null al terminar; concatena antes de interpretar JSON'},
  rules:{Dialogue:'Usa un CharacterId del catálogo, o incidental:<identificador> con SpeakerCue para un papel genérico sin ficha. Mode indica la modalidad.',
   Hud:'Text visible; Cue indica la presentación; HUD nativo de Akane',Screen:'Text visible; Cue identifica el soporte',
   ObjectText:'Texto del objeto con soporte en Cue',Subjective:'CharacterId opcional hasta clasificar; Text de la percepción',
   Written:'Dialogue con Mode=Written y hablante explícito, de catálogo o incidental',Sequence:'SequenceStart y SequenceEnd conservan bloques internos independientes',
   Transition:'Kind=Transition, Text explícito',Action:'Kind=Action',Imported:'Las líneas de origen compatibles se actualizan junto al texto. Las líneas reemplazadas quedan en el historial.',
   style:'Action es el valor legado; los estilos especializados de cada tipo son '+JSON.stringify(defaultStyles),
   scenes:'Heading, DisplayNumber opcional y posición por ancla; SceneNumberOffset controla el número automático',
   aliases:'Campo nativo ProfileFields.aliases; arreglo JSON de cadenas; sin inferir coincidencias',
   workflow:'Permisos y versión del flujo autoritativo de la sala. Los capítulos incorporados requieren expectedWorkflowVersion. El parche conserva la etapa.'}};
}
