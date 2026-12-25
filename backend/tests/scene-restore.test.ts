import test from 'node:test';
import assert from 'node:assert/strict';
import {DatabaseSync,type SQLInputValue} from 'node:sqlite';
import {fingerprintElements} from '../src/drive-checkpoint';
import {reviewBoard,restoredElements} from '../src/scene-reviews';
import {asApiError} from '../src/security';
import type {Elements} from '../src/script-model';
import {savePlan,setupPatchStorage} from '../src/patch-storage';

const entry=(value:string)=>({value,revision:4});
function fixture(ids:string[],text:string){
 const values:Elements={metadata:entry('{}'),layout:entry(JSON.stringify(ids.map(Id=>({Id,Blocks:['b'+Id]}))))};
 for(const id of ids)values['scene:'+id]=values['block:b'+id]=entry(text+id);
 return values;
}
const ids=['s1','s2','s3'],current=fixture(ids,'new'),cut=fixture(ids,'old');
test('restauración completa recupera solo elementos activos',()=>{
 const result=restoredElements(current,{...cut,unused:entry('x')},null);
 assert.deepEqual(Object.keys(result).sort(),Object.keys(cut).sort());
 for(const key in cut)assert.equal(result[key].value,cut[key].value);
});
test('solo sube revisiones de la escena seleccionada y sus bloques',()=>{
 const result=restoredElements(current,cut,['s2']);
 assert.deepEqual(result,{...current,'scene:s2':{value:'olds2',revision:5},'block:bs2':{value:'olds2',revision:5}});
});
test('reinserta escenas al principio o tras su predecesora sin duplicar bloques trasladados',()=>{
 for(const missing of ['s1','s2']){
  const now=fixture(ids.filter(x=>x!==missing),'new'),layout=JSON.parse(now.layout.value);
  layout[0].Blocks.push('b'+missing);now.layout=entry(JSON.stringify(layout));now['block:b'+missing]=entry('moved');
  assert.equal(restoredElements(now,cut,[missing,missing]).layout.value,cut.layout.value);
 }
 assert.throws(()=>restoredElements(current,cut,['missing']),/restore_scene_missing/);
});

test('conserva los errores de validación al cruzar el RPC',()=>{
 for(const code of ['restore_scene_missing','review_assignee_invalid'])
  assert.equal(asApiError(new Error('infinity-api:422:'+code))?.status,422);
});

