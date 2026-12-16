import test from 'node:test';import assert from 'node:assert/strict';
import {fixture} from './sync-fixture';import {callStudioTool} from '../src/mcp';
test('connector status separates user identity from official Drive and never exports credentials',async()=>{
 const f=await fixture();try{
  const result=await callStudioTool('studio_status',{},f.env,{sub:'admin',role:'administrator',display_name:'Admin'} as any,'scripts:read','a'.repeat(64),async()=>Response.json({access_token:'do-not-export'})) as any;
  assert.equal(result.connectorVersion,'1.16.0');assert.equal(result.account.name,'Admin');assert.equal(result.drive.connected,true);assert.ok(!JSON.stringify(result).includes('do-not-export'));assert.ok(!JSON.stringify(result).includes('refresh_encrypted'));
  const reader=await callStudioTool('studio_status',{},f.env,{role:'reader',display_name:'Reader'} as any,'scripts:read','a'.repeat(64),async()=>{throw new Error('Reader must not touch central Drive');}) as any;
  assert.deepEqual(reader.drive,{administratorRequired:true});
  await assert.rejects(callStudioTool('studio_status',{},f.env,{role:'reader'} as any,'scripts:comment','a'.repeat(64),fetch),{code:'insufficient_scope'});
 }finally{f.db.close();}
});
