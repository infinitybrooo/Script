import {incidentalCue,incidentalReference,incidentalProfile} from './incidental-speaker';
import {createHash} from 'node:crypto';
import roster from '../../app/Characters.json';
import type {Script} from './mcp-documents';

export type Character = {Id:string;Name:string;FullName?:string;ProfileFields?:Record<string,string>};
export type ProjectSpeaker = Character & {archived:boolean;incidental?:boolean};
export type CharacterSource = 'local'|'global'|'bible'|'legacy'|'incidental'|'missing';
const cheatguys='c4ea7001-11f1-4111-8111-000000000001';
const studioRoster:Character[]=roster.map(profile=>({Id:profile.Id,Name:profile.Name,FullName:profile.FullName,
 ...(incidentalProfile(profile)?{ProfileFields:{hierarchy:'Incidental'}}:{ProfileFields:undefined})}));
const imported=/^imported:([a-f0-9]{12})$/i;
const portable=/^(?:imported|bible):[a-f0-9]{12}$/i;
const compatibleId=(id:string)=>portable.test(id)?id.toLowerCase():id;
const aliasKey=(id:string)=>id.trim().normalize('NFC').toLowerCase();

function aliases(character:Character):string[]{
 try{
  const items:unknown=JSON.parse(character.ProfileFields?.aliases??'[]');
  return Array.isArray(items)?items.filter((value):value is string=>typeof value==='string'&&!!value.trim()):[];
 }catch{return [];}
}

export function projectCharacters(project:unknown):readonly Character[]{
 return project===cheatguys?studioRoster:[];
}

// Word's native importer hashes the bare cue, with age and delivery modifiers removed.
export function inheritedCharacters(doc:Script){
 const result=new Map<string,Character>(),checked=new Set<string>(),labels=new Map<string,string>();
 for(const scene of doc.Scenes)for(const block of scene.Blocks){
  if(typeof block.CharacterId!=='string'||!imported.test(block.CharacterId))continue;
  const cue=block.SpeakerCue??(Array.isArray(block.SourceLines)?block.SourceLines.find((line:any)=>line?.Style==='Character')?.Text:undefined);
  if(typeof cue!=='string'||cue.length>2000)continue;
  const name=cue.replace(/\s*\([^)]*\)\s*$/,'').trim().replace(/\s+(NIÑA|NIÑO|JOVEN)$/i,'');
  const key=compatibleId(block.CharacterId),verification=key+'\0'+name;
  if(!name||checked.has(verification))continue;
  checked.add(verification);
  if(!labels.has(name))labels.set(name,'imported:'+createHash('sha256').update(name,'utf8').digest('hex').slice(0,12));
  if(labels.get(name)===key)result.set(key,{Id:block.CharacterId,Name:name});
 }
 return result;
}

export function characterResolver(local:readonly Character[],project:unknown,legacy:ReadonlyMap<string,Character>=new Map(),shared:readonly Character[]=[]){
 const exact=new Map<string,{character:Character;source:CharacterSource}>(),compatible=new Map<string,Character>(),byAlias=new Map<string,Map<string,Character>>();
 for(const character of projectCharacters(project))exact.set(character.Id,{character,source:character.Id.startsWith('bible:')?'bible':'global'});
 for(const character of local)exact.set(character.Id,{character,source:'local'});
 for(const character of shared)exact.set(character.Id,{character,source:'global'});
 for(const {character} of exact.values()){
  if(portable.test(character.Id))compatible.set(compatibleId(character.Id),character);
  for(const alias of aliases(character)){
   const key=aliasKey(alias);
   if(!byAlias.has(key))byAlias.set(key,new Map());
   byAlias.get(key)!.set(character.Id,character);
  }
 }
 const resolve=(id:unknown):{source:CharacterSource;character?:Character}=>{
  if(typeof id!=='string'||!id||incidentalReference(id))return {source:'missing'};
  const entry=exact.get(id);
  if(entry)return entry;
  const matched=byAlias.get(aliasKey(id));
  if(matched&&matched.size>1)return {source:'missing'};
  const inherited=compatible.get(compatibleId(id))??matched?.values().next().value??legacy.get(compatibleId(id));
  return inherited?{source:'legacy',character:inherited}:{source:'missing'};
 };
 const resolveSpeaker=(block:{Kind?:unknown;CharacterId?:unknown;SpeakerCue?:unknown}):{source:CharacterSource;character?:Character}=>{
  const name=incidentalCue(block);
  return name?{source:'incidental',character:{Id:block.CharacterId as string,Name:name}}:resolve(block.CharacterId);
 };
 return {resolve,resolveSpeaker,has:(id:unknown)=>resolve(id).source!=='missing',catalog:()=>[...exact.values()]};
}

export function scriptCharacterResolver(doc:Script,shared:readonly ProjectSpeaker[]=[]){
 return characterResolver(doc.Characters??[],doc.Identity?.ProjectId,inheritedCharacters(doc),availableProjectSpeakers(doc,shared));

}

export function availableProjectSpeakers(doc:Script,shared:readonly ProjectSpeaker[],includeActive=true){
 const used=new Set(doc.Scenes.flatMap((scene:any)=>scene.Blocks.map((block:any)=>block.CharacterId)));
 return shared.filter(character=>used.has(character.Id)||(includeActive&&!character.archived&&!character.incidental));
}

// Create a view for rendering. The original Characters and screenplay remain byte-for-byte intact.
export function scriptForRendering(doc:Script,shared:readonly ProjectSpeaker[]){
 const preferred=availableProjectSpeakers(doc,shared,false);
 if(!preferred.length)return doc;
 const sharedIds=new Set(preferred.map(character=>character.Id));
 return {...doc,Characters:[...preferred,...(doc.Characters??[]).filter((character:Character)=>!sharedIds.has(character.Id))]};
}
