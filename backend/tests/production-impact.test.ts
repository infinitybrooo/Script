import test from 'node:test';
import assert from 'node:assert/strict';
import {performanceKey,productionImpact} from '../src/production-impact';
import {compareScenes,impactPage,impactSummary} from '../src/scene-reviews';
import {scriptElements} from '../src/mcp-documents';

const line={Kind:'Dialogue',CharacterId:'A',Text:'¿Sí?',Mode:'Spoken'};
const block=(Id:string,fields={})=>({...line,Id,...fields});
const cut=(Scenes:unknown[])=>Object.fromEntries(Object.entries(scriptElements({Scenes})).map(([k,value])=>[k,{value,revision:1}]));
test('clave estable solo para la misma interpretación',async()=>{
 const key=await performanceKey(line);
 assert.match(key,/^[a-f0-9]{64}$/);
 assert.equal(await performanceKey({...line,Position:4,revision:2}),key);
 for(const field of ['Mode','Parenthetical','Cue','SpeakerCue','CharacterId','Text','Kind'])
  assert.notEqual(await performanceKey({...line,[field]:'otro'}),key);
});
test('impacto global entre hitos sin registros de cabina',async()=>{
 const before=cut([{Id:'old',Blocks:[block('move'),block('gone')]},
  {Id:'s',Blocks:['cast','note','write','kind'].map(id=>block(id))}]);
 const after=cut([{Id:'s',Blocks:[block('cast',{CharacterId:'B'}),block('note',{Parenthetical:'bajo',Text:'¡Sí!'}),
  block('write',{Mode:'Written'}),block('kind',{Kind:'Action'})]},
  {Id:'new',Blocks:[block('move'),block('add')]}]);
 const report=await productionImpact(before,after,compareScenes(before,after));
 assert.deepEqual(report.scenes.map(s=>s.sceneId).sort(),['new','old','s']);
 assert.equal(report.changes.length,7);
 const change=(id:string)=>report.changes.find(c=>c.blockId===id)!;
 assert.deepEqual(change('move').facts,['moved']);
 assert.equal(change('move').suggestion,'Sin nueva toma');
 assert.deepEqual(change('cast').characters,['A','B']);
 for(const id of ['cast','add'])assert.equal(change(id).suggestion,'Grabar');
 for(const id of ['gone','write','kind'])assert.equal(change(id).suggestion,'Retirar voz');
 assert.equal(change('note').before?.block.Text,'¿Sí?');
 assert.equal(change('note').after?.block.Text,'¡Sí!');
 assert.equal(change('note').suggestion,'Regrabación sin confirmar');
 assert.equal((await productionImpact(before,before,[])).changes.length,0);
});
test('guardar desde la aplicación conserva el diálogo MCP',async()=>{
 const a={Id:'v',Kind:'Dialogue',CharacterId:'A',Text:'Hola'};
 const b={...a,Mode:'Spoken',Parenthetical:'',Cue:'',SpeakerCue:null,VisualLabel:''};
 assert.equal(await performanceKey(a),await performanceKey(b));
 const doc=(v:unknown)=>cut([{Id:'s',Blocks:[v]}]);
 assert.deepEqual((await productionImpact(doc(a),doc(b),[])).changes,[]);
});
test('impact pages preserve 41 scenes and an oversized line',async()=>{
 const from=crypto.randomUUID(),to=crypto.randomUUID(),large='😀'.repeat(9000);
 const docs=new Map([[from,cut([])],[to,cut(Array.from({length:41},(_,i)=>({Id:String(i),Blocks:[block('b'+i,{Text:i?'a':large})]})))]]);
 const sql={exec:(_:string,key:string)=>[{data:new TextEncoder().encode(JSON.stringify(docs.get(key)))}]} as unknown as SqlStorage;
 let cursor:string|undefined,raw='';
 const rows:any[]=[];
 do{
  const page=await impactPage(sql,from,to,cursor,9900);
  assert.ok(Buffer.byteLength(JSON.stringify(JSON.stringify(page)))<=10000);
  for(const row of page.changes){
   if('fragment' in row){
    raw+=row.fragment;
    if(row.last){rows.push(JSON.parse(raw));raw='';}
   }else rows.push(row);
  }
  cursor=page.next??undefined;
 }while(cursor);
 assert.equal(rows.length,41);assert.equal(rows[0].after.block.Text,large);
 await assert.rejects(impactPage(sql,to,from,(await impactPage(sql,from,to,undefined,9900)).next!,9900));
});

