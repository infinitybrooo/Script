// Run against the local workerd-drive-fixture only (no real accounts or Drive).
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {createHash,randomUUID} from 'node:crypto';
import WebSocket from 'ws';
const origin=process.env.INFINITY_TEST_ORIGIN??'http://127.0.0.1:8795',fixture=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8'));
const doc=fixture.document,project=doc.Identity.ProjectId,id=doc.Id,headers={Authorization:'Bearer '+'a'.repeat(64)},results=[];
async function call(path,body,auth=true){return fetch(origin+path,{method:body===undefined?'GET':'POST',headers:auth?headers:{},body:body instanceof FormData?body:body===undefined?undefined:JSON.stringify(body)});}
const migrations=new URL('../migrations/',import.meta.url);const schema=readdirSync(migrations).filter(f=>f.endsWith('.sql')).sort().map(f=>readFileSync(new URL(f,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
const seed=await call('/__seed',{schema,project,document:id},false);assert.equal(seed.status,200,(await seed.text()).slice(-2000));
const messages=[];const ws=new WebSocket(origin.replace('http','ws')+`/v1/projects/${project}/documents/${id}/live`,{headers});
ws.on('message',bytes=>messages.push(JSON.parse(bytes)));await new Promise((resolve,reject)=>{ws.once('open',resolve);ws.once('error',reject);});
async function until(test){for(let n=0;n<200;n++){const m=messages.find(test);if(m)return m;await new Promise(r=>setTimeout(r,50));}throw new Error('Timed out waiting for shared acknowledgement');}
ws.send(JSON.stringify({type:'init',opId:randomUUID(),values:fixture.values}));await until(m=>m.type==='ack'&&m.status==='accepted');results.push('PASS real WebSocket initialises persisted SQLite room');
function fingerprint(){return createHash('sha256').update(Object.keys(fixture.values).sort().map(k=>`${k.length}:${k}${fixture.values[k].length}:${fixture.values[k]}`).join('')).digest('hex');}
function form(document=doc,base='stale-base'){const f=new FormData();f.set('metadata',JSON.stringify({Id:id,Identity:document.Identity,Title:document.Title,Season:document.Season,Episode:document.Episode,Scenes:[{}],sharedFingerprint:fingerprint()}));f.set('cgs',new File([JSON.stringify(document)],'fixture.cgs.json'));f.set('word',new File(['technical mock Word bytes'],'fixture.docx'));f.set('baseHash',base);return f;}
const path=`/v1/projects/${project}/documents/${id}`;
await call('/__fail',{},false);let r=await call(path,form());assert.equal(r.status,502,await r.text());assert.equal(messages.filter(m=>m.type==='drive').length,0);results.push('PASS incomplete Drive pair cannot confirm a save');
r=await call(path,form());assert.equal(r.status,200,await r.clone().text());const row=await r.json();await until(m=>m.type==='drive'&&m.drive.hash===row.hash);results.push('PASS real RPC validates stale base and broadcasts committed Drive receipt');
r=await call(path+'/cgs?hash='+row.hash);assert.equal(r.status,200);assert.equal(createHash('sha256').update(new Uint8Array(await r.arrayBuffer())).digest('hex'),row.hash);results.push('PASS downloaded editable matches confirmed SHA-256');
r=await call(path+'/word?hash='+row.hash);assert.equal(await r.text(),'technical mock Word bytes');results.push('PASS both files are downloadable after confirmation');
const tampered=structuredClone(doc);tampered.Title='Unconfirmed tampering';r=await call(path,form(tampered));assert.equal(r.status,409,await r.text());results.push('PASS valid fingerprint cannot publish altered CGS');
doc.Title='Confirmed second revision';fixture.values.metadata=JSON.stringify({...JSON.parse(fixture.values.metadata),Title:doc.Title});const opId=randomUUID();ws.send(JSON.stringify({type:'edit',opId,changes:[{key:'metadata',base:1,value:fixture.values.metadata}]}));await until(m=>m.type==='ack'&&m.opId===opId&&m.status==='accepted');
r=await call(path,form(doc,'older-client-base'));assert.equal(r.status,200,await r.clone().text());const latest=await r.json();await until(m=>m.type==='drive'&&m.drive.hash===latest.hash);assert.notEqual(latest.hash,row.hash);results.push('PASS second confirmed revision advances stale client without overwriting unseen edits');
ws.close();console.log(results.join('\n'));writeFileSync(process.argv[2]??'workerd-drive-results.txt',results.join('\n')+'\nRESULT 7 integration checks passed (local workerd, mocked Google API)\n');
