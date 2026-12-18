import {readFileSync} from 'node:fs';
import {URL} from 'node:url';
import test from 'node:test';
import assert from 'node:assert/strict';
import {usagePage} from '../src/season-usage';
import {scriptElements} from '../src/mcp-documents';
import {hash} from '../src/security';

const project=crypto.randomUUID(),user={sub:'u',email:'',display_name:'Ana',role:'reader' as const,active:1};
const http=async()=>{throw Error('unexpected fetch');};
async function fixture(counts:number[],access={allowed:true},vector?:{script:any;cast:any[]}){
 const drafts=await Promise.all(counts.map(async(count,i)=>{
  const document_id=crypto.randomUUID(),draft=JSON.stringify({SchemaVersion:5,Id:document_id,Identity:{ProjectId:project},Title:'Ensayo',Season:1,Episode:String(i+1),
   Characters:vector?.cast??[{Id:'ana',Name:'Ana'}],Scenes:vector?.script.Scenes??[{Id:crypto.randomUUID(),Heading:'Sala',Blocks:Array.from({length:Math.abs(count)},()=>({
    Id:crypto.randomUUID(),Kind:'Dialogue',CharacterId:count>100?'id'+crypto.randomUUID():'ana',Text:count<0?' ':'hola'}))}]});
  return {project_id:project,document_id,draft,draft_hash:await hash(draft),season:1};
 }));
 const DB={prepare:(q:string)=>({bind:(...args:string[])=>({
  all:()=>({results:q.startsWith('SELECT c.*')?drafts.filter((_,i)=>counts[i]!==0):
   q.startsWith('SELECT d.*')?drafts.flatMap((d,i)=>counts[i]===0?[{...d,episode:String(i+1),word_id:null,cgs_id:'cgs'}]:[]):[]}),
  first:()=>q.includes('FROM projects')?{drive_folder_id:'x',role:access.allowed?'reader':null}:q.includes('FROM project_permissions')?{role:'reader'}:
   q.includes('FROM mcp_script_creations')?drafts.find(d=>d.document_id===args[1]):null
 })})};
 function getByName(key:string){
  return {connectorSnapshot:()=>{
   const doc=JSON.parse(drafts.find(d=>key.endsWith(d.document_id))!.draft);
   if(doc.Episode==='3')doc.Scenes[0].Blocks[0].Text='Cambio de sala';
   return {values:Object.fromEntries(Object.entries(scriptElements(doc)).map(([k,value])=>[k,{value,revision:2}]))};
  }};
 }
 return {DB,SCRIPT_ROOMS:{getByName}} as unknown as Env;
}

test('resúmenes ordenados, sala activa, omisiones y permisos por página',async()=>{
 const access={allowed:true},env=await fixture([1,0,1,-1],access);
 const read=(cursor?:{documentOffset:number;matchOffset:number})=>usagePage(env,user,'t',project,{season:1,cursor},http);
 const page=await read();
 assert.deepEqual(await read(),page);
 assert.equal(page.totalDocuments,4);
 assert.deepEqual(page.episodes.map(e=>[e.documentOffset,e.episode,e.rows[0].words]),[[0,'1',1],[2,'3',3]]);
 assert.deepEqual(page.episodes[0].rows,[{characterId:'ana',name:'Ana',spoken:1,words:1,scenes:1,thoughts:0,songs:0,written:0,localOnly:true}]);
 assert.deepEqual(page.skipped.map(x=>x.reason),['document_missing']);
 assert.deepEqual(page.next,{documentOffset:3,matchOffset:0});
 const tail=await read(page.next!);
 assert.equal(tail.next,null);assert.deepEqual(tail.episodes.map(e=>[e.episode,e.rows]),[['4',[]]]);
 access.allowed=false;
 await assert.rejects(read(page.next!),{status:403});
 for(const cursor of [{documentOffset:-1,matchOffset:0},{documentOffset:1,matchOffset:1}])
  await assert.rejects(read(cursor),{status:400});
});
test('avanza tres omisiones y conserva todas las filas',async()=>{
 const env=await fixture([0,0,0,1200]);
 const first=await usagePage(env,user,'t',project,{season:1},http);
 assert.equal(first.skipped.length,3);
 const last=await usagePage(env,user,'t',project,{season:1,cursor:first.next!},http);
 assert.equal(JSON.parse(JSON.stringify(last)).episodes[0].rows.length,1200);
});

test('cada resumen conserva el vector de estadísticas compartido con Core',async()=>{
 const url=new URL('../../tests/fixtures/script-statistics.json',import.meta.url);
 for(const vector of JSON.parse(readFileSync(url,'utf8'))){
  for(const scene of vector.script.Scenes)for(const block of scene.Blocks)block.Id=crypto.randomUUID();
  const env=await fixture([1],undefined,vector);
  const page=await usagePage(env,user,'t',project,{season:1},http);
  assert.deepEqual(page.episodes[0].rows.map(({localOnly,...stats})=>stats),vector.expectedRows);
 }
});
