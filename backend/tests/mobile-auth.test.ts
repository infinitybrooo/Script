import test from 'node:test';import assert from 'node:assert/strict';import {DatabaseSync,type SQLInputValue} from 'node:sqlite';import {readdirSync,readFileSync} from 'node:fs';import {URL as NodeURL} from 'node:url';import {createApi} from '../src/index';import {hash} from '../src/security';
class Statement {args:SQLInputValue[]=[];constructor(readonly db:DatabaseSync,readonly sql:string){}bind(...args:SQLInputValue[]){this.args=args;return this;}async first(){return this.db.prepare(this.sql).get(...this.args)??null;}async all(){return {results:this.db.prepare(this.sql).all(...this.args)};}async run(){return {meta:{changes:Number(this.db.prepare(this.sql).run(...this.args).changes)}};}}
async function setup(){const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');const dir=new NodeURL('../migrations/',import.meta.url);for(const file of readdirSync(dir).filter(n=>n.endsWith('.sql')).sort())db.exec(readFileSync(new NodeURL(file,dir),'utf8'));db.prepare('INSERT INTO users VALUES(?,?,?,?,1,1)').run('member','member@example.test','Member','editor');let identity={sub:'member',email:'member@example.test',email_verified:true,nonce:'',name:'Member'};let audience='';let calls=0;const env={DB:{prepare:(sql:string)=>new Statement(db,sql),batch:async(stmts:Statement[])=>{db.exec('BEGIN');try{for(const s of stmts)await s.run();db.exec('COMMIT');return [];}catch(e){db.exec('ROLLBACK');throw e;}}},GOOGLE_CLIENT_ID:'desktop',DRIVE_WEB_CLIENT_ID:'web-client',DRIVE_CLIENT_SECRET:'test-only',DRIVE_TOKEN_KEY:btoa('k'.repeat(32))} as unknown as Env;
 const http:typeof fetch=async(input,init)=>{calls++;assert.equal(String(input),'https://oauth2.googleapis.com/token');const params=init!.body as URLSearchParams;assert.equal(params.get('client_id'),'web-client');assert.ok(params.get('code_verifier'));return Response.json({id_token:'fixture',access_token:'must-not-return'});};
 const api=createApi(async(_,client)=>{audience=client;return identity;},http);
 async function call(path:string,body?:unknown){return await api.fetch!(new Request('https://test'+path,{method:body?'POST':'GET',...(body?{body:JSON.stringify(body)}:{})}) as Request<unknown,IncomingRequestCfProperties>,env,{} as ExecutionContext) as Response;}
 const proof='a'.repeat(64);const start=async(returnToApp=false)=>{const r=await call('/v1/mobile/start',{proofHash:await hash(proof),returnToApp});assert.equal(r.status,200);const data=await r.json() as {id:string;url:string};const url=new NodeURL(data.url);identity.nonce=url.searchParams.get('nonce')!;return {...data,url};};
 return {db,call,proof,start,identity,audience:()=>audience,calls:()=>calls};}
