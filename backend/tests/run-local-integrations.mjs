// Real workerd/Durable Object runtime; entirely local D1 and mocked Google/Drive.
import {Miniflare,convertV4MiniflareOptions} from 'miniflare';
import {build} from 'esbuild';
import {spawn} from 'node:child_process';
import {mkdirSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';

const here=dirname(fileURLToPath(import.meta.url)),output=resolve(process.argv[2]??resolve(here,'../../artifacts/local-integrations'));
mkdirSync(output,{recursive:true});
const bundled=await build({entryPoints:[resolve(here,'workerd-drive-fixture.ts')],bundle:true,write:false,loader:{'.ttf':'binary'},format:'esm',platform:'neutral',target:'es2022',conditions:['workerd','worker','browser'],mainFields:['browser','module','main'],external:['cloudflare:workers','node:*'],define:{'navigator.userAgent':'"Cloudflare-Workers"'}});
const suites=['drive','mcp','preview','numbering','editorial','catalog','workflow','delivery'];
const requested=process.argv.slice(3);
for(const name of requested.length?suites.filter(suite=>requested.includes(suite)):suites){
 const mf=new Miniflare(convertV4MiniflareOptions({host:'127.0.0.1',port:0,workers:[{name:'local-integration',script:bundled.outputFiles[0].text,modules:true,compatibilityDate:'2026-11-03',compatibilityFlags:['nodejs_compat'],durableObjects:{SCRIPT_ROOMS:{className:'ScriptRoom',useSQLite:true},MCP_GATEWAYS:{className:'McpGateway',useSQLite:true},FIXTURE_DRIVE:{className:'MockDrive',useSQLite:true}},d1Databases:['DB'],bindings:{LOCAL_FIXTURE:'only-localhost',GOOGLE_CLIENT_ID:'fixture',DRIVE_WEB_CLIENT_ID:'fixture',DRIVE_CLIENT_SECRET:'fixture',DRIVE_TOKEN_KEY:btoa('x'.repeat(32)),DRIVE_ACCOUNT_EMAIL:'fixture@example.test'}}]}));
 try{
  const origin=(await mf.ready).origin;
  if(!new URL(origin).hostname.match(/^(127\.0\.0\.1|localhost)$/))throw Error('Integration must remain loopback');
  await new Promise((done,fail)=>{
   const runner=spawn(process.execPath,[resolve(here,`run-workerd-${name}.mjs`),resolve(output,`${name}.txt`)],{cwd:resolve(here,'..'),env:{...process.env,INFINITY_TEST_ORIGIN:origin},stdio:'inherit'});
   const timeout=setTimeout(()=>{runner.kill();fail(Error(`${name}: integration timed out`));},name==='numbering'?240000:120000);
   runner.once('error',e=>{clearTimeout(timeout);fail(e);});
   runner.once('exit',code=>{clearTimeout(timeout);if(code===0)done();else fail(Error(`${name}: runner exited ${code}`));});
  });
 }finally{await mf.dispose();}
}
