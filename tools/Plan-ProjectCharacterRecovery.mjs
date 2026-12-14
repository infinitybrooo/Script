// Reads only pinned CGS files and emits a plan containing IDs, hashes and counts.
import {createHash} from 'node:crypto';
import {readFileSync} from 'node:fs';
import {join} from 'node:path';

const [projectId,manifestPath,cache]=process.argv.slice(2);
const uuid=/^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/;
if(!uuid.test(projectId)||!manifestPath||!cache)
 throw new Error('Uso: node tools/Plan-ProjectCharacterRecovery.mjs PROJECT_ID MANIFEST_JSON CARPETA_CGS');
const rows=JSON.parse(readFileSync(manifestPath,'utf8').replace(/^\uFEFF/,''));
if(!Array.isArray(rows)||!rows.length)throw new Error('El manifiesto publicado no contiene guiones.');
const documents=[],profiles=new Map(),ids=new Set();
const canonical=value=>JSON.stringify(value,(_,current)=>current&&typeof current==='object'&&!Array.isArray(current)
 ?Object.fromEntries(Object.keys(current).sort().map(key=>[key,current[key]])):current);
let scenes=0,blocks=0,dialogues=0,linked=0,incidental=0;
for(const row of rows){
 const {documentId,hash,season}=row;
 if(!uuid.test(documentId)||!(/^[a-f0-9]{64}$/.test(hash))||ids.has(documentId)||
    season!==undefined&&(!Number.isInteger(season)||season<1||season>99)||row.revisionDriveDisponible===false)
  throw new Error('Referencia publicada inválida o duplicada.');
 const path=join(cache,...(season===undefined?[]:[String(season)]),documentId+'.cgs.json');
 const bytes=readFileSync(path);
 if(createHash('sha256').update(bytes).digest('hex')!==hash)throw new Error('Hash distinto en '+documentId);
 const doc=JSON.parse(bytes.toString('utf8').replace(/^\uFEFF/,''));
 if(doc.Id!==documentId||doc.Identity?.ProjectId!==projectId||!Array.isArray(doc.Characters)||!Array.isArray(doc.Scenes))
  throw new Error('Identidad o estructura incorrecta en '+documentId);
 const seen=new Set(),confirmed=[];
 for(const profile of doc.Characters){
  const id=profile?.Id;
  if(typeof id!=='string'||!id.trim()||seen.has(id))throw new Error('Ficha inválida o duplicada en '+documentId);
  seen.add(id);
  if(/^(?:imported|incidental):/i.test(id)||profile.ProfileFields?.hierarchy?.trim().toLowerCase()==='incidental')continue;
  const value=canonical(profile);
  if(profiles.has(id)&&profiles.get(id)!==value)throw new Error('La ficha requiere revisión editorial: '+id);
  profiles.set(id,value);confirmed.push(id);
 }
 for(const scene of doc.Scenes){
  scenes++;
  for(const block of scene.Blocks){
   blocks++;
   if(block.Kind!=='Dialogue')continue;
   dialogues++;
   if(seen.has(block.CharacterId))linked++;
   else if(/^incidental:[a-z0-9]+(?:-[a-z0-9]+)*$/.test(block.CharacterId??'')&&block.SpeakerCue?.trim())incidental++;
   else throw new Error('Diálogo sin ficha o indicación incidental válida: '+documentId+'/'+block.Id);
  }
 }
 ids.add(documentId);documents.push({documentId,hash,characterIds:confirmed.sort()});
}
const remaining=new Set(profiles.keys()),previewCalls=[];
for(const doc of [...documents].sort((a,b)=>b.characterIds.length-a.characterIds.length)){
 const pending=doc.characterIds.filter(id=>remaining.delete(id));
 for(let offset=0;offset<pending.length;offset+=100)
  previewCalls.push({projectId,documentId:doc.documentId,expectedHash:doc.hash,characterIds:pending.slice(offset,offset+100),apply:false});
}
console.log(JSON.stringify({projectId,counts:{documents:documents.length,scenes,blocks,dialogues,linked,incidental,characters:profiles.size},
 manifests:documents.map(({documentId,hash})=>({documentId,hash})),previewCalls},null,2));