test('mobile login uses server OAuth, identity scopes only, PKCE, nonce and proof-bound one-time delivery',async()=>{const f=await setup();try{const s=await f.start();assert.equal(s.url.origin,'https://accounts.google.com');assert.equal(s.url.searchParams.get('scope'),'openid email profile');assert.equal(s.url.searchParams.get('code_challenge_method'),'S256');assert.equal(s.url.searchParams.get('redirect_uri'),'https://infinity-script-api-staging.ramonhern11.workers.dev/v1/drive/oauth/callback');assert.equal((await f.call('/v1/mobile/poll',{id:s.id,proof:f.proof})).status,202);assert.equal((await f.call('/v1/mobile/poll',{id:s.id,proof:'b'.repeat(64)})).status,401);const callback='/v1/drive/oauth/callback?'+new URLSearchParams({state:s.url.searchParams.get('state')!,code:'fixture'});const done=await f.call(callback);assert.equal(done.status,200);assert.ok(!(await done.text()).includes('must-not-return'));assert.equal(f.audience(),'web-client');assert.equal((await f.call(callback)).status,400);const poll=await f.call('/v1/mobile/poll',{id:s.id,proof:f.proof});assert.equal(poll.status,200);const result=await poll.json() as {session:string;user:{sub:string}};assert.match(result.session,/^[a-f0-9]{64}$/);assert.equal(result.user.sub,'member');assert.equal((await f.call('/v1/mobile/poll',{id:s.id,proof:f.proof})).status,401);assert.equal(f.db.prepare('SELECT count(*) n FROM drive_connection').get()!.n,0);}finally{f.db.close();}});
test('mobile nonce failure never issues a session',async()=>{const f=await setup();try{const s=await f.start();f.identity.nonce='wrong';const r=await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:s.url.searchParams.get('state')!,code:'fixture'}));assert.equal(r.status,400);assert.equal((await f.call('/v1/mobile/poll',{id:s.id,proof:f.proof})).status,403);assert.equal(f.db.prepare('SELECT count(*) n FROM sessions').get()!.n,0);}finally{f.db.close();}});
test('mobile login refuses uninvited accounts and expires stale challenges',async()=>{const f=await setup();try{const s=await f.start();f.identity.sub='stranger';f.identity.email='stranger@example.test';assert.equal((await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:s.url.searchParams.get('state')!,code:'fixture'}))).status,400);assert.equal((await f.call('/v1/mobile/poll',{id:s.id,proof:f.proof})).status,403);const old=await f.start();f.db.exec('UPDATE mobile_logins SET expires_at=0');assert.equal((await f.call('/v1/mobile/poll',{id:old.id,proof:f.proof})).status,401);assert.equal(f.db.prepare('SELECT count(*) n FROM sessions').get()!.n,0);}finally{f.db.close();}});
test('cancelled or malformed mobile login makes no Google exchange',async()=>{const f=await setup();try{assert.equal((await f.call('/v1/mobile/start',{proofHash:'short'})).status,400);const s=await f.start();assert.equal((await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:s.url.searchParams.get('state')!,error:'access_denied'}))).status,400);assert.equal(f.calls(),0);assert.equal((await f.call('/v1/mobile/poll',{id:s.id,proof:f.proof})).status,403);}finally{f.db.close();}});

test('native callback returns no session in URI and proof-bound delivery survives a lost response until acknowledgement',async()=>{
 const f=await setup();try{const s=await f.start(true);
 const done=await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:s.url.searchParams.get('state')!,code:'fixture'}));
 assert.equal(done.status,302);const dest=new URL(done.headers.get('Location')!);
 assert.equal(dest.protocol,'studio.infinitybrothers.script.auth:');assert.equal(dest.hostname,'complete');assert.equal(dest.searchParams.get('login_id'),s.id);assert.equal(dest.searchParams.has('session'),false);
 const body={id:s.id,proof:f.proof,retainResult:true};
 const first=await (await f.call('/v1/mobile/poll',body)).json();const again=await (await f.call('/v1/mobile/poll',body)).json();assert.deepEqual(first,again);
 assert.equal((await f.call('/v1/mobile/ack',{id:s.id,proof:'b'.repeat(64)})).status,401);
 assert.equal((await f.call('/v1/mobile/ack',body)).status,200);assert.equal((await f.call('/v1/mobile/poll',body)).status,401);
 }finally{f.db.close();}
});

