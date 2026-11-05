import test from 'node:test';import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';import {DatabaseSync,type SQLInputValue} from 'node:sqlite';import {URL as NodeURL} from 'node:url';
import {createApi} from '../src/index';import {hash} from '../src/security';import {seal} from '../src/drive';import {storageSpec} from '../src/project-storage';
class Statement {
  args:SQLInputValue[]=[];constructor(readonly db:DatabaseSync,readonly sql:string){}bind(...args:SQLInputValue[]){this.args=args;return this;}
  async first(){return this.db.prepare(this.sql).get(...this.args)??null;}async all(){return {results:this.db.prepare(this.sql).all(...this.args)};}async run(){return {meta:{changes:Number(this.db.prepare(this.sql).run(...this.args).changes)}};}
}
async function fixture(){
  const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');for(const m of ['0001_studio.sql','0002_invitations.sql','0003_drive_connection.sql','0004_project_storage.sql','0006_profiles.sql'])db.exec(readFileSync(new NodeURL('../migrations/'+m,import.meta.url),'utf8'));
  const binding={prepare:(sql:string)=>new Statement(db,sql),batch:async(statements:Statement[])=>{db.exec('BEGIN');try{for(const s of statements)await s.run();db.exec('COMMIT');return [];}catch(e){db.exec('ROLLBACK');throw e;}}};
  const token='a'.repeat(64),key=btoa('k'.repeat(32));db.exec("INSERT INTO users VALUES('admin','admin@example.test','Admin','administrator',1,1)");db.prepare('INSERT INTO sessions VALUES(?,?,?)').run(await hash(token),'admin',Math.floor(Date.now()/1000)+3600);db.prepare('INSERT INTO drive_connection VALUES(?,?,?,?,?,?)').run('studio','official','studio@example.test',await seal('fake-refresh',key,'drive-refresh'),'scope',1);
  const folders=new Map<string,{id:string;name:string;mimeType:string;parents:string[]}>();const add=(id:string,name:string,parent='root')=>folders.set(id,{id,name,mimeType:'application/vnd.google-apps.folder',parents:[parent]});add('root','Mi unidad','');add('cheatguys','CHEATGUYS!');add('old-scripts','05 Guiones cinematográficos','cheatguys');
  let created=0,sequence=0,loseResponse=false,deny=false;
  const http:typeof fetch=async function(this:unknown,input,init){
    assert.ok(this===undefined||this===globalThis,'fetch must not receive a client instance as this (workerd)');
    const url=new URL(String(input));if(url.hostname==='oauth2.googleapis.com')return Response.json({access_token:'fake-access'});
    if(url.pathname.endsWith('/generateIds'))return Response.json({ids:['generated-'+(++sequence)]});
    if(url.pathname==='/drive/v3/files'&&init?.method==='POST'){
      if(deny)return Response.json({error:'permission'}, {status:403});const value=JSON.parse(String(init.body));if(folders.has(value.id))return Response.json({}, {status:409});add(value.id,value.name,value.parents[0]);created++;if(loseResponse){loseResponse=false;throw new Error('simulated lost response');}return Response.json(folders.get(value.id));
    }
    if(url.pathname==='/drive/v3/files'){const parent=/'([^']+)' in parents/.exec(url.searchParams.get('q')??'')?.[1];return Response.json({files:[...folders.values()].filter(f=>f.parents.includes(parent??''))});}
    const id=decodeURIComponent(url.pathname.split('/').at(-1)!);return folders.has(id)?Response.json(folders.get(id)):Response.json({}, {status:404});
  };
  const env={DB:binding,GOOGLE_CLIENT_ID:'fixture',DRIVE_WEB_CLIENT_ID:'fixture',DRIVE_CLIENT_SECRET:'fixture',DRIVE_TOKEN_KEY:key,DRIVE_ACCOUNT_EMAIL:'studio@example.test'} as unknown as Env;const api=createApi(undefined,http);
  async function call(path:string,body?:unknown,authorized=true,method='POST'){return await api.fetch!(new Request('https://test'+path,{method,headers:authorized?{Authorization:'Bearer '+token}:{},...(body===undefined?{}:{body:JSON.stringify(body)})}) as Request<unknown,IncomingRequestCfProperties>,env,{} as ExecutionContext) as Response;}
  async function finish(planId:string){for(let i=0;i<20;i++){const result=await call('/v1/admin/project-storage/commit',{planId});if(result.status!==202)return result;}throw new Error('commit did not complete');}
  return {db,call,finish,folders,add,created:()=>created,loseNext:()=>{loseResponse=true;},deny:(value:boolean)=>{deny=value;}};
}
const spec=(id=crypto.randomUUID())=>({id,name:'Nueva producción',mode:'new',parentId:'root',rootName:'Nueva producción',folders:[{key:'scripts',path:'Guiones/Temporada 1'},{key:'characters',path:'Personajes'}]});
test('folder specifications reject traversal, excessive depth, invalid names and ambiguous case',()=>{
  for(const path of ['../escape','A//B','A/./B','A/B/C/D/E','A\\B','A?B'])assert.throws(()=>storageSpec({...spec(),folders:[{key:'scripts',path}]}));
  assert.throws(()=>storageSpec({...spec(),folders:[{key:'a',path:'Guiones'},{key:'b',path:'guiones'}]}));assert.equal(storageSpec(spec()).folders[0]!.path,'Guiones/Temporada 1');
});
test('CheatGuys links to its actual existing folder exactly once without creating folders',async()=>{const f=await fixture();try{
  const preferred=crypto.randomUUID();const a=await f.call('/v1/admin/projects/ensure-cheatguys',{preferredId:preferred});assert.equal(a.status,200);const p=await a.json() as any;assert.equal(p.id,preferred);assert.equal(p.drive_folder_id,'cheatguys');
  assert.equal(p.folders.find((x:any)=>x.key==='scripts').driveId,'old-scripts');const b=await f.call('/v1/admin/projects/ensure-cheatguys',{preferredId:crypto.randomUUID()});assert.equal((await b.json() as any).id,preferred);assert.equal(f.created(),0);assert.equal(f.db.prepare('SELECT COUNT(*) n FROM projects').get()!.n,1);
}finally{f.db.close();}});
test('concurrent project roots, duplicate names, expired plans and leases are rejected before writes',async()=>{const f=await fixture();try{
  const one=spec(),two={...spec(),name:'Segunda producción'};
  const p1=await (await f.call('/v1/admin/project-storage/preview',one)).json() as any;const p2=await (await f.call('/v1/admin/project-storage/preview',two)).json() as any;
  assert.equal((await f.finish(p1.planId)).status,200);const count=f.created();assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:p2.planId})).status,409);assert.equal(f.created(),count);
  assert.equal((await f.call('/v1/admin/project-storage/preview',spec())).status,409);
  const third={...spec(),name:'Tercera producción',rootName:'Tercera'};const p3=await (await f.call('/v1/admin/project-storage/preview',third)).json() as any;f.db.prepare('UPDATE project_storage_plans SET expires_at=1 WHERE id=?').run(p3.planId);assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:p3.planId})).status,409);
  const fourth={...spec(),name:'Cuarta producción',rootName:'Cuarta'};const p4=await (await f.call('/v1/admin/project-storage/preview',fourth)).json() as any;f.db.prepare('INSERT INTO project_storage_leases VALUES(?,?,?)').run(fourth.id,'other',Math.floor(Date.now()/1000)+900);assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:p4.planId})).status,409);assert.equal(f.created(),count);
}finally{f.db.close();}});
test('preview writes no Drive files; commit creates nested folders with stable ids and is idempotent',async()=>{const f=await fixture();try{
  const draft=spec();const response=await f.call('/v1/admin/project-storage/preview',draft);assert.equal(response.status,200);const plan=await response.json() as any;assert.equal(plan.steps.length,4);assert.equal(f.created(),0);
  const first=await f.call('/v1/admin/project-storage/commit',{planId:plan.planId});assert.equal(first.status,202);const done=await f.finish(plan.planId);assert.equal(done.status,200);const p=await done.json() as any;assert.equal(p.id,draft.id);assert.equal(p.folders.length,2);assert.equal(f.created(),4);
  assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:plan.planId})).status,200);assert.equal(f.created(),4);
  assert.equal((await f.call('/v1/admin/project-storage/preview',{...draft,mode:'existing',parentId:'cheatguys'})).status,409);
}finally{f.db.close();}});
test('lost create response can resume, even after preview expiry, without duplicate folders',async()=>{const f=await fixture();try{
  const draft=spec();const plan=await (await f.call('/v1/admin/project-storage/preview',draft)).json() as any;f.loseNext();assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:plan.planId})).status,500);assert.equal(f.created(),1);
  f.db.exec('UPDATE project_storage_plans SET expires_at=1');const resumed=await (await f.call('/v1/admin/project-storage/resume',{projectId:draft.id})).json() as any;
  assert.equal((await f.finish(resumed.planId)).status,200);assert.equal(f.created(),4);assert.equal([...f.folders.values()].filter(x=>x.name===draft.rootName).length,1);
}finally{f.db.close();}});
test('existing folders are reused; unchecked folders are retained, and another project cannot share the root',async()=>{const f=await fixture();try{
  const id=crypto.randomUUID(),draft={...spec(id),mode:'existing',parentId:'cheatguys',folders:[{key:'scripts',path:'05 Guiones cinematográficos'}]};const plan=await (await f.call('/v1/admin/project-storage/preview',draft)).json() as any;
  assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:plan.planId})).status,200);assert.equal(f.created(),0);
  const removed=await (await f.call('/v1/admin/project-storage/preview',{...draft,folders:[]})).json() as any;assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:removed.planId})).status,200);assert.ok(f.folders.has('old-scripts'));
  assert.equal((await f.call('/v1/admin/project-storage/preview',{...draft,id:crypto.randomUUID()})).status,409);
}finally{f.db.close();}});
test('authorization and preview changes are enforced by the server; denied writes leave a resumable project',async()=>{const f=await fixture();try{
  assert.equal((await f.call('/v1/admin/project-storage/preview',spec(),false)).status,401);
  const draft=spec();const plan=await (await f.call('/v1/admin/project-storage/preview',draft)).json() as any;f.deny(true);assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:plan.planId})).status,403);assert.equal(f.created(),0);f.deny(false);
  assert.equal((await f.finish(plan.planId)).status,200);
  const second=spec();second.name='Otra producción';second.rootName='Otra';const stale=await (await f.call('/v1/admin/project-storage/preview',second)).json() as any;f.add('foreign','Otra');assert.equal((await f.call('/v1/admin/project-storage/commit',{planId:stale.planId})).status,409);assert.equal(f.created(),4);
  const reviewed=await f.call('/v1/admin/project-storage/preview',{...second,mode:'existing',parentId:'foreign',folders:[]});assert.equal(reviewed.status,200);const reviewedPlan=await reviewed.json() as any;assert.equal((await f.finish(reviewedPlan.planId)).status,200);assert.equal(f.created(),4);
}finally{f.db.close();}});
