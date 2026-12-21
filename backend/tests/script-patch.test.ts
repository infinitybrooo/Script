import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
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
 const plan=buildPatch(doc,current,[edit]);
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

test('external and inherited speakers are project-scoped and remain unchanged after a patch',()=>{
 const doc=structuredClone(fixture);
 doc.Identity.ProjectId='c4ea7001-11f1-4111-8111-000000000001';
 doc.Characters=[{Id:'person-local',Name:'Persona local',ProfileFields:{aliases:'["test-alias"]'}}];
 const blocks=doc.Scenes[0].Blocks=[
  block('Original',{Kind:'Dialogue',CharacterId:'akane'}),
  block('Alias',{Kind:'Dialogue',CharacterId:'test-alias'}),
  block('Biblia',{Kind:'Dialogue',CharacterId:'bible:c5be8c011f67'}),
  block('Error heredado',{Kind:'Dialogue',CharacterId:'unknown-from-import'})
 ];
 const current=entries(doc);
 const edit={op:'editBlock',blockId:blocks[0].Id,fields:{Text:'Revisado'}};
 const patched=buildPatch(doc,current,[edit]);
 const after=applyScript(doc,nextValues(current,patched.entries));
 assert.deepEqual(after.Characters,doc.Characters);
 assert.deepEqual(after.Scenes[0].Blocks.map((b:any)=>b.CharacterId),blocks.map((b:any)=>b.CharacterId));
 assert.equal(after.Scenes[0].Blocks[0].Text,'Revisado');
 assert.ok(patched.warnings.some(w=>w.includes('"kind":"legacy"')&&w.includes('unknown-from-import')));
 assert.throws(()=>buildPatch(doc,current,[{...edit,fields:{CharacterId:'bible:000000000000'}}]),/dialogue_missing_character/);
 assert.throws(()=>buildPatch({...doc,Identity:{...doc.Identity,ProjectId:crypto.randomUUID()}},current,
  [{...edit,fields:{CharacterId:'rika'}}]),/dialogue_missing_character/);
 assert.throws(()=>buildPatch(doc,current,[{...edit,blockId:blocks[3].Id,fields:{CharacterId:'another-missing-id'}}]),/dialogue_missing_character/);
});

test('new dialogue issues cannot be multiplied by splitting unresolved legacy dialogue',()=>{
 const doc=structuredClone(fixture),line=block('Sin ficha. Otra línea.',{Kind:'Dialogue',CharacterId:'missing'});
 doc.Scenes[0].Blocks=[line];
 assert.throws(()=>buildPatch(doc,entries(doc),[{op:'splitBlock',blockId:line.Id,offsets:[10]}]),/dialogue_missing_character/);
});

test('removing the last source cue cannot silently orphan a surviving legacy speaker',()=>{
 const doc=structuredClone(fixture),name='PERSONA HEREDADA';
 const id='imported:'+createHash('sha256').update(name).digest('hex').slice(0,12).toUpperCase();
 const evidence=block('Diálogo de origen',{Kind:'Dialogue',CharacterId:id,SpeakerCue:name});
 const survivor=block('Diálogo del mismo personaje',{Kind:'Dialogue',CharacterId:id});
 doc.Scenes[0].Blocks=[evidence,survivor];
 assert.throws(()=>buildPatch(doc,entries(doc),[{op:'deleteBlocks',blockIds:[evidence.Id]}]),/dialogue_missing_character/);
 assert.doesNotThrow(()=>buildPatch(doc,entries(doc),[{op:'deleteBlocks',blockIds:[survivor.Id]}]));
});

test('automatic dialogue merging preserves speaker and delivery',()=>{
 const doc=structuredClone(fixture);
 doc.Characters=[{Id:'one',Name:'Persona 1'},{Id:'two',Name:'Persona 2'}];
 const first=block('A',{Kind:'Dialogue',CharacterId:'one'});
 const second=block('B',{Kind:'Dialogue',CharacterId:'two'});
 doc.Scenes[0].Blocks=[first,second];
 const merge={op:'mergeBlocks',blockIds:[first.Id,second.Id],primaryId:first.Id,separator:' '};
 assert.throws(()=>buildPatch(doc,entries(doc),[merge]),/merge_requires_explicit_attribution/);
 second.CharacterId=first.CharacterId;
 const current=entries(doc);
 const plan=buildPatch(doc,current,[merge]);
 assert.equal(applyScript(doc,nextValues(current,plan.entries)).Scenes[0].Blocks[0].Text,'A B');
});

