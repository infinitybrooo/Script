import test from "node:test";
import assert from "node:assert/strict";
import {readFileSync} from "node:fs";
import {DatabaseSync} from "node:sqlite";
import {URL as NodeURL} from "node:url";
test("database refuses demotion, blocking and deletion of the last active admin",()=>{
  const db=new DatabaseSync(":memory:");db.exec(readFileSync(new NodeURL("../migrations/0001_studio.sql",import.meta.url),"utf8"));
  db.prepare("INSERT INTO users VALUES(?,?,?,?,?,?)").run("one","one@example.test","One","administrator",1,1);
  assert.throws(()=>db.exec("UPDATE users SET active=0 WHERE sub='one'"),/last_active_administrator/);
  assert.throws(()=>db.exec("UPDATE users SET role='reader' WHERE sub='one'"),/last_active_administrator/);
  assert.throws(()=>db.exec("DELETE FROM users WHERE sub='one'"),/last_active_administrator/);
  db.prepare("INSERT INTO users VALUES(?,?,?,?,?,?)").run("two","two@example.test","Two","administrator",1,1);
  db.exec("UPDATE users SET active=0 WHERE sub='one'");
  assert.throws(()=>db.exec("UPDATE users SET active=0 WHERE sub='two'"),/last_active_administrator/);
  assert.equal(db.prepare("SELECT COUNT(*) n FROM users WHERE active=1 AND role='administrator'").get()!.n,1);
  db.close();
});
