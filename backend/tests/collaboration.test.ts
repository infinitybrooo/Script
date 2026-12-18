import test from 'node:test';import assert from 'node:assert/strict';import {editLab,initialLab} from '../src/collaboration-model';
const op=(id:string,block:string,base:number,text:string)=>({type:'edit',opId:id,block,base,text});
test('different blocks converge; same block refuses a stale edit without overwriting',()=>{let state=initialLab();state=editLab(state,'fixture-A',op('a','action',0,'A ñ 日本語 💜')).state;state=editLab(state,'fixture-B',op('b','dialogue',0,'B')).state;assert.equal(state.revision,2);assert.equal(state.blocks[0]!.text,'A ñ 日本語 💜');assert.equal(state.blocks[1]!.text,'B');const conflict=editLab(state,'fixture-B',op('c','action',0,'stale'));assert.equal(conflict.status,'conflict');assert.deepEqual(conflict.state,state);});
test('reconnect retries are idempotent, bound to user and immutable operation payload',()=>{const first=editLab(initialLab(),'a',op('one','action',0,'text'));assert.equal(first.status,'accepted');assert.equal(editLab(first.state,'a',op('one','action',0,'text')).status,'duplicate');assert.equal(editLab(first.state,'a',op('one','action',0,'other')).status,'invalid');assert.equal(editLab(first.state,'b',op('one','action',0,'text')).status,'conflict');const restored=JSON.parse(JSON.stringify(first.state));assert.equal(editLab(restored,'a',op('one','action',0,'text')).status,'duplicate');});
test('invalid and oversized edits preserve room state',()=>{const state=initialLab();for(const value of [null,op('x','missing',0,'x'),op('x','action',-1,'x'),op('x','action',0,'x'.repeat(12001))])assert.notEqual(editLab(state,'a',value).status,'accepted');assert.deepEqual(state,initialLab());});

test('sendAll serializes once and closes only the revoked socket',async()=>{
 const {registerHooks}=await import('node:module');
 const hooks=registerHooks({resolve(specifier,context,next){
  return specifier==='cloudflare:workers'?{shortCircuit:true,url:'data:text/javascript,export class DurableObject {}'}:next(specifier,context);
 }});
 try{
  const {ScriptRoom}=await import('../src/script-room');
  const sent:[string,string][]=[],closed:[string,number,string][]=[];
  const sockets=['a','revoked','b'].map(sub=>({
   deserializeAttachment:()=>({sub}),
   send:(text:string)=>sent.push([sub,text]),
   close:(code:number,reason:string)=>closed.push([sub,code,reason])
  }));
  const room=Object.assign(Object.create(ScriptRoom.prototype),{
   ctx:{getWebSockets:()=>sockets},role:async({sub}:{sub:string})=>sub==='revoked'?null:'editor'
  });
  let count=0;
  await room.sendAll({toJSON(){count++;return {type:'snapshot'};}});
  assert.deepEqual(sent,[['a','{"type":"snapshot"}'],['b','{"type":"snapshot"}']]);
  assert.equal(sent[0]![1],sent[1]![1]);
  assert.deepEqual(closed,[['revoked',1008,'Access revoked']]);
  assert.equal(count,1);
 }finally{hooks.deregister();}
});
