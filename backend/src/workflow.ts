import {capabilities} from './workflow-policy';
import type {WorkflowCommand} from './workflow-store';
import {ApiError,hash,jsonBody,projectRole} from './security';
import {response,auditStatement,type User} from './administration';
export async function productionWorkflow(request:Request,env:Env,user:User,path:string):Promise<Response|null>{
 const rollout=/^\/v1\/admin\/projects\/([a-f0-9-]{36})\/workflow-rollout$/.exec(path);
 if(rollout){
  if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
  if(!await env.DB.prepare('SELECT id FROM projects WHERE id=?').bind(rollout[1]).first())throw new ApiError(404,'project_missing');
  if(request.method==='GET')return response({newDocuments:!!(await env.DB.prepare('SELECT new_documents FROM workflow_project_rollout WHERE project_id=?').bind(rollout[1]).first<{new_documents:number}>())?.new_documents});
  if(request.method==='POST'){
   const b=await jsonBody(request);if(typeof b.newDocuments!=='boolean')throw new ApiError(400,'invalid_workflow_rollout');
   // Disabling controls creation only; it never removes existing chapter protection.
   await env.DB.batch([env.DB.prepare('INSERT INTO workflow_project_rollout VALUES(?,?,?,?) ON CONFLICT(project_id) DO UPDATE SET new_documents=excluded.new_documents,actor_sub=excluded.actor_sub,updated_at=excluded.updated_at').bind(rollout[1],b.newDocuments?1:0,user.sub,Date.now()),auditStatement(env,user.sub,'workflow.rollout_new_documents',rollout[1]!)]);return response({newDocuments:b.newDocuments});
  }throw new ApiError(405,'method_not_allowed');
 }
 const route=/^\/v1\/projects\/([a-f0-9-]{36})\/documents\/([a-f0-9-]{36})\/workflow(?:\/(reviews|requests|events|enroll|transition|request|cancel|approve|reject))?$/.exec(path);if(!route)return null;
 const [,project,document,action]=route;
 const access=await env.DB.prepare('SELECT pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?').bind(user.sub,project).first<{role:import('./security').Role|null}>();
 if(!access||!projectRole(user.role,access.role))throw new ApiError(403,'project_not_authorized');
 if(action==='reviews'&&request.method==='POST'){
  const member={sub:user.sub,name:user.display_name,sessionHash:await hash(request.headers.get('Authorization')!.slice(7)),project:project!,document:document!};
  return response(await env.SCRIPT_ROOMS.getByName(project+':'+document).sceneReviews(member,await jsonBody(request,16384)));
 }
 const row=await env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=? UNION ALL SELECT draft_hash hash FROM mcp_script_creations WHERE project_id=? AND document_id=? LIMIT 1').bind(project,document,project,document).first<{hash:string}>();if(!row){if(request.method==='GET'&&!action)return response({managed:false,workflow:null,revision:0,hash:null,capabilities:capabilities(projectRole(user.role,access.role),user.sub,null),effectiveRole:projectRole(user.role,access.role),minimumProtocol:0,unpublished:true});throw new ApiError(404,'document_missing');}
 const member={sub:user.sub,name:user.display_name,sessionHash:await hash(request.headers.get('Authorization')!.slice(7)),project:project!,document:document!},room=env.SCRIPT_ROOMS.getByName(project+':'+document);
 if(request.method==='GET'){
  if(!action)return response({...await room.workflowView(member),hash:row.hash});
  if(action==='requests')return response(await room.workflowList(member));
  if(action==='events')return response(await room.workflowAudit(member));
 }
 if(request.method==='POST'&&action&&['enroll','transition','request','cancel','approve','reject'].includes(action)){
  const body=await jsonBody(request,16384);
  return response(JSON.parse(await room.workflowCommand(member,action as 'enroll'|'transition'|'request'|'cancel'|'approve'|'reject',body as WorkflowCommand)));
 }
 throw new ApiError(405,'method_not_allowed');
}
