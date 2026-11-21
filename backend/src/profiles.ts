import {type User,response} from './administration';import {jsonBody,ApiError,projectRole,hash} from './security';
import {pendingCreation} from './script-create';
import {scriptElements} from './mcp-documents';
export async function profile(user:User,env:Env){const p=await env.DB.prepare('SELECT picture_url,job_title FROM user_profiles WHERE user_sub=?').bind(user.sub).first<{picture_url:string;job_title:string}>();return {...p,sub:user.sub,displayName:user.display_name,role:user.role,permissions:user.role==='administrator'?['Administrar estudio','Editar guiones','Comentar y agregar notas','Leer proyectos']:user.role==='editor'?['Editar proyectos autorizados','Comentar y agregar notas']:user.role==='commenter'?['Leer proyectos autorizados','Comentar y agregar notas']:['Leer proyectos autorizados']};}
export async function nativeScript(request:Request,env:Env,user:User,path:string){if(path==='/v1/me/profile'&&request.method==='PATCH'){const b=await jsonBody(request);if(typeof b.jobTitle!=='string'||b.jobTitle.length>100)throw new ApiError(400,'invalid_job_title');await env.DB.prepare("INSERT INTO user_profiles(user_sub,job_title) VALUES(?,?) ON CONFLICT(user_sub) DO UPDATE SET job_title=excluded.job_title").bind(user.sub,b.jobTitle.trim()).run();return response(await profile(user,env));}
 const m=/^\/v1\/projects\/([a-f0-9-]{36})\/documents\/([a-f0-9-]{36})\/live$/.exec(path);if(!m)return null;
 const p=await env.DB.prepare('SELECT pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?').bind(user.sub,m[1]).first<{role:any}>();
 if(!p||!projectRole(user.role,p.role))throw new ApiError(403,'project_not_authorized');
 if(request.method!=='GET')throw new ApiError(405,'method_not_allowed');
 const published=await env.DB.prepare('SELECT 1 FROM api_documents WHERE project_id=? AND document_id=?').bind(m[1],m[2]).first();
 const creation=published?null:await pendingCreation(env,m[1],m[2]);if(!published&&!creation)throw new ApiError(404,'document_missing');
 const member={sub:user.sub,name:user.display_name,sessionHash:await hash(request.headers.get('Authorization')!.slice(7)),project:m[1],document:m[2]};
 const room=env.SCRIPT_ROOMS.getByName(m[1]+':'+m[2]);
 // Pending creations are registered chapters too. Replay the authorized reservation, never a client draft.
 if(creation)await room.connectorCreate(member,creation.request_id,scriptElements(JSON.parse(creation.draft)),creation.actor_name,creation.actor_sub,creation.created_at,creation.workflow_generation===1);
 const headers=new Headers({Upgrade:request.headers.get('Upgrade')??'','x-script-member':JSON.stringify(member)});
 return await room.fetch(new Request('https://script/socket',{headers}));
}
