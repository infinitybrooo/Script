import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readScriptPage} from '../src/mcp-reading';

test('bounded pages reconstruct an oversized block and empty scene in order',()=>{
 const first={Heading:'INT. CABINA — DÍA'};
 const second={Heading:'EXT. CABINA — NOCHE'};
 const block={Id:'huge',Kind:'Dialogue',Text:'«😀 \\ " texto»\n'.repeat(9_000)};
 const value=(input:unknown)=>({value:JSON.stringify(input),revision:3});
 const values={layout:value([{Id:'one',Blocks:['huge']},{Id:'two',Blocks:[]}]),
  'scene:one':value(first),'block:huge':value(block),'scene:two':value(second)};
 const revision='a'.repeat(64);
 let cursor:string|undefined, pages=0, fragment='';
 const reconstructed=[];
 do {
  assert.ok(++pages<100);
  const page=readScriptPage(values,0,2,revision,cursor);
  assert.ok(new TextEncoder().encode(JSON.stringify(page)).length<=10000);
  for(const record of page.records){
   assert.equal(record.offset,fragment.length);
   assert.doesNotMatch(record.fragment,/[\uD800-\uDBFF]$/u);
   fragment+=record.fragment;
   if(record.last){reconstructed.push(JSON.parse(fragment));fragment='';}
  }
  cursor=page.nextCursor??undefined;
  if(cursor)assert.throws(()=>readScriptPage(values,0,2,'b'.repeat(64),cursor),/document_changed_read_again/);
  assert.equal(page.complete,!cursor);
 } while(cursor);
 assert.deepEqual(reconstructed,[{...first,key:'scene:one',base:3},{...block,key:'block:huge',base:3},{...second,key:'scene:two',base:3}]);
});
