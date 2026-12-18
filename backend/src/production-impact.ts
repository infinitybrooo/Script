import {index} from './scene-index';
import type {compareScenes} from './scene-reviews';
import type {Elements} from './script-model';
import {hash} from './security';
import {hasDialogue} from './script-statistics';

type Block=Record<string,unknown>;
type Location={number?:string;sceneIndex?:number;scene:string;index:number;block:Block};
export type AffectedScene=ReturnType<typeof compareScenes>[number];
export type TakeEvidence={blockId:string;performanceKey:string};
type Fact='added'|'removed'|'moved'|'modified'|'became_dialogue'|'ceased_dialogue';
export type ImpactChange={
 blockId:string;before:Location|null;after:Location|null;facts:Fact[];characters:string[];
 beforeKey:string|null;afterKey:string|null;source:'milestones'|'take';suggestion:string;
};
export type ImpactReport={scenes:AffectedScene[];changes:ImpactChange[];characters:string[]};

const fields=['Kind','CharacterId','SpeakerCue','Mode','Text','Parenthetical','Cue'];
function normalized(block:Block,field:string){
 const value=block[field];
 return value==null||value===''?(field==='Mode'?'Spoken':''):value;
}
export function performanceKey(block:Block):Promise<string>{
 return hash(JSON.stringify(fields.map(field=>normalized(block,field))));
}

function voiced(block?:Block){
 return !!block&&hasDialogue(block)&&block.Mode!=='Written';
}

type Change=Omit<ImpactChange,'beforeKey'|'afterKey'>;

// Las páginas consumen filas bajo demanda, sin calcular claves de toma que no utilizan.
export function* impactRows(before:Elements,after:Elements,characterId?:string):Generator<Change>{
 const aIndex=index(before),bIndex=index(after);
 const previous=aIndex.blocks,current=bIndex.blocks,last=new Map<string,number>();
 function locate(location:Location|undefined,snapshot:typeof aIndex){
  if(!location)return null;
  const scene=snapshot.scenes.get(location.scene)!;
  return {...location,number:scene.number,sceneIndex:scene.index};
 }
 for(const blockId of new Set([...current.keys(),...previous.keys()])){
  const old=previous.get(blockId),next=current.get(blockId);
  const a=old?.block,b=next?.block,facts:Fact[]=[];
  if(!old)facts.push('added');
  else if(!next)facts.push('removed');
  else{
   if(old.scene!==next.scene)facts.push('moved');
   else{
    // Ignore shifts caused by insertions and removals, as in compareScenes.
    if((last.get(next.scene)??-1)>old.index)facts.push('moved');
    last.set(next.scene,old.index);
   }
   if([...fields,'ExportStyle','VisualHeader','VisualEnd','VisualLabel'].some(k=>normalized(old.block,k)!==normalized(next.block,k)))facts.push('modified');
   if(a?.Kind!==b?.Kind){
    if(a?.Kind==='Dialogue')facts.push('ceased_dialogue');
    if(b?.Kind==='Dialogue')facts.push('became_dialogue');
   }
  }
  if(!facts.length)continue;
  const characters=[...new Set([a,b].filter(v=>v?.Kind==='Dialogue').map(v=>v?.CharacterId)
   .filter((id):id is string=>typeof id==='string'&&!!id.trim()))];
  if(characterId!==undefined&&!characters.includes(characterId))continue;
  let suggestion='Sin nueva toma';
  if(voiced(a)&&!voiced(b))suggestion='Retirar voz';
  else if(voiced(b)){
   if(!voiced(a)||a?.CharacterId!==b?.CharacterId)suggestion='Grabar';
   else if(fields.some(k=>normalized(a!,k)!==normalized(b!,k)))suggestion='Regrabación sin confirmar';
  }
  yield {blockId,before:locate(old,aIndex),after:locate(next,bIndex),facts,characters,source:'milestones',suggestion};
 }
}

export function projectImpact(change:Change,compact:boolean):Change{
 function side(location:Location|null,against?:Block){
  if(!location)return null;
  const block:Block={};
  for(const field of fields){
   const value=normalized(location.block,field);
   if(!against||value!==normalized(against,field))block[field]=value;
  }
  return {...location,block};
 }
 return {...change,before:side(change.before,compact?change.after?.block:undefined),after:side(change.after)};
}

export async function productionImpact(before:Elements,after:Elements,scenes:AffectedScene[],evidence:TakeEvidence[]=[]):Promise<ImpactReport>{
 const changes:ImpactChange[]=[];
 const takes=new Set(evidence.map(e=>JSON.stringify([e.blockId,e.performanceKey])));
 for(const change of impactRows(before,after)){
  const beforeKey=change.before?await performanceKey(change.before.block):null;
  const afterKey=change.after?await performanceKey(change.after.block):null;
  const confirmed=voiced(change.after?.block)&&takes.has(JSON.stringify([change.blockId,afterKey]));
  changes.push({...change,beforeKey,afterKey,source:confirmed?'take':'milestones',
   suggestion:confirmed?'Sin nueva toma':change.suggestion});
 }
 return {scenes,changes,characters:[...new Set(changes.flatMap(c=>c.characters))]};
}
