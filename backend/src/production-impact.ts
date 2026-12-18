import {index,type compareScenes} from './scene-reviews';
import type {Elements} from './script-model';
import {hash} from './security';
import {hasDialogue} from './script-statistics';

type Block=Record<string,unknown>;
type Location={scene:string;index:number;block:Block};
export type AffectedScene=ReturnType<typeof compareScenes>[number];
export type TakeEvidence={blockId:string;performanceKey:string};
type Fact='added'|'removed'|'moved'|'modified'|'became_dialogue'|'ceased_dialogue';
export type ImpactChange={
 blockId:string;before:Location|null;after:Location|null;facts:Fact[];characters:string[];
 beforeKey:string|null;afterKey:string|null;source:'milestones'|'take';suggestion:string;
};
export type ImpactReport={scenes:AffectedScene[];changes:ImpactChange[];characters:string[]};

const fields=['Kind','CharacterId','SpeakerCue','Mode','Text','Parenthetical','Cue'];
export function performanceKey(block:Block):Promise<string>{
 return hash(JSON.stringify(fields.map(field=>block[field]??null)));
}

function voiced(block?:Block){
 return !!block&&hasDialogue(block)&&block.Mode!=='Written';
}

export async function productionImpact(before:Elements,after:Elements,scenes:AffectedScene[],evidence:TakeEvidence[]=[]):Promise<ImpactReport>{
 const previous=index(before).blocks,current=index(after).blocks;
 const changes:ImpactChange[]=[],last=new Map<string,number>();
 const takes=new Set(evidence.map(e=>JSON.stringify([e.blockId,e.performanceKey])));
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
   if([...fields,'ExportStyle','VisualHeader','VisualEnd','VisualLabel'].some(k=>old.block[k]!==next.block[k]))facts.push('modified');
   if(a?.Kind!==b?.Kind){
    if(a?.Kind==='Dialogue')facts.push('ceased_dialogue');
    if(b?.Kind==='Dialogue')facts.push('became_dialogue');
   }
  }
  if(!facts.length)continue;
  const characters=[...new Set([a,b].filter(v=>v?.Kind==='Dialogue').map(v=>v?.CharacterId)
   .filter((id):id is string=>typeof id==='string'&&!!id.trim()))];
  const beforeKey=a?await performanceKey(a):null,afterKey=b?await performanceKey(b):null;
  const confirmed=voiced(b)&&takes.has(JSON.stringify([blockId,afterKey]));
  let suggestion='Sin nueva toma';
  if(voiced(a)&&!voiced(b))suggestion='Retirar voz';
  else if(voiced(b)&&!confirmed){
   if(!voiced(a)||a?.CharacterId!==b?.CharacterId)suggestion='Grabar';
   else if(beforeKey!==afterKey)suggestion='Regrabación sin confirmar';
  }
  changes.push({blockId,before:old??null,after:next??null,facts,characters,beforeKey,afterKey,
   source:confirmed?'take':'milestones',suggestion});
 }
 return {scenes,changes,characters:[...new Set(changes.flatMap(c=>c.characters))]};
}