test('la página de retorno de Google móvil usa la página de resultado común sin cambiar estado ni cabeceras',async()=>{
 const f=await setup();
 try{
  const s=await f.start();
  const ok=await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:s.url.searchParams.get('state')!,code:'fixture'}));
  const html=await ok.text();
  f.identity.nonce=s.url.searchParams.get('nonce')!;
  assert.equal(ok.headers.get('Cache-Control'),'no-store');assert.equal(ok.headers.get('Referrer-Policy'),'no-referrer');assert.equal(ok.headers.get('X-Content-Type-Options'),'nosniff');
  const csp=ok.headers.get('Content-Security-Policy')!;assert.match(csp,/default-src 'none'/);assert.match(csp,/font-src 'self'/);assert.match(csp,/script-src 'nonce-[^']+'/);assert.doesNotMatch(csp,/https?:/);
  assert.ok(ok.status===400||ok.status===200);assert.match(html,/GOOGLE EN EL MÓVIL/);assert.match(html,/role="status"/);assert.match(html,/Puedes cerrar esta pestaña\./);
  const gone=await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:'mobile.'+'a'.repeat(64),code:'x'}));
  assert.equal(gone.status,400);const failed=await gone.text();assert.match(failed,/No se completó el acceso/);assert.match(failed,/Acceso fallido|tone-bad/);assert.doesNotMatch(failed,/class="btn/);
  const late=await f.call('/v1/drive/oauth/callback?'+new URLSearchParams({state:'mobile.app.'+'a'.repeat(64),code:'x'}));
  assert.equal(late.status,400);const app=await late.text();assert.match(app,/href="studio\.infinitybrothers\.script\.auth:\/\/complete\?status=failed"/);assert.match(app,/Volver a la app/);assert.doesNotMatch(app,/login_id|session/);
 }finally{f.db.close();}
});

test('authentication throttling is atomic, scoped and expires without storing raw IP',async t=>{
 const f=await setup();
 try{
  const now=Date.now();
  const clock=t.mock.method(Date,'now',()=>now);
  const random=t.mock.method(Math,'random',()=>0.5);
  const run=t.mock.method(Statement.prototype,'run');
  const deletes=()=>run.mock.calls.filter(call=>call.this instanceof Statement&&/^DELETE FROM auth_throttle/i.test(call.this.sql)).length;
  const proofHash=await hash(f.proof);
  const start=()=>f.call('/v1/mobile/start',{proofHash});
  for(let i=0;i<30;i++)assert.equal((await start()).status,200);
  const denied=await start();
  assert.equal(denied.status,429);
  assert.equal(denied.headers.get('Retry-After'),'60');
  const bucket=await hash('mobile-start:local');
  const row=()=>f.db.prepare('SELECT attempts,expires_at FROM auth_throttle WHERE bucket=?').get(bucket)!;
  assert.equal(row().attempts,30);
  clock.mock.mockImplementation(()=>now+61000);
  assert.equal((await start()).status,200);
  assert.equal(row().attempts,1);
  assert.equal(row().expires_at,Math.floor(now/1000)+121);
  assert.equal(deletes(),0);
  random.mock.mockImplementation(()=>0);
  assert.equal((await start()).status,200);
  assert.equal(deletes(),1);
  assert.equal(row().attempts,2);
 }finally{f.db.close();}
});

test('the web admin return requires an administrator and sends the session only to the proof-bound poll', async () => {
 const f = await setup();
 try {
  const run = async () => {
   const start = await f.call('/v1/mobile/start',{proofHash:await hash(f.proof),returnToAdmin:true});
   assert.equal(start.status,200);
   const {id,url} = await start.json() as {id:string;url:string};
   const authorization = new NodeURL(url);
   f.identity.nonce = authorization.searchParams.get('nonce')!;
   const callback = '/v1/drive/oauth/callback?' + new URLSearchParams({state:authorization.searchParams.get('state')!,code:'fixture'});
   const completed = await f.call(callback);
   assert.equal(completed.status,302);
   assert.equal(completed.headers.get('Location'),'/admin?login=return');
   const poll = (proof:string) => f.call('/v1/mobile/poll',{id,proof,retainResult:true});
   assert.equal((await poll('b'.repeat(64))).status,401);
   return poll(f.proof);
  };
  const denied = await run();
  assert.equal(denied.status,403);
  assert.deepEqual(await denied.json(),{error:'administrator_required'});
  assert.equal(f.db.prepare('SELECT COUNT(*) n FROM sessions').get()?.n,0);
  f.db.prepare("UPDATE users SET role='administrator' WHERE sub='member'").run();
  const allowed = await run();
  assert.equal(allowed.status,200);
  const payload = await allowed.json() as {session:string;user:{role:string}};
  assert.match(payload.session,/^[a-f0-9]{64}$/);
  assert.equal(payload.user.role,'administrator');
 } finally {f.db.close();}
});
