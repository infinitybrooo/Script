import test from 'node:test';import assert from 'node:assert/strict';
import {fixture} from './sync-fixture';
import {driveAccess,driveCallback,driveAdministration,seal,unseal} from '../src/drive';
const callback='https://test/v1/drive/oauth/callback';

test('temporary Google failures retry without clearing Drive or user sessions',async()=>{
 const f=await fixture();try{let calls=0;const token=await driveAccess(f.env,async()=>++calls<3?Response.json({error:'temporarily_unavailable'},{status:503}):Response.json({access_token:'fake-access'}));assert.equal(token,'fake-access');assert.equal(calls,3);assert.equal(f.db.prepare('SELECT count(*) n FROM sessions').get()!.n,1);assert.equal(f.db.prepare('SELECT count(*) n FROM drive_connection').get()!.n,1);}finally{f.db.close();}
});
test('refresh rotation stays encrypted and a late old failure retries the newly authorized grant',async()=>{
 const f=await fixture();try{let calls=0;const newer=await seal('new-fake-refresh',f.env.DRIVE_TOKEN_KEY,'drive-refresh');
 const token=await driveAccess(f.env,async(_url,init)=>{assert.equal(init!.redirect,'manual');calls++;const sent=new URLSearchParams(String(init!.body));if(calls===1){f.db.prepare("UPDATE drive_connection SET refresh_encrypted=? WHERE id='studio'").run(newer);return Response.json({error:'invalid_grant'},{status:400});}assert.equal(sent.get('refresh_token'),'new-fake-refresh');return Response.json({access_token:'fake-access',refresh_token:'rotated-fake-refresh'});});
 assert.equal(token,'fake-access');const stored=f.db.prepare("SELECT refresh_encrypted FROM drive_connection WHERE id='studio'").get()!.refresh_encrypted as string;assert.notEqual(stored,'rotated-fake-refresh');assert.equal(await unseal(stored,f.env.DRIVE_TOKEN_KEY,'drive-refresh'),'rotated-fake-refresh');assert.equal(calls,2);
 }finally{f.db.close();}
});
test('revoked grant and invalid client are distinguished without retry storms or deleting credentials',async()=>{
 const f=await fixture();try{for(const [code,expected] of [['invalid_grant','drive_reauthorization_required'],['invalid_client','drive_configuration_required']]){let calls=0;await assert.rejects(driveAccess(f.env,async()=>{calls++;return Response.json({error:code},{status:400});}),{code:expected});assert.equal(calls,1);}assert.equal(f.db.prepare('SELECT count(*) n FROM drive_connection').get()!.n,1);}finally{f.db.close();}
});
test('mobile Drive authorization returns status only, validates official identity and rejects replay',async()=>{
 const f=await fixture();try{
 const start=await f.call('/v1/admin/drive/authorize',{legacyRead:true,returnToApp:true});assert.equal(start.status,200);const url=new URL((await start.json() as any).url);const state=url.searchParams.get('state')!;assert.match(state,/^drive\.app\.[a-f0-9]{64}$/);
 const identity={sub:'official',email:'studio@example.test',email_verified:true,nonce:url.searchParams.get('nonce')!};
 const http:typeof fetch=async()=>Response.json({id_token:'fixture',refresh_token:'fake-renewal',scope:'openid email https://www.googleapis.com/auth/drive.file'});
 const request=()=>new Request(callback+'?state='+state+'&code=fake');
 const r=await driveCallback(request(),f.env,async()=>identity,http);assert.equal(r.status,302);assert.equal(r.headers.get('Location'),'studio.infinitybrothers.script.auth://complete?drive_status=connected');assert.equal(await r.text(),'');
 const replay=await driveCallback(request(),f.env,async()=>identity,http);assert.ok(replay.headers.get('Location')!.endsWith('failed'));
 assert.equal(f.db.prepare("SELECT count(*) n FROM admin_events WHERE action='drive.connected'").get()!.n,1);
 }finally{f.db.close();}
});
test('another Google account and removed administrator cannot replace official Drive',async()=>{
 const f=await fixture();try{for(const deactivate of [false,true]){
 const start=await f.call('/v1/admin/drive/authorize',{legacyRead:false,returnToApp:true});const url=new URL((await start.json() as any).url);const stored=f.db.prepare('SELECT refresh_encrypted FROM drive_connection').get()!.refresh_encrypted;
 if(deactivate)f.db.exec("INSERT INTO users VALUES('backup-admin','backup@example.test','Backup','administrator',1,1); UPDATE users SET active=0 WHERE sub='admin'");
 const result=await driveCallback(new Request(callback+'?state='+url.searchParams.get('state')+'&code=fake'),f.env,async()=>({sub:'foreign',email:'personal@example.test',email_verified:true,nonce:url.searchParams.get('nonce')!}),async()=>Response.json({id_token:'fixture',refresh_token:'foreign',scope:'https://www.googleapis.com/auth/drive.file'}));
 assert.ok(result.headers.get('Location')!.endsWith('failed'));assert.equal(f.db.prepare('SELECT refresh_encrypted FROM drive_connection').get()!.refresh_encrypted,stored);
 }}finally{f.db.close();}
});
test('Drive admin APIs reject anonymous and non-admin callers and unsafe mobile returns',async()=>{
 const f=await fixture();try{assert.equal((await f.call('/v1/admin/drive/authorize',{legacyRead:false},false)).status,401);assert.equal((await f.call('/v1/admin/drive/authorize',{legacyRead:false,returnToApp:'https://foreign.test'})).status,400);
 await assert.rejects(driveAdministration(new Request('https://test/v1/admin/drive/status'),f.env,{sub:'reader',role:'reader'} as any,'/v1/admin/drive/status',fetch),{status:403});
 }finally{f.db.close();}
});