test('la sala conserva respaldo, autor y recibo al repetir una restauración',async()=>{
 const db=new DatabaseSync(':memory:');
 db.exec('CREATE TABLE elements(key TEXT PRIMARY KEY,value,revision); CREATE TABLE history(id TEXT PRIMARY KEY,at,author,sub,kind,target,text)');
 const sql={exec(q:string,...args:(SQLInputValue|ArrayBuffer)[]){
  const rows=db.prepare(q).all(...args.map(a=>a instanceof ArrayBuffer?new Uint8Array(a):a));
  return Object.assign(rows,{toArray:()=>rows,one:()=>rows[0]});
 }};
 const ctx={storage:{sql,transactionSync:(fn:()=>unknown)=>fn()}};
 let changes=0;
 let stage='';
 const workflow={assert:()=>{if(stage)throw Error(stage);},state:()=>null,changed:()=>changes++};
 const actor={sessionHash:'',name:'Ana',sub:'u',project:'p',document:'d'};
 const values=fixture(ids,'');
 for(const id of ids)values['scene:'+id]=values['block:b'+id]=entry('{}');
 const run=(args:Record<string,unknown>)=>reviewBoard(ctx as any,workflow as any,actor,'editor',args,()=>values,{} as D1Database) as Promise<any>;
 const fingerprint=await fingerprintElements(values),milestoneId=crypto.randomUUID();
 await run({action:'name',requestId:milestoneId,expectedFingerprint:fingerprint,name:'Ensayo'});
 values['scene:s1']=entry(JSON.stringify({Heading:'Sala'}));
 const args={action:'restore',requestId:crypto.randomUUID(),milestoneId,expectedFingerprint:await fingerprintElements(values)};
 await assert.rejects(run({...args,expectedFingerprint:fingerprint}),/review_base_changed/);
 const result=await run(args);
 assert.equal(result.fingerprint,fingerprint);assert.equal(result.restoredScenes,3);
 assert.equal(db.prepare('SELECT revision FROM elements WHERE key=?').get('scene:s1')!.revision,5);
 assert.equal(db.prepare('SELECT sub FROM history').get()!.sub,'u');
 assert.equal(db.prepare('SELECT fingerprint FROM milestones WHERE id=?').get(result.backupMilestoneId)!.fingerprint,args.expectedFingerprint);
 assert.deepEqual(await run(args),{...result,status:'duplicate'});assert.equal(changes,1);
 stage='workflow_changed';
 assert.deepEqual(await run(args),{...result,status:'duplicate'},'la etapa cambió después de aplicarla');
 await assert.rejects(run({...args,requestId:crypto.randomUUID()}),/workflow_changed/);stage='';
 await assert.rejects(run({...args,milestoneId:crypto.randomUUID()}),/review_request_reused/);
 db.close();
});
test('un bloque trasladado no desaparece al restaurar solo su escena de destino',()=>{
 const layout=(rows:Record<string,string[]>)=>entry(JSON.stringify(Object.entries(rows).map(([Id,Blocks])=>({Id,Blocks}))));
 const old:Elements={...fixture(['s1','s2'],'old'),layout:layout({s1:['a','b','c'],s2:['d']})},now:Elements={...fixture(['s1','s2'],'new'),layout:layout({s1:['a','c'],s2:['b','d','e']})};
 for(const key of ['a','b','c','d'])old['block:'+key]=entry('old'+key);
 for(const key of ['a','b','c','d','e'])now['block:'+key]=entry('new'+key);
 const back=restoredElements(now,old,['s2']);
 assert.deepEqual(JSON.parse(back.layout!.value),[{Id:'s1',Blocks:['a','b','c']},{Id:'s2',Blocks:['d']}]);
 assert.equal(back['block:b']!.value,'newb');assert.equal(back['block:d']!.value,'oldd');assert.equal(back['block:e'],undefined);
 const alone={...now,layout:layout({s2:['b','d']})};
 assert.deepEqual(JSON.parse(restoredElements(alone,old,['s2']).layout!.value),[{Id:'s2',Blocks:['d','b']}]);
});
test('restaurar un hito anterior a la renumeración conserva la identidad actual',()=>{
 const numbered=(episode:string,text:string)=>{
  const values=fixture(['s1','s2'],text);
  values.metadata=entry(JSON.stringify({Title:text,Season:2,Episode:episode}));
  for(const [i,id] of ['s1','s2'].entries())values['scene:'+id]=entry(JSON.stringify({Heading:episode+'.0'+(i+1)+' · '+text,DisplayNumber:episode+'.0'+(i+1)}));
  return values;
 };
 const old=numbered('5','Antes'),now=numbered('6','Ahora');
 const full=restoredElements(now,old,null);
 assert.deepEqual(JSON.parse(full.metadata!.value),{Title:'Antes',Season:2,Episode:'6'});
 assert.deepEqual(JSON.parse(full['scene:s2']!.value),{Heading:'6.02 · Antes',DisplayNumber:'6.02'});
 const part=restoredElements(now,old,['s1']);
 assert.equal(part.metadata!.value,now.metadata!.value);
 assert.deepEqual(JSON.parse(part['scene:s1']!.value),{Heading:'6.01 · Antes',DisplayNumber:'6.01'});
});
test('restaurar un hito anterior a la primera edición de fichas devuelve las que tenía',async()=>{
 const db=new DatabaseSync(':memory:');
 db.exec('CREATE TABLE elements(key TEXT PRIMARY KEY,value,revision); CREATE TABLE history(id TEXT PRIMARY KEY,at,author,sub,kind,target,text)');
 const sql={exec(q:string,...args:(SQLInputValue|ArrayBuffer)[]){
  const rows=db.prepare(q).all(...args.map(a=>a instanceof ArrayBuffer?new Uint8Array(a):a));
  return Object.assign(rows,{toArray:()=>rows,one:()=>rows[0]});
 }} as any;
 setupPatchStorage(sql);
 const ctx={storage:{sql,transactionSync:(fn:()=>unknown)=>fn()}};
 const workflow={assert:()=>{},state:()=>null,changed:()=>{}};
 const actor={sessionHash:'',name:'Ana',sub:'u',project:'p',document:'d'};
 const values=fixture(ids,'');
 for(const id of ids)values['scene:'+id]=values['block:b'+id]=entry('{}');
 const run=(args:Record<string,unknown>)=>reviewBoard(ctx as any,workflow as any,actor,'editor',args,()=>values,{} as D1Database) as Promise<any>;
 const name=async()=>{const requestId=crypto.randomUUID();await run({action:'name',requestId,expectedFingerprint:await fingerprintElements(values),name:'Hito'});return requestId;};
 const restore=async(milestoneId:string,sceneIds?:string[])=>run({action:'restore',requestId:crypto.randomUUID(),milestoneId,expectedFingerprint:await fingerprintElements(values),...(sceneIds?{sceneIds}:{})});
 const cast=()=>db.prepare("SELECT value,revision FROM elements WHERE key='characters'").get() as {value:string;revision:number}|undefined;
 const old='[{"Id":"a","Name":"ANA"}]',middle='[{"Id":"a","Name":"ANA B"}]',latest='[{"Id":"a","Name":"ANA C"}]';
 let at=Date.now()+1000; // Edits come after the milestone.
 // Text quoting the key must not pass for a cast edit.
 const edit=(entries:unknown[])=>{
  const plan=crypto.randomUUID(),request=crypto.randomUUID();
  savePlan(sql,'u',plan,{entries,operations:[],warnings:[],provenance:[],generatedIds:[],hash:'',fingerprint:'',basis:'',workflowVersion:null} as any);
  sql.exec('UPDATE patch_plans SET request=? WHERE id=?',request,plan);
  sql.exec('INSERT INTO history VALUES(?,?,?,?,?,?,?)',request,++at,'Ana','u','change',null,'[]');
 };
 const change=(before:string,after:string,beforeRevision:number)=>({key:'characters',before,after,beforeRevision,afterRevision:beforeRevision+1});
 const first=await name();
 edit([{key:'block:bs1',before:'{}',after:'{"Text":"\\"key\\":\\"characters\\""}',beforeRevision:4,afterRevision:5}]);
 edit([change(old,middle,0)]);edit([change(middle,latest,1)]);
 values.characters={value:latest,revision:2};
 await restore(first,['s1']);assert.equal(cast(),undefined,'una escena suelta no toca las fichas');
 const back=await restore(first);
 assert.deepEqual({...cast()},{value:old,revision:3});
 assert.equal(back.fingerprint,await fingerprintElements({...values,characters:{value:old,revision:3}}));
 // Without a recorded origin the current cast stays, instead of falling back to the published document.
 db.exec("DELETE FROM patch_plans; DELETE FROM elements");
 db.prepare('INSERT INTO elements VALUES(?,?,?)').run('characters',latest,2);
 await restore(first);assert.deepEqual({...cast()},{value:latest,revision:2});
 assert.match(String((db.prepare('SELECT text FROM history ORDER BY rowid DESC LIMIT 1').get() as any).text),/fichas sin cambios/);
 db.close();
});