test('resumen sin texto, mismas fuentes y escenas recortadas por bytes',async()=>{
 const {from,to,sql}=fixture(320);
 const summary=await impactSummary(sql,from,to);
 assert.deepEqual(summary.sources,(await impactPage(sql,from,to,undefined,9900)).sources);
 assert.equal(summary.total,8000);
 assert.equal(summary.facts.modified,8000);
 assert.equal(summary.suggestions['Regrabación sin confirmar'],8000);
 assert.deepEqual(summary.characters[0],{characterId:'actor-0',count:1600});
 assert.ok(summary.omittedScenes>0);
 assert.equal(summary.scenes.length+summary.omittedScenes,320);
 assert.ok(summary.scenes.every(s=>s.count===25&&s.number));
 assert.ok(!JSON.stringify(summary).includes('Listos'));
 assert.ok(Buffer.byteLength(JSON.stringify(JSON.stringify(summary)))<=9900);
});
function fixture(count:number){
 const from=crypto.randomUUID(),to=crypto.randomUUID();
 const scenes=Array.from({length:count},(_,i)=>({Id:crypto.randomUUID(),Blocks:Array.from({length:25},(_,j)=>
  block(crypto.randomUUID(),{CharacterId:'actor-'+(j%5),Text:'Escena '+i+', diálogo '+j+' de ensayo para la grabación de mañana.',
   Parenthetical:'con calma',Cue:'entrada',SpeakerCue:'Voz',VisualHeader:'omitido',SourceLines:[123]}))}));
 const before=cut(scenes);
 for(const scene of scenes)for(const b of scene.Blocks)b.Text+=' ¿Listos?';
 const after=cut(scenes);
 const encode=(doc:typeof before)=>new TextEncoder().encode(JSON.stringify(doc));
 const docs=new Map([[from,encode(before)],[to,encode(after)]]);
 const sql={exec:(_:string,key:string)=>[{data:docs.get(key)}]} as unknown as SqlStorage;
 return {from,to,sql};
}
test('1000 réplicas en 40 escenas: presupuestos HTTP y MCP',async()=>{
 const {from,to,sql}=fixture(40);
 async function measure(budget:500000|9900,actor?:string){
  let cursor:string|undefined,pages=0,rows=0;
  do{
   const page=await impactPage(sql,from,to,cursor,budget,actor);
   const json=JSON.stringify(page);
   assert.ok(Buffer.byteLength(budget===9900?JSON.stringify(json):json)<=budget);
   pages++;rows+=page.changes.length;
   if(budget===500000)assert.ok(pages<=4,'más de cuatro páginas HTTP');
   if(actor)assert.deepEqual(page.characters,[actor]);
   cursor=page.next??undefined;
  }while(cursor);
  assert.equal(rows,actor?200:1000);
  return pages;
 }
 console.log('páginas HTTP / MCP / MCP actor-0',await measure(500000),await measure(9900),await measure(9900,'actor-0'));
});
test('proyecciones de impacto y cursores ligados al reparto y transporte',async()=>{
 const {from,to,sql}=fixture(5);
 const http=await impactPage(sql,from,to,undefined,500000);
 const mcp=await impactPage(sql,from,to,undefined,9900,'actor-0');
 for(const page of [http,mcp]){
  assert.doesNotMatch(JSON.stringify(page),/SourceLines|VisualHeader|ExportStyle/);
  const row=page.changes[0]!;
  assert.ok('after' in row);
  assert.equal(row.after?.sceneIndex,0);
  assert.deepEqual(Object.keys(row.after!.block).sort(),['CharacterId','Cue','Kind','Mode','Parenthetical','SpeakerCue','Text']);
  if(page===mcp)assert.deepEqual(Object.keys(row.before!.block),['Text']);
  else assert.equal(row.before?.block.CharacterId,'actor-0');
 }
 assert.ok(mcp.next);
 await assert.rejects(impactPage(sql,from,to,mcp.next,9900,'actor-1'));
 await assert.rejects(impactPage(sql,from,to,mcp.next,500000,'actor-0'));
});
test('el filtro incluye ambos personajes de una reasignación y conserva la baja',async()=>{
 const from=crypto.randomUUID(),to=crypto.randomUUID();
 const before=cut([{Id:'s',Blocks:[block('v'),block('gone')]}]);
 const after=cut([{Id:'s',Blocks:[block('v',{CharacterId:'B'})]}]);
 const sql={exec:(_:string,key:string)=>[{data:new TextEncoder().encode(JSON.stringify(key===from?before:after))}]} as unknown as SqlStorage;
 const filtered=(actor:string)=>impactPage(sql,from,to,undefined,9900,actor);
 const [a,b,lower]=await Promise.all(['A','B','a'].map(filtered));
 assert.equal(a!.changes.length,2);assert.equal(b!.changes.length,1);assert.equal(lower!.changes.length,0);
 const changed=b!.changes[0]!,gone=a!.changes[1]!;
 assert.ok('before' in changed&&'before' in gone);
 assert.deepEqual(changed.before?.block,{CharacterId:'A'});
 assert.equal(gone.before?.block.Text,'¿Sí?');assert.equal(gone.after,null);
});
