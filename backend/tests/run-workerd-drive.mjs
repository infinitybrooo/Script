// Run against the local workerd-drive-fixture only (no real accounts or Drive).
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {createHash,randomUUID} from 'node:crypto';
import WebSocket from 'ws';
const origin=process.env.INFINITY_TEST_ORIGIN??'http://127.0.0.1:8795',fixture=JSON.parse(readFileSync(new URL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8'));
// The studio project is not seeded with a shared catalog on publish, so this chapter keeps editable profiles of its own.
fixture.document.Identity.ProjectId='c4ea7001-11f1-4111-8111-000000000001';
const doc=fixture.document,project=doc.Identity.ProjectId,id=doc.Id,headers={Authorization:'Bearer '+'a'.repeat(64)},results=[];
async function call(path,body,auth=true){return fetch(origin+path,{method:body===undefined?'GET':'POST',headers:auth?headers:{},body:body instanceof FormData?body:body===undefined?undefined:JSON.stringify(body)});}
const migrations=new URL('../migrations/',import.meta.url);const schema=readdirSync(migrations).filter(f=>f.endsWith('.sql')).sort().map(f=>readFileSync(new URL(f,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
const seed=await call('/__seed',{schema,project,document:id},false);assert.equal(seed.status,200,(await seed.text()).slice(-2000));
const messages=[];const ws=new WebSocket(origin.replace('http','ws')+`/v1/projects/${project}/documents/${id}/live`,{headers});
ws.on('message',bytes=>messages.push(JSON.parse(bytes)));await new Promise((resolve,reject)=>{ws.once('open',resolve);ws.once('error',reject);});
async function until(test){for(let n=0;n<200;n++){const m=messages.find(test);if(m)return m;await new Promise(r=>setTimeout(r,50));}throw new Error('Timed out waiting for shared acknowledgement');}
ws.send(JSON.stringify({type:'init',opId:randomUUID(),values:fixture.values}));await until(m=>m.type==='ack'&&m.status==='accepted');results.push('PASS real WebSocket initialises persisted SQLite room');
function fingerprint(){return createHash('sha256').update(Object.keys(fixture.values).sort().map(k=>`${k.length}:${k}${fixture.values[k].length}:${fixture.values[k]}`).join('')).digest('hex');}
function form(document=doc,base='stale-base',shared=fingerprint()){const f=new FormData();f.set('metadata',JSON.stringify({Id:id,Identity:document.Identity,Title:document.Title,Season:document.Season,Episode:document.Episode,Scenes:[{}],sharedFingerprint:shared}));f.set('cgs',new File([JSON.stringify(document)],'fixture.cgs.json'));f.set('word',new File(['technical mock Word bytes'],'fixture.docx'));f.set('baseHash',base);return f;}
const path=`/v1/projects/${project}/documents/${id}`;
await call('/__fail',{},false);let r=await call(path,form());assert.equal(r.status,502,await r.text());assert.equal(messages.filter(m=>m.type==='drive').length,0);results.push('PASS incomplete Drive pair cannot confirm a save');
r=await call(path,form());assert.equal(r.status,200,await r.clone().text());const row=await r.json();await until(m=>m.type==='drive'&&m.drive.hash===row.hash);results.push('PASS real RPC validates stale base and broadcasts committed Drive receipt');
r=await call(path+'/cgs?hash='+row.hash);assert.equal(r.status,200);assert.equal(createHash('sha256').update(new Uint8Array(await r.arrayBuffer())).digest('hex'),row.hash);results.push('PASS downloaded editable matches confirmed SHA-256');
r=await call(path+'/word?hash='+row.hash);assert.equal(await r.text(),'technical mock Word bytes');results.push('PASS both files are downloadable after confirmation');
const tampered=structuredClone(doc);tampered.Title='Unconfirmed tampering';r=await call(path,form(tampered));assert.equal(r.status,409,await r.text());results.push('PASS valid fingerprint cannot publish altered CGS');
doc.Title='Confirmed second revision';fixture.values.metadata=JSON.stringify({...JSON.parse(fixture.values.metadata),Title:doc.Title});const opId=randomUUID();ws.send(JSON.stringify({type:'edit',opId,changes:[{key:'metadata',base:1,value:fixture.values.metadata}]}));await until(m=>m.type==='ack'&&m.opId===opId&&m.status==='accepted');
r=await call(path,form(doc,'older-client-base'));assert.equal(r.status,200,await r.clone().text());const latest=await r.json();await until(m=>m.type==='drive'&&m.drive.hash===latest.hash);assert.notEqual(latest.hash,row.hash);results.push('PASS second confirmed revision advances stale client without overwriting unseen edits');
// Cast edited through MCP: the room gains `characters`, which installed apps leave out of their fingerprint.
const published=doc;r=await call('/__seed-work',published,false);assert.equal(r.status,200,await r.text());
async function tool(name,args){const res=await fetch(origin+'/mcp',{method:'POST',headers:{Authorization:'Bearer mcp_'+'b'.repeat(64),'Content-Type':'application/json'},body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:{projectId:project,documentId:id,...args}}})});assert.equal(res.status,200,await res.clone().text());const value=JSON.parse((await res.json()).result.content[0].text);assert.ok(!value.error||value.changeRegistered,name+' '+JSON.stringify(value));return value;}
// Named before anybody edits the cast, so this milestone holds no `characters` of its own.
const beforeCast=randomUUID();await tool('name_script_revision',{requestId:beforeCast,expectedFingerprint:(await tool('script_review_board',{})).fingerprint,name:'Antes de editar fichas'});
const read=await tool('read_script',{});
const preview=await tool('manage_script_characters',{expectedHash:read.hash,expectedFingerprint:read.fingerprint,operations:[{op:'updateCharacter',characterId:published.Characters[0].Id,fields:{Notes:'Ficha editada por MCP'}},{op:'createCharacter',characterId:'segunda',fields:{Name:'SEGUNDA'}}]});
let review=await tool('preview_script_patch',{previewId:preview.previewId,format:'entries'});while(review.nextCursor)review=await tool('preview_script_patch',{previewId:preview.previewId,format:'entries',cursor:review.nextCursor});
await call('/__fail',{},false); // Leave the MCP edit pending so the app is the one that completes the pair.
const requestId=randomUUID(),applied=await tool('apply_script_patch',{previewId:preview.previewId,reviewReceipt:review.reviewReceipt,requestId});
assert.equal(applied.changeRegistered,true);assert.equal(applied.guardadoDrive,false,JSON.stringify(applied));
const seen=messages.length;ws.send(JSON.stringify({type:'refresh'}));const room=(await until(m=>messages.indexOf(m)>=seen&&m.type==='snapshot'&&m.values.characters)).values;
function hashOf(keys){return createHash('sha256').update(keys.sort().map(k=>`${k.length}:${k}${room[k].value.length}:${room[k].value}`).join('')).digest('hex');}
const legacyKeys=['metadata','layout',...JSON.parse(room.layout.value).flatMap(s=>['scene:'+s.Id,...s.Blocks.map(b=>'block:'+b)])];
const legacy=hashOf([...legacyKeys]),official=hashOf([...legacyKeys,'characters']);assert.notEqual(legacy,official);
// The native model writes every profile field, including those the MCP profile omitted.
const defaults={Id:'',Name:'',FullName:'',VoiceT1:'',SourceUrl:'',BibleProfile:'',WorkingProfile:'',Notes:'',AccentColor:'#BCA9DC',ReferenceImageBase64:null,ProfileFields:{},Favorite:false};
const native={...published,Characters:JSON.parse(room.characters.value).map(c=>({...defaults,...c}))};
const stale={...native,Characters:published.Characters};r=await call(path,form(stale,latest.hash,legacy));assert.equal(r.status,409,await r.text());
r=await call(path,form(native,latest.hash,'f'.repeat(64)));assert.equal(r.status,409,await r.text());
results.push('PASS pre-cast or foreign fingerprint cannot publish different profiles');
// Durable state of the MCP edit itself: confirmed only when the receipt carries the room's fingerprint.
async function edit(){const res=await fetch(origin+'/mcp',{method:'POST',headers:{Authorization:'Bearer mcp_'+'b'.repeat(64),'Content-Type':'application/json'},body:JSON.stringify({jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name:'batch_operation_status',arguments:{requests:[{projectId:project,documentId:id,requestId}]}}})});return JSON.parse((await res.json()).result.content[0].text).results[0];}
assert.equal((await edit()).guardadoDrive,false);
for(const [label,offered] of [['pre-cast',legacy],['official',official]]){
 native.UpdatedAt=new Date(Date.UTC(2026,0,label==='official'?2:1)).toISOString();
 r=await call(path,form(native,latest.hash,offered));assert.equal(r.status,200,label+' '+await r.clone().text());const saved=await r.json();
 const receipt=await until(m=>m.type==='drive'&&m.drive.hash===saved.hash);assert.equal(receipt.drive.fingerprint,official,label);
 const state=await edit();assert.equal(state.state,'saved_verified',label);assert.equal(state.guardadoDrive,true,label+' '+JSON.stringify(state));
 const again=await tool('save_script',{});assert.equal(again.guardadoDrive,true);assert.equal(again.alreadySaved,true);assert.equal(again.hash,saved.hash);assert.equal(again.fingerprint,official);
 results.push('PASS '+label+' fingerprint publishes a room with MCP profiles and confirms the official receipt');
}
// The new profiles are already published: restoring the older milestone must bring the original ones back.
async function castOf(){const from=messages.length;ws.send(JSON.stringify({type:'refresh'}));const {values}=await until(m=>messages.indexOf(m)>=from&&m.type==='snapshot');return values.characters&&JSON.parse(values.characters.value).map(c=>c.Name);}
assert.ok((await castOf()).includes('SEGUNDA'));
const restored=await tool('restore_script_revision',{milestoneId:beforeCast,requestId:randomUUID(),expectedFingerprint:(await tool('script_review_board',{})).fingerprint});
assert.equal(restored.status,'accepted',JSON.stringify(restored));
assert.deepEqual(await castOf(),published.Characters.map(c=>c.Name));
const kept=await tool('save_script',{});assert.equal(kept.guardadoDrive,true,JSON.stringify(kept));
r=await call(path+'/cgs?hash='+kept.hash);assert.equal(r.status,200);assert.deepEqual((await r.json()).Characters,published.Characters);
results.push('PASS restoring a milestone older than the first cast edit publishes the original profiles');
const undone=await tool('restore_script_revision',{milestoneId:restored.backupMilestoneId,requestId:randomUUID(),expectedFingerprint:kept.fingerprint});
assert.equal(undone.status,'accepted',JSON.stringify(undone));assert.ok((await castOf()).includes('SEGUNDA'));
results.push('PASS the backup milestone brings the edited profiles back');
ws.close();console.log(results.join('\n'));writeFileSync(process.argv[2]??'workerd-drive-results.txt',results.join('\n')+'\nRESULT '+results.length+' integration checks passed (local workerd, mocked Google API)\n');
