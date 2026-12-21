import {dossierSchema} from './character-dossier';
import {ApiError} from './security';
import {blockFields,operationFields,patchLimits,profileText,requiredOperationFields} from './script-patch';
import {kinds,modes,styles,uuid} from './script-import';

export const STRUCTURAL_VERSION='1.20.0';
const uuidSchema={type:'string',pattern:uuid.source};
const digest={type:'string',pattern:'^[a-f0-9]{64}$'};
const shared={projectId:uuidSchema,documentId:uuidSchema},ids=['projectId','documentId'];
const basis={expectedHash:digest,expectedFingerprint:digest,expectedWorkflowVersion:{type:['integer','null'],minimum:0}};
const baseRequired=['expectedHash','expectedFingerprint'];
const offset={type:'integer',minimum:0};
const string={type:'string'},nullableString={type:['string','null']};
const array=(items:unknown)=>({type:'array',items,minItems:1,maxItems:patchLimits.operations});
const blockShape=Object.fromEntries(blockFields.map(field=>[field,
 field==='Kind'?{type:'string',enum:kinds}:field==='Mode'?{type:'string',enum:modes}:
 field==='ExportStyle'?{type:'string',enum:styles}:['CharacterId','SpeakerCue','VisualHeader','VisualEnd','VisualLabel'].includes(field)?
 nullableString:string]));
