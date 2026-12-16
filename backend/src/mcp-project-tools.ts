import {type User} from './administration';
import {serviceOrigin} from './service-origin';
import {projectStorage} from './project-storage';
import {ApiError} from './security';

const uuidPattern=/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/;
const uuid={type:'string',pattern:uuidPattern.source};
export const projectTools=[
 {
  name:'preview_project_storage',
  description:'Solo administración. Revisa la carpeta principal y la plantilla del editor (Guiones, Personajes, Referencias, Exportaciones y Respaldos). Elige un projectId UUID y consérvalo para todos los reintentos. Sin existingFolderId se crea la carpeta en Mi unidad del Drive oficial. Con resume=true recupera un proyecto interrumpido. Devuelve planId para create_project; la revisión todavía no crea carpetas.',
  inputSchema:{type:'object',properties:{
   projectId:uuid,name:{type:'string',minLength:1,maxLength:160},rootName:{type:'string',minLength:1,maxLength:100},
   existingFolderId:{type:'string',pattern:'^[a-zA-Z0-9_-]{1,160}$'},resume:{type:'boolean'}
  },required:['projectId'],additionalProperties:false},
  annotations:{readOnlyHint:true}
 },
 {
  name:'create_project',
  description:'Solo administración. Crea o vincula el proyecto y las carpetas oficiales confirmando el plan de preview_project_storage. Usa el mismo planId si la respuesta es pending=true o se interrumpe la llamada. Si el plan caducó, revisa el mismo projectId con resume=true antes de generar otro. El proyecto queda listo cuando storage_state=ready.',
  inputSchema:{type:'object',properties:{planId:uuid},required:['planId'],additionalProperties:false},
  annotations:{readOnlyHint:false,destructiveHint:false,idempotentHint:true}
 },
];

export function isProjectTool(name:string){return projectTools.some(tool=>tool.name===name);}

export async function runProjectTool(name:string,args:Record<string,unknown>,env:Env,user:User,http:typeof fetch){
 if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
 const tool=projectTools.find(tool=>tool.name===name);
 if(!tool||Object.keys(args).some(key=>!Object.hasOwn(tool.inputSchema.properties,key)))throw new ApiError(400,'invalid_arguments');
 const identifier=name==='create_project'?args.planId:args.projectId;
 if(typeof identifier!=='string'||!uuidPattern.test(identifier))throw new ApiError(400,'invalid_identifier');
 let action:string,body:Record<string,unknown>;
 if(name==='create_project'){
  action='commit';body={planId:identifier};
 }else if(args.resume===true){
  if(Object.keys(args).length!==2)throw new ApiError(400,'invalid_arguments');
  action='resume';body={projectId:identifier};
 }else{
  if(args.resume!==undefined&&args.resume!==false||typeof args.name!=='string'||args.existingFolderId!==undefined&&args.rootName!==undefined)
   throw new ApiError(400,'invalid_arguments');
  const rootName=args.name.replace(/\s*[:/\\*?"<>|]+\s*/g,' - ').trim().slice(0,100).replace(/[. ]+$/,'');
  action='preview';body={id:identifier,name:args.name,mode:args.existingFolderId===undefined?'new':'existing',parentId:args.existingFolderId??'root',rootName:args.rootName===undefined?rootName:args.rootName};
 }
 const path='/v1/admin/project-storage/'+action;
 const result=await projectStorage(new Request(serviceOrigin(env)+path,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)}),env,user,path,http);
 if(!result)throw new ApiError(404,'not_found');
 return result.json();
}
