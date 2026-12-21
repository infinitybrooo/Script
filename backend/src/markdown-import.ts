import {createHash} from 'node:crypto';
import {ApiError} from './security';
import {availableProjectSpeakers,type ProjectSpeaker} from './script-characters';
import type {Script} from './mcp-documents';
import {defaultStyles,semanticIssues} from './script-patch';
import {headerKind,closes} from './script-visuals';

type Warning={code:string;line:number};
type Ambiguity={cue:string;candidates:{id:string;name:string}[];occurrences:number;firstScene:number};
type Input={markdown:string;current:Script;speakers:readonly ProjectSpeaker[];requestId:string;
 sourceFileName:string;sourceSha256:string;speakerMap?:Record<string,string>};
const key=(s:string)=>s.trim().normalize('NFC').toLocaleLowerCase('es');
const fold=(s:string)=>key(s).normalize('NFD').replace(/\p{M}/gu,'');
const heading=(s:Script)=>key(String(s?.Heading??'')).replace(/^\d+[.)]?\s+/,'').replace(/\s+/g,' ');
const blockKey=(b:Script)=>JSON.stringify([b.Kind,b.CharacterId,b.Text]);

// One row of lengths plus one byte per decision. Bound work before allocation.
function matches(a:Script[],b:Script[],signature:(s:Script)=>string){
 if(a.length*b.length>25000000)throw new ApiError(400,'revision_too_large');
 const left=a.map(signature),right=b.map(signature),width=right.length;
 const decisions=new Uint8Array(left.length*width),row=new Uint16Array(width+1);
 for(let i=left.length-1;i>=0;i--){
  let diagonal=0;
  for(let j=width-1;j>=0;j--){
   const down=row[j],next=row[j+1];
   if(left[i]===right[j]){decisions[i*width+j]=1;row[j]=diagonal+1;}
   else if(next>down){decisions[i*width+j]=2;row[j]=next;}
   diagonal=down;
  }
 }
 const pairs:[number,number][]=[];
 for(let i=0,j=0;i<left.length&&j<width;){
  const step=decisions[i*width+j];
  if(step===1)pairs.push([i++,j++]);else if(step===2)j++;else i++;
 }
 return pairs;
}

