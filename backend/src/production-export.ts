import {PDFDocument,rgb,type PDFFont,type PDFPage} from 'pdf-lib';
import fontkit from '@pdf-lib/fontkit';
import {wordSnapshot,scriptLines,type Script} from './mcp-documents';
import {ApiError} from './security';
export const DELIVERY_PROFILE='production-clean-v1';
export const DELIVERY_EXPORTER='infinity-export-1';
export type DeliveryStamp={workflowVersion:number;revision:number;at:number};
const visible=new Set(['Scene','Action','Transition','Character','Parenthetical','Dialogue','ScreenHeader','VisibleLabel','VisibleText','ScreenEnd']);
const editorial=new Set(['Note','Comment','Diagnostic','Warning','Internal']);
/** Projection only: never mutate CGS, IDs, history, notes or character references. */
export function cleanScript(source:Script):Script{
 const doc=structuredClone(source);doc.Status='';doc.SourceFileName=null;doc.SourceSha256=null;doc.ImportWarnings=[];
 doc.Scenes=doc.Scenes.map((s:any)=>({...s,Blocks:s.Blocks.filter((b:any)=>b.Kind!=='Note'&&!(b.Kind==='Imported'&&editorial.has(b.ExportStyle))).map((b:any)=>{
  if(b.SourceLines!=null){const lines=b.SourceLines.filter((l:any)=>!editorial.has(l.Style));if(lines.some((l:any)=>!visible.has(l.Style)))throw new ApiError(409,'delivery_unresolved_content');return {...b,SourceLines:lines};}
  if(b.Kind==='Imported'&&!visible.has(b.ExportStyle??'Action'))throw new ApiError(409,'delivery_unresolved_content');return b;
 })}));return doc;
}
export function deliveryLabel(doc:Script){const labels:Record<string,string>={Episode:'Episodio',Minisode:'Minisodio',Special:'Especial',Film:'Cinematográfico',Unnumbered:'Sin numeración'};return [doc.Identity?.Season!=null?'Temporada '+doc.Identity.Season:null,labels[doc.Identity?.Category]??'Episodio',doc.Identity?.Episode].filter(Boolean).join(' · ');}
export function deliveryEdition(stamp:DeliveryStamp){return `Entrega ${stamp.workflowVersion}.${stamp.revision} · ${new Date(stamp.at).toISOString().slice(0,10)}`;}
export function productionMarkdown(source:Script,stamp:DeliveryStamp){
 const doc=cleanScript(source),lines=scriptLines(doc),inline=(s:unknown)=>String(s??'').replace(/[\\`*_\[\]#<>]/g,c=>'\\'+c).replace(/[\r\n]/g,' ');
 const max=lines.flatMap(l=>[...l.Text.matchAll(/`+/g)].map(m=>m[0].length)),fence='`'.repeat(Math.max(3,...max.map(n=>n+1)));
 return `# ${inline(doc.Title)}\n\n${inline(deliveryLabel(doc))}\n\n${inline(doc.Authors)}\n\n${deliveryEdition(stamp)}\n\n${fence}text\n${lines.map(l=>l.Text).join('\n\n')}\n${fence}\n`;
}
type Fonts={regular:Uint8Array;bold:Uint8Array};
async function bundledFonts():Promise<Fonts>{const fonts=await import('./production-fonts');return fonts.productionFonts();}
/** Carta, 12 pt, 1.5in binding margin; explicit line wrapping and page keep rules. */
export async function productionPdf(source:Script,stamp:DeliveryStamp,fonts?:Fonts):Promise<Uint8Array>{
 const doc=cleanScript(source),bytes=fonts??await bundledFonts(),pdf=await PDFDocument.create();pdf.registerFontkit(fontkit);
 const regular=await pdf.embedFont(bytes.regular,{subset:true}),bold=await pdf.embedFont(bytes.bold,{subset:true});
 const supported=new Set(regular.getCharacterSet());const safe=(text:string)=>{if([...text].some(c=>c!=='\n'&&c!=='\r'&&c!=='\t'&&!supported.has(c.codePointAt(0)!)))throw new ApiError(409,'delivery_unsupported_glyph');return text.replace(/\r\n?/g,'\n').replace(/\t/g,'    ');};
 const at=new Date(stamp.at);pdf.setTitle(String(doc.Title));pdf.setAuthor(String(doc.Authors??''));pdf.setProducer(DELIVERY_EXPORTER);pdf.setCreator('Infinity Brothers Studios');pdf.setCreationDate(at);pdf.setModificationDate(at);
 let page:PDFPage=pdf.addPage([612,792]),y=576,pageNumber=0;
 const widths=new Map<string,number>();function measure(text:string,font:PDFFont,size:number){let width=0;for(const char of text){const key=font.name+':'+size+':'+char;let w=widths.get(key);if(w==null){w=font.widthOfTextAtSize(char,size);widths.set(key,w);}width+=w;}return width;}
 function wrap(text:string,font:PDFFont,width:number,size=12):string[]{const output:string[]=[];for(const paragraph of safe(text).split('\n')){let line='',lineWidth=0;for(const token of paragraph.match(/\s+|\S+/g)??[]){if(line&&lineWidth+measure(token,font,size)>width){output.push(line.trimEnd());line='';lineWidth=0;}for(const char of token){const charWidth=measure(char,font,size);if(line&&lineWidth+charWidth>width){output.push(line);line='';lineWidth=0;}line+=char;lineWidth+=charWidth;}}output.push(line.trimEnd());}return output;}
 function cover(text:string,size=12){for(const line of wrap(text,regular,432,size)){page.drawText(line,{x:(612-regular.widthOfTextAtSize(line,size))/2,y,size,font:regular,color:rgb(0,0,0)});y-=size+5;}y-=18;}
 cover('INFINITY BROTHERS STUDIOS',18);cover(String(doc.Title),18);cover(deliveryLabel(doc));cover(String(doc.Authors??''));cover(deliveryEdition(stamp));
 function next(){page=pdf.addPage([612,792]);y=720;pageNumber++;page.drawText(String(pageNumber),{x:535-regular.widthOfTextAtSize(String(pageNumber),10),y:38,size:10,font:regular});}
 next();const lines=scriptLines(doc);if(lines.length>20000)throw new ApiError(413,'delivery_too_large');
 function layout(line:{Style:string;Text:string}){const style=line.Style,font=['Scene','ScreenHeader','VisibleLabel'].includes(style)?bold:regular;const left=style==='Dialogue'?72:style==='Character'?144:style==='Parenthetical'?108:style==='VisibleText'?36:0,right=style==='Dialogue'||style==='Parenthetical'?108:style==='Character'?72:0;const width=432-left-right;return {font,left,width,wrapped:wrap(line.Text,font,width),space:['Action','Dialogue'].includes(style)?6:0};}
 for(let i=0;i<lines.length;i++){
  const line=lines[i]!,box=layout(line),keep=['Scene','Character','Parenthetical','ScreenHeader','VisibleLabel'].includes(line.Style);let needed=Math.min(box.wrapped.length,2)*12+box.space;
  if(keep&&lines[i+1])needed+=Math.min(layout(lines[i+1]!).wrapped.length,2)*12;
  if(y-needed<72&&y<720)next();
  for(const text of box.wrapped){if(y<72)next();const x=line.Style==='Transition'?540-box.font.widthOfTextAtSize(text,12):108+box.left;page.drawText(text,{x,y,size:12,font:box.font});y-=12;}
  y-=box.space;
 }
 return pdf.save({useObjectStreams:false,addDefaultPage:false,updateFieldAppearances:false});
}
export async function productionFiles(source:Script,stamp:DeliveryStamp,fonts?:Fonts){return {word:wordSnapshot(cleanScript(source),{edition:deliveryEdition(stamp),clean:true}),pdf:await productionPdf(source,stamp,fonts),markdown:productionMarkdown(source,stamp)};}
