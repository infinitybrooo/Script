// Real workerd/Durable Object runtime; entirely local D1 and mocked Google/Drive.
import {Miniflare,convertV4MiniflareOptions} from 'miniflare';
import {build} from 'esbuild';
import {spawn,execFileSync} from 'node:child_process';
import {tmpdir} from 'node:os';
import {existsSync,mkdirSync,mkdtempSync,rmSync,readFileSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';

const here=dirname(fileURLToPath(import.meta.url));
const rollback=process.argv[2]==='--rollback';
const output=rollback?mkdtempSync(resolve(tmpdir(),'infinity-rollback-')):resolve(process.argv[2]??resolve(here,'../../artifacts/local-integrations'));
mkdirSync(output,{recursive:true});
// Drive normally lives only in memory. Persist only the mock service across restarts.
const persistDrive={name:'rollback-drive',setup(builder){
 // Resolve archived modules without enumerating protected parent directories.
 builder.onResolve({filter:/workerd-drive-fixture\.ts$/},args=>args.path.startsWith(output)?{path:args.path,namespace:'archive'}:undefined);
 builder.onResolve({filter:/^\./},args=>{
  if(!args.importer.startsWith(output))return;
  const base=resolve(args.resolveDir,args.path);
  const path=[base+'.ts',base+'.js',base].find(existsSync);
  if(path)return {path,namespace:'archive'};
 });
 builder.onResolve({filter:/^[a-z@]/},args=>{
  if(!args.importer.startsWith(output)||args.path.includes(':'))return;
  return builder.resolve(args.path,{kind:args.kind,resolveDir:here});
 });
 builder.onLoad({filter:/mock-drive\.ts$/},({path})=>{
  const source=readFileSync(path,'utf8');
  const signature='async fetch(request:Request):Promise<Response>{';
  if(!source.includes(signature))throw Error('Unexpected MockDrive fixture');
  return {loader:'ts',resolveDir:dirname(path),contents:source.replace(signature,`async fetch(request:Request):Promise<Response>{
   const saved=await this.ctx.storage.get('rollback-drive');
   if(saved)Object.assign(this,saved);
   const result=await this.handleFixture(request);
   await this.ctx.storage.put('rollback-drive',{folders:this.folders,contents:this.contents,sequence:this.sequence});
   return result;
  }
  async handleFixture(request:Request):Promise<Response>{`)};
 });
 builder.onLoad({filter:/.*/,namespace:'archive'},({path})=>({
  contents:readFileSync(path),resolveDir:dirname(path),loader:path.endsWith('.json')?'json':path.endsWith('.ttf')?'binary':'ts'
 }));
}};
const bundle=folder=>build({nodePaths:[resolve(here,'../node_modules')],plugins:rollback?[persistDrive]:[],entryPoints:[resolve(folder,'workerd-drive-fixture.ts')],bundle:true,write:false,loader:{'.ttf':'binary'},format:'esm',platform:'neutral',target:'es2022',conditions:['workerd','worker','browser'],mainFields:['browser','module','main'],external:['cloudflare:workers','node:*'],define:{'navigator.userAgent':'"Cloudflare-Workers"'}});
const suites=['drive','mcp','preview','numbering','editorial','catalog','workflow','delivery'];
const requested=process.argv.slice(3);
async function run(name,bundled,phase){
 const storage=phase?resolve(output,'storage'):undefined;
 const mf=new Miniflare(convertV4MiniflareOptions({resourcePersistencePath:storage,host:'127.0.0.1',port:0,workers:[{name:'local-integration',script:bundled.outputFiles[0].text,modules:true,compatibilityDate:'2026-11-03',compatibilityFlags:['nodejs_compat'],durableObjects:{SCRIPT_ROOMS:{className:'ScriptRoom',useSQLite:true},MCP_GATEWAYS:{className:'McpGateway',useSQLite:true},FIXTURE_DRIVE:{className:'MockDrive',useSQLite:true}},d1Databases:['DB'],bindings:{LOCAL_FIXTURE:'only-localhost',GOOGLE_CLIENT_ID:'fixture',DRIVE_WEB_CLIENT_ID:'fixture',DRIVE_CLIENT_SECRET:'fixture',DRIVE_TOKEN_KEY:btoa('x'.repeat(32)),DRIVE_ACCOUNT_EMAIL:'fixture@example.test'}}]}));
 try{
  const origin=(await mf.ready).origin;
  if(!new URL(origin).hostname.match(/^(127\.0\.0\.1|localhost)$/))throw Error('Integration must remain loopback');
  await new Promise((done,fail)=>{
   const runner=spawn(process.execPath,[resolve(here,`run-workerd-${name}.mjs`),resolve(output,`${name}.txt`)],{cwd:resolve(here,'..'),env:{...process.env,INFINITY_TEST_ORIGIN:origin,ROLLBACK_PHASE:phase??'',ROLLBACK_STORAGE:storage??''},stdio:'inherit'});
   const timeout=setTimeout(()=>{runner.kill();fail(Error(`${name}: integration timed out`));},name==='numbering'?240000:120000);
   runner.once('error',e=>{clearTimeout(timeout);fail(e);});
   runner.once('exit',code=>{clearTimeout(timeout);if(code===0)done();else fail(Error(`${name}: runner exited ${code}`));});
  });
 }finally{await mf.dispose();}
}
async function runRollbackScenario(before,legacy,after){
 for(const [phase,worker] of [['C-before',before],['B',legacy],['C-after',after]])
  await run('mcp',worker,phase);
}
if(rollback){
 try{
  const archive=resolve(output,'legacy.tar');
  execFileSync('git',['archive','--format=tar','-o',archive,'2775661','backend/src','backend/tests','backend/assets','app/Characters.json'],{cwd:resolve(here,'../..')});
  execFileSync('tar',['-xf','legacy.tar'],{cwd:output});
  const current=await bundle(here),legacy=await bundle(resolve(output,'backend/tests'));
  if(process.argv.includes('--bundle-only'))console.log('PASS bundled C and 2775661');
  else await runRollbackScenario(current,legacy,current);
 }finally{rmSync(output,{recursive:true,force:true});}
}else{
 const bundled=await bundle(here);
 for(const name of requested.length?suites.filter(suite=>requested.includes(suite)):suites)await run(name,bundled);
}
