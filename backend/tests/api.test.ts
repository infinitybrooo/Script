import test from "node:test";
import assert from "node:assert/strict";
import {readFileSync} from "node:fs";
import {DatabaseSync,type SQLInputValue} from "node:sqlite";
import {URL as NodeURL} from "node:url";
import {createApi} from "../src/index";
import {hash,projectRole} from "../src/security";
import {seal,unseal} from "../src/drive";

// SQLite executes the real SQL and transactions; no remote data or credentials.
class Statement {
  values:SQLInputValue[]=[];
  constructor(readonly db:DatabaseSync,readonly sql:string){}
  bind(...values:SQLInputValue[]){this.values=values;return this;}
  async first(){return this.db.prepare(this.sql).get(...this.values)??null;}
  async all(){return {results:this.db.prepare(this.sql).all(...this.values),success:true};}
  async run(){const r=this.db.prepare(this.sql).run(...this.values);return {success:true,meta:{changes:Number(r.changes)}};}
}
async function fixture() {
  const db=new DatabaseSync(":memory:");db.exec("PRAGMA foreign_keys=ON");
  for(const name of ["0001_studio.sql","0002_invitations.sql","0003_drive_connection.sql","0004_project_storage.sql","0006_profiles.sql","0009_auth_throttle.sql","0011_project_covers.sql"])db.exec(readFileSync(new NodeURL("../migrations/"+name,import.meta.url),"utf8"));
  const binding={prepare:(sql:string)=>new Statement(db,sql),batch:async(statements:Statement[])=>{
    db.exec("BEGIN");try{const results=[];for(const s of statements)results.push(await s.run());db.exec("COMMIT");return results;}catch(e){db.exec("ROLLBACK");throw e;}
  }};
  const env={DB:binding,GOOGLE_CLIENT_ID:"test",ENFORCE_ACCESS:"false"} as unknown as Env;
  const tokens={admin:"a".repeat(64),reader:"b".repeat(64),editor:"c".repeat(64)};
  for(const [sub,role] of [["admin","administrator"],["reader","reader"],["editor","editor"]]) {
    db.prepare("INSERT INTO users VALUES(?,?,?,?,1,1)").run(sub,sub+"@example.test",sub,role);
    db.prepare("INSERT INTO sessions VALUES(?,?,?)").run(await hash(tokens[sub as keyof typeof tokens]),sub,Math.floor(Date.now()/1000)+3600);
  }
  let identity={sub:"new",email:"new@example.test",email_verified:true,nonce:"",name:"New"};
  let googleCalls=0;
  const mockGoogle:typeof fetch=async(input)=>{googleCalls++;return String(input).includes('/drive/v3/')?Response.json({files:[{id:"folder",name:"Ensayo",mimeType:"application/vnd.google-apps.folder"}]}):Response.json({id_token:"fixture",refresh_token:"test-only-refresh-never-real",access_token:"test-only-access-never-real",scope:"openid email https://www.googleapis.com/auth/drive.file"});};
  const api=createApi(async()=>identity,mockGoogle);
  async function call(path:string,method="GET",body?:unknown,who:keyof typeof tokens|null="admin") {
    const request=new Request("https://test"+path,{method,headers:who?{Authorization:"Bearer "+tokens[who]}:{},...(body===undefined?{}:{body:JSON.stringify(body)})});
    return await api.fetch!(request as Request<unknown,IncomingRequestCfProperties>,env,{} as ExecutionContext) as Response;
  }
  async function login(email="new@example.test",sub="new") {
    const challenge=await (await call("/v1/auth/challenge","POST",{},null)).json() as {nonce:string;challengeId:string};
    identity={...identity,email,sub,nonce:challenge.nonce};
    return await call("/v1/session","POST",{idToken:"test-fixture",nonce:challenge.nonce,challengeId:challenge.challengeId},null);
  }
  return {db,env,call,login,googleCalls:()=>googleCalls,setIdentity:(value:Partial<typeof identity>)=>{identity={...identity,...value};}};
}
test("Drive secrets are authenticated, purpose-bound and never returned to the desktop",async()=>{
  const key=btoa("x".repeat(32)),secret="test-only-secret";const encrypted=await seal(secret,key,"drive-refresh");assert.ok(!encrypted.includes(secret));assert.equal(await unseal(encrypted,key,"drive-refresh"),secret);
  await assert.rejects(()=>unseal(encrypted,key,"oauth-pkce"));await assert.rejects(()=>unseal(encrypted,btoa("y".repeat(32)),"drive-refresh"));
  const f=await fixture();try{
    assert.equal((await f.call("/v1/admin/drive/status","GET",undefined,"reader")).status,403);
    assert.equal((await f.call("/v1/admin/drive/authorize","POST",{legacyRead:false})).status,503);
    Object.assign(f.env,{DRIVE_WEB_CLIENT_ID:"web-test",DRIVE_ACCOUNT_EMAIL:"studio@example.test",DRIVE_CLIENT_SECRET:"test-only",DRIVE_TOKEN_KEY:key});
    const started=await (await f.call("/v1/admin/drive/authorize","POST",{legacyRead:false})).json() as {url:string};
    const authorize=new URL(started.url);assert.equal(authorize.origin,"https://accounts.google.com");assert.equal(authorize.searchParams.get("access_type"),"offline");assert.equal(authorize.searchParams.get("code_challenge_method"),"S256");assert.ok(!authorize.searchParams.get("scope")!.includes("drive.readonly"));
    f.setIdentity({sub:"studio",email:"studio@example.test",nonce:authorize.searchParams.get("nonce")!});
    const callback="/v1/drive/oauth/callback?"+new URLSearchParams({code:"test-code",state:authorize.searchParams.get("state")!});
    assert.equal((await f.call(callback,"GET",undefined,null)).status,200);
    const stored=f.db.prepare("SELECT refresh_encrypted FROM drive_connection").get()!.refresh_encrypted as string;assert.ok(!stored.includes("test-only-refresh"));
    const status=await (await f.call("/v1/admin/drive/status")).text();assert.ok(status.includes('"connected":true'));assert.ok(!status.includes("refresh"));assert.ok(!status.includes("access_token"));
    assert.equal((await f.call(callback,"GET",undefined,null)).status,400);
    assert.equal((await f.call("/v1/admin/drive/files?parent=root")).status,200);
    assert.equal((await f.call("/v1/admin/drive/files?parent=%27%20or%20true")).status,400);
  }finally{f.db.close();}
});
test("Drive callback rejects wrong accounts, state and administrators blocked after starting",async()=>{const f=await fixture();try{
  Object.assign(f.env,{DRIVE_WEB_CLIENT_ID:"web-test",DRIVE_ACCOUNT_EMAIL:"studio@example.test",DRIVE_CLIENT_SECRET:"test-only",DRIVE_TOKEN_KEY:btoa("x".repeat(32))});
  async function begin(){const result=await (await f.call("/v1/admin/drive/authorize","POST",{legacyRead:true})).json() as {url:string};return new URL(result.url);}
  const first=await begin();assert.ok(first.searchParams.get("scope")!.includes("drive.readonly"));f.setIdentity({email:"wrong@example.test",nonce:first.searchParams.get("nonce")!});
  const suffix=(url:URL)=>"/v1/drive/oauth/callback?"+new URLSearchParams({state:url.searchParams.get("state")!,code:"test"});
  assert.equal((await f.call(suffix(first),"GET",undefined,null)).status,400);assert.equal(f.db.prepare("SELECT COUNT(*) n FROM drive_connection").get()!.n,0);
  const second=await begin();f.db.prepare("INSERT INTO users VALUES('admin2','admin2@example.test','Admin 2','administrator',1,1)").run();f.db.exec("UPDATE users SET active=0 WHERE sub='admin'");
  const calls=f.googleCalls();assert.equal((await f.call(suffix(second),"GET",undefined,null)).status,400);assert.equal(f.googleCalls(),calls);
  assert.equal((await f.call("/v1/drive/oauth/callback?state=unknown&code=test","GET",undefined,null)).status,400);
}finally{f.db.close();}});
test("Google verification, verified email, nonce and one-use challenge remain mandatory",async()=>{const f=await fixture();try{
  await f.call("/v1/admin/invitations","POST",{email:"new@example.test",role:"reader"});
  f.setIdentity({email_verified:false});assert.equal((await f.login()).status,401);
  f.setIdentity({email_verified:true});const challenge=await (await f.call("/v1/auth/challenge","POST",{},null)).json() as {nonce:string;challengeId:string};
  f.setIdentity({nonce:"wrong"});const body={idToken:"fixture",nonce:challenge.nonce,challengeId:challenge.challengeId};assert.equal((await f.call("/v1/session","POST",body,null)).status,401);
  f.setIdentity({nonce:challenge.nonce});assert.equal((await f.call("/v1/session","POST",body,null)).status,200);assert.equal((await f.call("/v1/session","POST",body,null)).status,401);
  const real=createApi();const rejected=await real.fetch!(new Request("https://test/v1/session",{method:"POST",body:JSON.stringify({...body,idToken:"not-a-signed-token"})}) as Request<unknown,IncomingRequestCfProperties>,f.env,{} as ExecutionContext) as Response;
  assert.equal(rejected.status,401);
}finally{f.db.close();}});
test("operator recovery restores verified founders only and revokes their sessions",async()=>{const f=await fixture();try{
  f.db.prepare("INSERT INTO founder_candidates VALUES(?,?,1)").run("reader@example.test","reader");
  f.db.prepare("INSERT INTO founder_candidates VALUES(?,NULL,NULL)").run("unverified@example.test");
  f.db.exec("UPDATE users SET active=0 WHERE sub='reader'");
  f.db.exec(readFileSync(new NodeURL("../tools/recover-founders.sql",import.meta.url),"utf8"));
  assert.deepEqual({...f.db.prepare("SELECT role,active FROM users WHERE sub='reader'").get()},{role:"administrator",active:1});
  assert.equal(f.db.prepare("SELECT COUNT(*) n FROM sessions WHERE user_sub='reader'").get()!.n,0);
  assert.equal(f.db.prepare("SELECT COUNT(*) n FROM users WHERE email='unverified@example.test'").get()!.n,0);
}finally{f.db.close();}});
test("admin endpoints require live administrator session",async()=>{const f=await fixture();try{
  assert.equal((await f.call("/v1/admin/invitations","GET",undefined,null)).status,401);
  assert.equal((await f.call("/v1/admin/invitations","GET",undefined,"reader")).status,403);
  assert.equal((await f.call("/v1/admin/projects","POST",{id:crypto.randomUUID(),name:"No"},"editor")).status,403);
}finally{f.db.close();}});
test("authorized verified email binds to stable Google sub only at first login",async()=>{const f=await fixture();try{
  assert.equal((await f.login()).status,403);
  assert.equal((await f.call("/v1/admin/invitations","POST",{email:" NEW@EXAMPLE.TEST ",role:"commenter"})).status,200);
  assert.equal((await f.call("/v1/admin/invitations","POST",{email:"admin@example.test",role:"reader"})).status,409);
  const response=await f.login();assert.equal(response.status,200);const result=await response.json() as {user:{sub:string;role:string}};
  assert.deepEqual(result.user,{sub:"new",displayName:"New",role:"commenter"});
  assert.equal(f.db.prepare("SELECT status FROM invitations").get()!.status,"accepted");
  assert.equal((await f.login("new@example.test","different-sub")).status,403);
  assert.equal((await f.call("/v1/admin/invitation","PATCH",{email:"new@example.test"})).status,409);
}finally{f.db.close();}});
test("expired and revoked authorizations cannot create users",async()=>{const f=await fixture();try{
  await f.call("/v1/admin/invitations","POST",{email:"new@example.test",role:"editor"});
  f.db.exec("UPDATE invitations SET expires_at=1");assert.equal((await f.login()).status,403);
  const list=await (await f.call("/v1/admin/invitations")).json() as {status:string}[];assert.equal(list[0].status,"expired");
  await f.call("/v1/admin/invitations","POST",{email:"new@example.test",role:"reader"});
  await f.call("/v1/admin/invitation","PATCH",{email:"new@example.test"});assert.equal((await f.login()).status,403);
  assert.equal(f.db.prepare("SELECT COUNT(*) n FROM users WHERE sub='new'").get()!.n,0);
}finally{f.db.close();}});
test("project access intersects studio and project roles and revocation is immediate",async()=>{const f=await fixture();try{
  const id=crypto.randomUUID();assert.equal((await f.call("/v1/admin/projects","POST",{id,name:"Separate project"})).status,200);
  assert.equal((await f.call("/v1/admin/projects","POST",{id,name:"Overwrite"})).status,409);
  assert.equal((await f.call(`/v1/projects/${id}/access`,"GET",undefined,"reader")).status,403);
  for(const sub of ["reader","editor"])assert.equal((await f.call("/v1/admin/permission","PATCH",{projectId:id,sub,role:sub==="reader"?"editor":"commenter"})).status,200);
  for(const [sub,role] of [["reader","reader"],["editor","commenter"]] as const){const r=await (await f.call(`/v1/projects/${id}/access`,"GET",undefined,sub)).json() as {role:string;canEdit:boolean};assert.equal(r.role,role);assert.equal(r.canEdit,false);}
  await f.call("/v1/admin/permission","PATCH",{projectId:id,sub:"reader",role:null});
  assert.equal((await f.call(`/v1/projects/${id}/access`,"GET",undefined,"reader")).status,403);
  assert.deepEqual(await (await f.call("/v1/projects","GET",undefined,"reader")).json(),[]);
  assert.equal((await f.call("/v1/admin/permission","PATCH",{projectId:id,sub:"admin",role:"reader"})).status,409);
  assert.equal(projectRole("editor",null),null);
}finally{f.db.close();}});
test("account blocking invalidates sessions and cannot remove last admin",async()=>{const f=await fixture();try{
  assert.equal((await f.call("/v1/admin/user","PATCH",{sub:"admin",role:"reader",active:false})).status,409);
  assert.equal((await f.call("/v1/me")).status,200);
  assert.equal((await f.call("/v1/admin/user","PATCH",{sub:"editor",role:"editor",active:false})).status,200);
  assert.equal((await f.call("/v1/me","GET",undefined,"editor")).status,401);
  assert.equal((await f.call("/v1/admin/user","PATCH",{sub:"missing",role:"reader",active:true})).status,404);
}finally{f.db.close();}});
test("administrative writes roll back if audit persistence fails",async()=>{const f=await fixture();try{
  f.db.exec("CREATE TRIGGER fail_audit BEFORE INSERT ON admin_events BEGIN SELECT RAISE(ABORT,'test_only'); END");
  assert.equal((await f.call("/v1/admin/invitations","POST",{email:"new@example.test",role:"editor"})).status,500);
  assert.equal(f.db.prepare("SELECT COUNT(*) n FROM invitations").get()!.n,0);
}finally{f.db.close();}});

