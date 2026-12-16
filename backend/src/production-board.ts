import {ApiError,projectRole,type Role} from './security';
import {response,type User} from './administration';
export async function productionBoard(request:Request,env:Env,user:User,path:string):Promise<Response|null>{
 if(!['/v1/production','/v1/production/requests'].includes(path)&&!/^\/v1\/projects\/[a-f0-9-]{36}\/workflow-editors$/.test(path))return null;
 if(request.method!=='GET')throw new ApiError(405,'method_not_allowed');
 const projects=(await env.DB.prepare('SELECT p.id,p.name,pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=?').bind(user.sub).all<{id:string;name:string;role:Role|null}>()).results.filter(p=>projectRole(user.role,p.role));
 if(path.endsWith('/workflow-editors')){
  const project=path.split('/')[3];if(!projects.some(p=>p.id===project))throw new ApiError(403,'project_not_authorized');
  if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
  const users=(await env.DB.prepare("SELECT u.sub,u.display_name name,u.role,pp.role assigned FROM users u JOIN project_permissions pp ON pp.user_sub=u.sub WHERE pp.project_id=? AND u.active=1").bind(project).all<{sub:string;name:string;role:Role;assigned:Role}>()).results;
  return response(users.filter(u=>projectRole(u.role,u.assigned)==='editor').map(u=>({sub:u.sub,name:u.name})));
 }
 // D1 is the board projection; every decision still reads and compares the room's basis.
 const rows=(await env.DB.prepare(`SELECT d.project_id projectId,d.document_id documentId,d.title,d.season,m.episode,d.hash,w.stage,COALESCE(w.workflow_version,0) version,COALESCE(w.content_revision,0) revision,COALESCE(w.editors_json,'[]') editors
 FROM api_documents d LEFT JOIN document_details m ON m.project_id=d.project_id AND m.document_id=d.document_id AND m.hash=d.hash LEFT JOIN workflow_documents w ON w.project_id=d.project_id AND w.document_id=d.document_id
 UNION ALL SELECT c.project_id,c.document_id,json_extract(c.draft,'$.Title'),c.season,json_extract(c.draft,'$.Episode'),c.draft_hash,w.stage,COALESCE(w.workflow_version,0),COALESCE(w.content_revision,0),COALESCE(w.editors_json,'[]') FROM mcp_script_creations c LEFT JOIN workflow_documents w ON w.project_id=c.project_id AND w.document_id=c.document_id WHERE NOT EXISTS(SELECT 1 FROM api_documents d WHERE d.project_id=c.project_id AND d.document_id=c.document_id)` ).all<{projectId:string;documentId:string;title:string;season:number;episode:string|null;hash:string;stage:string|null;version:number;revision:number;editors:string}>()).results;
 const chapters=rows.filter(r=>projects.some(p=>p.id===r.projectId)).map(r=>({...r,projectName:projects.find(p=>p.id===r.projectId)!.name,editors:JSON.parse(r.editors)}));
 if(path==='/v1/production/requests'){
  if(!projects.length)return response([]);
  const requests=(await env.DB.prepare(`SELECT project_id,document_id,payload FROM workflow_requests WHERE (?=1 OR actor_sub=?) AND project_id IN (${projects.map(()=>'?').join(',')}) ORDER BY (status='pending') DESC,event_sequence DESC LIMIT 500`).bind(user.role==='administrator'?1:0,user.sub,...projects.map(p=>p.id)).all<{project_id:string;document_id:string;payload:string}>()).results;
  return response(requests.map(r=>({chapter:chapters.find(c=>c.projectId===r.project_id&&c.documentId===r.document_id),request:JSON.parse(r.payload)})).filter(r=>r.chapter));
 }
 return response(chapters);
}
