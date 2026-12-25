export type Element={value:string;revision:number};
export type Elements=Record<string,Element>;
// Shared with drive-checkpoint.ts and app/Core/SharedScript.cs.
export const singletonKeys=['metadata','layout','characters'] as const;
const elementKey=new RegExp(`^(${singletonKeys.join('|')}|scene:[a-f0-9-]{36}|block:[a-f0-9-]{36})$`);
// Layout holds every scene/block ID; production episodes exceed 60k here.
// Keep the per-block limit and the 5 MB transport limit unchanged.
export function validateElements(values:unknown):values is Record<string,string>{return !!values&&typeof values==='object'&&!Array.isArray(values)&&Object.keys(values).length<=5000&&Object.entries(values).every(([key,v])=>elementKey.test(key)&&typeof v==='string'&&v.length<=(key==='layout'?500000:key==='characters'?1000000:60000));}
export function applyElements(state:Elements,changes:any):{status:string;next:Elements}{
 if(!Array.isArray(changes)||changes.length<1||changes.length>500||new Set(changes.map(c=>c?.key)).size!==changes.length||changes.some(c=>!c||!validateElements({[c.key]:c.value})||!Number.isSafeInteger(c.base)||c.base<0))return {status:'invalid',next:state};
 if(changes.some(c=>(state[c.key]?.revision??0)!==c.base))return {status:'conflict',next:state};const next={...state};for(const c of changes)next[c.key]={value:c.value,revision:c.base+1};return {status:'accepted',next};
}
