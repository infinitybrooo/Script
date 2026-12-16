import {incidentalCue,incidentalLabel} from './incidental-speaker';
import {zipSync,strToU8} from 'fflate';
import {ApiError} from './security';
import {refreshSourceLines} from './source-lines';
import {scriptCharacterResolver} from './script-characters';
import {activeElements} from './drive-checkpoint';

// Source of truth is the native SchemaVersion=5 document, with IDs left untouched.
export type Script=Record<string,any>;
export function scriptElements(doc:Script):Record<string,string>{
 const values:Record<string,string>={metadata:JSON.stringify({Title:doc.Title,Authors:doc.Authors,Season:doc.Season,Episode:doc.Episode,SceneNumberOffset:doc.SceneNumberOffset??0}),layout:JSON.stringify(doc.Scenes.map((s:any)=>({Id:s.Id,Blocks:s.Blocks.map((b:any)=>b.Id)})))};
 for(const s of doc.Scenes){values['scene:'+s.Id]=JSON.stringify({Heading:s.Heading,SourceHeading:s.SourceHeading??null,...(s.DisplayNumber==null?{}:{DisplayNumber:s.DisplayNumber})});for(const b of s.Blocks)values['block:'+b.Id]=JSON.stringify(b);}return values;
}
export function applyScript(source:Script,values:Record<string,{value:string;revision:number}>):Script{
 if(!Object.keys(values).length)return structuredClone(source);
 const active=activeElements(values),meta=JSON.parse(active.metadata!.value),layout=JSON.parse(active.layout!.value);
 // Scenes are reconstructed below; cloning their old contents doubles the work.
 const result={...structuredClone({...source,Scenes:[]}),...meta};if(result.Identity){result.Identity.Season=result.Identity.Season==null?null:result.Season;result.Identity.Episode=result.Episode;}
 if(active.characters)result.Characters=JSON.parse(active.characters.value);
 result.Scenes=layout.map((s:any)=>({Id:s.Id,...JSON.parse(active['scene:'+s.Id]!.value),Blocks:s.Blocks.map((id:string)=>JSON.parse(active['block:'+id]!.value))}));return result;
}
export const editFields=['Text','Parenthetical','Cue'] as const;
/** Project just the requested scenes. Do not parse all blocks before slicing. */
export function readScenes(values:Record<string,{value:string;revision:number}>,start:number,count:number){
 const layout=JSON.parse(values.layout!.value) as {Id:string;Blocks:string[]}[];
 return {totalScenes:layout.length,scenes:layout.slice(start,start+count).map(s=>({Id:s.Id,...JSON.parse(values['scene:'+s.Id]!.value),key:'scene:'+s.Id,base:values['scene:'+s.Id]!.revision,Blocks:s.Blocks.map(id=>{const entry=values['block:'+id]!;return {...JSON.parse(entry.value),key:'block:'+id,base:entry.revision};})}))};
}
// Stable request identity uses the caller's patch, never fields from current state.
export function patchIdentity(kind:string,patches:unknown){
 function sorted(v:any):any{if(Array.isArray(v))return v.map(sorted);if(v&&typeof v==='object')return Object.fromEntries(Object.keys(v).sort().map(k=>[k,sorted(v[k])]));return v;}
 return JSON.stringify({kind,patches:sorted(patches)});
}
export function headingChanges(values:Record<string,{value:string;revision:number}>,patch:any){
 if(!patch||!/^scene:[a-f0-9-]{36}$/.test(patch.key)||!Number.isSafeInteger(patch.base)||patch.base<0||typeof patch.heading!=='string'||!patch.heading.trim()||patch.heading.length>2000)throw new ApiError(400,'invalid_heading');
 const old=activeElements(values)[patch.key];if(!old)throw new ApiError(404,'scene_missing');
 // A stale SourceHeading takes precedence in Word export; clear it with Heading.
 return [{key:patch.key,base:patch.base,value:JSON.stringify({...JSON.parse(old.value),Heading:patch.heading,SourceHeading:null})}];
}
export function blockChanges(values:Record<string,{value:string;revision:number}>,patches:unknown){
 if(!Array.isArray(patches)||patches.length<1||patches.length>50)throw new ApiError(400,'invalid_changes');
 const active=activeElements(values),keys=new Set<string>();
 return patches.map((p:any)=>{
  if(!p||!/^block:[a-f0-9-]{36}$/.test(p.key)||keys.has(p.key)||!Number.isSafeInteger(p.base)||p.base<0||!p.fields||typeof p.fields!=='object'||Array.isArray(p.fields))throw new ApiError(400,'invalid_changes');
  keys.add(p.key);const old=active[p.key];if(!old)throw new ApiError(404,'block_missing');
  const fields=Object.entries(p.fields);if(!fields.length||fields.some(([key,value])=>!editFields.includes(key as any)||typeof value!=='string'||value.length>40000||/[\u0000-\u0008\u000B\u000C\u000E-\u001F\uFFFE\uFFFF\uD800-\uDFFF]/u.test(value)))throw new ApiError(400,'invalid_fields');
  const before=JSON.parse(old.value),block=refreshSourceLines(before,{...before,...p.fields});
  return {key:p.key,base:p.base,value:JSON.stringify(block)};
 });
}
const xml=(v:unknown)=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&apos;'}[c]!));
export function scriptLines(p:Script){
 const out:{Style:string;Text:string}[]=[],add=(Style:string,Text:unknown)=>out.push({Style,Text:String(Text??'')});
 const characters=scriptCharacterResolver(p);
 const modes:Record<string,string>={VoiceOver:'V.O.',OffScreen:'O.S.',Phone:'TELÉFONO',AudibleThought:'PENSAMIENTO AUDIBLE',Singing:'CANTO',Written:'MENSAJE ESCRITO'};
 for(const [i,s] of p.Scenes.entries()){
  const index=String(i+1+(p.SceneNumberOffset??0)).padStart(2,'0'),number=s.DisplayNumber??(p.Identity?.Episode===''?index:`${p.Episode}.${index}`);
  const prefix=/^[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\.\d+[A-Za-z]*(?:[.-][A-Za-z0-9]+)*(?=\s|$)/;
  const source=typeof s.SourceHeading==='string'&&prefix.test(s.SourceHeading)?s.SourceHeading:null;
  const heading=typeof s.Heading==='string'?s.Heading.replace(prefix,'').trimStart():'';
  add('Scene',source?source.replace(prefix,number):`${number} · ${heading}`);
  for(const b of s.Blocks){
   if(b.Kind==='Note'||b.SourceLines==null&&!b.Text?.trim())continue;
   const cue=incidentalCue(b),mode=modes[b.Mode]??'';
   const speaker=cue?incidentalLabel(cue,mode):null;
   if(b.SourceLines!=null&&(!speaker||b.SourceLines.filter((line:any)=>line.Style==='Character').length===1)){
    for(const line of b.SourceLines)add(line.Style,speaker&&line.Style==='Character'?speaker:line.Text);
    continue;
   }
   const person=characters.resolve(b.CharacterId).character?.Name??'[PERSONAJE SIN ASIGNAR]';
   switch(b.Kind){
    case 'Dialogue':add('Character',speaker??b.SpeakerCue??person+(mode?` (${mode})`:''));if(b.Parenthetical?.trim())add('Parenthetical','('+b.Parenthetical.trim().replace(/^[()]+|[()]+$/g,'')+')');add(b.Mode==='Written'?'VisibleText':'Dialogue',b.Text);break;
    case 'Hud':add('ScreenHeader',b.VisualHeader??(p.Season===3?'HUD DE AKANE - SOBREIMPRESIÓN SUBJETIVA':'HUD DE AKANE — SOBREIMPRESIÓN'));if(b.Cue?.trim())add('Action',b.Cue);if(b.VisualLabel!=='')add('VisibleLabel',b.VisualLabel??'TEXTO VISIBLE:');add('VisibleText',b.Text);add('ScreenEnd',b.VisualEnd??'FIN DEL HUD');break;
    case 'Subjective':add('ScreenHeader',b.VisualHeader??'SUBJETIVA DE '+person);if(b.Cue?.trim())add('Action',b.Cue);if(b.VisualLabel)add('VisibleLabel',b.VisualLabel);add(b.ExportStyle==='VisibleText'?'VisibleText':'Action',b.Text);add('ScreenEnd',b.VisualEnd??'REGRESO A LA ESCENA');break;
    case 'Screen':case 'ObjectText':if(b.VisualHeader!=='')add('ScreenHeader',b.VisualHeader??((b.Kind==='Screen'?'INSERTO DE PANTALLA — ':'INSERTO DE OBJETO — ')+(b.Cue?.trim()?b.Cue:'[SOPORTE POR DEFINIR]')));if(b.VisualLabel!=='')add('VisibleLabel',b.VisualLabel??'TEXTO VISIBLE:');add('VisibleText',b.Text);if(b.VisualEnd!=='')add('ScreenEnd',b.VisualEnd??'FIN DEL INSERTO');break;
    case 'Transition':add('Transition',b.Text);break;
    case 'SequenceStart':add('ScreenHeader',b.Text);break;
    case 'SecondaryHeading':case 'Intercut':case 'Montage':case 'Flashback':case 'ReturnToPresent':case 'InsertShot':add('ScreenHeader',b.Text);break;
    case 'SequenceEnd':add('ScreenEnd',b.Text);break;
    case 'Sound':add('Action','SONIDO: '+b.Text);break;
    case 'Imported':add(b.ExportStyle??'Action',b.Text);break;
    default:add('Action',b.Text);
   }
  }
 }
 return out;
}
/** Same Carta / Courier 12 paragraph semantics as the native portable DocxWriter. */
export function wordSnapshot(doc:Script,profile?:{clean:boolean;edition:string}):Uint8Array{
 const w='http://schemas.openxmlformats.org/wordprocessingml/2006/main';
 const paragraph=(style:string,text:unknown)=>`<w:p><w:pPr><w:pStyle w:val="${xml(style)}"/></w:pPr><w:r>${String(text??'').replace(/\r\n?/g,'\n').split('\n').map((line,i)=>(i?'<w:br/>':'')+`<w:t xml:space="preserve">${xml(line)}</w:t>`).join('')}</w:r></w:p>`;
 const section=(body:boolean)=>`<w:sectPr>${body?'<w:footerReference w:type="default" r:id="footer"/>':''}<w:type w:val="nextPage"/><w:pgSz w:w="12240" w:h="15840"/><w:pgMar w:top="1440" w:right="1440" w:bottom="1440" w:left="2160" w:header="720" w:footer="720"/>${body?'<w:pgNumType w:start="1"/>':''}</w:sectPr>`;
 const labels:Record<string,string>={Episode:'Episodio',Minisode:'Minisodio',Special:'Especial',Film:'Cinematográfico',Unnumbered:'Sin numeración'};
 const label=[doc.Identity?.Season!=null?'Temporada '+doc.Identity.Season:null,labels[doc.Identity?.Category]??'Episodio',doc.Identity?.Episode].filter(Boolean).join(' · ');
 const body=paragraph('Cover','INFINITY BROTHERS STUDIOS')+paragraph('Cover',doc.Title)+paragraph('CoverInfo',label)+paragraph('CoverInfo',doc.Authors)+paragraph('CoverInfo','Infinity Brothers Studios')+(profile?.clean?'':paragraph('CoverInfo',doc.Status))+paragraph('CoverInfo',profile?.edition??`Revisión ${doc.Revision} · ${String(doc.UpdatedAt).slice(0,10)}`)+`<w:p><w:pPr>${section(false)}</w:pPr></w:p>`+scriptLines(doc).map(l=>paragraph(l.Style,l.Text)).join('')+section(true);
 const style=(id:string,left=0,right=0,bold=false,keep=false,align='left',size=24)=>`<w:style w:type="paragraph" w:styleId="${id}"><w:name w:val="${id}"/><w:basedOn w:val="Normal"/><w:pPr><w:ind w:left="${left}" w:right="${right}"/><w:jc w:val="${align}"/><w:spacing w:after="${['Action','Dialogue'].includes(id)?120:0}" w:line="240" w:lineRule="auto"/>${keep?'<w:keepNext/>':''}</w:pPr><w:rPr><w:sz w:val="${size}"/>${bold?'<w:b/>':''}</w:rPr></w:style>`;
 const styles=style('Scene',0,0,true,true)+style('Action')+style('Transition',0,0,false,false,'right')+style('Character',2880,1440,false,true)+style('Parenthetical',2160,2160,false,true)+style('Dialogue',1440,2160)+style('ScreenHeader',0,0,true,true)+style('VisibleLabel',0,0,true,true)+style('VisibleText',720)+style('ScreenEnd')+style('Cover',0,0,false,false,'center',36)+style('CoverInfo',0,0,false,false,'center');
 const files:Record<string,Uint8Array>={},put=(name:string,value:string)=>files[name]=strToU8('<?xml version="1.0" encoding="utf-8"?>'+value);
 put('[Content_Types].xml','<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/>'+['document','styles','footer'].map(n=>`<Override PartName="/word/${n}.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.${n==='document'?'document.main':n}+xml"/>`).join('')+'</Types>');
 const rel=(id:string,type:string,target:string)=>`<Relationship Id="${id}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/${type}" Target="${target}"/>`;
 put('_rels/.rels','<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'+rel('rId1','officeDocument','word/document.xml')+'</Relationships>');
 put('word/_rels/document.xml.rels','<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'+rel('styles','styles','styles.xml')+rel('footer','footer','footer.xml')+'</Relationships>');
 put('word/document.xml',`<w:document xmlns:w="${w}" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><w:body>${body}</w:body></w:document>`);
 put('word/styles.xml',`<w:styles xmlns:w="${w}"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Courier New" w:hAnsi="Courier New"/><w:sz w:val="24"/></w:rPr></w:rPrDefault></w:docDefaults><w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style>${styles}</w:styles>`);
 put('word/footer.xml',`<w:ftr xmlns:w="${w}"><w:p><w:pPr><w:jc w:val="right"/></w:pPr><w:fldSimple w:instr="PAGE"><w:r><w:t>1</w:t></w:r></w:fldSimple></w:p></w:ftr>`);
 const timestamp=Date.parse(doc.UpdatedAt)||Date.UTC(1980,0,1);
 return zipSync(files,{level:0,mtime:new Date(Math.max(Date.UTC(1980,0,1),Math.min(Date.UTC(2107,11,31),timestamp)))});
}

export function mergeImportMetadata(source:Script,metadata:Script){
 const characters=[...source.Characters,...(metadata.Characters??[]).filter((c:any)=>!source.Characters.some((prior:any)=>prior.Id===c.Id))];
 if(source.SourceSha256!==metadata.SourceSha256)Object.assign(source,metadata);
 source.Characters=characters;return source;
}
