const idPattern=/^incidental:[a-z0-9]+(?:-[a-z0-9]+)*$/;
const controls=/[\x00-\x1f\x7f-\x9f\u2028\u2029\uD800-\uDFFF]/u;
const prefix=/^incidental:/i;
const modeSuffix=/\s*\((?:V\.?\s*O\.?|O\.?\s*S\.?|TEL[ÉE]FONO|PHONE|PENSAMIENTO\s+AUDIBLE|CANTO|MENSAJE\s+ESCRITO)\)\s*$/i;

export function incidentalProfile(profile:Record<string,unknown>){
 const fields=profile.ProfileFields as Record<string,unknown>|undefined;
 const hierarchy=fields?.hierarchy;
 return incidentalReference(profile.Id)||(typeof hierarchy==='string'?/^\s*incidental/i.test(hierarchy):
  typeof profile.BibleProfile==='string'&&/Jerarquía:\s*Incidental/i.test(profile.BibleProfile));
}

export function incidentalReference(id:unknown):id is string{
 return typeof id==='string'&&prefix.test(id);
}

export function incidentalCue(block:{Kind?:unknown;CharacterId?:unknown;SpeakerCue?:unknown}){
 const {Kind,CharacterId,SpeakerCue}=block;
 if(Kind!=='Dialogue'||typeof CharacterId!=='string'||CharacterId.length>100||controls.test(CharacterId)||!idPattern.test(CharacterId)||
    typeof SpeakerCue!=='string'||SpeakerCue.length>100||!SpeakerCue.replace(modeSuffix,'').trim()||controls.test(SpeakerCue))return null;
 return SpeakerCue.trim();
}

// The cue labels the incidental role while Mode remains the source of delivery.
export function incidentalLabel(cue:string,mode:string){
 const name=cue.replace(modeSuffix,'').trim()||cue;
 return mode?name+' ('+mode+')':name;
}
