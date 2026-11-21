import type {Elements} from './script-model';
export function activeElements(elements:Elements):Elements{
 const selected:Elements={metadata:elements.metadata!,layout:elements.layout!};
 if(elements.characters)selected.characters=elements.characters;
 const layout=JSON.parse(elements.layout!.value) as {Id:string;Blocks:string[]}[];
 for(const scene of layout){selected['scene:'+scene.Id]=elements['scene:'+scene.Id]!;for(const id of scene.Blocks)selected['block:'+id]=elements['block:'+id]!;}
 if(Object.values(selected).some(v=>!v))throw new Error('Incomplete shared structure');return selected;
}
function canonical(value:unknown,depth=0):string{if(depth>24)throw new Error('Deep input');if(Array.isArray(value))return '['+value.map(v=>canonical(v,depth+1)).join(',')+']';if(value&&typeof value==='object')return '{'+Object.entries(value).sort(([a],[b])=>a.localeCompare(b,'en')).map(([k,v])=>JSON.stringify(k)+':'+canonical(v,depth+1)).join(',')+'}';return JSON.stringify(value);}
export function matchesSharedDocument(raw:string,elements:Elements,project:string,id:string):boolean{
 try{
  const doc=JSON.parse(raw);if(doc.Id!==id||doc.Identity?.ProjectId!==project)return false;
  const values:Record<string,unknown>={metadata:{Title:doc.Title,Authors:doc.Authors,Season:doc.Season,Episode:doc.Episode,SceneNumberOffset:doc.SceneNumberOffset},layout:doc.Scenes.map((s:any)=>({Id:s.Id,Blocks:s.Blocks.map((b:any)=>b.Id)}))};
  for(const scene of doc.Scenes){values['scene:'+scene.Id]={Heading:scene.Heading,SourceHeading:scene.SourceHeading??null,...(scene.DisplayNumber==null?{}:{DisplayNumber:scene.DisplayNumber})};for(const block of scene.Blocks)values['block:'+block.Id]=block;}
  const active=activeElements(elements);if(active.characters)values.characters=doc.Characters;return Object.keys(values).length===Object.keys(active).length&&Object.entries(values).every(([key,value])=>active[key]&&canonical(value)===canonical(JSON.parse(active[key]!.value)));
 }catch{return false;}
}
export async function fingerprintElements(elements:Elements){
 elements=activeElements(elements);
 const text=Object.keys(elements).sort().map(key=>`${key.length}:${key}${elements[key]!.value.length}:${elements[key]!.value}`).join('');
 return Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(text)))).map(n=>n.toString(16).padStart(2,'0')).join('');
}
