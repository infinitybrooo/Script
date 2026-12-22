import test from 'node:test';
import assert from 'node:assert/strict';
import {DatabaseSync} from 'node:sqlite';
import {readFileSync,readdirSync} from 'node:fs';
import {URL as NodeURL} from 'node:url';
import {createApi} from '../src/index';
import {mcp} from '../src/mcp';
import {allowedRedirect,MCP_ORIGIN,MCP_RESOURCE,pkce} from '../src/mcp-oauth';
import {hash} from '../src/security';
import {mergeImportMetadata,blockChanges,scriptElements,applyScript,scriptLines,wordSnapshot} from '../src/mcp-documents';
import {unzipSync,strFromU8} from 'fflate';
import {validateImportedRevision} from '../src/script-import';

class Statement {
 values:any[]=[];constructor(readonly db:DatabaseSync,readonly sql:string){}
 bind(...values:any[]){this.values=values;return this;}
 async first(){return this.db.prepare(this.sql).get(...this.values)??null;}
 async all(){return {results:this.db.prepare(this.sql).all(...this.values),success:true};}
 async run(){return {success:true,meta:{changes:this.db.prepare(this.sql).run(...this.values).changes}};}
}
function fixture(){
 const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');const migrations=new NodeURL('../migrations/',import.meta.url);
 for(const name of readdirSync(migrations).filter(n=>n.endsWith('.sql')).sort())db.exec(readFileSync(new NodeURL(name,migrations),'utf8'));
 const binding={prepare:(sql:string)=>new Statement(db,sql),batch:async(statements:Statement[])=>{db.exec('BEGIN');try{const r=[];for(const s of statements)r.push(await s.run());db.exec('COMMIT');return r;}catch(e){db.exec('ROLLBACK');throw e;}}};
 db.prepare('INSERT INTO users VALUES(?,?,?,?,1,1)').run('tester','tester@example.test','Verified tester','administrator');
 let nonce='',sub='tester';
 const env={DB:binding,DRIVE_WEB_CLIENT_ID:'fake-google-client',DRIVE_CLIENT_SECRET:'local-test-only',DRIVE_TOKEN_KEY:btoa('x'.repeat(32)),GOOGLE_CLIENT_ID:'fake-client'} as unknown as Env;
 const upstream:typeof fetch=async()=>Response.json({id_token:'local-test-only'});
 env.MCP_GATEWAYS={getByName:()=>({fetch:(request:Request)=>mcp(request,env,upstream)})} as unknown as Env['MCP_GATEWAYS'];
 const api=createApi(async()=>({sub,email:sub+'@example.test',email_verified:true,nonce,name:'Verified tester'}),upstream);
 async function call(path:string,body?:any,token?:string){const headers:any={};if(body instanceof URLSearchParams)headers['Content-Type']='application/x-www-form-urlencoded';else if(body!==undefined)headers['Content-Type']='application/json';if(token)headers.Authorization='Bearer '+token;return api.fetch!(new Request(MCP_ORIGIN+path,{method:body===undefined?'GET':'POST',headers,body:body===undefined?undefined:body instanceof URLSearchParams?body:JSON.stringify(body)}) as Request<unknown,IncomingRequestCfProperties>,env,{} as ExecutionContext) as Promise<Response>;}
 async function authorize(scope='scripts:read scripts:write scripts:comment',resource=MCP_RESOURCE,redirect='https://chatgpt.com/connector_platform_oauth_redirect'){
  const registered=await call('/oauth/register',{redirect_uris:[redirect],token_endpoint_auth_method:'none',client_name:'Work <unsafe>'});assert.equal(registered.status,201);const client=await registered.json() as any;
  const verifier='v'.repeat(64),params={client_id:client.client_id,redirect_uri:client.redirect_uris[0],resource,response_type:'code',scope,state:'external-state',code_challenge:await pkce(verifier),code_challenge_method:'S256'};
  const consent=await call('/oauth/authorize?'+new URLSearchParams(params)),html=await consent.text();assert.match(html,/<strong>Work &lt;unsafe&gt;<\/strong>/);
  assert.match(html,/<h2>Con este permiso, Work &lt;unsafe&gt; podrá<\/h2>/);assert.doesNotMatch(html,/Work <unsafe>/);
  const id=/name="id" value="([^"]+)"/.exec(html)![1]!,secret=/name="consent" value="([^"]+)"/.exec(html)![1]!;
  const accepted=await call('/oauth/consent',new URLSearchParams({id,consent:secret}));
  assert.equal(accepted.status,200);
  assert.equal(accepted.headers.get('Location'),null);
  assert.equal(accepted.headers.get('Cache-Control'),'no-store');
  assert.equal(accepted.headers.get('Referrer-Policy'),'no-referrer');
  assert.match(accepted.headers.get('Content-Security-Policy')!,/form-action 'self';/);
  const handoff=await accepted.text();
  const target=/<a href="([^"]+)">continúa con Google/.exec(handoff)![1]!;
  assert.ok(handoff.includes(`<meta http-equiv="refresh" content="0;url=${target}">`));
  const google=new URL(target.replaceAll('&amp;','&'));
  assert.equal(google.origin,'https://accounts.google.com');
  assert.equal(google.searchParams.get('code_challenge_method'),'S256');
  nonce=google.searchParams.get('nonce')!;
  for(const retry of [await call('/oauth/consent'),await call('/oauth/consent',new URLSearchParams({id,consent:secret}))]){
   assert.equal(retry.status,400);
   const expired=await retry.text();
   assert.match(expired,/Inicia la conexión de nuevo/);
   assert.match(expired,/INFINITY BROTHERS STUDIOS[\s\S]*tone-wait[\s\S]*Enlace caducado/);
   assert.match(expired,/Regresa a tu cliente y selecciona Conectar/);
  }
  const callback=await call('/v1/drive/oauth/callback?'+new URLSearchParams({state:google.searchParams.get('state')!,code:'fake-google-code'}));assert.equal(callback.status,302);const url=new URL(callback.headers.get('Location')!);
  assert.equal(url.searchParams.get('iss'),MCP_ORIGIN);assert.equal(url.searchParams.get('state'),'external-state');
  return {client,verifier,url};
 }
 return {db,env,call,authorize,setSub:(s:string)=>sub=s};
}
test('OAuth accepts existing ChatGPT and local loopback redirects',()=>{
 for(const u of ['https://evil.test/callback','https://chatgpt.com.evil.test/connector_platform_oauth_redirect','https://chatgpt.com/connector_platform_oauth_redirect?next=evil','http://192.168.1.4/callback','http://localhost/other','https://user:pass@chatgpt.com/connector_platform_oauth_redirect'])assert.equal(allowedRedirect(u),false,u);
 assert.equal(allowedRedirect('https://chatgpt.com/connector_platform_oauth_redirect'),true);assert.equal(allowedRedirect('http://127.0.0.1:4123/callback'),true);
});
test('MCP exposes discovery but requires authentication for tools',async()=>{
 const f=fixture();const meta=await f.call('/.well-known/oauth-authorization-server');assert.equal((await meta.json() as any).authorization_response_iss_parameter_supported,true);
 const init=await f.call('/mcp',{jsonrpc:'2.0',id:1,method:'initialize',params:{protocolVersion:'2025-06-18'}});assert.equal(init.status,200);assert.equal((await init.json() as any).result.serverInfo.version,'1.20.0');
 const catalog=await f.call('/mcp',{jsonrpc:'2.0',id:2,method:'tools/list'});assert.equal(catalog.status,200);const list=(await catalog.json() as any).result.tools;assert.equal(list.length,59);
 assert.equal(new Set(list.map((t:any)=>t.name)).size,59);
 const markdown=list.find((t:any)=>t.name==='import_script_markdown');
 assert.deepEqual(markdown.inputSchema.required,['projectId','documentId','requestId']);
 assert.equal(markdown.inputSchema.properties.reusePreview.type,'boolean');
 assert.equal(markdown.inputSchema.properties.previewId.type,'string');
 assert.equal(markdown.inputSchema.additionalProperties,false);
 assert.equal(markdown.inputSchema.properties.markdown.maxLength,900000);
 assert.deepEqual(markdown.annotations,{readOnlyHint:false,destructiveHint:true,idempotentHint:true});
 assert.deepEqual(list.find((t:any)=>t.name==='preview_script_patch').inputSchema.properties.format.enum,['entries','summary']);
 for(const name of ['read_script_page','character_usage_report','production_change_report']){
  const tool=list.find((t:any)=>t.name===name);
  assert.equal(tool.annotations.readOnlyHint,true);
  assert.equal(tool.inputSchema.additionalProperties,false);
  assert.match(tool.description,/next/);
 }
 const impact=list.find((t:any)=>t.name==='production_change_report');
 assert.equal(impact.inputSchema.properties.summary.type,'boolean');
 assert.equal(impact.inputSchema.properties.characterId.type,'string');
 assert.ok(!impact.inputSchema.required.includes('characterId'));
 assert.match(list.find((t:any)=>t.name==='character_usage_report').description,/incluso si la página está vacía/);
 for(const tool of list){assert.equal(tool.securitySchemes[0].type,'oauth2');assert.deepEqual(tool._meta.securitySchemes,tool.securitySchemes);
  const denied=await f.call('/mcp',{jsonrpc:'2.0',id:3,method:'tools/call',params:{name:tool.name,arguments:{}}});assert.equal(denied.status,401,tool.name);assert.match(denied.headers.get('WWW-Authenticate')!,/oauth-protected-resource\/mcp/);
 }
 assert.equal(f.db.prepare('SELECT COUNT(*) n FROM mcp_grants').get()!.n,0);f.db.close();
});
test('OAuth verifies PKCE, resource, user allowlist, single-use codes, scopes, refresh and revocation',async()=>{
 const f=fixture();const {client,verifier,url}=await f.authorize('scripts:read');const code=url.searchParams.get('code')!;assert.ok(code);
 const base={grant_type:'authorization_code',client_id:client.client_id,redirect_uri:client.redirect_uris[0],resource:MCP_RESOURCE,code,code_verifier:verifier};
 assert.equal((await f.call('/oauth/token',new URLSearchParams({...base,code_verifier:'z'.repeat(64)}))).status,400);
 assert.equal((await f.call('/oauth/token',new URLSearchParams({...base,resource:'https://evil.test'}))).status,400);
 const issued=await f.call('/oauth/token',new URLSearchParams(base));assert.equal(issued.status,200);const token=await issued.json() as any;
 assert.equal((await f.call('/oauth/token',new URLSearchParams(base))).status,400);
 const stored=f.db.prepare('SELECT * FROM mcp_grants').get() as any;assert.notEqual(stored.access_hash,token.access_token);assert.notEqual(stored.refresh_hash,token.refresh_token);assert.equal(stored.access_hash,await hash(token.access_token));
 assert.equal((await f.call('/v1/me',undefined,token.access_token)).status,401,'connector token cannot access general API/admin');
 assert.equal((await f.call('/mcp/claude',{jsonrpc:'2.0',id:1,method:'initialize'},token.access_token)).status,401);
 const tools=await f.call('/mcp',{jsonrpc:'2.0',id:1,method:'tools/list'},token.access_token);assert.equal(tools.status,200);
 const exposed=(await tools.json() as any).result.tools;assert.equal(exposed.length,59);
 for(const name of ['import_script_markdown','restore_script_revision','name_script_revision','preview_project_storage','create_project','add_script_incidental','put_project_character','recover_project_characters','manage_project_characters']){
  assert.deepEqual(exposed.find((tool:any)=>tool.name===name)?.securitySchemes[0].scopes,['scripts:write']);
 }
 for(const name of ['read_script_page','character_usage_report','production_change_report','review_assignments','script_review_board','compare_script_revisions']){
  assert.deepEqual(exposed.find((tool:any)=>tool.name===name)?.securitySchemes[0].scopes,['scripts:read']);
 }
 for(const name of ['add_scene_note','update_scene_note']){
  assert.deepEqual(exposed.find((tool:any)=>tool.name===name)?.securitySchemes[0].scopes,['scripts:comment']);
  const denied=await f.call('/mcp',{jsonrpc:'2.0',id:3,method:'tools/call',params:{name,arguments:{}}},token.access_token);
  assert.match(JSON.stringify(await denied.json()),/insufficient_scope/);
 }
 const edit=await f.call('/mcp',{jsonrpc:'2.0',id:2,method:'tools/call',params:{name:'edit_script_blocks',arguments:{}}},token.access_token);assert.match(JSON.stringify(await edit.json()),/insufficient_scope/);
 const refresh=new URLSearchParams({grant_type:'refresh_token',client_id:client.client_id,resource:MCP_RESOURCE,refresh_token:token.refresh_token});
 const rotated=await f.call('/oauth/token',refresh);assert.equal(rotated.status,200);const next=await rotated.json() as any;
 assert.equal((await f.call('/mcp',{jsonrpc:'2.0',id:3,method:'ping'},token.access_token)).status,401);
 assert.equal((await f.call('/oauth/token',refresh)).status,400);
 await f.call('/oauth/revoke',new URLSearchParams({client_id:client.client_id,token:next.refresh_token}));
 assert.equal((await f.call('/mcp',{jsonrpc:'2.0',id:4,method:'ping'},next.access_token)).status,401);f.db.close();
});
test('Cancelar vuelve al redirect_uri validado con access_denied y el state original, sin código ni escritura',async()=>{
 const f=fixture();const snapshot=()=>JSON.stringify(['mcp_authorizations','mcp_grants','sessions','mcp_clients'].map(t=>f.db.prepare(`SELECT * FROM ${t} ORDER BY 1`).all()));
 for(const redirect of ['https://chatgpt.com/connector_platform_oauth_redirect','http://127.0.0.1:4123/callback']){
  const registered=await (await f.call('/oauth/register',{redirect_uris:[redirect],token_endpoint_auth_method:'none',client_name:'Work'})).json() as any;
  const state='estado original/ñ&=x';
  const params={client_id:registered.client_id,redirect_uri:redirect,resource:MCP_RESOURCE,response_type:'code',scope:'scripts:read',state,code_challenge:await pkce('v'.repeat(64)),code_challenge_method:'S256'};
  const consent=await f.call('/oauth/authorize?'+new URLSearchParams(params));assert.equal(consent.status,200);const html=await consent.text();
  assert.match(html,/Autorizar e identificarme con Google/);
  const href=/<a class="btn ghost" href="([^"]+)">[\s\S]*?Cancelar<\/a>/.exec(html)![1]!.replaceAll('&amp;','&');
  const expected=new URL(redirect);expected.searchParams.set('error','access_denied');expected.searchParams.set('state',state);expected.searchParams.set('iss',MCP_ORIGIN);
  assert.equal(href,expected.toString());
  const dest=new URL(href);assert.equal(dest.origin+dest.pathname,redirect);assert.equal(dest.searchParams.get('state'),state);assert.equal(dest.searchParams.get('error'),'access_denied');assert.equal(dest.searchParams.has('code'),false);
  const id=/name="id" value="([^"]+)"/.exec(html)![1]!,secret=/name="consent" value="([^"]+)"/.exec(html)![1]!;
  const before=snapshot();
  // Seguir Cancelar es navegar al cliente: el servidor no recibe nada. Se comprueba el estado tras esa navegación.
  assert.equal(new URL(href).host,new URL(redirect).host);
  assert.equal(snapshot(),before);
  assert.equal(f.db.prepare('SELECT COUNT(*) n FROM mcp_authorizations WHERE code_hash IS NOT NULL OR user_sub IS NOT NULL').get()!.n,0);
  assert.equal(f.db.prepare('SELECT COUNT(*) n FROM mcp_grants').get()!.n,0);
  const pending=f.db.prepare('SELECT consent_hash,google_state_hash FROM mcp_authorizations WHERE id=?').get(id) as any;
  assert.equal(pending.consent_hash,await hash(secret));assert.equal(pending.google_state_hash,null);
  // Igual que antes del cambio: la solicitud sigue pendiente y el POST de consentimiento aún funciona (Cancelar no la revoca).
  const resumed=await f.call('/oauth/consent',new URLSearchParams({id,consent:secret}));assert.equal(resumed.status,200);assert.match(await resumed.text(),/continúa con Google/);
 }
});
test('state y client_name con < " \' & salen escapados en el consentimiento y codificados en Cancelar',async()=>{
 const f=fixture();const redirect='https://chatgpt.com/connector_platform_oauth_redirect',name='<b>"x"\'&</b>',state='<s>"a\'&b=c';
 const registered=await (await f.call('/oauth/register',{redirect_uris:[redirect],token_endpoint_auth_method:'none',client_name:name})).json() as any;
 const params={client_id:registered.client_id,redirect_uri:redirect,resource:MCP_RESOURCE,response_type:'code',scope:'scripts:read',state,code_challenge:await pkce('v'.repeat(64)),code_challenge_method:'S256'};
 const html=await (await f.call('/oauth/authorize?'+new URLSearchParams(params))).text();
 assert.doesNotMatch(html,/<b>|<s>|<\/b>/);assert.match(html,/&lt;b&gt;&quot;x&quot;&#39;&amp;&lt;\/b&gt;/);
 const raw=/<a class="btn ghost" href="([^"]+)">/.exec(html)![1]!;assert.doesNotMatch(raw,/[<>"']/);
 const dest=new URL(raw.replaceAll('&amp;','&'));assert.equal(dest.searchParams.get('state'),state);assert.doesNotMatch(dest.search,/[<>"']/);
});
test('un redirect_uri no registrado no redirige y muestra el aviso',async()=>{
 const f=fixture();const registered=await (await f.call('/oauth/register',{redirect_uris:['https://chatgpt.com/connector_platform_oauth_redirect'],token_endpoint_auth_method:'none',client_name:'Work'})).json() as any;
 for(const redirect of ['https://evil.test/callback','http://127.0.0.1:4123/callback']){
  const params={client_id:registered.client_id,redirect_uri:redirect,resource:MCP_RESOURCE,response_type:'code',scope:'scripts:read',state:'s',code_challenge:await pkce('v'.repeat(64)),code_challenge_method:'S256'};
  const r=await f.call('/oauth/authorize?'+new URLSearchParams(params));const html=await r.text();
  assert.equal(r.status,400);assert.equal(r.headers.get('Location'),null);assert.match(html,/Enlace no válido/);assert.doesNotMatch(html,/Cancelar|evil\.test|access_denied/);
 }
 assert.equal(f.db.prepare('SELECT COUNT(*) n FROM mcp_authorizations').get()!.n,0);
});
test('whole revision import rejects identity changes and duplicate IDs before recording',()=>{
 const baseline=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
 const candidate={...structuredClone(baseline),SourceFileName:'approved.docx',SourceSha256:'a'.repeat(64),SourceParagraphs:20,ImportWarnings:[]};
 const validated=validateImportedRevision(JSON.stringify(candidate),baseline,baseline.Identity.ProjectId,baseline.Id);
 assert.equal(validated.document.Id,baseline.Id);
 const changed=structuredClone(candidate);changed.Id=crypto.randomUUID();assert.throws(()=>validateImportedRevision(JSON.stringify(changed),baseline,baseline.Identity.ProjectId,baseline.Id));
 const duplicated=structuredClone(candidate);duplicated.Scenes[0].Blocks.push(duplicated.Scenes[0].Blocks[0]);assert.throws(()=>validateImportedRevision(JSON.stringify(duplicated),baseline,baseline.Identity.ProjectId,baseline.Id));
 const foreign=structuredClone(candidate);foreign.Scenes[0].Blocks[0].CharacterId='unknown-character';assert.throws(()=>validateImportedRevision(JSON.stringify(foreign),baseline,baseline.Identity.ProjectId,baseline.Id));
});
test('Google identity outside studio allowlist never receives a connector code',async()=>{
 const f=fixture();f.setSub('unknown');const a=await f.authorize();assert.equal(a.url.searchParams.get('error'),'access_denied');assert.equal(a.url.searchParams.has('code'),false);assert.equal(f.db.prepare('SELECT COUNT(*) n FROM mcp_grants').get()!.n,0);f.db.close();
});
test('expired or disabled account cannot refresh',async()=>{
 const f=fixture(),a=await f.authorize();const r=await f.call('/oauth/token',new URLSearchParams({grant_type:'authorization_code',client_id:a.client.client_id,redirect_uri:a.client.redirect_uris[0],resource:MCP_RESOURCE,code:a.url.searchParams.get('code')!,code_verifier:a.verifier}));const token=await r.json() as any;
 // Downgrade first: the database deliberately protects the last administrator.
 f.db.prepare("INSERT INTO users VALUES('other','other@example.test','Other','administrator',1,1)").run();f.db.prepare("UPDATE users SET active=0 WHERE sub='tester'").run();
 const refresh=await f.call('/oauth/token',new URLSearchParams({grant_type:'refresh_token',client_id:a.client.client_id,resource:MCP_RESOURCE,refresh_token:token.refresh_token}));assert.equal(refresh.status,400);f.db.close();
});
test('block patches preserve identities and forbid arbitrary metadata or paths',()=>{
 const fixtureDoc=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
 const values=Object.fromEntries(Object.entries(scriptElements(fixtureDoc)).map(([key,value])=>[key,{value,revision:4}]));
 const key=Object.keys(values).find(k=>k.startsWith('block:'))!,old=JSON.parse(values[key]!.value);
 const change=blockChanges(values,[{key,base:4,fields:{Text:'Cambio & <seguro> 日本語'}}])[0]!;
 const modified=JSON.parse(change.value);assert.equal(modified.Id,old.Id);assert.equal(modified.Kind,old.Kind);assert.equal(modified.SourceLines,null);
 assert.throws(()=>blockChanges(values,[{key,base:4,fields:{Id:crypto.randomUUID()}}]));assert.throws(()=>blockChanges(values,[{key:'metadata',base:4,fields:{Text:'x'}}]));
 const applied=applyScript(fixtureDoc,{...values,[key]:{value:change.value,revision:5}});assert.equal(applied.Id,fixtureDoc.Id);assert.equal(applied.Identity.ProjectId,fixtureDoc.Identity.ProjectId);
 const zipped=unzipSync(wordSnapshot(applied)),xml=strFromU8(zipped['word/document.xml']!);assert.match(xml,/Cambio &amp; &lt;seguro&gt; 日本語/);assert.match(xml,/w:w="12240"/);assert.match(strFromU8(zipped['word/styles.xml']!),/Courier New/);
 assert.deepEqual(wordSnapshot(applied),wordSnapshot(applied),'Word bytes remain stable for an unchanged revision');
 assert.equal(scriptLines(applied).some(l=>l.Text==='Cambio & <seguro> 日本語'),true);
});

test('typed subjective export generates readable boundaries without authored labels',()=>{
 const doc={Season:2,Episode:'12',Characters:[{Id:'momo',Name:'MOMO'}],Scenes:[{Heading:'INT. SALA — DÍA',Blocks:[{Id:'fixture',Kind:'Subjective',CharacterId:'momo',Mode:'Spoken',Text:'Imagen de prueba.',Cue:'',Parenthetical:'',SourceLines:null}]}]};
 const lines=scriptLines(doc);assert.ok(lines.some(l=>l.Text==='SUBJETIVA DE MOMO'));assert.ok(lines.some(l=>l.Text==='REGRESO A LA ESCENA'));assert.ok(lines.some(l=>l.Text==='Imagen de prueba.'));assert.equal(doc.Scenes[0].Blocks[0].Text,'Imagen de prueba.');
});

test('Work import metadata preserves characters subsequently created in native editor',()=>{
 const source={SourceSha256:'same',Status:'Actual',Characters:[{Id:'momo',Name:'MOMO',Notes:'Perfil actualizado'},{Id:'new',Name:'NUEVO'}]};
 mergeImportMetadata(source,{SourceSha256:'same',Status:'Antiguo',Characters:[{Id:'momo',Name:'MOMO',Notes:'Anterior'},{Id:'import',Name:'IMPORTADO'}]});
 assert.deepEqual(source.Characters.map(c=>c.Id),['momo','new','import']);assert.equal(source.Characters[0].Notes,'Perfil actualizado');assert.equal(source.Status,'Actual');
});

test('invalid OAuth grants remain limited while authenticated reads have a separate path',async()=>{
 const f=fixture();
 try{
  const failed=()=>f.call('/oauth/token',new URLSearchParams({grant_type:'authorization_code',client_id:'fixture',
   resource:MCP_RESOURCE,code:'0'.repeat(64),code_verifier:'v'.repeat(64)}));
  for(let i=0;i<30;i++)assert.equal((await failed()).status,400);
  const rejected=await failed();assert.equal(rejected.status,429);assert.equal(rejected.headers.get('Retry-After'),'60');
 }finally{f.db.close();}
});

test('incidental speakers survive CGS import and replace the source cue in Word',()=>{
 const doc=JSON.parse(readFileSync(new NodeURL('./fixtures/drive-checkpoint.json',import.meta.url),'utf8')).document;
 doc.SourceFileName='incidental.docx';doc.SourceSha256='f'.repeat(64);
 const block=doc.Scenes[0].Blocks[0];
 Object.assign(block,{Kind:'Dialogue',CharacterId:'incidental:guardia-1',SpeakerCue:'GUARDIA 1 (O.S.)',Mode:'OffScreen',Text:'Adelante.',
  SourceLines:[{Style:'Character',Text:'INDICACIÓN ANTERIOR'},{Style:'Dialogue',Text:'Adelante.'}]});
 const revision=validateImportedRevision(JSON.stringify(doc),doc,doc.Identity.ProjectId,doc.Id).document;
 assert.deepEqual(revision.Characters,doc.Characters);
 const lines=scriptLines({...revision,Scenes:[{...revision.Scenes[0],Blocks:[revision.Scenes[0].Blocks[0]]}]});
 assert.deepEqual(lines.filter(l=>l.Style==='Character'),[{Style:'Character',Text:'GUARDIA 1 (O.S.)'}]);
 assert.ok(lines.some(l=>l.Style==='Dialogue'&&l.Text==='Adelante.'));
 block.SpeakerCue='';
 assert.throws(()=>validateImportedRevision(JSON.stringify(doc),doc,doc.Identity.ProjectId,doc.Id),/invalid_blocks/);
});

test('Claude discovery, DCR, consent, PKCE, refresh and audience isolation',async()=>{
 const f=fixture(),path='/mcp/claude',resource=MCP_ORIGIN+path;
 const redirect='https://claude.ai/api/mcp/auth_callback';
 try{
  assert.ok(allowedRedirect(redirect));
  for(const invalid of [redirect+'/',redirect+'?next=x',redirect+'#x',redirect.replace('.ai/','.ai.example/'),redirect.replace('https:','http:')])
   assert.equal(allowedRedirect(invalid),false);
  const init={jsonrpc:'2.0',method:'initialize',id:1,params:{protocolVersion:'2025-11-25'}};
  const metadata='/.well-known/oauth-protected-resource'+path;
  const challenge=await f.call(path,init);
  assert.equal(challenge.status,401);
  assert.ok(challenge.headers.get('WWW-Authenticate')?.includes(MCP_ORIGIN+metadata));
  assert.equal((await (await f.call(metadata)).json() as any).resource,resource);
  const {client,verifier,url}=await f.authorize('scripts:read',resource,redirect);
  assert.equal(url.origin+url.pathname,redirect);
  const args={grant_type:'authorization_code',client_id:client.client_id,redirect_uri:redirect,
   resource,code:url.searchParams.get('code')!,code_verifier:verifier};
  const exchange=(data:Record<string,string>)=>f.call('/oauth/token',new URLSearchParams(data));
  assert.equal((await exchange({...args,resource:MCP_RESOURCE})).status,400);
  const issued=await exchange(args);
  assert.equal(issued.status,200);
  const token=await issued.json() as any;
  assert.equal(token.resource,resource);
  assert.equal(token.scope,'scripts:read');
  assert.equal((await f.call(path,init,token.access_token)).status,200);
  const list={jsonrpc:'2.0',method:'tools/list',id:2};
  assert.equal((await f.call(path,list)).status,401);
  const catalog=await (await f.call(path,list,token.access_token)).json() as any;
  assert.ok(catalog.result.tools.some((t:any)=>t.name==='studio_projects'));
  const projects=await f.call(path,{jsonrpc:'2.0',method:'tools/call',id:4,params:{name:'studio_projects',arguments:{}}},token.access_token);
  const result=(await projects.json() as any).result;
  assert.ok(!result.isError);
  assert.deepEqual(JSON.parse(result.content[0].text),[]);
  const ping={jsonrpc:'2.0',method:'ping',id:3};
  assert.equal((await f.call('/mcp',ping,token.access_token)).status,401);
  const refresh={grant_type:'refresh_token',client_id:args.client_id,resource,refresh_token:token.refresh_token};
  assert.equal((await exchange({...refresh,resource:MCP_RESOURCE})).status,400);
  const renewed=await exchange(refresh);
  assert.equal(renewed.status,200);
  assert.equal((await f.call(path,ping,token.access_token)).status,401);
  assert.equal((await f.call(path,ping,(await renewed.json() as any).access_token)).status,200);
 }finally{f.db.close();}
});

test('read_script_page por tools/call conserva contenido, rango, revisión y permiso',async()=>{
 const f=fixture(),{client,verifier,url}=await f.authorize('scripts:read');
 const issued=await f.call('/oauth/token',new URLSearchParams({grant_type:'authorization_code',client_id:client.client_id,
  redirect_uri:client.redirect_uris[0],resource:MCP_RESOURCE,code:url.searchParams.get('code')!,code_verifier:verifier}));
 const token=(await issued.json() as any).access_token;
 const projectId=crypto.randomUUID(),documentId=crypto.randomUUID();
 const Heading='Cabina "😀"\n'.repeat(950),block={Id:'a',Kind:'Action',Text:'"😀\n'.repeat(900)};
 const doc={SchemaVersion:5,Id:documentId,Identity:{ProjectId:projectId},Title:'Prueba',Season:1,Episode:'1',Characters:[],
  Scenes:[{Id:'one',Heading,Blocks:[block]},{Id:'two',Heading:'Vacía',Blocks:[]}]};
 const raw=JSON.stringify(doc);
 f.db.prepare("INSERT INTO projects(id,name,provider,drive_folder_id) VALUES(?,'Ensayo','GoogleDrive','root')").run(projectId);
 f.db.prepare('INSERT INTO mcp_script_creations(project_id,request_id,document_id,actor_sub,actor_name,request_hash,draft,draft_hash,season,category,episode_key,created_at) VALUES(?,?,?,?,?,?,?,?,?,?,?,?)')
  .run(projectId,crypto.randomUUID(),documentId,'tester','Ana','digest',raw,await hash(raw),1,'Episode','1',123);
 const values=Object.fromEntries(Object.entries(scriptElements(doc)).map(([k,value])=>[k,{value,revision:7}]));
 f.env.SCRIPT_ROOMS={getByName:()=>({connectorSnapshot:()=>({values})})} as unknown as Env['SCRIPT_ROOMS'];
 async function read(extra:object){
  const response=await f.call('/mcp',{jsonrpc:'2.0',id:1,method:'tools/call',params:{name:'read_script_page',arguments:{projectId,documentId,...extra}}},token);
  const text=(await response.json() as any).result.content[0].text;
  assert.ok(Buffer.byteLength(JSON.stringify(text))<=10000);
  return JSON.parse(text);
 }
 async function report(name:string,args:object){
  const response=await f.call('/mcp',{jsonrpc:'2.0',id:1,method:'tools/call',params:{name,arguments:{projectId,...args}}},token);
  return JSON.parse((await response.json() as any).result.content[0].text);
 }
 const pair={documentId,from:crypto.randomUUID(),to:crypto.randomUUID()};
 for(const args of [{season:1,documentId},{season:1,cursor:null},{season:1,cursor:{documentOffset:1,matchOffset:1}},{season:0}])
  assert.equal((await report('character_usage_report',args)).status,400);
 for(const args of [{...pair,characterId:42},{...pair,characterId:' '},{...pair,budget:500000},{...pair,requestId:crypto.randomUUID()},{...pair,cursor:1},{...pair,from:'bad'}])
  assert.equal((await report('production_change_report',args)).status,400);
 const rooms=f.env.SCRIPT_ROOMS;
 f.env.SCRIPT_ROOMS={getByName:()=>({sceneReviews:(_:unknown,args:unknown,budget:number)=>({args,budget})})} as unknown as Env['SCRIPT_ROOMS'];
 for(const extra of [{summary:true,cursor:'x'},{summary:1}])
  assert.equal((await report('production_change_report',{...pair,...extra})).status,400);
 const actorReport=await report('production_change_report',{...pair,characterId:'Ana'});
 assert.equal(actorReport.budget,9900);
 assert.equal(actorReport.args.characterId,'Ana');
 assert.equal(actorReport.args.action,'impact');
 f.env.SCRIPT_ROOMS=rooms;
 const records=[];let cursor,first,fragment='';
 do{
  const page=await read({cursor});
  assert.equal(page.error,undefined);assert.ok(page.records.length);
  for(const row of page.records){
   assert.equal(row.offset,fragment.length);
   assert.doesNotMatch(row.fragment,/[\uD800-\uDBFF]$/u);
   fragment+=row.fragment;
   if(row.last){records.push(JSON.parse(fragment));fragment='';}
  }
  assert.notEqual(page.nextCursor,cursor);
  cursor=page.nextCursor;first??=cursor;
 }while(cursor);
 assert.equal(cursor,null);
 assert.deepEqual(records,[{Heading,SourceHeading:null,key:'scene:one',base:7},{...block,key:'block:a',base:7},
  {Heading:'Vacía',SourceHeading:null,key:'scene:two',base:7}]);
 for(const extra of [{cursor:first,sceneCount:1},{cursor:'bad'},{requestId:crypto.randomUUID()},{expectedWorkflowVersion:1},{sceneCount:6}])
  assert.equal((await read(extra)).status,400);
 values['block:a'].value=JSON.stringify({...block,Text:'Nuevo'});
 const stale=await read({cursor:first});
 assert.equal(stale.status,409);assert.equal(stale.error,'document_changed_read_again');
 f.db.exec("INSERT INTO users VALUES('other','other@example.test','Admin','administrator',1,1); UPDATE users SET role='reader' WHERE sub='tester'");
 assert.equal((await read({cursor:first})).status,403);
});
