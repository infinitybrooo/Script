import {createHash} from 'node:crypto';import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';import {DatabaseSync,type SQLInputValue} from 'node:sqlite';import {URL as NodeURL} from 'node:url';
import {createApi} from '../src/index';import {hash} from '../src/security';import {seal} from '../src/drive';import {storageSpec} from '../src/project-storage';
class Statement {
  args:SQLInputValue[]=[];constructor(readonly db:DatabaseSync,readonly sql:string){}bind(...args:SQLInputValue[]){this.args=args;return this;}
  async first(){return this.db.prepare(this.sql).get(...this.args)??null;}async all(){return {results:this.db.prepare(this.sql).all(...this.args)};}async run(){return {meta:{changes:Number(this.db.prepare(this.sql).run(...this.args).changes)}};}
}
export async function fixture(){
  const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');for(const m of ['0001_studio.sql','0002_invitations.sql','0003_drive_connection.sql','0004_project_storage.sql','0005_api_documents.sql','0006_profiles.sql','0008_document_details.sql','0009_auth_throttle.sql','0010_android_releases.sql','0011_project_covers.sql','0013_script_creations.sql','0014_windows_releases.sql'])db.exec(readFileSync(new NodeURL('../migrations/'+m,import.meta.url),'utf8'));
  const binding={prepare:(sql:string)=>new Statement(db,sql),batch:async(statements:Statement[])=>{db.exec('BEGIN');try{const results=[];for(const s of statements)results.push(await s.run());db.exec('COMMIT');return results;}catch(e){db.exec('ROLLBACK');throw e;}}};
  const token='a'.repeat(64),key=btoa('k'.repeat(32));db.exec("INSERT INTO users VALUES('admin','admin@example.test','Admin','administrator',1,1)");db.prepare('INSERT INTO sessions VALUES(?,?,?)').run(await hash(token),'admin',Math.floor(Date.now()/1000)+3600);db.prepare('INSERT INTO drive_connection VALUES(?,?,?,?,?,?)').run('studio','official','studio@example.test',await seal('fake-refresh',key,'drive-refresh'),'scope',1);
  const folders=new Map<string,{id:string;name:string;mimeType:string;parents:string[]}>();const add=(id:string,name:string,parent='root')=>folders.set(id,{id,name,mimeType:'application/vnd.google-apps.folder',parents:[parent]});add('root','Mi unidad','');add('cheatguys','CHEATGUYS!');add('old-scripts','05 Guiones cinematográficos','cheatguys');
  const contents=new Map<string,Uint8Array>();let failUpload=0;
  let created=0,sequence=0,loseResponse=false,deny=false,oauthFailure=0;
  const http:typeof fetch=async function(this:unknown,input,init){
    assert.ok(this===undefined||this===globalThis,'fetch must not receive a client instance as this (workerd)');
    const url=new URL(String(input));if(url.hostname==='oauth2.googleapis.com')return oauthFailure?Response.json({error:oauthFailure===400?'invalid_grant':'temporarily_unavailable'},{status:oauthFailure}):Response.json({access_token:'fake-access'});
    if(url.pathname==='/upload/drive/v3/files'){if(failUpload>0&&--failUpload===0)return Response.json({}, {status:502});const raw=Buffer.from(await (init!.body as Blob).arrayBuffer());const separator=raw.subarray(0,raw.indexOf('\r\n'));const begin=raw.indexOf('\r\n\r\n')+4;const jsonEnd=raw.indexOf('\r\n'+separator.toString(),begin);const v=JSON.parse(raw.subarray(begin,jsonEnd).toString());const bodyBegin=raw.indexOf('\r\n\r\n',jsonEnd)+4;const end=raw.indexOf('\r\n'+separator.toString(),bodyBegin);contents.set(v.id,raw.subarray(bodyBegin,end));folders.set(v.id,{id:v.id,name:v.name,mimeType:v.mimeType,parents:v.parents});return Response.json({id:v.id});}
    if(url.pathname.endsWith('/generateIds'))return Response.json({ids:['generated-'+(++sequence)]});
    if(url.pathname==='/drive/v3/files'&&init?.method==='POST'){
      if(deny)return Response.json({error:'permission'}, {status:403});const value=JSON.parse(String(init.body));if(folders.has(value.id))return Response.json({}, {status:409});add(value.id,value.name,value.parents[0]);created++;if(loseResponse){loseResponse=false;throw new Error('simulated lost response');}return Response.json(folders.get(value.id));
    }
    if(url.pathname==='/drive/v3/files'){const parent=/'([^']+)' in parents/.exec(url.searchParams.get('q')??'')?.[1];return Response.json({files:[...folders.values()].filter(f=>f.parents.includes(parent??''))});}
    const id=decodeURIComponent(url.pathname.split('/').at(-1)!);const bytes=contents.get(id);if(bytes&&url.searchParams.get('alt')==='media')return new Response(bytes as BodyInit);return folders.has(id)?Response.json({...folders.get(id),...(bytes?{version:'1',sha256Checksum:createHash('sha256').update(bytes).digest('hex'),md5Checksum:createHash('md5').update(bytes).digest('hex'),size:String(bytes.length)}:{})}):Response.json({}, {status:404});
  };
  const env={DB:binding,GOOGLE_CLIENT_ID:'fixture',DRIVE_WEB_CLIENT_ID:'fixture',DRIVE_CLIENT_SECRET:'fixture',DRIVE_TOKEN_KEY:key,DRIVE_ACCOUNT_EMAIL:'studio@example.test'} as unknown as Env;const api=createApi(undefined,http);
  async function call(path:string,body?:unknown,authorized=true,method='POST'){return await api.fetch!(new Request('https://test'+path,{method,headers:authorized?{Authorization:'Bearer '+token}:{},...(body===undefined?{}:{body:body instanceof FormData?body:JSON.stringify(body)})}) as Request<unknown,IncomingRequestCfProperties>,env,{} as ExecutionContext) as Response;}
  async function finish(planId:string){for(let i=0;i<20;i++){const result=await call('/v1/admin/project-storage/commit',{planId});if(result.status!==202)return result;}throw new Error('commit did not complete');}
  return {db,env,call,finish,oauthFailure:(status:number)=>{oauthFailure=status;},setRoom:(value:unknown)=>{env.SCRIPT_ROOMS={getByName:()=>value} as unknown as Env["SCRIPT_ROOMS"];},folders,add,contents,failUpload:(nth:number)=>{failUpload=nth;},created:()=>created,loseNext:()=>{loseResponse=true;},deny:(value:boolean)=>{deny=value;}};
}
