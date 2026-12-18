import test from 'node:test';
import assert from 'node:assert/strict';
import {DatabaseSync,type SQLInputValue} from 'node:sqlite';
import {readFileSync} from 'node:fs';
import {reviewBoard} from '../src/scene-reviews';
import {fingerprintElements} from '../src/drive-checkpoint';

async function fixture(t:import('node:test').TestContext,role:'commenter'|'reader'='commenter'){
 t.after(()=>db.close());
 const db=new DatabaseSync(':memory:');
 db.exec(readFileSync('migrations/0020_review_assignments.sql','utf8'));
 db.exec(`CREATE TABLE users(sub,display_name,role,active); INSERT INTO users VALUES('me','Ana','commenter',1);
 CREATE TABLE project_permissions(project_id,user_sub,role); INSERT INTO project_permissions VALUES('p','me','commenter');
 CREATE TABLE scene_notes(id TEXT PRIMARY KEY,sceneId TEXT,blockId TEXT,anchor TEXT,text TEXT,assignee TEXT,author TEXT,at INTEGER,status TEXT,version INTEGER);
 INSERT INTO scene_notes VALUES('old','s',NULL,'a','old','Equipo','A',1,'open',1);`);
 const sql={exec(q:string,...args:SQLInputValue[]){
  const rows=db.prepare(q).all(...args);
  return Object.assign(rows,{toArray:()=>rows,one:()=>rows[0],rowsWritten:db.prepare('SELECT changes() n').get()!.n});
 }};
 const DB={prepare:(q:string)=>({bind:(...args:SQLInputValue[])=>({all:()=>({results:db.prepare(q).all(...args)}),run:()=>db.prepare(q).run(...args)})})};
 const ctx={storage:{sql,transactionSync:(fn:()=>unknown)=>fn()}},actor={sub:'me',project:'p',document:'d',name:'Ana',sessionHash:''};
 const sceneId=crypto.randomUUID(),entry=(value:string)=>({value,revision:1});
 const values={layout:entry(JSON.stringify([{Id:sceneId,Blocks:[]}])),metadata:entry('{}'),['scene:'+sceneId]:entry('{}')};
 const expectedFingerprint=await fingerprintElements(values);
 const run=(action:string,args={})=>reviewBoard(ctx as any,{state:()=>null,assert:()=>{}} as any,actor,role,{action,expectedFingerprint,requestId:crypto.randomUUID(),...args},()=>values,DB as any) as Promise<any>;
 const owner=async()=>{
  const {assignee,assigneeSub}= (await run('list')).notes[0];
  return {assignee,assigneeSub};
 };
 return {db,sceneId,run,owner};
}
test('add sin cuenta guarda el nombre libre',async t=>{
 const {run,sceneId,owner}=await fixture(t);
 await run('add',{sceneId,text:'x',assignee:'Equipo'});
 assert.deepEqual(await owner(),{assignee:'Equipo',assigneeSub:null});
});
test('la app 1.10 resuelve reenviando el mismo nombre y cambia o quita el responsable por nombre',async t=>{
 const {db,run,owner}=await fixture(t),noteId=crypto.randomUUID();
 db.prepare("UPDATE scene_notes SET id=? WHERE id='old'").run(noteId);
 await run('update',{noteId,status:'resolved',expectedVersion:1,assignee:'Equipo'});
 assert.deepEqual(await owner(),{assignee:'Equipo',assigneeSub:null});
 assert.equal((await run('list')).notes[0].status,'resolved');
 await run('update',{noteId,status:'open',expectedVersion:2,assignee:'Edición'});
 assert.deepEqual(await owner(),{assignee:'Edición',assigneeSub:null});
 await run('update',{noteId,status:'open',expectedVersion:3,assignee:''});
 assert.deepEqual(await owner(),{assignee:'',assigneeSub:null});
});
test('update sin assigneeSub conserva cuenta y nombre',async t=>{
 const {run,sceneId,owner}=await fixture(t);
 const {id:noteId}=await run('add',{sceneId,text:'x',assigneeSub:'me'});
 await run('update',{noteId,status:'resolved',expectedVersion:1});
 assert.deepEqual(await owner(),{assignee:'Ana',assigneeSub:'me'});
 await run('update',{noteId,status:'open',expectedVersion:2,assignee:'Ana'});
 assert.deepEqual(await owner(),{assignee:'Ana',assigneeSub:'me'});
 await run('update',{noteId,status:'open',expectedVersion:3,assignee:'Otro'});
 assert.deepEqual(await owner(),{assignee:'Otro',assigneeSub:null});
 assert.equal((await run('list')).mine,0);
});
test('update con sub válido asigna el nombre de la cuenta',async t=>{
 const {run,sceneId,owner}=await fixture(t);
 const {id:noteId}=await run('add',{sceneId,text:'x',assignee:'Equipo'});
 await run('update',{noteId,status:'open',expectedVersion:1,assigneeSub:'me',assignee:'Otro'});
 assert.deepEqual(await owner(),{assignee:'Ana',assigneeSub:'me'});
});
test('update con null quita cuenta y nombre',async t=>{
 const {run,sceneId,owner}=await fixture(t);
 const {id:noteId}=await run('add',{sceneId,text:'x',assigneeSub:'me'});
 await run('update',{noteId,status:'open',expectedVersion:1,assigneeSub:null,assignee:'Otro'});
 assert.deepEqual(await owner(),{assignee:'',assigneeSub:null});
});
test('asignaciones, espejo D1 y notas anteriores',async t=>{
 const {db,sceneId,run}=await fixture(t);
 assert.equal((await run('list')).notes[0].assigneeSub,null);
 await assert.rejects(run('add',{sceneId,text:'x',assigneeSub:'other'}),/review_assignee_invalid/);
 const request={sceneId,text:'x',assigneeSub:'me',requestId:crypto.randomUUID()};
 db.exec("CREATE TRIGGER offline BEFORE INSERT ON review_assignments BEGIN SELECT RAISE(ABORT,'offline'); END");
 const {id:noteId}=await run('add',request);
 assert.equal(db.prepare('SELECT * FROM review_assignments').get(),undefined);
 db.exec('DROP TRIGGER offline');
 assert.equal((await run('add',request)).duplicate,true);
 const board=await run('list');
 assert.equal(board.mine,1);assert.equal(board.notes[0].assignee,'Ana');assert.equal(board.notes[0].assigneeSub,'me');
 assert.equal(db.prepare('SELECT assignee_sub FROM review_assignments').get()!.assignee_sub,'me');
 db.exec("DELETE FROM project_permissions");
 assert.equal((await run('list')).notes[0].assignee,'Ana');
 await assert.rejects(run('add',{sceneId,text:'x',assigneeSub:'me'}),/review_assignee_invalid/);
 await run('update',{noteId,status:'resolved',expectedVersion:1});
 assert.equal((await run('list')).mine,0);
 await run('update',{noteId,status:'open',assigneeSub:null,expectedVersion:2});
 assert.equal((await run('list')).mine,0);
 assert.equal(db.prepare('SELECT assignee_sub FROM review_assignments').get()!.assignee_sub,null);
});
test('un lector autorizado a comentar añade sin responsable pero no asigna cuentas',async t=>{
 const {run,sceneId,owner}=await fixture(t,'reader');
 await run('add',{sceneId,text:'x',assigneeSub:null});
 assert.deepEqual(await owner(),{assignee:'',assigneeSub:null});
 await assert.rejects(run('add',{sceneId,text:'x',assigneeSub:'me'}),/commenter_required/);
});

