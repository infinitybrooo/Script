import test from 'node:test';
import assert from 'node:assert/strict';
import {scan,eligible,compareRevision} from '../src/mcp-editorial';

const block=(id:string,text:string,characterId:string|null)=>({Id:id,Kind:'Dialogue',Text:text,CharacterId:characterId});
const doc={Characters:[{Id:'akane',Name:'Akane'}],Scenes:[{Id:'scene',Heading:'Sala',Blocks:[block('a','Primera línea','akane'),block('b','¿Quién habla?',null),block('c','Última línea','akane')]}]};

test('ambiguity offers adjacent lines, scene cast and only the unresolved block',()=>{
 const {hits}=scan(doc,'review_ambiguities','','',0);
 assert.equal(hits.length,1);assert.equal(hits[0]!.key,'block:b');assert.equal(hits[0]!.before?.blockId,'a');assert.equal(hits[0]!.after?.blockId,'c');
 assert.deepEqual(hits[0]!.sceneCharacters,[{id:'akane',name:'Akane'}]);
});
test('search resumes without dropping a matching line and enforces speaker filter',()=>{
 const large={...doc,Scenes:[{...doc.Scenes[0],Blocks:Array.from({length:22},(_,n)=>block(String(n),'Árbol',n===21?'other':'akane'))}]};
 const first=scan(large,'search_season','árbol','akane',0),last=scan(large,'search_season','árbol','akane',20);
 assert.equal(first.hits.length,20);assert.equal(first.more,true);assert.deepEqual(last.hits.map(h=>h.key),['block:20']);assert.equal(last.more,false);
});
test('continuity excludes later seasons, later episodes and ambiguous numbering',()=>{
 for(const [season,episode,allowed] of [[1,'13',true],[2,'05',true],[2,'06',false],[3,'01',false],[2,'06-EXTRA',false]]){
  assert.equal(eligible({season,episode},'character_continuity',2,5),allowed);
 }
});
test('preview distinguishes reassignment, removal and insertion by stable ID',()=>{
 const after=structuredClone(doc);after.Scenes[0]!.Blocks=[block('b','¿Quién habla?','akane'),block('d','Nueva',null)];
 const diff=compareRevision(doc,after,0);
 assert.equal(diff.total,4);assert.deepEqual(diff.changes.map(c=>[c.key,c.change]),[['block:a','removed'],['block:b','changed'],['block:c','removed'],['block:d','added']]);
 assert.ok(diff.changes[1]!.fields.includes('CharacterId'));
});
