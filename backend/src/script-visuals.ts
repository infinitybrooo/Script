import {scriptCharacterResolver,type CharacterSource,type ProjectSpeaker} from './script-characters';
import {blockIssues,sequenceProblems} from './script-patch';
import type {Script} from './mcp-documents';

const visualStyles=new Set(['ScreenHeader','VisibleLabel','VisibleText','ScreenEnd']);
const key=(s:unknown)=>(typeof s==='string'?s:'').normalize('NFD').replace(/\p{M}/gu,'').trim().toUpperCase();
const redundant=(s:string)=>/^TEXTO VISIBLE\s*:\s*$/.test(key(s));
export const headerKind=(s:string)=>{
 const text=key(s);
 if(/^HUD(?:\s+DE\s+AKANE)?(?:\s*[-—:][\s\S]*|\s+SOBREIMPRESION[\s\S]*)?$/.test(text))return 'Hud';
 if(/^(?:RECURSO SUBJETIVO|SUBJETIVA\b|SOBREIMPRESION SUBJETIVA)/.test(text))return 'Subjective';
 if(/^HUD DE \S/.test(text))return 'Screen';
 if(/^INSERTO DE OBJETO\b/.test(text))return 'ObjectText';
 if(/^(?:INSERTO(?: DE PANTALLA)?\b|EN PANTALLA\b|TEXTO EN PANTALLA\b|SOBREIMPRESION\b|ROTULO\b|MATERIAL DE ARCHIVO\b)/.test(text))return 'Screen';
 return null;
};
export const closes=(kind:string,s:string)=>{
 const text=key(s);
 if(kind==='Hud')return /^FIN (?:DEL |DE )?HUD[.!]?$/.test(text);
 if(kind==='Subjective')return /^(?:FIN (?:DEL RECURSO SUBJETIVO|DE LA SUBJETIVA)|REGRESO A LA ESCENA)[.!]?$/.test(text);
 return /^(?:FIN (?:DEL INSERTO|DE LA SOBREIMPRESION|DEL TEXTO EN PANTALLA|DEL ROTULO|DE PANTALLA|DEL MATERIAL DE ARCHIVO)|REGRESO A LA ESCENA)[.!]?$/.test(text);
};
type Labels='keep'|'simplify'|'remove';
type Line={Style:string;Text:string};
const imported=(b:any,style:string)=>b.Kind==='Imported'&&b.ExportStyle===style;
const lines=(b:any):Line[]=>b.SourceLines??[{Style:b.ExportStyle,Text:b.Text}];
const groupBlock=(b:any,kind:string,text:string,source:Line[],visual?:{VisualHeader:string;VisualEnd:string;VisualLabel:string})=>({...b,Kind:kind,Text:text,Cue:'',...visual,
 Mode:'Spoken',CharacterId:null,Parenthetical:'',SpeakerCue:null,ExportStyle:
 kind==='SequenceStart'?'ScreenHeader':kind==='SequenceEnd'?'ScreenEnd':'VisibleText',SourceLines:source});

