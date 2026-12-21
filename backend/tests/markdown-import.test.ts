import assert from 'node:assert/strict';
import {test} from 'node:test';
import {readFileSync} from 'node:fs';
import {URL as NodeURL} from 'node:url';
import {createHash,randomUUID} from 'node:crypto';
import {convertMarkdownRevision} from '../src/markdown-import';
import {fillRevisionDefaults,validateImportedRevision} from '../src/script-import';
import {semanticIssues} from '../src/script-patch';
import {compareRevision} from '../src/mcp-editorial';
import type {Script} from '../src/mcp-documents';

const fixture=(file:string)=>readFileSync(new NodeURL('./fixtures/markdown/'+file,import.meta.url),'utf8');
const speakers=JSON.parse(fixture('ensayo-personajes.json'));
const current:Script={SchemaVersion:5,Id:randomUUID(),Title:'El eco de cobre',Authors:'Ensayo técnico',Season:1,Episode:'01',
 Identity:{ProjectId:'b25e23ee-a59f-4423-b004-8b66008d19d8',Category:'Episode',Season:1,Episode:'01'},
 Status:'Ensayo',SceneNumberOffset:3,Characters:[],Scenes:[]};
const source={SourceFileName:'ensayo.md',SourceSha256:'f'.repeat(64)};
const requestId=randomUUID(),markdown=fixture('ensayo-maestro.md');
const input={markdown,current,speakers,requestId,sourceFileName:source.SourceFileName,
 sourceSha256:createHash('sha256').update(markdown).digest('hex'),speakerMap:{ECO:'ensayo-luz'}};
