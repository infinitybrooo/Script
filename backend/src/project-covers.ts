import {ApiError,projectRole,canEdit,jsonBody} from './security';
import {response,now,type User,auditStatement} from './administration';
export async function projectCover(request:Request,env:Env,user:User,path:string){
 const match=/^\/v1\/projects\/([a-f0-9-]{36})\/(?:cover|characters\/([^/]{1,256})\/image)$/.exec(path);if(!match)return null;const id=match[1]!,character=match[2]?decodeURIComponent(match[2]):undefined;if(character&&!/^[a-zA-Z0-9_:.-]{1,128}$/.test(character))throw new ApiError(400,"invalid_character_id");const table=character?'project_character_images':'project_covers',where=character?'project_id=? AND character_id=?':'project_id=?',keys=character?[id,character]:[id];
 const project=await env.DB.prepare('SELECT p.id,pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?').bind(user.sub,id).first<{id:string;role:any}>();
 const role=project?projectRole(user.role,project.role):null;if(!role)throw new ApiError(403,'project_not_authorized');
 if(request.method==='GET')return response(await env.DB.prepare(`SELECT image,version FROM ${table} WHERE ${where}`).bind(...keys).first()??{image:null,version:0});
 if(request.method!=='PUT')throw new ApiError(405,'method_not_allowed');if(!canEdit(role))throw new ApiError(403,'editor_required');
 const body=await jsonBody(request,1004096);if(!Number.isSafeInteger(body.version)||Number(body.version)<0)throw new ApiError(400,'invalid_cover_version');
 const image=body.image;if(image!==null){if(typeof image!=='string'||image.length>1000000||!(/^(?:[A-Za-z0-9+/]{4})*(?:[A-Za-z0-9+/]{2}==|[A-Za-z0-9+/]{3}=)?$/).test(image))throw new ApiError(400,'invalid_cover');const bytes=Uint8Array.from(atob(image),c=>c.charCodeAt(0));if(!(bytes[0]===255&&bytes[1]===216&&bytes[2]===255)&&!(bytes[0]===137&&bytes[1]===80&&bytes[2]===78&&bytes[3]===71&&bytes[4]===13&&bytes[5]===10&&bytes[6]===26&&bytes[7]===10))throw new ApiError(400,'invalid_cover');}
 const previous=await env.DB.prepare(`SELECT image,version FROM ${table} WHERE ${where}`).bind(...keys).first<{image:string|null;version:number}>();
 if(previous&&previous.image===image)return response(previous);
 const saved=body.version===0?await env.DB.prepare(`INSERT INTO ${table} VALUES(${character?'?,?,?,1,?':'?,?,1,?'}) ON CONFLICT DO NOTHING RETURNING image,version`).bind(...keys,image,now()).first():await env.DB.prepare(`UPDATE ${table} SET image=?,version=version+1,updated_at=? WHERE ${where} AND version=? RETURNING image,version`).bind(image,now(),...keys,body.version).first();
 if(!saved)throw new ApiError(409,'cover_conflict');await auditStatement(env,user.sub,'project.cover.updated',id).run();return response(saved);
}