test('administrator revoked during Google exchange cannot commit a new Drive grant',async()=>{
 const f=await fixture();try{
  const start=await f.call('/v1/admin/drive/authorize',{legacyRead:false,returnToApp:true});const url=new URL((await start.json() as any).url);const original=f.db.prepare('SELECT refresh_encrypted FROM drive_connection').get()!.refresh_encrypted;
  const result=await driveCallback(new Request(callback+'?state='+url.searchParams.get('state')+'&code=fake'),f.env,async()=>({sub:'official',email:'studio@example.test',email_verified:true,nonce:url.searchParams.get('nonce')!}),async()=>{f.db.exec("INSERT INTO users VALUES('backup-admin','backup@example.test','Backup','administrator',1,1); UPDATE users SET active=0 WHERE sub='admin'");return Response.json({id_token:'fixture',refresh_token:'do-not-store',scope:'https://www.googleapis.com/auth/drive.file'});});
  assert.ok(result.headers.get('Location')!.endsWith('failed'));assert.equal(f.db.prepare('SELECT refresh_encrypted FROM drive_connection').get()!.refresh_encrypted,original);assert.equal(f.db.prepare("SELECT count(*) n FROM admin_events WHERE action='drive.connected'").get()!.n,0);
 }finally{f.db.close();}
});
test('el retorno web de Drive usa la página de resultado común con la misma política y estado',async()=>{
 const f=await fixture();try{
  const start=await f.call('/v1/admin/drive/authorize',{legacyRead:false});const url=new URL((await start.json() as any).url);
  const state=url.searchParams.get('state')!;
  const bad=await driveCallback(new Request(callback+'?state='+state+'&error=access_denied'),f.env,async()=>({}) as any,async()=>Response.json({}));
  assert.equal(bad.status,400);assert.equal(bad.headers.get('Cache-Control'),'no-store');assert.equal(bad.headers.get('Referrer-Policy'),'no-referrer');assert.equal(bad.headers.get('Content-Security-Policy'),"default-src 'none'; style-src 'unsafe-inline'; font-src 'self'; img-src 'self'; frame-ancestors 'none'");
  const html=await bad.text();assert.match(html,/DRIVE DEL ESTUDIO/);assert.match(html,/No se completó la conexión/);assert.match(html,/role="status"/);assert.doesNotMatch(html,/<script/);
  assert.match(html,/<a class="btn primary" rel="noreferrer" href="\/admin">/);assert.match(html,/Intentar desde el panel/);
 }finally{f.db.close();}
});
test('el retorno web de Drive conectado muestra «Drive del estudio conectado»',async()=>{
 const f=await fixture();try{
  const start=await f.call('/v1/admin/drive/authorize',{legacyRead:false});const url=new URL((await start.json() as any).url);
  const identity={sub:'official',email:'studio@example.test',email_verified:true,nonce:url.searchParams.get('nonce')!};
  const http:typeof fetch=async()=>Response.json({id_token:'fixture',refresh_token:'fake-renewal',scope:'openid email https://www.googleapis.com/auth/drive.file'});
  const ok=await driveCallback(new Request(callback+'?state='+url.searchParams.get('state')+'&code=fake'),f.env,async()=>identity,http);
  assert.equal(ok.status,200);const html=await ok.text();assert.match(html,/<h1>Drive del estudio conectado<\/h1>/);assert.match(html,/tone-ok/);
  assert.match(html,/No se convirtió ni modificó ningún documento/);
  assert.doesNotMatch(html,/<button|Volver al editor|Intentar de nuevo/);
 }finally{f.db.close();}
});
