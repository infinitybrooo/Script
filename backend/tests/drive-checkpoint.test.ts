import {URL as NodeURL} from 'node:url';import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';import {fixture} from './sync-fixture';import {activeElements,fingerprintElements,matchesSharedDocument,publicationFingerprint} from '../src/drive-checkpoint';import {singletonKeys,validateElements,type Elements} from '../src/script-model';
const native=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8'));
const project='c4ea7001-11f1-4111-8111-000000000001';
function setupDoc(){const doc=structuredClone(native.document);doc.Identity.ProjectId=project;const values:Elements=Object.fromEntries(Object.entries(native.values).map(([k,value])=>[k,{value:value as string,revision:1}]));return {doc,values};}
function form(doc:unknown,sharedFingerprint:string,base=''){const data=new FormData();const d=doc as any;data.set('metadata',JSON.stringify({Id:d.Id,Identity:d.Identity,Season:d.Season,Title:d.Title,Scenes:[{}],sharedFingerprint}));data.set('cgs',new File([JSON.stringify(doc)],'fixture.cgs.json'));data.set('word',new File(['word fixture'],'fixture.docx'));data.set('baseHash',base);return data;}
test('C# and TypeScript shared fingerprints agree on a real portable CGS fixture',async()=>{const {doc,values}=setupDoc();assert.equal(await fingerprintElements(values),native.fingerprint);assert.equal(matchesSharedDocument(JSON.stringify(doc),values,project,doc.Id),true);});
test('inactive deleted blocks do not block publication and changing active text invalidates proof',async()=>{const {doc,values}=setupDoc();values['block:00000000-0000-4000-8000-000000000001']={value:'{"Text":"deleted"}',revision:3};assert.equal(await fingerprintElements(values),native.fingerprint);assert.equal(Object.keys(activeElements(values)).length,Object.keys(native.values).length);doc.Scenes[0].Blocks[0].Text='Unconfirmed local text';assert.equal(matchesSharedDocument(JSON.stringify(doc),values,project,doc.Id),false);});
test('shared proof cannot be used to publish another identity or a tampered document',()=>{const {doc,values}=setupDoc();assert.equal(matchesSharedDocument(JSON.stringify({...doc,Id:'wrong'}),values,project,doc.Id),false);assert.equal(matchesSharedDocument(JSON.stringify({...doc,Title:'wrong'}),values,project,doc.Id),false);assert.equal(matchesSharedDocument('{broken',values,project,doc.Id),false);});
test('verified current shared snapshot can advance a stale Drive base and confirms only a complete pair',async()=>{
 const f=await fixture();try{await f.call('/v1/admin/projects/ensure-cheatguys',{});const {doc,values}=setupDoc();const fp=await fingerprintElements(values);const receipts:string[]=[];
 f.setRoom({checkDriveSave:async(_m:unknown,p:string,raw:string)=>publicationFingerprint(raw,values,project,doc.Id,p),confirmDriveSave:async(_m:unknown,_p:string,hash:string)=>{receipts.push(hash);}});
 const url=`/v1/projects/${project}/documents/${doc.Id}`;f.failUpload(2);assert.equal((await f.call(url,form(doc,fp,'stale'))).status,502);assert.equal(receipts.length,0);assert.equal(f.db.prepare('SELECT COUNT(*) n FROM api_documents').get()!.n,0);
 assert.equal((await f.call(url,form(doc,fp,'stale'))).status,200);assert.equal(receipts.length,1);assert.equal(f.contents.size,2);assert.equal((await f.call(url,form(doc,fp,'older'))).status,200);assert.equal(f.contents.size,2);
 const damaged=structuredClone(doc);damaged.Scenes[0].Blocks[0].Text='Not acknowledged';assert.equal((await f.call(url,form(damaged,fp,'stale'))).status,409);assert.equal(receipts.length,2);
 }finally{f.db.close();}
});
// Rooms gain `characters` once a cast is edited; installed apps (Windows 1.15.1, Android 0.13.0) hash without it.
function withCast(values:Elements,cast:unknown):Elements{return {...values,characters:{value:JSON.stringify(cast),revision:1}};}
test('the shared singleton keys are one list and validation follows it',()=>{
 assert.deepEqual([...singletonKeys],['metadata','layout','characters']);
 for(const key of singletonKeys)assert.equal(validateElements({[key]:'[]'}),true,key);
 assert.equal(validateElements({other:'[]'}),false);
});
test('publication accepts the official or the pre-cast fingerprint and always answers with the official one',async()=>{
 const {doc,values}=setupDoc(),raw=JSON.stringify(doc),room=withCast(values,doc.Characters);
 const legacy=await fingerprintElements(values),official=await fingerprintElements(room);assert.notEqual(legacy,official);
 assert.equal(await publicationFingerprint(raw,room,project,doc.Id,official),official);
 assert.equal(await publicationFingerprint(raw,room,project,doc.Id,legacy),official);
 assert.equal(await publicationFingerprint(raw,room,project,doc.Id,'f'.repeat(64)),null);
 const changed=structuredClone(doc);changed.Characters[0].Notes='Ficha distinta';
 for(const offered of [legacy,official])assert.equal(await publicationFingerprint(JSON.stringify(changed),room,project,doc.Id,offered),null);
 // Without a shared cast nothing changes: one fingerprint, and the document cast is not compared.
 assert.equal(await publicationFingerprint(JSON.stringify(changed),values,project,doc.Id,legacy),legacy);
 assert.equal(await publicationFingerprint(raw,values,project,doc.Id,official),null);
});
test('omitted profile fields equal the C# defaults, while order and extra fields still count',()=>{
 const {doc,values}=setupDoc();
 const written={Id:'a',Name:'A',FullName:'',VoiceT1:'',SourceUrl:'',BibleProfile:'',WorkingProfile:'',Notes:'',AccentColor:'#BCA9DC',ReferenceImageBase64:null,ProfileFields:{},Favorite:false};
 const other={...written,Id:'b',Name:'B'},matches=(cast:unknown[],room:unknown[])=>matchesSharedDocument(JSON.stringify({...doc,Characters:cast}),withCast(values,room),project,doc.Id);
 assert.equal(matches([written,other],[{Id:'a',Name:'A'},{Id:'b',Name:'B'}]),true);
 assert.equal(matches([{Id:'a',Name:'A'}],[written]),true);
 assert.equal(matches([other,written],[written,other]),false);
 assert.equal(matches([written],[{...written,Extra:'x'}]),false);
 assert.equal(matches([{...written,Extra:'x'}],[written]),false);
 for(const [field,value] of Object.entries({FullName:'x',AccentColor:'#000000',ReferenceImageBase64:'AA==',ProfileFields:{age:'1'},Favorite:true}))
  assert.equal(matches([{...written,[field]:value}],[{Id:'a',Name:'A'}]),false,field);
 // Scenes and blocks stay exact.
 const block=structuredClone(doc);delete block.Scenes[0].Blocks[0].Cue;
 assert.equal(matchesSharedDocument(JSON.stringify(block),values,project,doc.Id),false);
});
test('an installed app saves a room with a shared cast and the receipt keeps the official fingerprint',async()=>{
 const f=await fixture();try{await f.call('/v1/admin/projects/ensure-cheatguys',{});const {doc,values}=setupDoc(),room=withCast(values,doc.Characters);
  const legacy=await fingerprintElements(values),official=await fingerprintElements(room);const confirmed:string[]=[];
  f.setRoom({checkDriveSave:async(_m:unknown,p:string,raw:string)=>publicationFingerprint(raw,room,project,doc.Id,p),confirmDriveSave:async(_m:unknown,p:string)=>{confirmed.push(p);}});
  const url=`/v1/projects/${project}/documents/${doc.Id}`;
  assert.equal((await f.call(url,form(doc,legacy,'stale'))).status,200);assert.deepEqual(confirmed,[official]);
  // The identical-bytes shortcut confirms with the official fingerprint too.
  assert.equal((await f.call(url,form(doc,legacy,'older'))).status,200);assert.deepEqual(confirmed,[official,official]);
  const changed=structuredClone(doc);changed.Characters[0].Notes='Ficha distinta';
  for(const rejected of [form(changed,legacy),form(doc,'f'.repeat(64))]){const r=await f.call(url,rejected);assert.equal(r.status,409);assert.equal((await r.json() as {error:string}).error,'shared_document_changed');}
  assert.equal(confirmed.length,2);
 }finally{f.db.close();}
});
