import test from 'node:test';
import assert from 'node:assert/strict';
import {performanceKey,productionImpact} from '../src/production-impact';
import {compareScenes} from '../src/scene-reviews';
import {scriptElements} from '../src/mcp-documents';

const line={Kind:'Dialogue',CharacterId:'A',Text:'¿Sí?',Mode:'Spoken'};
const block=(Id:string,fields={})=>({...line,Id,...fields});
const cut=(Scenes:unknown[])=>Object.fromEntries(Object.entries(scriptElements({Scenes})).map(([k,value])=>[k,{value,revision:1}]));
test('clave estable solo para la misma interpretación',async()=>{
 const key=await performanceKey(line);
 assert.match(key,/^[a-f0-9]{64}$/);
 assert.equal(await performanceKey({...line,Position:4,revision:2}),key);
 for(const field of ['Mode','Parenthetical','Cue','SpeakerCue','CharacterId','Text','Kind'])
  assert.notEqual(await performanceKey({...line,[field]:'otro'}),key);
});
test('impacto global entre hitos sin registros de cabina',async()=>{
 const before=cut([{Id:'old',Blocks:[block('move'),block('gone')]},
  {Id:'s',Blocks:['cast','note','write','kind'].map(id=>block(id))}]);
 const after=cut([{Id:'s',Blocks:[block('cast',{CharacterId:'B'}),block('note',{Parenthetical:'bajo',Text:'¡Sí!'}),
  block('write',{Mode:'Written'}),block('kind',{Kind:'Action'})]},
  {Id:'new',Blocks:[block('move'),block('add')]}]);
 const report=await productionImpact(before,after,compareScenes(before,after));
 assert.deepEqual(report.scenes.map(s=>s.sceneId).sort(),['new','old','s']);
 assert.equal(report.changes.length,7);
 const change=(id:string)=>report.changes.find(c=>c.blockId===id)!;
 assert.deepEqual(change('move').facts,['moved']);
 assert.equal(change('move').suggestion,'Sin nueva toma');
 assert.deepEqual(change('cast').characters,['A','B']);
 for(const id of ['cast','add'])assert.equal(change(id).suggestion,'Grabar');
 for(const id of ['gone','write','kind'])assert.equal(change(id).suggestion,'Retirar voz');
 assert.equal(change('note').before?.block.Text,'¿Sí?');
 assert.equal(change('note').after?.block.Text,'¡Sí!');
 assert.equal(change('note').suggestion,'Regrabación sin confirmar');
 assert.equal((await productionImpact(before,before,[])).changes.length,0);
});