const shape=(properties:Record<string,unknown>,required:string[])=>({type:'object',properties,required,additionalProperties:false});
const clear=array({type:'string',enum:['CharacterId','Mode','Cue','Parenthetical','SpeakerCue','ExportStyle','SourceLines','VisualHeader','VisualEnd','VisualLabel']});
const characterShape=shape({
 ...Object.fromEntries(profileText.map(field=>[field,field==='ReferenceImageBase64'?nullableString:string])),
 ProfileFields:{type:'object',additionalProperties:string},Favorite:{type:'boolean'}
},[]);
const commonFields:Record<string,unknown>={
 position:{type:'string',enum:['before','after','start','end']},heading:string,displayNumber:nullableString,
 characterId:string,fromId:string,toId:string,aliases:{type:'array',items:string,maxItems:50},
 blockIds:array(uuidSchema),sceneIds:array(uuidSchema),parts:array(shape({Id:uuidSchema,fields:shape(blockShape,['Text']),clear},['fields'])),
 blocks:array(shape({Id:uuidSchema,...blockShape},['Kind','Text'])),text:string,separator:string,clear,
 offsets:array({type:'integer',minimum:1}),deleteBlocks:{type:'boolean'},dossier:dossierSchema
};
const sceneOps=['createScene','editScene','moveScene','splitScene','mergeScenes','deleteScene'];
const characterOps=['createCharacter','updateCharacter','reassignCharacter','mergeCharacters'];
function operationSchema(name:string,operationRequired=true){
 const properties=Object.fromEntries(operationFields[name]!.map(field=>[field,field==='fields'?
  characterOps.includes(name)?characterShape:shape(blockShape,[]):commonFields[field]??uuidSchema]));
 return shape({op:{type:'string',const:name},...properties},[...(operationRequired?['op']:[]),...requiredOperationFields[name]!]);
}
const operationList=(names:string[])=>array({anyOf:names.map(name=>operationSchema(name))});
const ops=operationList(Object.keys(operationFields));
export const blockToolOperations:Record<string,string>={
 edit_block_properties:'editBlock',insert_script_blocks:'insertBlocks',delete_script_blocks:'deleteBlocks',
 merge_script_blocks:'mergeBlocks',split_script_block:'splitBlock',move_script_blocks:'moveBlocks'
};
function tool(name:string,description:string,properties:Record<string,unknown>,required:string[],write=false,apply=false){
 return {name,description,inputSchema:{type:'object',properties,required,additionalProperties:false},
  annotations:{readOnlyHint:!apply,destructiveHint:apply,idempotentHint:apply},scope:write?'scripts:write':'scripts:read'};
}
function preview(name:string,description:string,operations:string|string[]){
 const single=typeof operations==='string';
 return tool(name,description+' Prepara una vista previa; aplica el resultado con apply_script_patch.',{...shared,...basis,
  ...(single?{operation:operationSchema(operations,false)}:{operations:operationList(operations)})},[...ids,...baseRequired,single?'operation':'operations'],true);
}
export const structuralTools=[
 tool('get_script_schema','Consulta SchemaVersion 5, tipos, modalidades, reglas, operaciones, permisos y límites.',{},[]),
 preview('edit_block_properties','Previsualiza propiedades de un bloque; clear declara explícitamente los campos retirados.','editBlock'),
 preview('insert_script_blocks','Previsualiza inserción por ancla y genera solo IDs ausentes.','insertBlocks'),
 preview('delete_script_blocks','Previsualiza retirar bloques por ID con historial recuperable.','deleteBlocks'),
 preview('merge_script_blocks','Previsualiza fusión contigua con ID principal y texto o separador explícito.','mergeBlocks'),
 preview('split_script_block','Previsualiza división con partes explícitas o posiciones UTF-16.','splitBlock'),
 preview('move_script_blocks','Previsualiza movimientos por ID dentro de una escena o entre escenas.','moveBlocks'),
 preview('edit_script_scenes','Previsualiza creación, encabezado, numeración visible, división, fusión o retiro de escenas. Para cambiar el orden usa moveScene con sceneId, anchorSceneId y position before o after; conserva los IDs y los bloques.',sceneOps),
 tool('manage_script_characters','Consulta las referencias de personajes del guion y previsualiza reasignaciones. Para crear o editar fichas compartidas usa put_project_character. Las operaciones createCharacter y updateCharacter.dossier quedan disponibles para compatibilidad con producciones sin catálogo registrado. Aplica las reasignaciones con apply_script_patch.',
  {...shared,...basis,operations:operationList(characterOps),offset},ids),
 tool('add_script_incidental','Previsualiza un parlamento incidental al final de una escena. La identidad y el rótulo se guardan en el diálogo. Usa characterId incidental:<identificador> o un UUID para generar esa referencia. Aplica con apply_script_patch.',
  {...shared,...basis,sceneId:uuidSchema,characterId:{type:'string',minLength:1,maxLength:100,pattern:'^(incidental:[a-z0-9]+(-[a-z0-9]+)*|[a-f0-9-]{36})$'},name:{type:'string',minLength:1,maxLength:100},dialogue:{type:'string',minLength:1,maxLength:40000}},
  [...ids,...baseRequired,'sceneId','characterId','name','dialogue'],true),
 tool('preview_script_patch','Crea una previa atómica con operations y las bases esperadas. format=summary devuelve conteos y recibo en una llamada sin cursor ni offset. format=entries devuelve la primera página de registros completos. Para continuar usa previewId, format=entries y nextCursor como cursor hasta null. Ante 429 conserva el cursor y espera Retry-After antes de reintentar la misma página, hasta dos veces. Una previa caducada requiere un cotejo nuevo. offset mantiene el formato UTF-16 anterior.',
  {...shared,...basis,operations:ops,previewId:uuidSchema,offset,format:{enum:['entries','summary'],type:'string'},cursor:string},ids,true),
 tool('apply_script_patch','Para format=entries envía el reviewReceipt de la última página cotejada. Aplica la vista previa exacta por documento y publica editable y Word. Reintenta con los mismos IDs tras timeout. Si ya se registró y falla Drive, usa save_script.',
  {...shared,previewId:uuidSchema,reviewReceipt:uuidSchema,requestId:uuidSchema},[...ids,'previewId','requestId'],true,true),
 tool('validate_script','Audita un capítulo o temporada. Agrupa referencias por personaje, informa hallazgos de importación y distingue bloqueos. Con format=entries entrega hallazgos completos. Continúa con nextCursor.',
  {...shared,season:{type:'integer',minimum:1,maximum:99},format:{const:'entries',type:'string'},cursor:{type:'object'}},['projectId']),
 tool('preview_import_normalization','Previsualiza secuencias visuales reconocibles. labels: keep, simplify o remove. Conserva las ambiguas para revisión.',
  {...shared,...basis,sceneId:uuidSchema,labels:{type:'string',enum:['keep','simplify','remove']}},[...ids,...baseRequired],true),
 tool('get_script_history','Pagina el historial durable o recupera el detalle íntegro de un cambio estructural por changeId.',
  {...shared,offset,changeId:uuidSchema},ids),
 tool('restore_script_change','Previsualiza revertir una intervención estructural sin pisar cambios posteriores. Aplica con apply_script_patch.',
  {...shared,...basis,changeId:uuidSchema},[...ids,...baseRequired,'changeId'],true),
 tool('batch_operation_status','Consulta el estado durable de solicitudes propias por documento sin descargar guiones de Drive.',
  {requests:{type:'array',minItems:1,maxItems:patchLimits.documentsPerBatch,items:{type:'object',properties:{...shared,requestId:uuidSchema},
    required:[...ids,'requestId'],additionalProperties:false}}},['requests'])
];
export function validateToolArguments(name:string,args:Record<string,unknown>){
 const tool=structuralTools.find(t=>t.name===name)!;
 if(tool.inputSchema.required.some(k=>!Object.hasOwn(args,k))||Object.keys(args).some(k=>!Object.hasOwn(tool.inputSchema.properties,k)))
  throw new ApiError(400,'invalid_arguments');
}
export function structuralId(v:unknown){
 if(typeof v!=='string'||!uuid.test(v))throw new ApiError(400,'invalid_identifier');
 return v;
}
export function pageOffset(v:unknown){
 if(v===undefined)return 0;
 if(typeof v!=='number'||!Number.isSafeInteger(v)||v<0)throw new ApiError(400,'invalid_pagination');
 return v;
}
export function fragmentPage(data:unknown,offset:number){
 const json=JSON.stringify(data);
 if(offset>=json.length||offset>0&&/[\uDC00-\uDFFF]/.test(json[offset]!))throw new ApiError(400,'invalid_pagination');
 let end=Math.min(offset+patchLimits.pageCharacters,json.length);
 if(end<json.length&&/[\uDC00-\uDFFF]/.test(json[end]!))end--;
 return {offset,jsonFragment:json.slice(offset,end),nextOffset:end<json.length?end:null};
}

export function recordPageIndex(previewId:string,cursor:unknown){
 if(cursor===undefined)return 0;
 if(typeof cursor!=='string'||!cursor.startsWith(previewId+':'))throw new ApiError(400,'invalid_pagination');
 const index=cursor.slice(previewId.length+1);
 if(!/^[1-9][0-9]{0,7}$/.test(index))throw new ApiError(400,'invalid_pagination');
 return Number(index);
}

export function findingsPage(findings:unknown[],offset:number){
 if(offset>findings.length||offset!==0&&offset===findings.length)throw new ApiError(400,'invalid_pagination');
 let end=offset,length=2;
 while(end<findings.length&&end-offset<100){
  const size=JSON.stringify(findings[end]).length+1;
  if(end>offset&&length+size>patchLimits.pageCharacters)break;
  length+=size;end++;
 }
 return {offset,findings:findings.slice(offset,end),nextOffset:end<findings.length?end:null};
}
