import test from 'node:test';
import assert from 'node:assert/strict';
import {seasonQuery} from '../src/editorial-search';
import {callStudioTool} from '../src/mcp';
import {hash} from '../src/security';

const project=crypto.randomUUID(),user={sub:'u',email:'',display_name:'Ana',role:'reader' as const,active:1};
const http=async()=>{throw Error('unexpected fetch');};
async function fixture(counts:number[],allowed=true,badHash=false,broken=''){
 const drafts=await Promise.all(counts.map(async(count,i)=>{
  const document_id=crypto.randomUUID(),draft=i===0&&broken?broken:JSON.stringify({Id:document_id,Identity:{ProjectId:project},Title:'Ensayo',Season:1,Episode:String(i+1),
   Characters:[{Id:'ana',Name:'Ana'}],Scenes:[{Id:crypto.randomUUID(),Heading:'Sala',Blocks:Array.from({length:Math.abs(count)},()=>({
    Id:crypto.randomUUID(),Kind:'Dialogue',CharacterId:'ana',Text:count<0?'x'.repeat(5242881):'hola'}))}]});
  return {project_id:project,document_id,draft,draft_hash:badHash&&i===0?'0'.repeat(64):await hash(draft),season:1};
 }));
 const DB={prepare:(q:string)=>({bind:(...args:string[])=>({
  all:()=>({results:q.startsWith('SELECT c.*')?drafts:[]}),
  first:()=>q.includes('FROM projects')?{drive_folder_id:'x',role:allowed?'reader':null}:q.includes('FROM project_permissions')?{role:'reader'}:
   q.includes('FROM mcp_script_creations')?drafts.find(d=>d.document_id===args[1]&&(d.draft===broken||JSON.parse(d.draft).Scenes[0].Blocks.length)):null
 })})};
 return {DB,SCRIPT_ROOMS:{getByName:()=>({connectorSnapshot:()=>({values:{}}),connectorCreate:()=>{}})}} as unknown as Env;
}
const args={mode:'search' as const,season:1,query:'hola'};
test('HTTP y MCP comparten resultados y cursor entre episodios',async()=>{
 const env=await fixture([12,12,1,1]);
 const page=await seasonQuery(env,user,'t',project,args,http);
 const mcp=await callStudioTool('search_season',{projectId:project,season:1,query:'hola'},env,user,'scripts:read','t',http) as any;
 assert.equal(page.hits.length,20);assert.deepEqual(page.next,{documentOffset:1,matchOffset:8});
 assert.deepEqual(page.hits.map(h=>h.blockId),mcp.hits.map((h:any)=>h.key.slice(6)));
 const tail=await seasonQuery(env,user,'t',project,{...args,cursor:page.next!},http);
 assert.equal(new Set([...page.hits,...tail.hits].map(h=>h.blockId)).size,26);assert.equal(tail.next,null);
});
test('omite ausentes y archivos grandes, conserva continuidad y exige acceso',async()=>{
 const env=await fixture([0,-1,1,1]);
 const page=await seasonQuery(env,user,'t',project,{mode:'continuity',season:1,characterId:'ana',throughEpisode:4},http);
 assert.deepEqual(page.skipped.map(s=>s.reason),['document_missing','document_too_large']);assert.equal(page.hits[0]?.speaker,'Ana');assert.equal(page.next?.documentOffset,3);
 await assert.rejects(seasonQuery(await fixture([],false),user,'t',project,args,http),{status:403});
});
test('rechaza parámetros obligatorios ausentes',async()=>{
 const env=await fixture([1]);
 for(const body of [{mode:'search'},{mode:'continuity',characterId:'ana'},{mode:'continuity',throughEpisode:1}] as const)
  await assert.rejects(seasonQuery(env,user,'t',project,{season:1,...body},http),{status:400,code:'invalid_arguments'});
});
test('search filtra por ID exacto y continuity respeta el episodio límite',async()=>{
 const env=await fixture([1,1]);
 for(const [characterId,n] of [['ana',2],['Ana',0]] as const)
  assert.equal((await seasonQuery(env,user,'t',project,{...args,characterId},http)).hits.length,n);
 const page=await seasonQuery(env,user,'t',project,{mode:'continuity',season:1,characterId:'ana',throughEpisode:1},http);
 assert.deepEqual(page.hits.map(h=>h.episode),['1']);
});
test('omite el documento con hash incorrecto y continúa',async()=>{
 const page=await seasonQuery(await fixture([1,1],true,true),user,'t',project,args,http);
 assert.deepEqual(page.skipped.map(s=>s.reason),['hash_mismatch']);
 assert.equal(page.hits[0]?.episode,'2');
});
test('acepta los campos opcionales nulos que envían las apps',async()=>{
 const env=await fixture([1,1]);
 const body={...args,characterId:null,throughEpisode:null,cursor:null} as any;
 assert.equal((await seasonQuery(env,user,'t',project,body,http)).hits.length,2);
 assert.equal((await seasonQuery(env,user,'t',project,{...body,characterId:'ana'},http)).hits.length,2);
});
test('un guion ilegible se omite con aviso y el MCP también lo informa',async()=>{
 for(const broken of ['{}']){
  const env=await fixture([1,1],true,false,broken);
  const page=await seasonQuery(env,user,'t',project,args,http);
  assert.deepEqual(page.skipped.map(s=>s.reason),['document_invalid']);assert.equal(page.hits[0]?.episode,'2');
  const mcp=await callStudioTool('search_season',{projectId:project,season:1,query:'hola'},env,user,'scripts:read','t',http) as any;
  assert.deepEqual(mcp.skipped,page.skipped);
 }
});
