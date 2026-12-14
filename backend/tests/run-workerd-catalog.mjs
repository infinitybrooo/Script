import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {createHash,randomUUID} from 'node:crypto';

const origin=process.env.INFINITY_TEST_ORIGIN;
assert.ok(origin&&new URL(origin).hostname==='127.0.0.1');
const projectId=randomUUID(),secondProject=randomUUID(),documentId=randomUUID();
const migrations=new URL('../migrations/',import.meta.url);
const schema=readdirSync(migrations).filter(f=>f.endsWith('.sql')).sort().map(f=>readFileSync(new URL(f,migrations),'utf8').replace(/--[^\n]*/g,'').replace(/\s+/g,' '));
const pid='protagonista-fixture';
const profile={Id:pid,Name:'TESTIGO',FullName:'Testigo de prueba',WorkingProfile:'Ficha técnica',ReferenceImageBase64:'aW1hZ2U=',ProfileFields:{aliases:'["TEST"]',color:'violeta'},Custom:{tag:true}};
const block=(Kind,CharacterId=null,SpeakerCue=null)=>({Id:randomUUID(),Kind,CharacterId,SpeakerCue,Text:'Texto sintético',Cue:'',Parenthetical:'',Mode:'Spoken',ExportStyle:'Action'});
const doc=(episode,Characters=[],Blocks=[block('Action')],id=randomUUID())=>({Id:id,SchemaVersion:5,Title:'Prueba '+episode,Authors:'Fixture',Season:1,Episode:episode,
 Identity:{ProjectId:projectId,Category:'Episode',Season:1,Episode:episode},Characters,Scenes:[{Id:randomUUID(),Heading:'INT. ENSAYO',Blocks}]});
const legacy=Array.from({length:40},(_,i)=>({...profile,Id:'legado-'+String(i+1).padStart(2,'0')}));
const old=doc('01',legacy,[block('Dialogue',legacy[0].Id)],documentId);
const json=(path,body,headers={})=>fetch(origin+path,{method:'POST',headers,body:JSON.stringify(body)});
let r=await json('/__seed',{schema,project:projectId,document:documentId});assert.equal(r.status,200,await r.clone().text());
r=await json('/__seed-work',old);assert.equal(r.status,200,await r.clone().text());
const native={Authorization:'Bearer '+'a'.repeat(64)};
r=await json('/v1/admin/projects',{id:secondProject,name:'Otra producción de ensayo'},native);assert.ok(r.ok,await r.clone().text());
const admin=await (await json('/__fixture-admin-mcp',{})).json();
async function mcp(name,args={},token='mcp_'+'b'.repeat(64)){
 const rpc=await (await json('/mcp',{jsonrpc:'2.0',id:randomUUID(),method:'tools/call',params:{name,arguments:{projectId,...args}}},{Authorization:'Bearer '+token})).json();
 return JSON.parse(rpc.result.content[0].text);
}
const endpoint='/v1/projects/'+projectId+'/catalog/characters';
const get=(path=endpoint)=>fetch(origin+path,{headers:native}).then(r=>r.json());
const put=(body,path=endpoint)=>fetch(origin+path,{method:'PUT',headers:native,body:JSON.stringify(body)});
assert.deepEqual(await mcp('project_characters'),{items:[],next:null});
const first=await mcp('put_project_character',{expectedRevision:0,profile});
assert.equal(first.revision,1);
assert.deepEqual((await get(endpoint+'?id='+pid)).profile,profileWithDefaults(profile));
assert.equal(await put({expectedRevision:0,profile}).then(r=>r.status),409); // distinct authenticated actor
const replay=await mcp('put_project_character',{expectedRevision:0,profile});
assert.equal(replay.revision,1);
assert.equal((await mcp('put_project_character',{expectedRevision:1,profile:{Id:pid,Notes:'Propuesta'}},'mcp_'+'c'.repeat(64))).error,'editor_required');
assert.equal((await mcp('project_characters',{projectId:secondProject})).error,'project_not_authorized');
const next=await mcp('put_project_character',{expectedRevision:1,profile:{Id:pid,Name:'TESTIGO II',ProfileFields:{color:'lila'}}});
assert.equal(next.revision,2);
assert.equal(next.profile.ProfileFields.aliases,profile.ProfileFields.aliases);
assert.equal(next.profile.ReferenceImageBase64,profile.ReferenceImageBase64);
assert.equal((await put({expectedRevision:1,profile})).status,409);
const race=await Promise.all([put({expectedRevision:2,profile:{...next.profile,Notes:'Uno'}}),put({expectedRevision:2,profile:{...next.profile,Notes:'Dos'}})]);
assert.deepEqual(race.map(x=>x.status).sort(),[200,409]);
const episode=doc('02',[],[block('Dialogue',pid),block('Dialogue','incidental:grupo','CORO'),block('Imported',null,'GRUPO')]);
const create={requestId:randomUUID(),scriptJson:JSON.stringify(episode)};
const publication=await mcp('create_script',create);
assert.equal(publication.guardadoDrive,true,JSON.stringify(publication));
const visible=await get('/v1/projects/'+projectId+'/documents');
assert.equal(visible.length,2);
const published=await get('/v1/projects/'+projectId+'/documents/'+episode.Id+'/cgs');
assert.equal(published.Characters.length,1);
assert.equal(published.Scenes[0].Blocks[0].CharacterId,pid);
assert.equal(published.Characters[0].Custom.tag,true);
assert.equal((await mcp('create_script',create)).hash,publication.hash);
const incidentalId=randomUUID();
const other=doc('03',[{Id:'nuevo',Name:'NUEVO'},{Id:incidentalId,Name:'CORO DE ENSAYO',ProfileFields:{hierarchy:'Incidental'}}],
 [block('Dialogue','nuevo'),block('Dialogue',incidentalId)]);
