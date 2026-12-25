import {singletonKeys,type Elements} from './script-model';
export function activeElements(elements:Elements):Elements{
 const selected:Elements={};
 // The room holds the cast only once somebody edits it there.
 for(const key of singletonKeys)if(key!=='characters'||elements[key])selected[key]=elements[key]!;
 const layout=JSON.parse(elements.layout!.value) as {Id:string;Blocks:string[]}[];
 for(const scene of layout){selected['scene:'+scene.Id]=elements['scene:'+scene.Id]!;for(const id of scene.Blocks)selected['block:'+id]=elements['block:'+id]!;}
 if(Object.values(selected).some(v=>!v))throw new Error('Incomplete shared structure');return selected;
}
function canonical(value:unknown,depth=0):string{if(depth>24)throw new Error('Deep input');if(Array.isArray(value))return '['+value.map(v=>canonical(v,depth+1)).join(',')+']';if(value&&typeof value==='object')return '{'+Object.entries(value).sort(([a],[b])=>a.localeCompare(b,'en')).map(([k,v])=>JSON.stringify(k)+':'+canonical(v,depth+1)).join(',')+'}';return JSON.stringify(value);}
// Character defaults written by app/Core/ScriptModel.cs. Profiles saved by other tools may omit them.
const profileDefaults={Id:'',Name:'',FullName:'',VoiceT1:'',SourceUrl:'',BibleProfile:'',WorkingProfile:'',Notes:'',AccentColor:'#BCA9DC',ReferenceImageBase64:null,ProfileFields:{},Favorite:false};
function profiles(value:unknown){return Array.isArray(value)?value.map(c=>c&&typeof c==='object'&&!Array.isArray(c)?{...profileDefaults,...c}:c):value;}
export function matchesSharedDocument(raw:string,elements:Elements,project:string,id:string):boolean{
 try{
  const doc=JSON.parse(raw);if(doc.Id!==id||doc.Identity?.ProjectId!==project)return false;
  const values:Record<string,unknown>={metadata:{Title:doc.Title,Authors:doc.Authors,Season:doc.Season,Episode:doc.Episode,SceneNumberOffset:doc.SceneNumberOffset},layout:doc.Scenes.map((s:any)=>({Id:s.Id,Blocks:s.Blocks.map((b:any)=>b.Id)}))};
  for(const scene of doc.Scenes){values['scene:'+scene.Id]={Heading:scene.Heading,SourceHeading:scene.SourceHeading??null,...(scene.DisplayNumber==null?{}:{DisplayNumber:scene.DisplayNumber})};for(const block of scene.Blocks)values['block:'+block.Id]=block;}
  const active=activeElements(elements);if(active.characters)values.characters=doc.Characters;const comparable=(key:string,value:unknown)=>canonical(key==='characters'?profiles(value):value);
  return Object.keys(values).length===Object.keys(active).length&&Object.entries(values).every(([key,value])=>active[key]&&comparable(key,value)===comparable(key,JSON.parse(active[key]!.value)));
 }catch{return false;}
}
export async function fingerprintElements(elements:Elements){
 elements=activeElements(elements);
 const text=Object.keys(elements).sort().map(key=>`${key.length}:${key}${elements[key]!.value.length}:${elements[key]!.value}`).join('');
 return Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(text)))).map(n=>n.toString(16).padStart(2,'0')).join('');
}
// Installed apps (Windows 1.15.1, Android 0.13.0) leave the cast out of their fingerprint. The whole document,
// profiles included, is still compared, and only the official fingerprint is returned to be stored.
export async function publicationFingerprint(raw:string,elements:Elements,project:string,id:string,offered:string):Promise<string|null>{
 if(!matchesSharedDocument(raw,elements,project,id))return null;
 const official=await fingerprintElements(elements);
 if(offered===official)return official;
 const {characters,...legacy}=elements;
 return characters&&offered===await fingerprintElements(legacy)?official:null;
}
