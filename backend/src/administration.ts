import {hash,asApiError,ApiError, canComment, canEdit, jsonBody, normalizedEmail, projectRole, validRole, type Role} from "./security";
export type User={sub:string;email:string;display_name:string;role:Role;active:number};
export const now=()=>Math.floor(Date.now()/1000);
export function response(value:unknown,status=200):Response {
  return Response.json(value,{status,headers:{"Cache-Control":"no-store","X-Content-Type-Options":"nosniff"}});
}
export function auditStatement(env:Env,actor:string,action:string,target:string|null):D1PreparedStatement {
  return env.DB.prepare("INSERT INTO admin_events VALUES(?,?,?,?,?)").bind(crypto.randomUUID(),actor,action,target,now());
}
export async function projectMembers(db:D1Database,project:string){
 const rows=await db.prepare("SELECT u.sub,u.display_name name,u.role,pp.role assigned FROM users u LEFT JOIN project_permissions pp ON pp.user_sub=u.sub AND pp.project_id=? WHERE u.active=1 AND (pp.role IS NOT NULL OR u.role='administrator') ORDER BY u.display_name,u.sub")
  .bind(project).all<{sub:string;name:string;role:Role;assigned:Role|null}>();
 return rows.results.map(({sub,name,role,assigned})=>({sub,name,role:projectRole(role,assigned)!}));
}
export async function reviewAssignments(env:Env,user:User,token:string,project:string){
 const actor=(await projectMembers(env.DB,project)).find(m=>m.sub===user.sub);
 if(!actor)throw new ApiError(403,'project_not_authorized');
 const items=[],byDocument:Record<string,number>={};
 if(canComment(actor.role)){
  const docs=await env.DB.prepare("SELECT DISTINCT document_id FROM review_assignments a WHERE project_id=? AND assignee_sub=? AND status='open' AND (EXISTS(SELECT 1 FROM api_documents d WHERE d.project_id=a.project_id AND d.document_id=a.document_id) OR EXISTS(SELECT 1 FROM mcp_script_creations c WHERE c.project_id=a.project_id AND c.document_id=a.document_id))").bind(project,user.sub).all<{document_id:string}>();
  const sessionHash=await hash(token);
  for(const {document_id:document} of docs.results){
   try{
    const notes=await env.SCRIPT_ROOMS.getByName(project+':'+document).assignedNotes({project,document,sessionHash,sub:user.sub,name:user.display_name});
    if(notes.length)byDocument[document]=notes.length;
    for(const n of notes)items.push({...n,documentId:document});
   }catch(e){const error=asApiError(e);if(error?.code!=='episode_number_checkpoint_pending'&&![403,404].includes(error?.status??0))throw e;}
  }
 }
 return {items:items.sort((a,b)=>b.updatedAt-a.updatedAt),byDocument};
}
// Each write and its audit record commit together. No public provisioning route.
export async function administration(request:Request,env:Env,user:User,path:string):Promise<Response|null> {
  if(request.method==="GET"&&path==="/v1/projects") {
    const rows=(await env.DB.prepare("SELECT p.*, pp.role assigned_role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE ?='administrator' OR pp.user_sub IS NOT NULL ORDER BY p.name").bind(user.sub,user.role).all<{id:string;name:string;provider:string;assigned_role:Role|null}>()).results;
    return response(rows.map(p=>({id:p.id,name:p.name,provider:p.provider,role:projectRole(user.role,p.assigned_role)})));
  }
  const access=/^\/v1\/projects\/([a-f0-9-]{36})\/(access|members)$/.exec(path);
  if(request.method==="GET"&&access) {
    const project=await env.DB.prepare("SELECT p.id, pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?").bind(user.sub,access[1]).first<{id:string;role:Role|null}>();
    const role=project?projectRole(user.role,project.role):null;
    if(!role)throw new ApiError(403,"project_not_authorized");
    if(access[2]==='members')return response(await projectMembers(env.DB,project!.id));
    return response({projectId:project!.id,role,canEdit:canEdit(role),canComment:canComment(role)});
  }
  if(!path.startsWith("/v1/admin/"))return null;
  if(user.role!=="administrator")throw new ApiError(403,"administrator_required");
  if(request.method==="GET"&&path==="/v1/admin/invitations")return response((await env.DB.prepare("SELECT email,role,CASE WHEN status='pending' AND expires_at<=? THEN 'expired' ELSE status END status,created_at,expires_at FROM invitations ORDER BY created_at DESC LIMIT 500").bind(now()).all()).results);
  if(request.method==="POST"&&path==="/v1/admin/invitations") {
    const body=await jsonBody(request),email=normalizedEmail(body.email);
    if(!validRole(body.role))throw new ApiError(400,"invalid_role");
    const reserved=await env.DB.prepare("SELECT email FROM founder_candidates WHERE email=? UNION SELECT email FROM users WHERE email=?").bind(email,email).first();
    if(reserved)throw new ApiError(409,"account_already_registered");
    await env.DB.batch([
      env.DB.prepare("INSERT INTO invitations VALUES(?,?,'pending',?,?,?,NULL) ON CONFLICT(email) DO UPDATE SET role=excluded.role,status='pending',created_by=excluded.created_by,created_at=excluded.created_at,expires_at=excluded.expires_at,accepted_sub=NULL").bind(email,body.role,user.sub,now(),now()+30*86400),
      auditStatement(env,user.sub,"invitation.authorized",email)
    ]);return response({authorized:true});
  }
  if(request.method==="PATCH"&&path==="/v1/admin/invitation") {
    const email=normalizedEmail((await jsonBody(request)).email);
    const invitation=await env.DB.prepare("SELECT status FROM invitations WHERE email=?").bind(email).first<{status:string}>();
    if(!invitation)throw new ApiError(404,"invitation_not_found");
    if(invitation.status==="accepted")throw new ApiError(409,"manage_registered_user");
    await env.DB.batch([env.DB.prepare("UPDATE invitations SET status='revoked' WHERE email=? AND status!='accepted'").bind(email),auditStatement(env,user.sub,"invitation.revoked",email)]);
    return response({revoked:true});
  }
  if(request.method==="POST"&&path==="/v1/admin/projects") {
    const body=await jsonBody(request);
    if(typeof body.id!=="string"||!/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/.test(body.id)||typeof body.name!=="string"||!body.name.trim()||body.name.trim().length>160)throw new ApiError(400,"invalid_project");
    if(await env.DB.prepare("SELECT id FROM projects WHERE id=?").bind(body.id).first())throw new ApiError(409,"project_already_registered");
    await env.DB.batch([env.DB.prepare("INSERT INTO projects(id,name) VALUES(?,?)").bind(body.id,body.name.trim()),auditStatement(env,user.sub,"project.registered",body.id)]);
    return response({registered:true});
  }
  if(request.method==="PATCH"&&(path==="/v1/admin/user-profile"||path==="/v1/admin/project")) {
    const body=await jsonBody(request);
    const userProfile=path.endsWith("/user-profile");
    const id=userProfile?body.sub:body.id;
    const name=userProfile?body.displayName:body.name;
    const invalid=userProfile?"invalid_user_profile":"invalid_project";
    if(typeof id!=="string"||!id||id.length>255||
       (!userProfile&&!/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/.test(id))||
       typeof name!=="string"||!name.trim()||name.trim().length>160||typeof body.previousName!=="string")
      throw new ApiError(400,invalid);
    const table=userProfile?"users":"projects";
    const key=userProfile?"sub":"id";
    const column=userProfile?"display_name":"name";
    const action=userProfile?"user.profile.updated":"project.renamed";
    const match=`${key}=? AND ${column}=?`;
    // Audit and compare-and-set use the same previous name in one D1 transaction.
    const [,updated]=await env.DB.batch([
      env.DB.prepare(`INSERT INTO admin_events SELECT ?,?,?,?,? FROM ${table} WHERE ${match}`)
        .bind(crypto.randomUUID(),user.sub,action,id,now(),id,body.previousName),
      env.DB.prepare(`UPDATE ${table} SET ${column}=? WHERE ${match}`)
        .bind(name.trim(),id,body.previousName)
    ]);
    if(!updated?.meta.changes) {
      if(!await env.DB.prepare(`SELECT 1 FROM ${table} WHERE ${key}=?`).bind(id).first())
        throw new ApiError(404,userProfile?"user_not_found":"project_not_found");
      throw new ApiError(409,userProfile?"user_profile_changed":"project_changed");
    }
    return response({updated:true});
  }
  if(request.method==="GET"&&path==="/v1/admin/permissions")return response((await env.DB.prepare("SELECT pp.project_id,pp.user_sub,pp.role,p.name project_name,u.display_name,u.email FROM project_permissions pp JOIN projects p ON p.id=pp.project_id JOIN users u ON u.sub=pp.user_sub ORDER BY p.name,u.display_name").all()).results);
  if(request.method==="PATCH"&&path==="/v1/admin/permission") {
    const body=await jsonBody(request);
    if(typeof body.projectId!=="string"||typeof body.sub!=="string"||!(body.role===null||["editor","commenter","reader"].includes(String(body.role))))throw new ApiError(400,"invalid_permission");
    const target=await env.DB.prepare("SELECT role FROM users WHERE sub=?").bind(body.sub).first<{role:Role}>();
    if(!target||!await env.DB.prepare("SELECT id FROM projects WHERE id=?").bind(body.projectId).first())throw new ApiError(404,"project_or_user_not_found");
    if(target.role==="administrator")throw new ApiError(409,"administrator_has_all_projects");
    await env.DB.batch([
      body.role===null?env.DB.prepare("DELETE FROM project_permissions WHERE project_id=? AND user_sub=?").bind(body.projectId,body.sub):env.DB.prepare("INSERT INTO project_permissions VALUES(?,?,?) ON CONFLICT(project_id,user_sub) DO UPDATE SET role=excluded.role").bind(body.projectId,body.sub,body.role),
      auditStatement(env,user.sub,"project.permission.updated",body.projectId+":"+body.sub)
    ]);return response({updated:true});
  }
  return null;
}
