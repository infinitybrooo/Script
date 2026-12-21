import {test} from 'node:test';
import assert from 'node:assert/strict';
import {DatabaseSync,type SQLInputValue} from 'node:sqlite';
import {consumeMarkdown,consumedBy,expireMarkdown,lifetime,loadMarkdown,saveMarkdown,setupMarkdown,type PreviewData} from '../src/markdown-preview';

const owner={sub:'editor',project:'technical',document:'synthetic'};
const payload={markdown:'á'.repeat(63986)+'🧭'.repeat(15000),converted:{ambiguities:[],document:{Scenes:[{Id:'scene'}]}}} as unknown as PreviewData;
function fixture(){
 const db=new DatabaseSync(':memory:');
 const sql={exec(q:string,...args:SQLInputValue[]){
  const rows=db.prepare(q).all(...args);
  return Object.assign(rows,{toArray:()=>rows,one:()=>rows[0]});
 }} as unknown as SqlStorage;
 db.exec('CREATE TABLE receipts(id TEXT PRIMARY KEY,result TEXT NOT NULL)');
 setupMarkdown(sql);setupMarkdown(sql);
 return {db,sql};
}
test('private Markdown chunks survive Unicode boundaries and enforce all three scope fields',()=>{
 const {db,sql}=fixture(),{previewId:id}=saveMarkdown(sql,owner,payload);
 assert.deepEqual(loadMarkdown(sql,owner,id).data,payload);
 for(const field of ['sub','project','document'])assert.throws(()=>loadMarkdown(sql,{...owner,[field]:'different'},id),/preview_missing_or_expired/);
 assert.ok(db.prepare('SELECT ordinal FROM markdown_preview_chunks').all().length>1);
 db.exec("UPDATE markdown_preview_chunks SET body=body||'x' WHERE ordinal>0");
 assert.throws(()=>loadMarkdown(sql,owner,id),/preview_integrity_failed/);
 db.exec('DELETE FROM markdown_preview_chunks WHERE ordinal>0');
 assert.throws(()=>loadMarkdown(sql,owner,id),/preview_integrity_failed/);
 db.close();
});
test('Markdown quota, replacement and scheduled cleanup, including inactive rooms',()=>{
 const {db,sql}=fixture(),ids=Array.from({length:4},()=>saveMarkdown(sql,owner,payload).previewId);
 assert.throws(()=>saveMarkdown(sql,owner,payload),/too_many_active_previews/);
 const replacement=saveMarkdown(sql,owner,payload,ids[0]);
 assert.equal(replacement.expiresIn,1800);
 assert.throws(()=>loadMarkdown(sql,owner,ids[0]),/preview_missing_or_expired/);
 saveMarkdown(sql,{...owner,sub:'another'},payload);
 db.prepare('UPDATE markdown_previews SET expires=0 WHERE id=?').run(ids[1]);
 assert.throws(()=>loadMarkdown(sql,owner,ids[1]),/preview_missing_or_expired/);
 assert.ok(expireMarkdown(sql)>Date.now());
 assert.equal(expireMarkdown(sql,Date.now()+lifetime+1),undefined);
 for(const table of ['markdown_previews','markdown_preview_chunks'])assert.equal(db.prepare('SELECT * FROM '+table).all().length,0);
 db.close();
});
test('Markdown consumption and its receipt roll back together, without retaining the content',()=>{
 const {db,sql}=fixture(),{previewId:id}=saveMarkdown(sql,owner,payload);
 const {digest}=loadMarkdown(sql,owner,id);
 assert.throws(()=>consumeMarkdown(sql,owner,id,'wrong','op'),/preview_not_ready/);
 db.exec('BEGIN');consumeMarkdown(sql,owner,id,digest,'op');db.exec('ROLLBACK');
 assert.equal(consumedBy(sql,owner,id),undefined);
 assert.equal(loadMarkdown(sql,owner,id).digest,digest);
 consumeMarkdown(sql,owner,id,digest,'op');
 assert.equal(consumedBy(sql,owner,id),'op');
 assert.equal(consumedBy(sql,{...owner,sub:'another'},id),undefined);
 assert.throws(()=>consumeMarkdown(sql,owner,id,digest,'op2'),/preview_missing_or_expired/);
 assert.equal(db.prepare('SELECT * FROM markdown_preview_chunks').all().length,0);
 db.close();
});
