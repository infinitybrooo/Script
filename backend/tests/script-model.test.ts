import test from 'node:test';import assert from 'node:assert/strict';import {applyElements,validateElements} from '../src/script-model';import {fixture} from './sync-fixture';
const block='block:11111111-2222-4333-8444-555555555555';
test('semantic block batches preserve metadata and reject stale mixed batches atomically',()=>{const state={[block]:{value:'{"Text":"ñ 日本語 💜","Kind":"Dialogue","CharacterId":"akane"}',revision:1},metadata:{value:'untouched',revision:3}};const change={key:block,base:1,value:'{"Text":"Nuevo","Kind":"Dialogue","CharacterId":"akane"}'};assert.equal(applyElements(state,[change]).status,'accepted');assert.equal(applyElements(state,[change]).next.metadata.value,'untouched');assert.equal(state[block].revision,1);assert.equal(applyElements(state,[change,{key:'metadata',base:0,value:'bad'}]).status,'conflict');assert.deepEqual(applyElements(state,[change,{key:'metadata',base:0,value:'bad'}]).next,state);assert.equal(applyElements(state,[change,change]).status,'invalid');});
test('profile job title never elevates permissions and unsafe fields do not become roles',async()=>{const f=await fixture();try{assert.equal((await f.call('/v1/me/profile',{jobTitle:'Guionista'},false,'PATCH')).status,401);const r=await f.call('/v1/me/profile',{jobTitle:'Director',role:'reader',picture_url:'https://wrong.test'},true,'PATCH');assert.equal(r.status,200);const p=await r.json() as any;assert.equal(p.job_title,'Director');assert.equal(p.role,'administrator');assert.equal(p.picture_url,'');const current=await (await f.call('/v1/me',undefined,true,'GET')).json() as any;assert.ok(current.permissions.includes('Administrar estudio'));}finally{f.db.close();}});

test('production-sized layouts are accepted without widening individual block limits',()=>{
 const scene=crypto.randomUUID(),ids=Array.from({length:1800},()=>crypto.randomUUID());
 const layout=JSON.stringify([{Id:scene,Blocks:ids}]);assert.ok(layout.length>60000);
 const values:Record<string,string>={metadata:'{}',layout,['scene:'+scene]:'{}'};
 for(const id of ids)values['block:'+id]='{"Text":"Ensayo"}';
 assert.equal(validateElements(values),true);
 assert.equal(applyElements({layout:{value:'[]',revision:1}},[{key:'layout',base:1,value:layout}]).status,'accepted');
 assert.equal(validateElements({['block:'+ids[0]]:'x'.repeat(60001)}),false);
 assert.equal(validateElements({layout:'x'.repeat(500001)}),false);
});

test('Google picture validation rejects lookalike hosts, credentials and insecure URLs',async()=>{const {safeGooglePicture}=await import('../src/security');assert.equal(safeGooglePicture('https://lh3.googleusercontent.com/photo'),'https://lh3.googleusercontent.com/photo');for(const u of ['https://evilgoogleusercontent.com/x','https://googleusercontent.com.evil.test/x','https://user@lh3.googleusercontent.com/x','http://lh3.googleusercontent.com/x','file:///private'])assert.equal(safeGooglePicture(u),'');});