test('the administration panel renames existing users and projects with conflict checks and audit', async () => {
  const f = await fixture();
  try {
    const id = "72bc4af1-00b8-4f92-a36a-c5ff0a5d8f15";
    f.db.prepare("INSERT INTO projects(id,name) VALUES(?,?)").run(id, "Old project");
    const mutations = [
      {path:"/v1/admin/project", body:{id, name:" New project ", previousName:"Old project"},
        action:"project.renamed", target:id, stale:"project_changed"},
      {path:"/v1/admin/user-profile", body:{sub:"editor", displayName:" Editor visible ", previousName:"editor"},
        action:"user.profile.updated", target:"editor", stale:"user_profile_changed"}
    ];
    for (const {path, body, action, target, stale} of mutations) {
      assert.equal((await f.call(path, "PATCH", body, null)).status, 401);
      assert.equal((await f.call(path, "PATCH", body, "editor")).status, 403);
      assert.equal((await f.call(path, "PATCH", body)).status, 200);
      const conflict = await f.call(path, "PATCH", body);
      assert.equal(conflict.status, 409);
      assert.deepEqual(await conflict.json(), {error:stale});
      const events = f.db.prepare("SELECT actor_sub FROM admin_events WHERE action=? AND target_sub=?").all(action, target);
      assert.equal(events.length, 1);
      assert.equal(events[0]?.actor_sub, "admin");
    }
    assert.equal(f.db.prepare("SELECT name FROM projects WHERE id=?").get(id)?.name, "New project");
    assert.equal((await (await f.call("/v1/me", "GET", undefined, "editor")).json() as {displayName:string}).displayName, "Editor visible");
  } finally { f.db.close(); }
});