test('abrir el tablero repara el espejo que falló y una escritura tardía no lo retrocede',async t=>{
 const {db,run,sceneId}=await fixture(t);
 db.exec("CREATE TRIGGER offline BEFORE INSERT ON review_assignments BEGIN SELECT RAISE(ABORT,'offline'); END");
 const {id:noteId}=await run('add',{sceneId,text:'x',assigneeSub:'me'});
 assert.equal(db.prepare('SELECT * FROM review_assignments').get(),undefined);
 db.exec('DROP TRIGGER offline');
 await run('list');
 assert.equal(db.prepare('SELECT assignee_sub FROM review_assignments').get()!.assignee_sub,'me');
 await run('update',{noteId,status:'resolved',expectedVersion:1});
 db.prepare("UPDATE review_assignments SET version=9,status='open'").run();
 db.prepare("UPDATE scene_note_owners SET mirrored=0").run();
 await run('list');
 assert.equal(db.prepare('SELECT status FROM review_assignments').get()!.status,'open');
});

test('volver al Worker 1.16 permite anotar y reasignar por nombre sin arrastrar la cuenta anterior',async t=>{
 const {db,run,sceneId}=await fixture(t);
 const {id:noteId}=await run('add',{sceneId,text:'x',assigneeSub:'me'});
 // Exact statements of the 1.16 Worker over a room already opened by 1.17.
 db.prepare('INSERT INTO scene_notes VALUES(?,?,?,?,?,?,?,?,?,?)').run('back',sceneId,null,'a','x','Equipo','A',1,'open',1);
 db.prepare('UPDATE scene_notes SET status=?,assignee=?,version=version+1 WHERE id=? AND version=?').run('open','Otra persona',noteId,1);
 const board=await run('list'),note=board.notes.find((n:any)=>n.id===noteId);
 assert.equal(board.mine,0);assert.equal(note.assignee,'Otra persona');assert.equal(note.assigneeSub,null);
 assert.equal(db.prepare('SELECT assignee_sub FROM review_assignments').get()!.assignee_sub,null);
});
