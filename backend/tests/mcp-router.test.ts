import test from 'node:test';
import assert from 'node:assert/strict';
import {forwardMcp} from '../src/mcp-router';

test('MCP edge forwards the original large request and response streams without parsing',async()=>{
 const payload='not JSON: '+'x'.repeat(1800000);
 const request=new Request('https://test/mcp',{method:'POST',headers:{Authorization:'Bearer mcp_'+'a'.repeat(64),'Content-Type':'application/json','mcp-protocol-version':'2025-11-25'},body:payload});
 const reply=new Response('gateway response: '+'y'.repeat(1000000),{status:200,headers:{'Content-Type':'application/json'}});
 let selected='';
 const env={MCP_GATEWAYS:{getByName:(key:string)=>{selected=key;return {fetch:async(forwarded:Request)=>{
  assert.equal(forwarded,request);assert.equal(forwarded.bodyUsed,false);assert.equal(forwarded.headers.get('mcp-protocol-version'),'2025-11-25');
  assert.equal(await forwarded.text(),payload);return reply;
 }};}}} as unknown as Env;
 const result=await forwardMcp(request,env);
 assert.match(selected,/^[a-f0-9]{64}$/);assert.ok(!selected.includes('mcp_'));assert.equal(result,reply);assert.equal(result.bodyUsed,false);
});

test('MCP processor routing is stable per token and groups unauthenticated discovery',async()=>{
 const names:string[]=[];
 const env={MCP_GATEWAYS:{getByName:(name:string)=>{names.push(name);return {fetch:async()=>new Response('')};}}} as unknown as Env;
 for(const authorization of ['', 'invalid', 'Bearer mcp_'+'a'.repeat(64), 'Bearer mcp_'+'a'.repeat(64), 'Bearer mcp_'+'b'.repeat(64)])await forwardMcp(new Request('https://test/mcp',{headers:{Authorization:authorization}}),env);
 assert.deepEqual(names.slice(0,2),['anonymous','anonymous']);assert.equal(names[2],names[3]);assert.notEqual(names[2],names[4]);
});
