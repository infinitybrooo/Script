import {incidentalCue,incidentalReference} from './incidental-speaker';
import {scriptCharacterResolver,type ProjectSpeaker} from './script-characters';
import {refreshSourceLines} from './source-lines';
import {ApiError} from './security';
import {activeElements} from './drive-checkpoint';
import type {Script} from './mcp-documents';

const uuid={type:'string',pattern:'^[a-f0-9-]{36}$'};
const integer={type:'integer',minimum:0};
const label={type:'string',minLength:1,maxLength:250};
function tool(name:string,description:string,properties:Record<string,unknown>,required:string[],write=false){
 return {name,description,inputSchema:{type:'object',properties:{projectId:uuid,...properties},required:['projectId',...required],additionalProperties:false},annotations:{readOnlyHint:!write,...(write?{destructiveHint:true,idempotentHint:true}:{})}};
}
const page={season:{type:'integer',minimum:1},documentOffset:integer,matchOffset:integer};
export const editorialTools=[
 tool('review_ambiguities','Localiza parlamentos sin personaje válido y bloques importados por revisar. Incluye contexto contiguo. Sigue next hasta null para cubrir la temporada. skipped lista los episodios que no se pudieron leer.',page,['season']),
 tool('search_season','Busca texto literal en una temporada, opcionalmente por personaje. Sigue next hasta null, incluso si una página llega vacía. skipped lista los episodios que no se pudieron leer.',{...page,query:label,characterId:label},['season','query']),
 tool('character_continuity','Localiza evidencia textual por ID de personaje hasta la temporada y episodio indicados inclusive. Incluye episodios numerados de temporadas anteriores. Sigue next hasta null. skipped lista los episodios que no se pudieron leer.',{...page,throughEpisode:integer,characterId:label},['season','throughEpisode','characterId']),
 tool('assign_speaker','Asigna un hablante confirmado a un diálogo o bloque importado. Para un papel sin ficha usa characterId incidental:<identificador> y speakerCue con el rótulo visible. Usa key y base actuales y un requestId estable. En capítulos incorporados envía expectedWorkflowVersion.',{documentId:uuid,key:{type:'string',pattern:'^block:[a-f0-9-]{36}$'},base:integer,characterId:label,speakerCue:{type:'string',minLength:1,maxLength:100},requestId:uuid,expectedWorkflowVersion:integer},['documentId','key','base','characterId','requestId'],true),
 tool('preview_script_revision','Compara una revisión CGS convertida de Word con la revisión compartida por IDs. Consulta todas las páginas antes de importar. Incluye hash y fingerprint de la base.',{documentId:uuid,revisionJson:{type:'string',maxLength:1800000},offset:integer},['documentId','revisionJson']),
 tool('batch_save_status','Comprueba hasta cinco capítulos por ID. saved confirma la pareja publicada; pending indica diferencias; conflict indica bases incompatibles; unknown requiere revisar la causa. Para pending usa save_script con la versión del flujo indicada.',{documentIds:{type:'array',minItems:1,maxItems:5,uniqueItems:true,items:uuid}},['documentIds'])
];
export function offset(value:unknown){
 if(value===undefined)return 0;
 if(typeof value!=='number'||!Number.isSafeInteger(value)||value<0)throw new ApiError(400,'invalid_pagination');
 return value;
}
export function validLabel(value:unknown):string{
 if(typeof value!=='string'||!value.trim()||value.length>250)throw new ApiError(400,'invalid_filter');
 return value.trim();
}
export function eligible(row:any,mode:string,season:number,episode:number){
 if(mode!=='character_continuity')return Number(row.season)===season;
 return Number(row.season)>0&&Number(row.season)<=season&&/^\d+$/.test(String(row.episode))&&
  (Number(row.season)<season||Number(row.episode)<=episode);
}
const fold=(v:string)=>v.normalize('NFC').toLocaleLowerCase('es');
const excerpt=(v:unknown)=>String(v??'').slice(0,350);
function context(block:any){return block?{blockId:block.Id,kind:block.Kind,characterId:block.CharacterId,text:excerpt(block.Text)}:null;}
function possibleDialogue(b:any){
 return b.Kind==='Action'&&/^\s*(?:[¿¡]|[—-]\s+|\([^)]*\)\s*$)/u.test(b.Text??'');
}
export function scan(doc:Script,mode:string,query:string,characterId:string,skip:number,shared:readonly ProjectSpeaker[]=[]){
 const known=scriptCharacterResolver(doc,shared);
 const hits=[];let count=0;
 for(const [index,scene] of doc.Scenes.entries()){
  for(const [i,b] of scene.Blocks.entries()){
   const source=b.SourceLines;
   const knownImportedRole=Array.isArray(source)&&source.length===1&&source[0].Text===b.Text&&
    ['Scene','Transition','ScreenHeader','VisibleLabel','VisibleText','ScreenEnd'].includes(source[0].Style);
   const unresolved=(b.Kind==='Imported'&&!knownImportedRole)||possibleDialogue(b)||b.Kind==='Dialogue'&&known.resolveSpeaker(b).source==='missing';
   const text=String(b.Text??'');
   const match=mode==='review_ambiguities'?unresolved:mode==='character_continuity'?b.CharacterId===characterId:(!characterId||b.CharacterId===characterId)&&fold(text).includes(fold(query));
   if(!match||count++<skip)continue;
   if(hits.length===20)return {hits,more:true};
   const at=mode==='search_season'?Math.max(0,fold(text).indexOf(fold(query))-80):0;
   hits.push({sceneId:scene.Id,startScene:index,heading:scene.Heading,key:'block:'+b.Id,kind:b.Kind,characterId:b.CharacterId,text:excerpt(text.slice(at)),
    ...(mode==='review_ambiguities'?{before:context(scene.Blocks[i-1]),after:context(scene.Blocks[i+1]),sceneCharacters:[...new Set(scene.Blocks.map((v:any)=>v.CharacterId).filter((id:any)=>known.has(id)))].slice(0,30).map(id=>({id,name:known.resolve(id).character?.Name}))}:{})});
  }
 }
 return {hits,more:false};
}
type Elements=Record<string,{value:string;revision:number}>;
export function speakerChange(values:Elements,patch:any){
 const entry=activeElements(values)[patch.key];
 if(!entry||!/^block:[a-f0-9-]{36}$/.test(patch.key)||!Number.isSafeInteger(patch.base)||patch.base<0)throw new ApiError(400,'invalid_changes');
 const b=JSON.parse(entry.value);
 if(!['Dialogue','Imported'].includes(b.Kind)&&!possibleDialogue(b))throw new ApiError(400,'not_a_dialogue_candidate');
 const text=b.Text?.trim()?b.Text:(b.SourceLines??[]).map((line:any)=>line.Text).join('\n');
 if(!text.trim())throw new ApiError(400,'empty_dialogue');
 const changed=b.Kind!=='Dialogue'||b.CharacterId!==patch.characterId;
 const result={...b,Text:b.Text?.trim()?b.Text:text,Kind:'Dialogue',CharacterId:patch.characterId,
  ExportStyle:b.Kind==='Dialogue'?b.ExportStyle:'Dialogue',SpeakerCue:patch.speakerCue??(changed?null:b.SpeakerCue)};
 if(incidentalReference(result.CharacterId)?!incidentalCue(result):patch.speakerCue!==undefined)
  throw new ApiError(400,'invalid_incidental_speaker');
 return [{key:patch.key,base:patch.base,value:JSON.stringify(refreshSourceLines(b,result))}];
}
export function compareRevision(before:Script,after:Script,start:number){
 function entries(doc:Script){
  const map=new Map<string,{location:string;data:any}>();
  for(const [i,s] of doc.Scenes.entries()){
   const {Blocks,...scene}=s;map.set('scene:'+s.Id,{location:String(i+1),data:scene});
   for(const [j,b] of Blocks.entries())map.set('block:'+b.Id,{location:s.Id+'/'+(j+1),data:b});
  }
  return map;
 }
 const old=entries(before),next=entries(after),changes=[];let total=0;
 for(const key of new Set([...old.keys(),...next.keys()])){
  const a=old.get(key),b=next.get(key);
  const fields=[...new Set([...Object.keys(a?.data??{}),...Object.keys(b?.data??{})])].filter(k=>JSON.stringify(a?.data[k])!==JSON.stringify(b?.data[k]));
  if(a&&b&&!fields.length&&a.location===b.location)continue;
  if(total++<start||changes.length>=25)continue;
  const summary=(v:typeof a)=>v?{position:v.location,text:excerpt(v.data.Text??v.data.Heading),characterId:v.data.CharacterId,kind:v.data.Kind}:null;
  changes.push({key,change:!a?'added':!b?'removed':'changed',fields,before:summary(a),after:summary(b)});
 }
 return {total,changes,nextOffset:start+changes.length<total?start+changes.length:null};
}
