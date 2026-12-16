import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {URL as NodeURL} from 'node:url';
import {unzipSync,strFromU8} from 'fflate';
import {PDFDocument} from 'pdf-lib';
import fontkit from '@pdf-lib/fontkit';
import {cleanScript,productionFiles,productionMarkdown} from '../src/production-export';
const root=new NodeURL('../src/fonts/',import.meta.url),fonts={regular:new Uint8Array(readFileSync(new NodeURL('NotoSansMono-Regular.ttf',root))),bold:new Uint8Array(readFileSync(new NodeURL('NotoSansMono-Bold.ttf',root)))};
test('native delivery review uses the exact PDF font coverage',async()=>{
 const pdf=await PDFDocument.create();pdf.registerFontkit(fontkit);
 const font=await pdf.embedFont(fonts.regular,{subset:true});
 const ranges=readFileSync(new NodeURL('../../app/Core/DeliveryFontRanges.txt',import.meta.url),'utf8').trim().split(/\r?\n/);
 const native=new Set<number>();
 for(const range of ranges){
  const [lo,hi]=range.split('-').map(v=>Number.parseInt(v,16));
  for(let code=lo!;code<=hi!;code++)native.add(code);
 }
 assert.deepEqual(native,new Set(font.getCharacterSet()));
});
const doc=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
doc.Title='Ensayo de entrega · La señal';doc.Authors='Elena Ríos · Bruno Vidal';doc.Status='BORRADOR PRIVADO';doc.SourceFileName='C:/privado/NO_PUBLICAR.docx';doc.ImportWarnings=['DIAGNÓSTICO PRIVADO'];doc.Characters=[{Id:'a',Name:'ELENA',BibleProfile:'BIBLIA PRIVADA',Notes:'NOTA PRIVADA'}];
doc.Scenes=[{Id:'11111111-1111-4111-8111-111111111111',Heading:'EXT. ESTACIÓN — AMANECER',Blocks:[
 {Id:'22222222-2222-4222-8222-222222222222',Kind:'Dialogue',Mode:'OffScreen',CharacterId:'a',Text:'El borrador sigue aquí. ¡No lo borres!'},
 {Id:'33333333-3333-4333-8333-333333333333',Kind:'Note',Text:'NOTA EDITORIAL SECRETA'},
 {Id:'44444444-4444-4444-8444-444444444444',Kind:'Hud',Text:'SEÑAL: 98 %',Cue:'La luz cruza el andén.'},
 {Id:'55555555-5555-4555-8555-555555555555',Kind:'Screen',Text:'El borrador está aprobado dentro de la ficción.',Cue:'Teléfono de Elena'},
 {Id:'66666666-6666-4666-8666-666666666666',Kind:'Imported',ExportStyle:'Action',SourceLines:[{Style:'Note',Text:'NOTA DE IMPORTACIÓN'},{Style:'Action',Text:'Una ráfaga mueve las hojas.'}]},
 {Id:'77777777-7777-4777-8777-777777777777',Kind:'Transition',Text:'CORTE A:'}]}];
const stamp={workflowVersion:4,revision:7,at:Date.UTC(2026,10,16)};
test('clean production is a projection, never a destructive text filter',()=>{const before=JSON.stringify(doc),clean=cleanScript(doc),md=productionMarkdown(doc,stamp);assert.equal(JSON.stringify(doc),before);assert.equal(clean.Id,doc.Id);assert.equal(clean.Scenes[0].Blocks[0].Id,doc.Scenes[0].Blocks[0].Id);assert.ok(md.includes('El borrador sigue aquí'));assert.ok(md.includes('ELENA (O.S.)'));assert.ok(md.includes('SEÑAL: 98 %'));assert.ok(md.includes('CORTE A:'));assert.ok(md.includes('Una ráfaga'));for(const privateText of ['BORRADOR PRIVADO','NOTA EDITORIAL','NOTA DE IMPORTACIÓN','BIBLIA PRIVADA','C:/privado','DIAGNÓSTICO','exportación de trabajo'])assert.ok(!md.includes(privateText),privateText);});
test('server Word/PDF/Markdown share the clean profile and stable retry bytes',async()=>{
 const a=await productionFiles(doc,stamp,fonts),b=await productionFiles(doc,stamp,fonts);assert.deepEqual(a.word,b.word);assert.deepEqual(a.pdf,b.pdf);assert.equal(a.markdown,b.markdown);
 const xml=strFromU8(unzipSync(a.word)['word/document.xml']!);for(const text of ['El borrador sigue aquí','ELENA (O.S.)','SEÑAL: 98 %','CORTE A:','Entrega 4.7'])assert.ok(xml.includes(text),text);for(const text of ['BORRADOR PRIVADO','NOTA EDITORIAL','NOTA DE IMPORTACIÓN','C:/privado','BIBLIA PRIVADA'])assert.ok(!xml.includes(text),text);
 const pdf=await PDFDocument.load(a.pdf);assert.equal(pdf.getPageCount(),2);assert.equal(pdf.getAuthor(),doc.Authors);assert.equal(pdf.getCreationDate()!.getTime(),stamp.at);
 const output=new NodeURL('../../artifacts/production-export/',import.meta.url);mkdirSync(output,{recursive:true});writeFileSync(new NodeURL('entrega.docx',output),a.word);writeFileSync(new NodeURL('entrega.pdf',output),a.pdf);writeFileSync(new NodeURL('entrega.md',output),a.markdown);writeFileSync(new NodeURL('fixture.json',output),JSON.stringify({doc,stamp}));
});
test('unsupported editorial style cannot be silently shipped as story',()=>{const changed=structuredClone(doc);changed.Scenes[0].Blocks[4].SourceLines=[{Style:'UnknownInternalStyle',Text:'NO SHIP'}];assert.throws(()=>productionMarkdown(changed,stamp),{code:'delivery_unresolved_content'});});
test('unavailable font glyph fails explicitly instead of silently replacing authored text',async()=>{const changed=structuredClone(doc);changed.Scenes[0].Blocks[0].Text='💥';await assert.rejects(productionFiles(changed,stamp,fonts),{code:'delivery_unsupported_glyph'});});
test('a long episode paginates without losing the last block or changing permanent IDs',async()=>{
 const episode=structuredClone(doc);episode.Scenes=Array.from({length:20},(_,i)=>({Id:crypto.randomUUID(),Heading:`INT. ESTACIÓN ${i} — NOCHE`,Blocks:Array.from({length:50},(_,j)=>({Id:crypto.randomUUID(),Kind:'Action',Text:`Escena ${i} bloque ${j}. `+'La señal cruza la ciudad, todavía visible entre la lluvia. '.repeat(4)}))}));episode.Scenes.at(-1).Blocks.at(-1).Text='FIN DEL ENSAYO EXTENSO';const before=JSON.stringify(episode);const files=await productionFiles(episode,stamp,fonts);assert.equal(JSON.stringify(episode),before);assert.ok(files.markdown.includes('FIN DEL ENSAYO EXTENSO'));const pdf=await PDFDocument.load(files.pdf);assert.ok(pdf.getPageCount()>30);writeFileSync(new NodeURL('../../artifacts/production-export/episodio-extenso.pdf',import.meta.url),files.pdf);
});
