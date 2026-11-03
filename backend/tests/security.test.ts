import test from "node:test";
import assert from "node:assert/strict";
import {canEdit,canComment,foundersReady,hash,jsonBody,randomToken,validRole} from "../src/security";
test("roles enforce editing and commenting boundaries",()=>{
  assert.equal(canEdit("reader"),false);assert.equal(canEdit("commenter"),false);assert.equal(canEdit("editor"),true);
  assert.equal(canComment("reader"),false);assert.equal(canComment("commenter"),true);assert.equal(validRole("owner"),false);
});
test("both distinct active verified founders are required",()=>{
  assert.equal(foundersReady([]),false);
  assert.equal(foundersReady([{verified_sub:"one",active:1,role:"administrator"}]),false);
  assert.equal(foundersReady([{verified_sub:"one",active:1,role:"administrator"},{verified_sub:"one",active:1,role:"administrator"}]),false);
  assert.equal(foundersReady([{verified_sub:"one",active:1,role:"administrator"},{verified_sub:null,active:1,role:"administrator"}]),false);
  assert.equal(foundersReady([{verified_sub:"one",active:1,role:"administrator"},{verified_sub:"two",active:0,role:"administrator"}]),false);
  assert.equal(foundersReady([{verified_sub:"one",active:1,role:"administrator"},{verified_sub:"two",active:1,role:"editor"}]),false);
  assert.equal(foundersReady([{verified_sub:"one",active:1,role:"administrator"},{verified_sub:"two",active:1,role:"administrator"}]),true);
});
test("session secrets use random values and stored hashes",async()=>{const a=randomToken(),b=randomToken();assert.match(a,/^[a-f0-9]{64}$/);assert.notEqual(a,b);assert.notEqual(await hash(a),a);assert.equal((await hash(a)).length,64);});
test("request body is bounded even without content-length",async()=>{const request=new Request("http://localhost",{method:"POST",body:"x".repeat(32769)});await assert.rejects(()=>jsonBody(request),{status:413});});
test("invalid JSON and non-object bodies are rejected",async()=>{for(const body of ["[]","null","{"]){await assert.rejects(()=>jsonBody(new Request("http://localhost",{method:"POST",body})),{status:400});}});
test("normal JSON parsed",async()=>assert.deepEqual(await jsonBody(new Request("http://localhost",{method:"POST",body:'{"ok":true}'})),{ok:true}));