export function normalizeVisuals(doc:Script,labels:Labels='keep',sceneId?:string){
 const operations:any[]=[],warnings:any[]=[];
 for(const scene of doc.Scenes){
  if(sceneId&&scene.Id!==sceneId)continue;
  const blocks=scene.Blocks;
  for(let i=0;i<blocks.length;i++){
   const open=blocks[i];
   if(!imported(open,'ScreenHeader')){
    if(open.Kind==='Imported'&&visualStyles.has(open.ExportStyle))warnings.push({sceneId:scene.Id,blockId:open.Id,reason:'visual_fragment_without_recognized_opening'});
    continue;
   }
   const kind=headerKind(open.Text);
   let end=i+1;
   while(end<blocks.length&&!imported(blocks[end],'ScreenHeader')&&!imported(blocks[end],'ScreenEnd'))end++;
   const body=blocks.slice(i+1,end),close=blocks[end],visible=body.filter((b:any)=>imported(b,'VisibleText'));
   const complete=kind!=null&&close&&imported(close,'ScreenEnd')&&closes(key(open.Text).startsWith('HUD DE ')?'Hud':kind,close.Text)&&body.length>0;
   const simpleBody=body.every((b:any)=>imported(b,'VisibleText')||imported(b,'VisibleLabel')&&redundant(b.Text))&&visible.length>0;
   const subjectiveBody=kind==='Subjective'&&body.every((b:any)=>b.Kind==='Action'||b.Kind==='Camera'||b.Kind==='Dialogue'||
      imported(b,'VisibleText')||imported(b,'VisibleLabel')&&redundant(b.Text));
   if(!complete||!simpleBody&&!subjectiveBody){
    warnings.push({sceneId:scene.Id,blockId:open.Id,reason:'unrecognized_visual_scope_or_semantics'});continue;
   }
   // Never consume a multi-line import fragment whose independent semantics differ from its style.
   if([open,...body,close].some(b=>b.Kind==='Imported'&&
       (lines(b).length!==1||lines(b)[0]!.Style!==b.ExportStyle||lines(b)[0]!.Text!==b.Text))){
    warnings.push({sceneId:scene.Id,blockId:open.Id,reason:'complex_source_lines_need_review'});continue;
   }
   let result;
   if(kind==='Subjective'&&!simpleBody){
    result=[groupBlock(open,'SequenceStart',open.Text,lines(open))];
    let part:any[]=[];
    const flush=()=>{
     if(!part.length)return;
     if(!part.some(b=>imported(b,'VisibleText'))){result.push(...part);part=[];return;}
     let keptLabel=false;
     const kept=part.filter(b=>{
      if(!imported(b,'VisibleLabel')||labels==='keep')return true;
      if(labels==='remove'||keptLabel)return false;
      keptLabel=true;return true;
     });
     const first=part.find(b=>imported(b,'VisibleText'));
     result.push(groupBlock(first,'Screen',part.filter(b=>imported(b,'VisibleText')).map(b=>b.Text).join('\n'),
      kept.flatMap(lines),{VisualHeader:'',VisualEnd:'',VisualLabel:kept.find(b=>imported(b,'VisibleLabel'))?.Text??''}));
     part=[];
    };
    for(const b of body){if(b.Kind==='Imported')part.push(b);else{flush();result.push(b);}}
    flush();result.push(groupBlock(close,'SequenceEnd',close.Text,lines(close)));
   }else{
    let keptLabel=false;
    const kept=body.filter((b:any)=>{
     if(!imported(b,'VisibleLabel')||labels==='keep')return true;
     if(labels==='remove'||keptLabel)return false;
     keptLabel=true;return true;
    });
    const source=[...lines(open),...kept.flatMap(lines),...lines(close)];
    result=[groupBlock(open,kind,visible.map((b:any)=>b.Text).join('\n'),source,{VisualHeader:open.Text,VisualEnd:close.Text,VisualLabel:kept.find((b:any)=>imported(b,'VisibleLabel'))?.Text??''})];
   }
   operations.push({op:'normalizeVisual',sceneId:scene.Id,blockIds:blocks.slice(i,end+1).map((b:any)=>b.Id),blocks:result});
   i=end;
  }
 }
 return {operations,warnings};
}

