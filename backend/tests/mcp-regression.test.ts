import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {URL as NodeURL} from 'node:url';
import {applyScript,blockChanges,headingChanges,patchIdentity,readScenes,scriptElements,scriptLines} from '../src/mcp-documents';
import {fingerprintElements} from '../src/drive-checkpoint';

const document=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
const entries=(doc:any)=>Object.fromEntries(Object.entries(scriptElements(doc)).map(([key,value])=>[key,{value,revision:1}]));
test('reading one scene in a 40-scene script parses only its blocks and preserves scene bases',()=>{
 const doc=structuredClone(document),template=doc.Scenes[0];
 doc.Scenes=Array.from({length:40},(_,i)=>({...template,Id:crypto.randomUUID(),Blocks:Array.from({length:54},()=>({...template.Blocks[0],Id:crypto.randomUUID()}))}));
 const values=entries(doc),first=doc.Scenes[0],last=doc.Scenes[39];
 // A getter in an unrequested block proves projection does not read the whole script.
 Object.defineProperty(values,'block:'+last.Blocks[0].Id,{get(){throw new Error('unrequested block parsed');}});
 const result=readScenes(values,0,1);assert.equal(result.totalScenes,40);assert.equal(result.scenes.length,1);assert.equal(result.scenes[0].Blocks.length,54);assert.equal(result.scenes[0].key,'scene:'+first.Id);assert.equal(result.scenes[0].base,1);
 assert.deepEqual(result.scenes[0].Blocks.map((b:any)=>b.Id),first.Blocks.map((b:any)=>b.Id));
 assert.deepEqual(readScenes(values,40,5),{totalScenes:40,scenes:[]});
});
test('patch identity is independent of field ordering and later collaborative fields',()=>{
 const values=entries(document),key='block:'+document.Scenes[0].Blocks[0].Id;
 const a=[{key,base:1,fields:{Text:'Technical test',Cue:'fixture'}}];
 const b=[{fields:{Cue:'fixture',Text:'Technical test'},base:1,key}];
 assert.equal(patchIdentity('blocks',a),patchIdentity('blocks',b));
 const before=blockChanges(values,a);
 values[key]!.value=JSON.stringify({...JSON.parse(values[key]!.value),Parenthetical:'Concurrent field'});
 assert.notEqual(before[0]!.value,blockChanges(values,a)[0]!.value);
 assert.notEqual(patchIdentity('blocks',a),patchIdentity('blocks',[{...a[0],base:2}]));
 assert.notEqual(patchIdentity('blocks',a),patchIdentity('scene-heading',a));
});
test('heading patch preserves document/scene/block identity and updates Word heading',async()=>{
 const doc=structuredClone(document),scene=doc.Scenes[0];scene.SourceHeading='01.01 OLD DATE';
 const values=entries(doc),before=await fingerprintElements(values);
 const change=headingChanges(values,{key:'scene:'+scene.Id,base:1,heading:'INT. FIXTURE — NEW DATE'})[0]!;
 const next={...values,[change.key]:{value:change.value,revision:2}},applied=applyScript(doc,next);
 assert.equal(applied.Id,doc.Id);assert.deepEqual(applied.Identity,doc.Identity);
 assert.equal(applied.Scenes[0].Id,scene.Id);assert.deepEqual(applied.Scenes[0].Blocks,scene.Blocks);
 assert.equal(applied.Scenes[0].SourceHeading,null);assert.ok(scriptLines(applied)[0]!.Text.includes('NEW DATE'));
 assert.notEqual(await fingerprintElements(next),before);
 assert.equal(doc.Scenes[0].SourceHeading,'01.01 OLD DATE');
 assert.throws(()=>headingChanges(values,{key:'block:'+scene.Blocks[0].Id,base:1,heading:'wrong target'}));
 assert.throws(()=>headingChanges(values,{key:'scene:'+scene.Id,base:1,heading:' '}));
});