test('an incidental dialogue needs an explicit valid label and never creates a catalog profile',()=>{
 const doc=structuredClone(fixture);
 const scene=doc.Scenes[0];
 scene.Blocks=[];
 const current=entries(doc);
 const props={Kind:'Dialogue',CharacterId:'incidental:guardia-1',SpeakerCue:'GUARDIA 1',Text:'Adelante.'};
 const insert=(fields:Record<string,unknown>)=>({op:'insertBlocks',sceneId:scene.Id,position:'start',blocks:[fields]});
 const plan=buildPatch(doc,current,[insert(props)]);
 const next=nextValues(current,plan.entries),after=applyScript(doc,next);
 const incidental=after.Scenes[0].Blocks[0];
 assert.equal(incidental.CharacterId,props.CharacterId);
 assert.deepEqual(after.Characters,doc.Characters);
 assert.throws(()=>buildPatch(doc,current,[insert({...props,SpeakerCue:'(O.S.)'})]),/invalid_incidental_speaker/);
 assert.throws(()=>buildPatch(doc,current,[insert({...props,Kind:'Action'})]),/invalid_incidental_speaker/);
 assert.throws(()=>buildPatch(doc,current,[insert({...props,CharacterId:'incidental:GUARDIA'})]),/invalid_incidental_speaker/);
 assert.throws(()=>buildPatch(doc,current,[insert({...props,CharacterId:'incidental:guardia\n'})]),/invalid_incidental_speaker/);
 assert.throws(()=>buildPatch(doc,current,[{op:'createCharacter',characterId:props.CharacterId,fields:{Name:'Guardia'}}]),/invalid_identifier/);
 const change=buildPatch(after,next,[{op:'editBlock',blockId:incidental.Id,fields:{Mode:'OffScreen'}}]);
 const edited=applyScript(after,nextValues(next,change.entries)).Scenes[0].Blocks[0];
 assert.equal(edited.SpeakerCue,props.SpeakerCue);
});

import {DatabaseSync,type SQLInputValue} from 'node:sqlite';
import {savePlan,summaryPage,summaryReviewed,setupPatchStorage,reviewPage} from '../src/patch-storage';
test('summary hashes every chunk, groups large warnings, shares the audit receipt and expires',()=>{
 const db=new DatabaseSync(':memory:');
 const sql={exec(q:string,...args:SQLInputValue[]){
  const rows=db.prepare(q).all(...args);
  return Object.assign(rows,{toArray:()=>rows,one:()=>rows[0]});
 }} as unknown as SqlStorage;
 setupPatchStorage(sql);
 const id=crypto.randomUUID(),sceneId=crypto.randomUUID(),layout=JSON.stringify([{Id:sceneId,Blocks:['b']}]);
 const plan={hash:'h',fingerprint:'f',workflowVersion:null,basis:'b',entries:[{key:'block:b',before:'a',after:'b',beforePosition:[0,0],afterPosition:[0,0],beforeRevision:0,afterRevision:1}],
  warnings:Array(600).fill(JSON.stringify({code:'legacy',reason:'repeated warning'})),operations:[],generatedIds:[],provenance:[]};
 savePlan(sql,'a',id,plan,true,false,layout);
 assert.equal(summaryReviewed(sql,id),false);
 const page=summaryPage(sql,id);
 assert.deepEqual(page.warnings,[{code:'legacy',count:600}]);assert.equal(page.warningsGrouped,true);
 assert.deepEqual(page.affectedScenes,[{sceneId,count:1}]);assert.equal(summaryReviewed(sql,id),true);
 let receipt;
 for(let n=0;n<20;n++){
  const result=reviewPage(sql,id,n,true);
  if('nextCursor' in result&&!result.nextCursor){receipt=result.reviewReceipt;break;}
 }
 assert.equal(receipt,page.reviewReceipt);
 db.exec("UPDATE patch_chunks SET body=body||' ' WHERE offset>0");
 assert.equal(summaryReviewed(sql,id),false);
 db.exec('UPDATE patch_plans SET expires=0');
 savePlan(sql,'a',crypto.randomUUID(),plan);
 for(const table of ['patch_summary_review','patch_scene_index','patch_review_receipts'])
  assert.equal(db.prepare('SELECT id FROM '+table+' WHERE id=?').get(id),undefined);
 db.close();
});