const convert=(text:string,existing=current)=>convertMarkdownRevision({...input,current:existing,markdown:text});
const validate=(d:Script)=>validateImportedRevision(JSON.stringify(d),current,current.Identity.ProjectId,current.Id,false,new Set<string>(speakers.map((p:Script)=>p.Id)));
test('Markdown technical project: exact native projection, semantic validation and repeatability',()=>{
 const result=convertMarkdownRevision(input),doc=result.document;
 assert.deepEqual(result,convertMarkdownRevision(input));
 const scenes=doc.Scenes.map(({Heading,Blocks}:Script)=>({Heading,Blocks:Blocks.map(({Id,...block}:Script)=>block)}));
 assert.deepEqual(scenes,JSON.parse(fixture('ensayo-esperado.revision.json')));
 for(const s of scenes)for(const b of s.Blocks)assert.deepEqual(semanticIssues(b,new Set(['ensayo-luz','ensayo-nara'])),[]);
 assert.equal(validate(doc).document.SceneNumberOffset,3);
 const again=convertMarkdownRevision({...input,current:doc,requestId:randomUUID()});
 assert.equal(again.stats.ids.blocksKept,15);assert.equal(compareRevision(doc,again.document,0).total,0);
 assert.notEqual(convertMarkdownRevision({...input,requestId:randomUUID()}).document.Scenes[0].Id,doc.Scenes[0].Id);
});
test('Markdown speakers: collisions, map, alias, full name, archived, incidental and voice modes',()=>{
 const preview=convertMarkdownRevision({...input,speakerMap:undefined});
 assert.equal(preview.ambiguities[0].candidates.length,2);assert.equal(preview.ambiguities[0].firstScene,2);
 assert.throws(()=>convertMarkdownRevision({...input,speakerMap:{ECO:'missing'}}),/invalid_speaker_map/);
 const dialogue=(cue:string,extra={})=>convertMarkdownRevision({...input,markdown:'INT. LUGAR\n\n'+cue+'\nTexto.',...extra}).document.Scenes[0].Blocks[0];
 for(const [suffix,mode] of Object.entries({'O.S.':'OffScreen','POR TELÉFONO':'Phone',CANTANDO:'Singing','PENSAMIENTO AUDIBLE':'AudibleThought','MENSAJE ESCRITO':'Written'})){
  const b=dialogue('NAR (CONT.) ('+suffix+')');assert.equal(b.Mode,mode);assert.equal(b.CharacterId,'ensayo-nara');
 }
 assert.equal(dialogue('Nara Lago').CharacterId,'ensayo-nara');
 assert.equal(dialogue('NARA',{speakerMap:{NARA:'incidental'}}).CharacterId,'incidental:nara');
 const archived=[{...speakers[0],archived:true}];
 assert.equal(dialogue('NARA',{speakers:archived,speakerMap:{}}).CharacterId,'incidental:nara');
 assert.equal(dialogue('NARA',{speakers:archived,speakerMap:{},current:convert(markdown).document}).CharacterId,'ensayo-nara');
 assert.equal(dialogue('VOZ EXTRAÑA').CharacterId,'incidental:voz-extrana');
});
test('Markdown alignment: repeated headings, stale source, edits, moves and warnings',()=>{
 const original=convert('INT. CASA\n\nHola.\n\nSe mueve.\n\nINT. CASA\n\nFin.').document;
 const [one,two]=original.Scenes;one.DisplayNumber='7A';one.SourceHeading='old';
 const {document:d,warnings}=convert('# Otro título\n\nINT.  CASA\n\nHola.\n\nSe sienta.\n\nINT. CASA\n\nFin.\n\nSe mueve.\n\n[???]',original);
 assert.deepEqual(d.Scenes.map((s:Script)=>s.Id),[one.Id,two.Id]);assert.equal(d.Scenes[0].DisplayNumber,'7A');
 assert.equal(d.Scenes[0].SourceHeading,null);assert.notEqual(d.Scenes[0].Blocks[1].Id,one.Blocks[1].Id);
 const edited=convert('INT. CASA\n\nHola.\n\nSe sienta.\n\nINT. CASA\n\nFin.',original);
 assert.equal(edited.document.Scenes[0].Blocks[1].Id,one.Blocks[1].Id);
 assert.notEqual(d.Scenes[1].Blocks[1].Id,one.Blocks[1].Id);
 assert.deepEqual(warnings.map(w=>w.code),['identity_differs_ignored','unrecognized_line']);
 assert.throws(()=>convert('INT. CASA\n\nControl\u0001'),/invalid_text/);
});
test('Revision defaults: minimal JSON, stable IDs, complete bytes, explicit invalid values',()=>{
 const minimal=()=>({...source,Scenes:[{Heading:'INT. SALA',Blocks:[{Kind:'Action',Text:'Una prueba.'}]}]});
 const fill=(d:Script)=>fillRevisionDefaults(d,current,requestId);
 const full=fill(minimal()),raw=JSON.stringify(full);
 assert.equal(JSON.stringify(fill(full)),raw);assert.deepEqual(validate(full),validate(fill(minimal())));
 assert.equal(JSON.stringify(fillRevisionDefaults(minimal(),full,requestId)),raw);
 assert.throws(()=>validate(fill({...minimal(),Title:'Otra'})),/revision_identity_mismatch/);
 for(const Mode of [null,'invalid']){
  const d=minimal();Object.assign(d.Scenes[0].Blocks[0],{Mode});assert.throws(()=>validate(fill(d)),/invalid_blocks/);
 }
 assert.throws(()=>validate(fill({...minimal(),SourceSha256:undefined})),/invalid_revision/);
});
test('Synthetic episode: 25 scenes and 921 blocks, no changes on reimport',()=>{
 const text=Array.from({length:25},(_,i)=>['INT. SALA '+i,...Array.from({length:i<21?37:36},(_,j)=>'Prueba '+j+'.')].join('\n\n')).join('\n\n');
 const first=convert(text);assert.equal(first.stats.blocks,921);
 const second=convert(text,validate(first.document).document);
 assert.equal(second.stats.ids.scenesKept,25);assert.equal(second.stats.ids.blocksKept,921);
 assert.equal(compareRevision(first.document,second.document,0).total,0);
});
test.skip('M011 private parity omitted by design: technical project and synthetic inputs only',()=>{});

test('Adjacent cues remain separate, including ambiguous speakers, visual text and orphan closures',()=>{
 const doc=convert('INT. CASA\nUna llave.\nGUARDIA\nAlto.\nNARA\nHola.\nECO\n¿Qué?\n\nEN PANTALLA (TELÉFONO): Hola\nSiguiente.\nREGRESO A LA ESCENA\nREGRESO A LA ESCENA');
 assert.deepEqual(doc.document.Scenes[0].Blocks.map((b:Script)=>b.Text),['Una llave.','Alto.','Hola.','¿Qué?','Hola\nSiguiente.','REGRESO A LA ESCENA']);
 assert.equal(doc.warnings[0].code,'unrecognized_line');
 const preview=convertMarkdownRevision({...input,speakerMap:undefined,markdown:'INT. CASA\nNARA\nHola.\nECO\n¿Qué?'});
 assert.equal(preview.ambiguities[0].cue,'ECO');
});
test('Swapped actions retire both IDs and minimal JSON retains scene numbering offset',()=>{
 const initial=convert('INT. CASA\nPrimero.\nEXT. CASA\nSegundo.').document;
 const swap=convert('INT. CASA\nSegundo.\nEXT. CASA\nPrimero.',initial);
 assert.equal(swap.stats.ids.blocksKept,0);
 const minimal=fillRevisionDefaults({...source,Scenes:[{Heading:'INT. CASA',Blocks:[]}]},initial,requestId);
 assert.equal(JSON.parse(validate(minimal).values.metadata).SceneNumberOffset,3);
});
