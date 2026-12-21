import {assignRevisionIds} from './markdown-import';
import {defaultStyles} from './script-patch';
import {incidentalCue,incidentalReference} from './incidental-speaker';
import {ApiError} from './security';
import {validateElements} from './script-model';
import {scriptElements,type Script} from './mcp-documents';
export const uuid=/^(?!00000000-0000-0000-0000-000000000000$)[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/;
export const kinds=['Action','Dialogue','Hud','Subjective','Screen','ObjectText','Sound','Note','Imported','Transition','SequenceStart','SequenceEnd','Camera','SecondaryHeading','Intercut','Montage','Flashback','ReturnToPresent','InsertShot'];
export const modes=['Spoken','VoiceOver','OffScreen','Phone','AudibleThought','Singing','Written'];
export const styles=['Scene','Action','Character','Parenthetical','Dialogue','ScreenHeader','VisibleLabel','VisibleText','ScreenEnd','Transition'];
function text(v:unknown,max=40000){return typeof v==='string'&&v.length<=max;}
export function validateImportedRevision(raw:unknown,existing:Script,project:string,document:string,creation=false,shared:ReadonlySet<string>=new Set()){
 if(typeof raw!=='string'||new TextEncoder().encode(raw).length>1800000)throw new ApiError(400,'invalid_revision');
 let d:Script;try{d=JSON.parse(raw);}catch{throw new ApiError(400,'invalid_revision');}
 if(d?.SchemaVersion!==5||d.Id!==document||d.Identity?.ProjectId!==project||
  d.Title!==existing.Title||d.Season!==existing.Season||d.Episode!==existing.Episode||d.Authors!==existing.Authors||
  d.Identity.Category!==existing.Identity?.Category||d.Identity.Season!==existing.Identity?.Season||d.Identity.Episode!==existing.Identity?.Episode)
  throw new ApiError(400,'revision_identity_mismatch');
 if(!Array.isArray(d.Scenes)||!d.Scenes.length||d.Scenes.length>500||!Array.isArray(d.Characters)||d.Characters.length>1000||
  !(creation&&d.SourceFileName==null&&d.SourceSha256==null)&&(!text(d.SourceFileName,250)||!(/^[a-f0-9]{64}$/i.test(d.SourceSha256)))||!text(d.Status,10000)||!Array.isArray(d.ImportWarnings)||d.ImportWarnings.some((w:unknown)=>!text(w,10000)))throw new ApiError(400,'invalid_revision');
 const ids=new Set<string>([d.Id]),characters=new Set<string>();
 for(const c of d.Characters){if(!c||!text(c.Id,100)||!c.Id||incidentalReference(c.Id)||characters.has(c.Id)||!text(c.Name,100)||!text(c.FullName,250)||!(/^#[a-fA-F0-9]{6}$/.test(c.AccentColor))||c.ReferenceImageBase64!=null&&!text(c.ReferenceImageBase64,2000000)||c.ProfileFields==null||typeof c.ProfileFields!=='object'||Array.isArray(c.ProfileFields)||Object.entries(c.ProfileFields).some(([k,v])=>!text(k,100)||!text(v,2000000)))throw new ApiError(400,'invalid_characters');characters.add(c.Id);}
 for(const s of d.Scenes){if(!s||!uuid.test(s.Id)||ids.has(s.Id)||!text(s.Heading,2000)||s.SourceHeading!=null&&!text(s.SourceHeading,2000)||s.DisplayNumber!=null&&(!text(s.DisplayNumber,40)||!/^[\p{L}\p{N}]+(?:[.-][\p{L}\p{N}]+)*$/u.test(s.DisplayNumber))||!Array.isArray(s.Blocks))throw new ApiError(400,'invalid_scenes');ids.add(s.Id);
  for(const b of s.Blocks){if(!b||!uuid.test(b.Id)||ids.has(b.Id)||!kinds.includes(b.Kind)||!modes.includes(b.Mode)||!styles.includes(b.ExportStyle)||!text(b.Text)||!text(b.Cue)||!text(b.Parenthetical)||b.SpeakerCue!=null&&!text(b.SpeakerCue,2000)||['VisualHeader','VisualEnd','VisualLabel'].some(k=>b[k]!=null&&!text(b[k]))||(incidentalReference(b.CharacterId)?!incidentalCue(b):b.CharacterId!=null&&!characters.has(b.CharacterId)&&!shared.has(b.CharacterId))||b.SourceLines!=null&&(!Array.isArray(b.SourceLines)||b.SourceLines.some((l:any)=>!l||!styles.includes(l.Style)||!text(l.Text))))throw new ApiError(400,'invalid_blocks');ids.add(b.Id);}
 }
 const values=scriptElements(d);if(!validateElements(values))throw new ApiError(400,'revision_too_large');
 // Imported content may add characters but cannot overwrite existing production profiles.
 d.Characters=existing.Characters.concat(d.Characters.filter((c:any)=>!shared.has(c.Id)&&!existing.Characters.some((old:any)=>old.Id===c.Id)));
 return {document:d,values,metadata:{Characters:d.Characters,SourceFileName:d.SourceFileName,SourceSha256:d.SourceSha256,SourceParagraphs:d.SourceParagraphs,ImportWarnings:d.ImportWarnings,Status:d.Status}};
}

export function fillRevisionDefaults(d:Script,existing:Script,requestId?:string):Script{
 if(!d||typeof d!=='object'||Array.isArray(d))throw new ApiError(400,'invalid_revision');
 const defaults:Script={SchemaVersion:5,Id:existing.Id,Identity:structuredClone(existing.Identity),Title:existing.Title,
  Season:existing.Season,Episode:existing.Episode,Authors:existing.Authors,SceneNumberOffset:existing.SceneNumberOffset,Characters:[],Status:existing.Status??'',ImportWarnings:[]};
 for(const [k,v] of Object.entries(defaults))if(d[k]===undefined)d[k]=v;
 if(Array.isArray(d.Scenes)){
  assignRevisionIds(d,existing,requestId);
  for(const scene of d.Scenes)if(Array.isArray(scene?.Blocks))for(const b of scene.Blocks){
   if(!b||typeof b!=='object'||typeof b.Kind!=='string')continue;
   const fields={Mode:'Spoken',ExportStyle:defaultStyles[b.Kind]??'Action',Cue:'',Parenthetical:'',CharacterId:null,SpeakerCue:null,SourceLines:null};
   for(const [k,v] of Object.entries(fields))if(b[k]===undefined)b[k]=v;
  }
 }
 return d;
}
