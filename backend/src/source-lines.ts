type Line={Style:string;Text:string};
const formattingFields=['Kind','Mode','CharacterId','Cue','Parenthetical','SpeakerCue','ExportStyle','VisualHeader','VisualEnd','VisualLabel'];

// Keep the source representation only when the edited fields can be located
// unambiguously. Exporters prefer SourceLines over the typed properties.
export function refreshSourceLines(before:any,after:any){
 if(before.SourceLines==null||after.SourceLines==null)return after;
 const changed=formattingFields.filter(key=>before[key]!==after[key]);
 if(!changed.length&&before.Text===after.Text)return after;
 const regenerate=()=>{
  const cue=after.Kind==='Dialogue'&&after.Kind===before.Kind&&after.CharacterId===before.CharacterId&&
   after.Mode===before.Mode&&after.SpeakerCue==null&&before.SpeakerCue==null&&Array.isArray(before.SourceLines)
    ? before.SourceLines.filter((line:any)=>line?.Style==='Character') : [];
  return {...after,...(cue.length===1&&typeof cue[0].Text==='string'&&cue[0].Text.length<=2000?{SpeakerCue:cue[0].Text}:{}),SourceLines:null};
 };
 if(changed.some(key=>!['Parenthetical','SpeakerCue'].includes(key))||
    changed.length&&after.Kind!=='Dialogue'||!Array.isArray(before.SourceLines))return regenerate();
 const lines:Line[]=before.SourceLines;
 if(lines.some(l=>!l||typeof l.Text!=='string'||typeof l.Style!=='string'))return regenerate();
 const select=(styles:string[])=>lines.flatMap((l,i)=>styles.includes(l.Style)?[i]:[]);
 const replace=new Map<number,Line|null>();
 let insert:{index:number;line:Line}|undefined;
 if(before.Text!==after.Text){
  const style=after.Kind==='Dialogue'?(after.Mode==='Written'?'VisibleText':'Dialogue'):
   ['Hud','Screen','ObjectText'].includes(after.Kind)?'VisibleText':after.ExportStyle;
  const body=select([style]);
  if(!body.length)return regenerate();
  if(body.length===1){
   const i=body[0]!;
   replace.set(i,{...lines[i]!,Text:after.Text});
  }else{
   if(body.map(i=>lines[i]!.Text).join('\n')!==before.Text)return regenerate();
   if(typeof after.Text!=='string')return regenerate();
   const parts=after.Text.split('\n');
   if(parts.length===body.length)body.forEach((i,j)=>replace.set(i,{...lines[i]!,Text:parts[j]!}));
   else if(body.every((i,j)=>i===body[0]!+j)){
    body.forEach((i,j)=>replace.set(i,j===0?{...lines[i]!,Text:after.Text}:null));
   }else return regenerate();
  }
 }
 if(changed.includes('SpeakerCue')){
  const cue=select(['Character']);
  if(cue.length!==1||!after.SpeakerCue)return regenerate();
  replace.set(cue[0]!,{...lines[cue[0]!]!,Text:after.SpeakerCue});
 }
 if(changed.includes('Parenthetical')){
  const roles=select(['Parenthetical']);
  const cue=select(['Character']);
  if(roles.length>1||roles.length===0&&cue.length!==1)return regenerate();
  if(typeof after.Parenthetical!=='string')return regenerate();
  const value=after.Parenthetical.trim().replace(/^[()]+|[()]+$/g,'');
  const line=value?{Style:'Parenthetical',Text:'('+value+')'}:null;
  if(roles.length)replace.set(roles[0]!,line);
  else if(line)insert={index:cue[0]!,line};
 }
 const refreshed:Line[]=lines.flatMap((line,i)=>{
  const result=replace.has(i)?replace.get(i):line;
  return [...(result?[result]:[]),...(insert?.index===i?[insert.line]:[])];
 });
 const result={...after,SourceLines:refreshed};
 return JSON.stringify(result).length<=60000?result:regenerate();
}
