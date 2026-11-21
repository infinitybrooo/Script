import test from 'node:test';
import assert from 'node:assert/strict';
import {fixture} from './sync-fixture';
import {hash} from '../src/security';

test('pending registered chapter opens native collaboration without Drive and retains creation author',async()=>{
 const f=await fixture();try{
  await f.call('/v1/admin/projects/ensure-cheatguys',{});
  const project='c4ea7001-11f1-4111-8111-000000000001',document=crypto.randomUUID(),request=crypto.randomUUID();
  const draft=JSON.stringify({Id:document,Title:'Ensayo',Season:1,Episode:'01',Identity:{ProjectId:project,Episode:'01',Category:'Episode'},Characters:[],Scenes:[]});
  f.db.prepare('INSERT INTO mcp_script_creations(project_id,request_id,document_id,actor_sub,actor_name,request_hash,draft,draft_hash,season,category,episode_key,created_at) VALUES(?,?,?,?,?,?,?,?,?,?,?,?)').run(project,request,document,'admin','Autor original','digest',draft,await hash(draft),1,'Episode','1',123);
  let replay=0,sockets=0;
  f.setRoom({connectorCreate:async(_m:unknown,id:string,_v:unknown,author:string,sub:string,at:number)=>{replay++;assert.equal(id,request);assert.equal(author,'Autor original');assert.equal(sub,'admin');assert.equal(at,123);},fetch:async()=>{sockets++;return Response.json({connected:true});}});
  f.oauthFailure(400);
  const r=await f.call(`/v1/projects/${project}/documents/${document}/live`,undefined,true,'GET');assert.equal(r.status,200);assert.equal(replay,1);assert.equal(sockets,1);
  assert.equal((await f.call(`/v1/projects/${project}/documents/${crypto.randomUUID()}/live`,undefined,true,'GET')).status,404);
  assert.equal((await f.call(`/v1/projects/${crypto.randomUUID()}/documents/${document}/live`,undefined,true,'GET')).status,403);
  assert.equal((await f.call(`/v1/projects/${project}/documents/${document}/live`,undefined,false,'GET')).status,401);
 }finally{f.db.close();}
});

test('Drive status verifies authorization and distinguishes revoked grant from service outage',async()=>{
 const f=await fixture();try{
  const status=async()=>{const r=await f.call('/v1/admin/drive/status',undefined,true,'GET');assert.equal(r.status,200);return r.json() as Promise<any>;};
  assert.equal((await status()).connected,true);
  f.oauthFailure(400);const expired=await status();assert.equal(expired.connected,false);assert.equal(expired.error,'drive_reauthorization_required');
  assert.equal((await f.call('/v1/admin/drive/files',undefined,true,'GET')).status,409);
  f.oauthFailure(503);assert.equal((await status()).error,'drive_temporarily_unavailable');assert.equal((await f.call('/v1/admin/drive/files',undefined,true,'GET')).status,503);
  f.oauthFailure(0);assert.equal((await status()).connected,true);
  assert.equal(f.db.prepare('SELECT count(*) n FROM drive_connection').get()!.n,1);
 }finally{f.db.close();}
});