const seeded=await mcp('create_script',{requestId:randomUUID(),scriptJson:JSON.stringify(other)});
assert.equal(seeded.guardadoDrive,true,JSON.stringify(seeded));
assert.equal((await get(endpoint+'?id=nuevo')).revision,1);

const expectedHash=createHash('sha256').update(JSON.stringify(old)).digest('hex');
const recovery={documentId,expectedHash,characterIds:legacy.map(c=>c.Id)};
assert.equal((await mcp('recover_project_characters',recovery)).error,'administrator_required');
assert.equal((await mcp('recover_project_characters',{...recovery,expectedHash:'f'.repeat(64)},admin.token)).error,'character_recovery_basis_changed');
assert.equal((await mcp('recover_project_characters',recovery,admin.token)).items[0].state,'missing');
const nativePreview=await json(endpoint+'/recovery',{...recovery,apply:false},native);
assert.equal(nativePreview.status,200);
assert.equal((await nativePreview.json()).items[0].state,'missing');
assert.equal((await mcp('recover_project_characters',{...recovery,apply:true},admin.token)).items.filter(c=>c.state==='created').length,40);
assert.equal((await mcp('recover_project_characters',{...recovery,apply:true},admin.token)).items.filter(c=>c.state==='present').length,40);
assert.equal((await get('/v1/projects/'+projectId+'/documents')).find(d=>d.document_id===documentId).hash,expectedHash);
assert.deepEqual((await get(endpoint)).items.map(x=>x.id),[...legacy.map(c=>c.Id),'nuevo',pid]);
const empty='/v1/projects/'+secondProject+'/catalog/characters';
assert.deepEqual((await get(empty)).items,[]);
assert.equal((await put({expectedRevision:0,profile},empty)).status,200);
assert.equal((await get(empty)).items.length,1);
const checks=[
 'PASS production cast independent of any episode and visible through the native API',
 'PASS access scopes, project isolation, optimistic updates and concurrent writer fencing',
 'PASS fields, aliases, images, custom fields and script references preserved',
 'PASS new publication seeds explicit profiles and excludes incidental and Imported speakers',
 'PASS pinned recovery preview, insertion and safe retry without changing the CGS hash'
];
console.log(checks.join('\n'));writeFileSync(process.argv[2],checks.join('\n')+'\n');

function profileWithDefaults(value){return {AccentColor:'#BCA9DC',...value};}
