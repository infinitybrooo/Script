import {wordSnapshot} from '../src/mcp-documents';
// Shared local-only network fixture: main Worker and MCP processor have separate
// isolates, so fake Drive bytes/controls must live in one explicit test service.
import {DurableObject} from 'cloudflare:workers';
import {Buffer} from 'node:buffer';
import {createHash} from 'node:crypto';

export class MockDrive extends DurableObject<Env>{
 private folders=new Map<string,any>([['fixture-root',{id:'fixture-root',name:'Technical fixture',parents:[]}]]);
 private contents=new Map<string,Uint8Array>();
 private sequence=0;
 private failUpload=0;
 private failDownload=false;
 private rateLimit=false;
 private downloads=0;
 private uploads=0;
 async fetch(request:Request):Promise<Response>{
  if((this.env as Env&{LOCAL_FIXTURE?:string}).LOCAL_FIXTURE!=='only-localhost')return new Response('Local fixture only',{status:403});
  const url=new URL(request.url);
  if(url.hostname==='fixture.test'){
   if(url.pathname==='/metrics')return Response.json({downloads:this.downloads,uploads:this.uploads});
   if(url.pathname==='/fail'){this.failUpload=2;return Response.json({ok:true});}
   if(url.pathname==='/fail-download'){this.failDownload=await request.text()==='true';return Response.json({ok:true});}
   if(url.pathname==='/rate-limit'){this.rateLimit=true;return Response.json({ok:true});}
   if(url.pathname==='/seed-numbering'){
    const doc=await request.json() as any;
    this.contents.set('cgs-'+doc.Id,new TextEncoder().encode(JSON.stringify(doc)));
    this.contents.set('word-'+doc.Id,wordSnapshot(doc));
    return Response.json({ok:true});
   }
   if(url.pathname==='/seed'){
    const doc=await request.json() as any;
    this.contents.set('old-cgs',new TextEncoder().encode(JSON.stringify(doc)));
    this.contents.set('old-word',new TextEncoder().encode('previous Word'));
    return Response.json({ok:true});
   }
   return new Response('Missing fixture control',{status:404});
  }
  if(url.hostname==='oauth2.googleapis.com')return Response.json({access_token:'local-fixture'});
  if(url.pathname==='/upload/drive/v3/files'){
   this.uploads++;
   if(this.rateLimit){this.rateLimit=false;return new Response(null,{status:429,headers:{"Retry-After":"1"}});}
   if(this.failUpload>0&&--this.failUpload===0)return new Response('',{status:502});
   const raw=Buffer.from(await request.arrayBuffer()),separator=raw.subarray(0,raw.indexOf('\r\n')).toString();
   const start=raw.indexOf('\r\n\r\n')+4,end=raw.indexOf('\r\n'+separator,start),meta=JSON.parse(raw.subarray(start,end).toString());
   const body=raw.indexOf('\r\n\r\n',end)+4,tail=raw.indexOf('\r\n'+separator,body);
   this.contents.set(meta.id,raw.subarray(body,tail));this.folders.set(meta.id,meta);return Response.json({id:meta.id});
  }
  if(url.pathname.endsWith('/generateIds'))return Response.json({ids:['fixture-'+(++this.sequence)]});
  if(url.pathname==='/drive/v3/files'&&request.method==='POST'){
   const meta=await request.json() as any;this.folders.set(meta.id,meta);return Response.json(meta);
  }
  if(url.pathname==='/drive/v3/files'){
   const parent=/'([^']+)' in parents/.exec(url.searchParams.get('q')??'')?.[1];
   return Response.json({files:[...this.folders.values()].filter(f=>f.parents?.includes(parent))});
  }
  const id=url.pathname.split('/').at(-1)!,bytes=this.contents.get(id);
  if(bytes&&url.searchParams.get('alt')==='media'){
   this.downloads++;if(this.failDownload)return new Response('',{status:502});return new Response(bytes as BodyInit);
  }
  return this.folders.has(id)?Response.json({...this.folders.get(id),...(bytes?{size:String(bytes.length),md5Checksum:createHash('md5').update(bytes).digest('hex')}:{})}):new Response('',{status:404});
 }
}
