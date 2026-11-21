import test from 'node:test';
import assert from 'node:assert/strict';
import {fixture} from './sync-fixture';
import {reserveCreation,parseCreation,episodeKey,requestCanonical} from '../src/script-create';
const project='11111111-1111-4111-8111-111111111111';
const sample=()=>({SchemaVersion:5,Title:'Ensayo técnico',Season:2,Episode:'01',Identity:{ProjectId:project,Season:2,Episode:'01',Category:'Episode'},Characters:[{Id:'momo',Name:'MOMO'}],Scenes:[{Heading:'INT. SALA — DÍA',Blocks:[{Kind:'Dialogue',CharacterId:'momo',Text:'Ensayo no canon.'}]}]});
test('creation generates only absent IDs and keeps submitted IDs and input untouched',()=>{
 const input=sample() as any;input.Id=crypto.randomUUID();input.Scenes[0].Id=crypto.randomUUID();input.Scenes[0].Blocks[0].Id=crypto.randomUUID();const raw=JSON.stringify(input),doc=parseCreation(raw,project,'Cuenta verificada');
 assert.equal(doc.Id,input.Id);assert.equal(doc.Scenes[0].Id,input.Scenes[0].Id);assert.equal(doc.Scenes[0].Blocks[0].Id,input.Scenes[0].Blocks[0].Id);assert.equal(doc.Characters[0].Id,'momo');assert.equal(JSON.stringify(input),raw);assert.equal(doc.SourceSha256,null);
 const generated=parseCreation(JSON.stringify(sample()),project,'Cuenta');assert.match(generated.Id,/^[a-f0-9-]{36}$/);assert.match(generated.Scenes[0].Id,/^[a-f0-9-]{36}$/);assert.match(generated.Scenes[0].Blocks[0].Id,/^[a-f0-9-]{36}$/);
});
test('creation rejects foreign identity, duplicate IDs, unknown cast references and invalid voice modes',()=>{
 for(const mutate of [(d:any)=>d.Identity.ProjectId=crypto.randomUUID(),(d:any)=>d.Scenes[0].Blocks[0].Mode='Telepathy',(d:any)=>d.Scenes[0].Blocks[0].CharacterId='foreign',(d:any)=>{d.Scenes[0].Id=crypto.randomUUID();d.Scenes[0].Blocks[0].Id=d.Scenes[0].Id;},(d:any)=>d.Identity.Episode='02',(d:any)=>d.Identity.Category='Unknown',(d:any)=>d.Id='not-a-uuid',(d:any)=>d.Id='00000000-0000-0000-0000-000000000000']){const d=sample();mutate(d);assert.throws(()=>parseCreation(JSON.stringify(d),project,'Cuenta'));}
});
test('creation request canonicalization ignores object ordering and normalizes numeric episode slots',()=>{assert.equal(requestCanonical({b:2,a:1}),requestCanonical({a:1,b:2}));assert.equal(episodeKey('0001'),episodeKey('1'));assert.equal(episodeKey('00'),'0');assert.equal(episodeKey('EX.01'),'ex.01');});

test('native publication cannot take a chapter reserved by create_script',async()=>{
 const f=await fixture();try{
  await f.call('/v1/admin/projects/ensure-cheatguys',{});const project='c4ea7001-11f1-4111-8111-000000000001',reserved=crypto.randomUUID(),other=crypto.randomUUID();
  f.db.prepare('INSERT INTO mcp_script_creations(project_id,request_id,document_id,actor_sub,actor_name,request_hash,draft,draft_hash,season,category,episode_key,created_at) VALUES(?,?,?,?,?,?,?,?,?,?,?,?)').run(project,crypto.randomUUID(),reserved,'admin','Admin','request-digest','{}','draft-hash',1,'Episode','1',Date.now());
  const d={Id:other,SchemaVersion:5,Title:'Ensayo nativo',Season:1,Episode:'01',Identity:{ProjectId:project,Category:'Episode',Season:1,Episode:'01'},Scenes:[{Blocks:[]}]};const form=new FormData();form.set('metadata',JSON.stringify(d));form.set('cgs',new File([JSON.stringify(d)],'native.cgs.json'));form.set('word',new File(['fixture'],'native.docx'));form.set('baseHash','');
  const response=await f.call(`/v1/projects/${project}/documents/${other}`,form);assert.equal(response.status,409,await response.clone().text());assert.equal(f.db.prepare('SELECT count(*) n FROM api_documents WHERE document_id=?').get(other)!.n,0);
 }finally{f.db.close();}
});

test('concurrent identical reservations keep the first generated IDs',async()=>{
 const f=await fixture();try{await f.call('/v1/admin/projects/ensure-cheatguys',{});const project='c4ea7001-11f1-4111-8111-000000000001',request=crypto.randomUUID(),doc=sample();doc.Identity.ProjectId=project;doc.Identity.Episode=doc.Episode='98';
 const env={DB:{prepare(sql:string){let values:any[]=[];return {bind(...args:any[]){values=args;return this;},async first(){return f.db.prepare(sql).get(...values)??null;},async run(){return f.db.prepare(sql).run(...values);}};}}} as unknown as Env;
 const user={sub:'admin',display_name:'Admin',role:'administrator'} as any;const [a,b]=await Promise.all([reserveCreation(env,user,project,request,JSON.stringify(doc)),reserveCreation(env,user,project,request,JSON.stringify(doc))]);assert.equal(a.document_id,b.document_id);assert.equal(a.draft,b.draft);assert.equal(f.db.prepare('SELECT count(*) n FROM mcp_script_creations').get()!.n,1);
 }finally{f.db.close();}
});
