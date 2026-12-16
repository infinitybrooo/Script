import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {kinds} from '../src/script-import';
import {semanticIssues} from '../src/script-patch';
import {scriptLines} from '../src/mcp-documents';
import {scan} from '../src/mcp-editorial';

const structural=['SecondaryHeading','Intercut','Montage','Flashback','ReturnToPresent','InsertShot'];

test('server accepts every block kind the editor can produce',()=>{
 const model=readFileSync('../app/Core/ScriptModel.cs','utf8');
 const editor=/enum BlockKind\s*\{([^}]*)\}/.exec(model)![1]!.split(',').map(name=>name.trim()).filter(Boolean);
 assert.deepEqual([...kinds].sort(),editor.sort());
});

test('structural headings export as screen headers without adding a scene',()=>{
 for(const kind of structural){
  const block={Id:'de394f44-a929-40db-98dc-448dca3baacb',Kind:kind,Text:'PASILLO — CONTINUO',
   Mode:'Spoken',ExportStyle:'ScreenHeader',Cue:'',Parenthetical:''};
  assert.deepEqual(semanticIssues(block,{has:()=>false}),[],kind);
  const lines=scriptLines({Characters:[],Scenes:[{Id:'scene',Heading:'INT. CASA — TARDE',Blocks:[block]}]} as any);
  assert.equal(lines.filter(line=>line.Style==='ScreenHeader'&&line.Text===block.Text).length,1,kind);
 }
});

test('ambiguity scan skips exact visual imports and keeps unclassified text',()=>{
 const doc={Characters:[],Scenes:[{Blocks:[
  {Kind:'Imported',Id:'visual',Text:'RECLUTAMIENTO',SourceLines:[{Style:'VisibleText',Text:'RECLUTAMIENTO'}]},
  {Kind:'Imported',Id:'pending',Text:'Texto pendiente.',SourceLines:[{Style:'Action',Text:'Texto pendiente.'}]}
 ]}]};
 assert.deepEqual(scan(doc as any,'review_ambiguities','','',0).hits.map(hit=>hit.key),['block:pending']);
});