export function auditScript(doc:Script,shared:readonly ProjectSpeaker[]=[]){
 const locations=new Map<string,{position:number[];block:any}>();
 const structure=new Map([...sequenceProblems(doc).values()].map(v=>[v.blockId,v.code]));
 const findings:any[]=[],ids=new Set([doc.Id]),chars=new Set<string>(),numbered=new Set<string>(),resolver=scriptCharacterResolver(doc,shared);
 const references={local:0,global:0,bible:0,legacy:0,incidental:0,missing:0};
 const grouped=new Map<string,{source:CharacterSource;characterId:string|null;resolvedId?:string;name?:string;count:number;examples:{sceneId:string;blockId:string;position:number[]}[]}>();
 const excerpt=(value:unknown)=>typeof value==='string'?value.slice(0,240):null;
 const report=(severity:string,code:string,sceneId:string|null,blockId:string|null,evidence:unknown,position?:number[])=>{
  const blocksStructuralEdits=['duplicate_scene_id','duplicate_block_id'].includes(code);
  findings.push({severity,code,sceneId,blockId,position,evidence,
   ...(severity==='error'?{blocksStructuralEdits,existing:true}:{}),
   ...(code==='source_lines_disagree_with_text'?{repair:'Revisar las líneas de origen y conservar el texto y estilo aprobados.'}:
     code==='possible_parenthetical_as_dialogue'?{repair:'Separar la acotación solo tras cotejar el Word de origen.'}:{})});
 };
 for(const c of doc.Characters){
  if(chars.has(c.Id))report('error','duplicate_character_id',null,null,c.Id);
  chars.add(c.Id);
 }
 for(const [si,scene] of doc.Scenes.entries()){
  const no=String(si+1+(doc.SceneNumberOffset??0)).padStart(2,'0');
  const number=scene.DisplayNumber??(doc.Identity?.Episode===''?no:`${doc.Episode}.${no}`);
  if(numbered.has(number))report('error','duplicate_visible_scene_number',scene.Id,null,number,[si]);
  numbered.add(number);
  if(typeof scene.Heading!=='string'||!scene.Heading.trim())report('error','empty_scene_heading',scene.Id,null,scene.Heading,[si]);
  const importedNumber=typeof scene.SourceHeading==='string'?scene.SourceHeading.match(/^(?:\d+|EX)\.\d+(?=\s)/)?.[0]:null;
  if(importedNumber&&importedNumber!==number)report('review','source_number_differs_from_display',scene.Id,null,{importedNumber,number},[si]);
  if(ids.has(scene.Id))report('error','duplicate_scene_id',scene.Id,null,scene.Id,[si]);
  ids.add(scene.Id);
  for(const [bi,b] of scene.Blocks.entries()){
   locations.set(b.Id,{position:[si,bi],block:b});
   const add=(severity:string,code:string,evidence:unknown)=>report(severity,code,scene.Id,b.Id,evidence,[si,bi]);
   if(ids.has(b.Id))add('error','duplicate_block_id',b.Id);
   ids.add(b.Id);
   if(b.Kind==='Dialogue'||b.CharacterId!=null){
    const {source,character}=resolver.resolveSpeaker(b);
    references[source]++;
    const characterId=excerpt(b.CharacterId),key=JSON.stringify([source,characterId,character?.Id]);
    if(!grouped.has(key))grouped.set(key,{source,characterId,resolvedId:character?.Id,name:character?.Name,count:0,examples:[]});
    const group=grouped.get(key)!;
    group.count++;
    if(group.examples.length<5)group.examples.push({sceneId:scene.Id,blockId:b.Id,position:[si,bi]});
   }
   for(const {code} of blockIssues(b,resolver)){
    if(code==='dialogue_missing_character'||code==='broken_character_reference')continue;
    add('error',code,{Kind:b.Kind,Mode:b.Mode,CharacterId:excerpt(b.CharacterId),ExportStyle:b.ExportStyle});
   }
   if(Array.isArray(b.SourceLines)&&b.SourceLines.length){
    const body=b.Kind==='Dialogue'?b.SourceLines.filter((line:any)=>line?.Style===(b.Mode==='Written'?'VisibleText':'Dialogue')):
     b.SourceLines.length===1?b.SourceLines:[];
    if(body.length&&body.map((line:any)=>line?.Text).join('\n')!==b.Text)
     add('review','source_lines_disagree_with_text',{sourceLines:body.length});
   }
   if(b.Kind==='Imported'){
    add('review','imported_block',{ExportStyle:b.ExportStyle,Text:excerpt(b.Text)});
    if(imported(b,'VisibleLabel')&&redundant(b.Text))add('review','redundant_visible_label',excerpt(b.Text));
   }
   if(b.Kind==='Dialogue'&&/^\s*\([\s\S]*\)\s*$/.test(b.Text))add('review','possible_parenthetical_as_dialogue',excerpt(b.Text));
   if(b.Kind==='Subjective'&&b.CharacterId==null)add('review','subjective_viewpoint_unassigned',excerpt(b.Cue||b.Text));
   const sequenceIssue=structure.get(b.Id);
   if(sequenceIssue)add('review',sequenceIssue,excerpt(b.Text));
  }
 }
 const normalized=normalizeVisuals(doc);
 for(const op of normalized.operations)report('review','fragmented_visual_resource',op.sceneId,op.blockIds[0],{blockCount:op.blockIds.length,blockIds:op.blockIds.slice(0,20),resultKinds:[...new Set(op.blocks.map((b:any)=>b.Kind))]},locations.get(op.blockIds[0])?.position);
 for(const w of normalized.warnings)report('review',w.reason,w.sceneId,w.blockId,{...w,Text:excerpt(locations.get(w.blockId)?.block.Text)},locations.get(w.blockId)?.position);
 for(const group of grouped.values()){
  const missing=group.source==='missing';
  findings.push({severity:missing?'error':'info',code:'character_reference_'+group.source,
   existing:missing,blocksStructuralEdits:false,evidence:group,
   ...(missing?{repair:'Comprobar el ID y el catálogo autorizado antes de asignar o reparar el hablante.'}:{})});
 }
 if(Array.isArray(doc.ImportWarnings))for(const [index,warning] of doc.ImportWarnings.entries())
  report('review','import_warning',null,null,{index,message:excerpt(warning)});
 return {findings,summary:{references,blockingFindings:findings.filter(f=>f.blocksStructuralEdits).length}};

}
