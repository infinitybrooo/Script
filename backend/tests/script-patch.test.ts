import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {test} from 'node:test';
import {URL as NodeURL} from 'node:url';
import {applyScript,scriptElements,type Script} from '../src/mcp-documents';
import {nextValues} from '../src/patch-storage';
import {buildPatch} from '../src/script-patch';
import {normalizeVisuals} from '../src/script-visuals';

const fixture=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
const entries=(doc:Script)=>Object.fromEntries(Object.entries(scriptElements(doc)).map(([key,value])=>[key,{value,revision:1}]));
const block=(Text:string,props:Record<string,unknown>={})=>({Id:crypto.randomUUID(),Kind:'Action',Text,Mode:'Spoken',
 CharacterId:null,Parenthetical:'',Cue:'',SpeakerCue:null,ExportStyle:'Action',SourceLines:null,...props});

test('scene split, movement, merge and retirement preserve blocks and explicit numbering',()=>{
 const doc=structuredClone(fixture),one=doc.Scenes[0];
 const two={Id:crypto.randomUUID(),Heading:'EXT. C',SourceHeading:null,Blocks:[block('C')]};
 const untouched=[{Id:crypto.randomUUID(),Heading:'EXT. D',SourceHeading:null,Blocks:[block('D')]}];
 doc.Scenes.push(two,...untouched);
 one.Blocks=[block('A'),block('B')];two.Blocks=[block('C')];
 const created=crypto.randomUUID(),current=entries(doc);
 const plan=buildPatch(doc,current,[
  {op:'splitScene',sceneId:one.Id,atBlockId:one.Blocks[1].Id,newSceneId:created,heading:'EXT. B',displayNumber:'EX.B'},
  {op:'moveScene',sceneId:two.Id,anchorSceneId:created,position:'after'},
  {op:'mergeScenes',sceneIds:[created,two.Id],primaryId:created},
  {op:'createScene',anchorSceneId:created,position:'after',heading:'INT. VACÍA',sceneId:crypto.randomUUID()},
 ]);
 const output=applyScript(doc,nextValues(current,plan.entries));
 assert.equal(output.Scenes[1].Id,created);
 assert.equal(output.Scenes[1].DisplayNumber,'EX.B');
 assert.deepEqual(output.Scenes[1].Blocks,[one.Blocks[1],two.Blocks[0]]);
 assert.ok(plan.entries.some(e=>e.key==='scene:'+two.Id&&e.after===null));
 assert.ok(plan.provenance.length>=2);
 assert.deepEqual(output.Scenes.slice(3),untouched);
});

test('character unification retains the explicit destination profile and saves both source profiles',()=>{
 const doc=structuredClone(fixture),scene=doc.Scenes[0];
 const profile=(Id:string)=>({Id,Name:Id,FullName:Id,AccentColor:'#ABCDEF',ProfileFields:{},WorkingProfile:'Perfil '+Id});
 doc.Characters=[profile('one'),profile('two')];
 scene.Blocks=[block('Visible',{Kind:'Dialogue',Mode:'Written',CharacterId:'one',SourceLines:[{Style:'VisibleText',Text:'Visible'}]})];
 const current=entries(doc),plan=buildPatch(doc,current,[{op:'mergeCharacters',fromId:'one',toId:'two'},
  {op:'updateCharacter',characterId:'two',aliases:['Segundo'],fields:{Notes:'Local'}}]);
 const out=applyScript(doc,nextValues(current,plan.entries));
 assert.equal(out.Characters.length,1);assert.equal(out.Characters[0].WorkingProfile,'Perfil two');
 assert.equal(out.Scenes[0].Blocks[0].CharacterId,'two');assert.equal(out.Scenes[0].Blocks[0].Mode,'Written');
 assert.match(plan.entries.find(e=>e.key==='characters')!.before!,/Perfil one/);
 assert.match(plan.entries.find(e=>e.key.startsWith('block:'))!.before!,/VisibleText/);
});

test('explicit removal of incompatible properties and sources is required',()=>{
 const doc=structuredClone(fixture),b=block('Texto',{Kind:'Imported',ExportStyle:'ScreenHeader',SourceLines:[{Style:'ScreenHeader',Text:'Texto'}]});
 doc.Scenes[0].Blocks=[b];
 const current=entries(doc);
 const edit={op:'editBlock',blockId:b.Id,fields:{Kind:'Hud',ExportStyle:'VisibleText',Text:'CONTINUAR'}};
 assert.throws(()=>buildPatch(doc,current,[edit]),/explicit_source_lines_clear_required/);
 const plan=buildPatch(doc,current,[{...edit,clear:['SourceLines']}]);
 assert.ok(plan.warnings[0]?.includes(b.Id));
 assert.equal(applyScript(doc,nextValues(current,plan.entries)).Scenes[0].Blocks[0].Kind,'Hud');
 assert.throws(()=>buildPatch(doc,current,[{...edit,clear:['SourceLines'],fields:{...edit.fields,CharacterId:'unverified'}}]),/broken_character_reference/);
});

test('keep and simplify preserve every visible paragraph and leave uncertain resources pending',()=>{
 const paragraph=(ExportStyle:string,Text:string)=>block(Text,{Kind:'Imported',ExportStyle,SourceLines:[{Style:ExportStyle,Text}]});
 const doc=structuredClone(fixture);
 doc.Scenes[0].Blocks=[paragraph('ScreenHeader','HUD DE AKANE'),paragraph('VisibleLabel','TEXTO VISIBLE:'),
  paragraph('VisibleText','Una\nDos'),paragraph('VisibleLabel','TEXTO VISIBLE:'),paragraph('VisibleText','Tres'),
  paragraph('ScreenEnd','FIN DEL HUD'),paragraph('ScreenHeader','INSERTO DE PANTALLA')];
 const keep=normalizeVisuals(doc),short=normalizeVisuals(doc,'simplify');
 assert.equal(keep.operations[0].blocks[0].Text,'Una\nDos\nTres');
 assert.equal(keep.operations[0].blocks[0].SourceLines.filter((l:any)=>l.Style==='VisibleLabel').length,2);
 assert.equal(short.operations[0].blocks[0].SourceLines.filter((l:any)=>l.Style==='VisibleLabel').length,1);
 assert.equal(short.warnings[0].blockId,doc.Scenes[0].Blocks.at(-1).Id);
});
