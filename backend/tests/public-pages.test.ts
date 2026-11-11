import test from 'node:test';import assert from 'node:assert/strict';
import {publicPages} from '../src/public-pages';
import {createApi} from '../src/index';

test('public product and policy pages work without touching account or script storage',async()=>{
 const api=createApi();const env=new Proxy({} as Env,{get(){throw new Error('Public information must not access bindings');}});
 for(const path of ['/','/privacy','/terms']){
  const r=await api.fetch!(new Request('https://test'+path) as any,env,{} as ExecutionContext) as Response;
  assert.equal(r.status,200);const html=await r.text();assert.ok(html.includes('Infinity Script'));assert.ok(html.includes('infinitybrooothers@gmail.com'));assert.ok(html.includes('href="/privacy"'));assert.ok(html.includes('href="/terms"'));assert.ok(!html.includes('<script'));assert.ok(r.headers.get('Content-Security-Policy')!.includes("script-src 'none'"));
 }
});
test('public pages do not echo OAuth data and do not accept form posts',async()=>{
 const value='fake-sensitive-query';const r=publicPages(new Request('https://test/privacy?code='+value))!;assert.ok(!(await r.text()).includes(value));
 assert.equal(publicPages(new Request('https://test/',{method:'POST',body:'test'}))!.status,405);
 assert.equal(await publicPages(new Request('https://test/terms',{method:'HEAD'}))!.text(),'');
});
test('public information does not match protected APIs or authorization callbacks',()=>{
 for(const path of ['/mcp','/oauth/token','/v1/projects','/v1/admin/drive/status','/v1/drive/oauth/callback','/privacy/other'])assert.equal(publicPages(new Request('https://test'+path)),null);
});