export function assignRevisionIds(doc:Script,current:Script,requestId?:string,markdown=false){
 const old:Script[]=current.Scenes,scenes:Script[]=doc.Scenes;
 if(scenes.length>500)throw new ApiError(400,'invalid_revision');
 const used=new Set<string>([current.Id]),reserved=new Set<string>();
 for(const scene of old){used.add(scene.Id);for(const b of scene.Blocks)used.add(b.Id);}
 for(const s of scenes){
  if(s?.Id)reserved.add(s.Id);
  if(Array.isArray(s?.Blocks))for(const b of s.Blocks)if(b?.Id)reserved.add(b.Id);
 }
 function fresh(i:number,j:number,prior?:string){
  for(let n=0;;n++){
   const seed=[requestId,current.Id,i,j].join(':')+(n?':'+n:'');
   const h=createHash('sha256').update(seed).digest('hex');
   const id=requestId?h.slice(0,8)+'-'+h.slice(8,12)+'-4'+h.slice(13,16)+'-'+
    (8|(parseInt(h[16],16)&3)).toString(16)+h.slice(17,20)+'-'+h.slice(20,32):crypto.randomUUID();
   if(!reserved.has(id)&&(!used.has(id)||(!markdown&&id===prior))){reserved.add(id);return id;}
  }
 }
 const aligned=new Map(matches(old,scenes,heading).map(([a,b])=>[b,old[a]]));
 // A unique block transferred elsewhere is not an in-place rewrite of either neighbour.
 function uniqueLocations(list:Script[]){
  const map=new Map<string,Script|null>();
  for(const scene of list)for(const b of scene.Blocks){
   const k=blockKey(b);map.set(k,map.has(k)?null:scene);
  }
  return map;
 }
 const origins=markdown?uniqueLocations(old):null,destinations=markdown?uniqueLocations(scenes):null;
 let scenesKept=0,blocksKept=0,total=0;
 scenes.forEach((scene,i)=>{
  if(!scene||typeof scene!=='object'||!Array.isArray(scene.Blocks))return;
  const prev=aligned.get(i);
  if(scene.Id===undefined){
   if(prev&&!reserved.has(prev.Id)){scene.Id=prev.Id;reserved.add(prev.Id);scenesKept++;}
   else scene.Id=fresh(i,-1);
  }
  const blocks:Script[]=scene.Blocks;
  total+=blocks.length;
  if(total>5000)throw new ApiError(400,'revision_too_large');
  if(markdown&&prev){
   if(prev.DisplayNumber!=null)scene.DisplayNumber=prev.DisplayNumber;
   scene.SourceHeading=prev.Heading===scene.Heading?prev.SourceHeading??null:null;
   const prior:Script[]=prev.Blocks;
   let x=0,y=0;
   for(const [a,b] of [...matches(prior,blocks,blockKey),[prior.length,blocks.length]]){
    if(a-x===b-y&&prior.slice(x,a).every((v,k)=>v.Kind===blocks[y+k].Kind)){
     while(x<a){
      const from=origins?.get(blockKey(blocks[y])),to=destinations?.get(blockKey(prior[x]));
      if((!from||from===prev)&&(!to||to===scene))blocks[y].Id=prior[x].Id;
      x++;y++;
     }
    }
    if(b<blocks.length)blocks[b].Id=prior[a].Id;
    x=a+1;y=b+1;
   }
  }
  blocks.forEach((block,j)=>{
   if(!block||typeof block!=='object')return;
   if(block.Id===undefined)block.Id=fresh(i,j,prev?.Blocks[j]?.Id);
   else blocksKept++;
  });
 });
 return {scenesKept,scenesNew:scenes.length-scenesKept,scenesRetired:old.length-scenesKept,
  blocksKept,blocksNew:total-blocksKept,blocksRetired:old.reduce((n,s)=>n+s.Blocks.length,0)-blocksKept};
}

function speakerResolver(input:Input){
 const available=availableProjectSpeakers(input.current,input.speakers);
 const ids=new Set(available.map(s=>s.Id)),names=new Map<string,Map<string,ProjectSpeaker>>();
 const forced=new Map<string,string>(),resolved=new Set<string>();
 const ambiguous=new Map<string,Ambiguity>(),incidental=new Map<string,{cue:string;id:string;count:number}>();
 for(const p of available){
  let aliases:unknown;
  try{aliases=JSON.parse(p.ProfileFields?.aliases??'[]');}catch{aliases=[];}
  for(const label of [p.Name,p.FullName,...(Array.isArray(aliases)?aliases:[])]){
   if(typeof label!=='string'||!label.trim())continue;
   const k=key(label),bucket=names.get(k)??new Map();
   bucket.set(p.Id,p);names.set(k,bucket);
  }
 }
 for(const [cue,id] of Object.entries(input.speakerMap??{})){
  if(!key(cue)||forced.has(key(cue))||id!=='incidental'&&!ids.has(id))throw new ApiError(400,'invalid_speaker_map');
  forced.set(key(cue),id);
 }
 function resolve(cue:string,scene:number){
  const k=key(cue),override=forced.get(k),list=[...(names.get(k)?.values()??[])];
  if(!override&&list.length>1){
   const issue=ambiguous.get(k)??{cue,candidates:list.map(p=>({id:p.Id,name:p.Name})),occurrences:0,firstScene:scene};
   issue.occurrences++;ambiguous.set(k,issue);
   return null;
  }
  const id=override??list[0]?.Id;
  if(id&&id!=='incidental'){resolved.add(id);return {CharacterId:id,SpeakerCue:null};}
  const slug=fold(cue).replace(/[^a-z0-9]+/g,'-').replace(/^-|-$/g,'');
  const item=incidental.get(k)??{cue,id:'incidental:'+slug,count:0};
  item.count++;incidental.set(k,item);
  return {CharacterId:item.id,SpeakerCue:cue};
 }
 return {ids,resolve,known:(s:string)=>names.has(key(s))||forced.has(key(s)),
  report:()=>({resolved:resolved.size,incidental:[...incidental.values()],ambiguous:[...ambiguous.values()]})};
}

