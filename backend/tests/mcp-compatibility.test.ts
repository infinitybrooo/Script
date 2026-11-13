import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {URL as NodeURL} from 'node:url';
import {applyScript,scriptElements,readScenes,headingChanges,patchIdentity} from '../src/mcp-documents';
import {forwardMcp} from '../src/mcp-router';
import {hash} from '../src/security';
import {callStudioTool} from '../src/mcp';
import {fixture} from './sync-fixture';

const doc=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
const elements=()=>Object.fromEntries(Object.entries(scriptElements(doc)).map(([key,value])=>[key,{value,revision:4}]));

test('MCP scene projection preserves native IDs, order and revisions without cloning unrelated scenes',()=>{
 const values=elements(),page=readScenes(values,0,1);
 assert.equal(page.totalScenes,doc.Scenes.length);assert.equal(page.scenes.length,1);
 assert.equal(page.scenes[0].Id,doc.Scenes[0].Id);assert.equal(page.scenes[0].base,4);
 assert.equal(page.scenes[0].key,'scene:'+doc.Scenes[0].Id);
 assert.deepEqual(page.scenes[0].Blocks.map((b:{Id:string})=>b.Id),doc.Scenes[0].Blocks.map((b:{Id:string})=>b.Id));
 assert.ok(page.scenes[0].Blocks.every((b:{Id:string;key:string;base:number})=>b.key==='block:'+b.Id&&b.base===4));
 assert.deepEqual(readScenes(values,99999,2).scenes,[]);
});
test('optimized applyScript preserves source identity and does not retain removed scenes',()=>{
 const values=elements(),before=JSON.stringify(doc);assert.deepEqual(applyScript(doc,values),doc);
 values.layout!.value=JSON.stringify(JSON.parse(values.layout!.value).slice(0,1));
 assert.equal(applyScript(doc,values).Scenes.length,1);assert.equal(JSON.stringify(doc),before);
});
test('heading patch clears stale export heading without changing IDs or block content',()=>{
 const values=elements(),key='scene:'+doc.Scenes[0].Id,before=JSON.stringify(values);
 const change=headingChanges(values,{key,base:4,heading:'INT. ESTUDIO — NOCHE'})[0]!;
 assert.equal(change.key,key);assert.equal(change.base,4);assert.equal(JSON.parse(change.value).SourceHeading,null);
 const updated=applyScript(doc,{...values,[key]:{value:change.value,revision:5}});
 assert.equal(updated.Scenes[0].Id,doc.Scenes[0].Id);assert.deepEqual(updated.Scenes[0].Blocks,doc.Scenes[0].Blocks);
 assert.equal(JSON.stringify(values),before);
 for(const patch of [null,{}, {key,base:-1,heading:'x'},{key,base:4,heading:' '},{key,base:4,heading:'x'.repeat(2001)},{key:'metadata',base:4,heading:'x'}])assert.throws(()=>headingChanges(values,patch));
});
test('logical patch identity ignores property order but retains array order and operation kind',()=>{
 assert.equal(patchIdentity('blocks',[{key:'x',base:1,fields:{Text:'ñ',Cue:'x'}}]),patchIdentity('blocks',[{fields:{Cue:'x',Text:'ñ'},base:1,key:'x'}]));
 assert.notEqual(patchIdentity('blocks',[1,2]),patchIdentity('blocks',[2,1]));
 assert.notEqual(patchIdentity('blocks',[]),patchIdentity('scene-heading',[]));
});
test('MCP routing hashes connector credentials and preserves request; native tokens use anonymous discovery gateway',async()=>{
 const names:string[]=[],requests:Request[]=[];
 const env={MCP_GATEWAYS:{getByName:(name:string)=>{names.push(name);return {fetch:async(request:Request)=>{requests.push(request);return Response.json({ok:true});}};}}} as unknown as Env;
 for(const authorization of ['', 'Bearer '+ 'a'.repeat(64),'Bearer mcp_'+'b'.repeat(64)]){
  const request=new Request('https://test/mcp',{method:'POST',headers:{Authorization:authorization},body:'{}'});
  assert.equal((await forwardMcp(request,env)).status,200);assert.equal(requests.at(-1),request);
 }
 assert.deepEqual(names.slice(0,2),['anonymous','anonymous']);assert.equal(names[2],await hash('Bearer mcp_'+'b'.repeat(64)));
 assert.ok(!names[2]!.includes('mcp_'));
});
test('MCP episode inventory distinguishes published pair from current shared confirmation',async()=>{
 const f=await fixture();try{
  const project='00000000-0000-4000-8000-000000000001',id='00000000-0000-4000-8000-000000000002';
  f.db.prepare('INSERT INTO projects(id,name,drive_folder_id) VALUES(?,?,?)').run(project,'QA inventory','fixture-root');
  f.db.prepare('INSERT INTO api_documents VALUES(?,?,?,?,?,?,?,?)').run(project,id,'a'.repeat(64),'cgs-fixture','word-fixture','QA',1,1);
  const result=await callStudioTool('studio_episodes',{projectId:project},f.env,{sub:'admin',role:'administrator',display_name:'Admin',email:'admin@example.test',active:1},'scripts:read','a'.repeat(64),async()=>{throw Error('Inventory must not read Drive');}) as {guardadoDrive:null;revisionDriveDisponible:boolean}[];
  assert.equal(result[0]!.revisionDriveDisponible,true);assert.equal(result[0]!.guardadoDrive,null);
  await assert.rejects(()=>callStudioTool('read_script',{projectId:project,documentId:id},f.env,{sub:'admin',role:'administrator',display_name:'Admin',email:'admin@example.test',active:1},'scripts:read','a'.repeat(64),async(input)=>String(input).includes('oauth2.googleapis.com')?Response.json({access_token:'fixture'}):new Response(null)),{code:'document_download_failed',status:502});
  await assert.rejects(()=>callStudioTool('edit_scene_heading',{},f.env,{sub:'admin',role:'administrator',display_name:'Admin',email:'admin@example.test',active:1},'scripts:read','a'.repeat(64),fetch),{code:'insufficient_scope'});
 }finally{f.db.close();}
});