const modes:Record<string,string>={vo:'VoiceOver',os:'OffScreen',off:'OffScreen',telefono:'Phone',portelefono:'Phone',
 phone:'Phone',pensamiento:'AudibleThought',pensamientoaudible:'AudibleThought',cantando:'Singing',canto:'Singing',mensajeescrito:'Written'};
function speakerLabel(text:string){
 let cue=text.replace(/:$/,'').trim(),Mode='Spoken';
 while(true){
  const suffix=cue.match(/\s*\(([^()]+)\)$/);
  if(!suffix)break;
  const name=fold(suffix[1]).replace(/[. ’']/g,'');
  if(Object.hasOwn(modes,name))Mode=modes[name];
  else if(!['cont','contd'].includes(name))break;
  cue=cue.slice(0,suffix.index).trim();
 }
 return {cue,Mode};
}
const sceneHeading=/^(?:\d+[.)]?\s+)?(?:INT\.?\/EXT\.?|EXT\.?\/INT\.?|INT\.|EXT\.|I\/E\.?)\s+/i;
function structural(t:string){
 const label=fold(t);
 if(/^montaje\b/.test(label))return 'Montage';
 if(/^(?:flashback\b|flashes\b|flash:)/.test(label))return 'Flashback';
 if(/^regreso\b.*\bpresente\b/.test(label))return 'ReturnToPresent';
 if(/^(?:bajo el agua|escena postcreditos)\b/.test(label))return 'SecondaryHeading';
 if(/^(?:corte a|fundido a|disolvencia a|corte directo a)\b/.test(label))return 'Transition';
 return '';
}

export function convertMarkdownRevision(input:Input){
 const {markdown,current,sourceFileName,sourceSha256,requestId}=input;
 if(/[\u0000-\u0008\u000B\u000C\u000E-\u001F\uFFFE\uFFFF\uD800-\uDFFF]/u.test(markdown))throw new ApiError(400,'invalid_text');
 const warnings:Warning[]=[],speakers=speakerResolver(input),scenes:Script[]=[];
 const raw=markdown.replace(/\r\n?/g,'\n'),lines=raw.replace(/<!--[\s\S]*?-->/g,m=>m.replace(/[^\n]/g,'')).split('\n');
 const clean=lines.map(line=>line.trim().replace(/^#{1,6}\s+/,'').replace(/^(?:---+|\*\*\*+)$/,'')
  .replace(/^\*\*(.+)\*\*$/,'$1').replace(/^_(.+)_$/,'$1').trim());
 let scene:Script|undefined;
 function add(Kind:string,Text:string,extra:Script={}){
  if(!scene)throw new ApiError(400,'scene_heading_required');
  const block={Kind,Text,Mode:'Spoken',CharacterId:null,SpeakerCue:null,Cue:'',Parenthetical:'',
   SourceLines:null,ExportStyle:defaultStyles[Kind]??'Action',...extra};
  if(semanticIssues(block,speakers.ids).length)throw new ApiError(400,'invalid_blocks');
  scene.Blocks.push(block);
 }
 function labelAt(i:number){
  if(!clean[i]||!clean[i+1]||boundary(clean[i+1]))return false;
  const {cue}=speakerLabel(clean[i]);
  return speakers.known(cue)||(/^[\p{Lu}\p{M}\d][\p{Lu}\p{M}\d .’'_-]*$/u.test(cue)&&!cue.endsWith('.'));
 }
 function boundary(t:string){
  return !t||sceneHeading.test(t)||!!structural(t)||!!headerKind(t)||closes('Screen',t)||closes('Hud',t)||closes('Subjective',t);
 }
 for(let i=0;i<clean.length;){
  const line=i+1,t=clean[i++];
  if(!t)continue;
  if(sceneHeading.test(t)){
   scene={Heading:t,SourceHeading:null,Blocks:[]};scenes.push(scene);continue;
  }
  if(!scene&&(/^#/.test(lines[line-1].trim())||/^(?:título|episodio|temporada):/i.test(t))){
   const field=t.split(':',1)[0].toLowerCase(),value=t.replace(/^(?:título|episodio|temporada):\s*/i,'');
   if(value!==String(field==='episodio'?current.Episode:field==='temporada'?current.Season:current.Title))warnings.push({code:'identity_differs_ignored',line});
   continue;
  }
  const kind=structural(t);
  if(kind){add(kind,t);continue;}
  if(closes('Screen',t)||closes('Hud',t)||closes('Subjective',t)){
   warnings.push({code:'unrecognized_line',line});add('Action',t);continue;
  }
  const letter=t.match(/^(?:INSERTO(?: DE OBJETO)?\s*[:—-]?\s*)?CARTA DE (.+?)\s*:?\s*$/i);
  const visual=letter?'ObjectText':headerKind(t);
  if(visual){
   if(letter)add('InsertShot',t);
   const inline=!letter?t.match(/^([^:]+):\s*(.+)$/):null;
   const content:string[]=inline?[inline[2]]:[];
   while(i<clean.length&&!boundary(clean[i])&&!labelAt(i))content.push(clean[i++]);
   if(i<clean.length&&closes(visual,clean[i]))i++;
   const cue=letter?'Carta de '+letter[1]:/tel[eé]fono/i.test(t)?'Teléfono':inline?.[1]??t;
   if(content.length)add(visual,content.join('\n'),{Cue:cue});
   else if(!letter){warnings.push({code:'unrecognized_line',line});add('Action',t);}
   continue;
  }
  const {cue,Mode}=speakerLabel(t);
  const isLabel=labelAt(i-1);
  if(isLabel&&i<clean.length&&!boundary(clean[i])){
   const parenthetical=clean[i].match(/^\((.+)\)$/);
   if(parenthetical)i++;
   const speech:string[]=[];
   while(i<clean.length&&!boundary(clean[i])&&(!speech.length||!labelAt(i)))speech.push(clean[i++]);
   if(speech.length){
    const person=speakers.resolve(cue,scenes.length);
    if(person)add('Dialogue',speech.join('\n'),{...person,Mode,Parenthetical:parenthetical?.[1]??''});
    continue;
   }
   if(parenthetical)i--;
  }
  if(isLabel||speakers.known(cue)||/^(?:[<>\[{\]]|#{1,6}\s)/.test(lines[line-1].trim()))warnings.push({code:'unrecognized_line',line});
  const action=[t];
  while(i<clean.length&&!boundary(clean[i])&&!labelAt(i))action.push(clean[i++]);
  add('Action',action.join('\n'));
 }
 if(!scenes.length)throw new ApiError(400,'invalid_scenes');
 const document:Script={SchemaVersion:current.SchemaVersion,Id:current.Id,Identity:structuredClone(current.Identity),Title:current.Title,
  Season:current.Season,Episode:current.Episode,Authors:current.Authors,SceneNumberOffset:current.SceneNumberOffset??0,
  Characters:[],Scenes:scenes,Status:current.Status??'',SourceFileName:sourceFileName,SourceSha256:sourceSha256,
  SourceParagraphs:raw.split('\n').filter(l=>l.trim()).length,ImportWarnings:warnings.slice(0,200).map(w=>JSON.stringify(w))};
 const ids=assignRevisionIds(document,current,requestId,true),report=speakers.report();
 const groups=new Map<string,{code:string;count:number;examples:{line:number}[]}>();
 for(const {code,line} of warnings){
  const group=groups.get(code)??{code,count:0,examples:[] as {line:number}[]};
  group.count++;if(group.examples.length<5)group.examples.push({line});groups.set(code,group);
 }
 return {document,warnings,ambiguities:report.ambiguous,stats:{scenes:scenes.length,blocks:ids.blocksKept+ids.blocksNew,ids,
  speakers:report,warnings:{total:warnings.length,byCode:[...groups.values()]}}};
}
