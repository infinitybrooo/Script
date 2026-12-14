import {ApiError,jsonBody} from "./security";
import {auditStatement,now,response,type User} from "./administration";
import {driveAccess} from "./drive";
import folderTemplate from "./project-folder-template.json";
const folderType="application/vnd.google-apps.folder";
const defaultId="c4ea7001-11f1-4111-8111-000000000001";
type Folder={id:string;name:string;mimeType:string;trashed?:boolean;parents?:string[]};
type Choice={key:string;path:string};
type Spec={id:string;name:string;mode:"existing"|"new";parentId:string;rootName:string;folders:Choice[];preserveLayout?:true};
type Step={path:string;id:string|null;name:string;exists:boolean};
type Preview={planId:string;projectId:string;projectName:string;rootName:string;steps:Step[]};
const validId=(v:unknown)=>typeof v==="string"&&/^[a-zA-Z0-9_-]{1,160}$/.test(v);
const uuid=(v:unknown)=>typeof v==="string"&&/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/.test(v);
function name(v:unknown):string {
  if(typeof v!=="string")throw new ApiError(400,"invalid_folder_name");
  const n=v.trim().normalize("NFC");if(!n||n.length>100||/[\\/:*?"<>|\x00-\x1f]/.test(n)||n==="."||n===".."||/[. ]$/.test(n))throw new ApiError(400,"invalid_folder_name");return n;
}
export function storageSpec(body:Record<string,unknown>):Spec {
  const requestedFolders=body.folders===undefined?folderTemplate:body.folders;
  if(!uuid(body.id)||typeof body.name!=="string"||!body.name.trim()||body.name.trim().length>160||!(body.mode==='existing'||body.mode==='new')||!validId(body.parentId)||!Array.isArray(requestedFolders)||requestedFolders.length>20)throw new ApiError(400,"invalid_storage_spec");
  if(body.mode==='existing'&&body.parentId==='root')throw new ApiError(400,'invalid_storage_spec');
  const keys=new Set<string>();const folders=requestedFolders.map((value:unknown)=>{
    if(!value||typeof value!=="object")throw new ApiError(400,"invalid_storage_spec");const item=value as Record<string,unknown>;
    if(typeof item.key!=="string"||!/^[a-z][a-z0-9_-]{0,79}$/.test(item.key)||keys.has(item.key)||typeof item.path!=="string")throw new ApiError(400,"invalid_storage_spec");keys.add(item.key);
    const parts=item.path.split("/");if(parts.length>4)throw new ApiError(400,"folder_depth_exceeded");return {key:item.key,path:parts.map(name).join("/")};
  });
  // Paths differing only in case are ambiguous on Windows/NAS.
  const paths=new Map<string,string>();for(const f of folders){for(const p of ancestors(f.path)){const prior=paths.get(p.toLowerCase());if(prior&&prior!==p)throw new ApiError(400,"ambiguous_folder_case");paths.set(p.toLowerCase(),p);}}
  if(paths.size>40)throw new ApiError(400,"too_many_folders");
  if(body.preserveLayout===true&&body.mode!=='existing')throw new ApiError(400,'invalid_storage_spec');
  return {id:body.id as string,name:body.name.trim(),mode:body.mode as Spec['mode'],parentId:body.parentId as string,rootName:body.mode==='new'?name(body.rootName):"",folders,...(body.preserveLayout===true?{preserveLayout:true}: {})};
}
function ancestors(path:string):string[]{const parts=path.split('/');return parts.map((_,i)=>parts.slice(0,i+1).join('/'));}
export class DriveFolders {
  private listings=new Map<string,Folder[]>();private calls=0;
  constructor(readonly token:string,readonly http:typeof fetch){}
  async call(path:string,init:RequestInit={}):Promise<any> {
    if(++this.calls>42)throw new ApiError(409,'folder_listing_too_large');
    // workerd's native fetch rejects a class instance as its receiver.
    const transport=this.http;
    const result=await transport("https://www.googleapis.com/drive/v3/"+path,{...init,headers:{Authorization:"Bearer "+this.token,...(init.body?{"Content-Type":"application/json"}:{}),...init.headers},signal:AbortSignal.timeout(15000)});
    if(!result.ok)throw new ApiError(result.status===403?403:result.status===404?404:502,result.status===403?"drive_folder_write_denied":result.status===404?"drive_folder_missing":"drive_unavailable");return await result.json();
  }
  async folder(id:string):Promise<Folder>{const f=await this.call("files/"+encodeURIComponent(id)+"?fields=id,name,mimeType,trashed,parents") as Folder;if(f.trashed||f.mimeType!==folderType)throw new ApiError(409,"drive_folder_missing");return f;}
  async children(parent:string):Promise<Folder[]> {
    const cached=this.listings.get(parent);if(cached)return cached;
    const rows:Folder[]=[];let page="";do{const query=new URLSearchParams({q:"'"+parent+"' in parents and trashed=false and mimeType='"+folderType+"'",fields:"nextPageToken,files(id,name,mimeType,parents)",pageSize:"1000",...(page?{pageToken:page}:{})});const result=await this.call('files?'+query);rows.push(...result.files);page=result.nextPageToken??"";if(rows.length>10000)throw new ApiError(409,"folder_listing_too_large");}while(page);this.listings.set(parent,rows);return rows;
  }
  async match(parent:string,n:string):Promise<Folder|null>{const matches=(await this.children(parent)).filter(f=>f.name.normalize('NFC').toLowerCase()===n.toLowerCase());if(matches.length>1)throw new ApiError(409,"duplicate_drive_folders");return matches[0]??null;}
  async generate():Promise<string>{const r=await this.call('files/generateIds?count=1&space=drive&type=files');if(!validId(r.ids?.[0]))throw new ApiError(502,"drive_unavailable");return r.ids[0];}
  async create(id:string,parent:string,n:string):Promise<Folder>{return await this.call('files?fields=id,name,mimeType,parents',{method:'POST',body:JSON.stringify({id,name:n,mimeType:folderType,parents:[parent]})});}
}
type StoredProject={id:string;name:string;provider:string;system_key:string|null;drive_folder_id:string|null;drive_folder_name:string|null;storage_state:string};
async function existingTemplate(env:Env,id:unknown,drive:DriveFolders):Promise<Spec> {
  if(!uuid(id))throw new ApiError(400,'invalid_storage_spec');
  const project=await env.DB.prepare('SELECT * FROM projects WHERE id=?').bind(id).first<StoredProject>();
  if(!project?.drive_folder_id)throw new ApiError(409,'project_storage_missing');
  const existing=(await env.DB.prepare('SELECT key,path,drive_id FROM project_storage_layout WHERE project_id=? ORDER BY path').bind(id).all<Choice&{drive_id:string}>()).results;
  const children=await drive.children(project.drive_folder_id);
  const looseName=(value:string)=>value.replace(/^\d+\s*[-_.]?\s*/,'').normalize('NFC').trim().toLowerCase();
  const missing=folderTemplate.filter(folder=>!existing.some(item=>item.key===folder.key)).map(folder=>{
    const matches=children.filter(child=>looseName(child.name)===looseName(folder.path));
    if(matches.length>1)throw new ApiError(409,'duplicate_drive_folders');
    return {key:folder.key,path:matches[0]?.name??folder.path};
  });
  return storageSpec({id,name:project.name,mode:'existing',parentId:project.drive_folder_id,folders:missing,preserveLayout:true});
}
export async function studioProjects(env:Env) {
  const projects=(await env.DB.prepare("SELECT id,name,provider,system_key,drive_folder_id,drive_folder_name,storage_state FROM projects ORDER BY system_key IS NULL,name").all<StoredProject>()).results;
  const layouts=(await env.DB.prepare("SELECT project_id,key,path,drive_id FROM project_storage_layout ORDER BY path").all<{project_id:string;key:string;path:string;drive_id:string}>()).results;
  return projects.map(p=>({...p,folders:layouts.filter(f=>f.project_id===p.id).map(f=>({key:f.key,path:f.path,driveId:f.drive_id}))}));
}
export async function projectStorage(request:Request,env:Env,user:User,path:string,http:typeof fetch):Promise<Response|null> {
  if(!path.startsWith('/v1/admin/project-storage/')&&path!=='/v1/admin/projects/ensure-cheatguys'&&!(path==='/v1/admin/projects'&&request.method==='GET'))return null;
  if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
  if(path==='/v1/admin/projects'&&request.method==='GET')return response(await studioProjects(env));
  if(request.method!=='POST')throw new ApiError(405,'method_not_allowed');
  const body=await jsonBody(request);
  if(path==='/v1/admin/projects/ensure-cheatguys'){
    const existing=await env.DB.prepare("SELECT id FROM projects WHERE system_key='cheatguys'").first();if(existing)return response((await studioProjects(env)).find((p:any)=>p.id===existing.id));
    const drive=new DriveFolders(await driveAccess(env,http),http);const found=await drive.match('root','CHEATGUYS!');
    if(!found)throw new ApiError(409,'cheatguys_folder_not_found');
    const id=uuid(body.preferredId)?body.preferredId as string:defaultId;
    const occupied=await env.DB.prepare("SELECT id,name,drive_folder_id FROM projects WHERE id=? OR drive_folder_id=?").bind(id,found.id).first<{id:string;name:string;drive_folder_id:string|null}>();
    if(occupied&&occupied.name.toLowerCase()!=='cheatguys!'&&occupied.name.toLowerCase()!=='cheatguys')throw new ApiError(409,'project_identity_conflict');
    const children=await drive.children(found.id);const known=[['scripts','05 Guiones cinematográficos'],['references','00 Fuentes y biblias'],['editorial','03 Control editorial'],['locations','04 Planos y escenarios']];
    const layout=known.flatMap(([key,n])=>{const matches=children.filter(f=>f.name.toLowerCase()===n!.toLowerCase());if(matches.length>1)throw new ApiError(409,'duplicate_drive_folders');return matches.length?[{key:key!,folder:matches[0]!}]:[];});
    await env.DB.batch([
      env.DB.prepare("INSERT INTO projects(id,name,provider,system_key,drive_folder_id,drive_folder_name,storage_state) VALUES(?,'CheatGuys!','GoogleDrive','cheatguys',?,?,'ready') ON CONFLICT(id) DO UPDATE SET system_key='cheatguys',provider='GoogleDrive',drive_folder_id=excluded.drive_folder_id,drive_folder_name=excluded.drive_folder_name,storage_state='ready'").bind(occupied?.id??id,found.id,found.name),
      ...layout.map(f=>env.DB.prepare('INSERT OR IGNORE INTO project_storage_layout VALUES(?,?,?,?)').bind(occupied?.id??id,f.key,f.folder.name,f.folder.id)),
      auditStatement(env,user.sub,'project.cheatguys.linked',occupied?.id??id)
    ]);return response((await studioProjects(env)).find((p:any)=>p.id===(occupied?.id??id)));
  }
  if(path==='/v1/admin/project-storage/preview'){
    let drive:DriveFolders|undefined;
    const spec=body.applyTemplate===true
      ?await existingTemplate(env,body.id,drive=new DriveFolders(await driveAccess(env,http),http))
      :storageSpec({...body,preserveLayout:false});
    const project=await env.DB.prepare("SELECT drive_folder_id FROM projects WHERE id=?").bind(spec.id).first<{drive_folder_id:string|null}>();
    if(await env.DB.prepare('SELECT id FROM projects WHERE lower(trim(name))=lower(?) AND id!=?').bind(spec.name,spec.id).first())throw new ApiError(409,'project_name_taken');
    if(project?.drive_folder_id&&(spec.mode!=='existing'||spec.parentId!==project.drive_folder_id))throw new ApiError(409,'project_root_immutable');
    if(spec.mode==='existing'&&await env.DB.prepare('SELECT id FROM projects WHERE drive_folder_id=? AND id!=?').bind(spec.parentId,spec.id).first())throw new ApiError(409,'folder_already_linked');
    drive??=new DriveFolders(await driveAccess(env,http),http);
    const parent=await drive.folder(spec.parentId);
    if(spec.mode==='new'&&await drive.match(parent.id,spec.rootName))throw new ApiError(409,'choose_existing_folder');
    const steps:Step[]=[{path:'',id:spec.mode==='existing'?parent.id:null,name:spec.mode==='existing'?parent.name:spec.rootName,exists:spec.mode==='existing'}];
    const paths=[...new Set(spec.folders.flatMap(f=>ancestors(f.path)))].sort((a,b)=>a.split('/').length-b.split('/').length||a.localeCompare(b));
    for(const p of paths){const parentPath=p.includes('/')?p.slice(0,p.lastIndexOf('/')):'';const parentStep=steps.find(s=>s.path===parentPath)!;const n=p.split('/').at(-1)!;const match=parentStep.id?await drive.match(parentStep.id,n):null;steps.push({path:p,id:match?.id??null,name:match?.name??n,exists:!!match});}
    const planId=crypto.randomUUID();const preview:Preview={planId,projectId:spec.id,projectName:spec.name,rootName:steps[0]!.name,steps};
    await env.DB.batch([env.DB.prepare("DELETE FROM project_storage_plans WHERE expires_at<=? AND completed=0 AND project_id NOT IN (SELECT id FROM projects WHERE storage_state='configuring')").bind(now()),env.DB.prepare('INSERT INTO project_storage_plans VALUES(?,?,?,?,?,?,0,0)').bind(planId,user.sub,spec.id,JSON.stringify(spec),JSON.stringify(preview),now()+1800)]);
    return response(preview);
  }
  if(path==='/v1/admin/project-storage/resume'){
    if(!uuid(body.projectId))throw new ApiError(400,'invalid_storage_plan');
    const pending=await env.DB.prepare("SELECT s.* FROM project_storage_plans s JOIN projects p ON p.id=s.project_id WHERE p.id=? AND p.storage_state='configuring' AND s.completed=0 ORDER BY s.expires_at DESC LIMIT 1").bind(body.projectId).first<{spec_json:string;preview_json:string}>();
    if(!pending)throw new ApiError(409,'storage_plan_expired');
    const id=crypto.randomUUID(),preview=JSON.parse(pending.preview_json) as Preview;preview.planId=id;
    await env.DB.prepare('INSERT INTO project_storage_plans VALUES(?,?,?,?,?,?,0,0)').bind(id,user.sub,body.projectId,pending.spec_json,JSON.stringify(preview),now()+1800).run();return response(preview);
  }
  if(path==='/v1/admin/project-storage/commit'){
    if(typeof body.planId!=='string')throw new ApiError(400,'invalid_storage_plan');
    const plan=await env.DB.prepare('SELECT * FROM project_storage_plans WHERE id=? AND actor_sub=?').bind(body.planId,user.sub).first<{project_id:string;spec_json:string;preview_json:string;expires_at:number;completed:number;progress_index:number}>();
    if(!plan||(!plan.completed&&plan.expires_at<=now()))throw new ApiError(409,'storage_plan_expired');
    if(plan.completed)return response((await studioProjects(env)).find((p:any)=>p.id===plan.project_id));
    const spec=storageSpec(JSON.parse(plan.spec_json)),preview=JSON.parse(plan.preview_json) as Preview;
    const lock=await env.DB.prepare('INSERT INTO project_storage_leases VALUES(?,?,?) ON CONFLICT(project_id) DO UPDATE SET owner=excluded.owner,expires_at=excluded.expires_at WHERE project_storage_leases.expires_at<=? RETURNING owner').bind(spec.id,body.planId,now()+900,now()).first();
    if(!lock)throw new ApiError(409,'project_storage_busy');
    try{
      const prior=await env.DB.prepare('SELECT drive_folder_id FROM projects WHERE id=?').bind(spec.id).first<{drive_folder_id:string|null}>();
      if(await env.DB.prepare('SELECT id FROM projects WHERE lower(trim(name))=lower(?) AND id!=?').bind(spec.name,spec.id).first())throw new ApiError(409,'project_name_taken');
      if(prior?.drive_folder_id&&(spec.mode!=='existing'||spec.parentId!==prior.drive_folder_id))throw new ApiError(409,'project_root_immutable');
      if(!prior)await env.DB.prepare("INSERT INTO projects(id,name,storage_state) VALUES(?,?,'configuring')").bind(spec.id,spec.name).run();
      const ownRoot=await env.DB.prepare('SELECT root_key FROM project_storage_roots WHERE project_id=?').bind(spec.id).first<{root_key:string}>();
      const rootKey=spec.mode==='existing'?(prior?.drive_folder_id===spec.parentId&&ownRoot?ownRoot.root_key:'id:'+spec.parentId):'new:'+spec.parentId+':'+spec.rootName.toLowerCase();
      if(ownRoot&&ownRoot.root_key!==rootKey){if(await env.DB.prepare("SELECT drive_id FROM project_storage_folders WHERE project_id=? AND path=''").bind(spec.id).first())throw new ApiError(409,'project_root_immutable');await env.DB.prepare('DELETE FROM project_storage_roots WHERE project_id=?').bind(spec.id).run();}
      await env.DB.prepare('INSERT OR IGNORE INTO project_storage_roots VALUES(?,?)').bind(rootKey,spec.id).run();
      const claimed=await env.DB.prepare('SELECT project_id FROM project_storage_roots WHERE root_key=?').bind(rootKey).first<{project_id:string}>();
      if(claimed?.project_id!==spec.id)throw new ApiError(409,'folder_already_linked');
      await env.DB.prepare("UPDATE projects SET storage_state='configuring' WHERE id=? AND drive_folder_id IS NULL AND storage_state!='configuring'").bind(spec.id).run();
      const drive=new DriveFolders(await driveAccess(env,http),http);const ids=new Map<string,string>();
      const ready=await env.DB.prepare("SELECT path,drive_id FROM project_storage_folders WHERE project_id=? AND state='ready'").bind(spec.id).all<{path:string;drive_id:string}>();for(const row of ready.results)ids.set(row.path,row.drive_id);
      const batch=preview.steps.slice(plan.progress_index,plan.progress_index+3);
      for(const step of batch){
        const parentPath=step.path.includes('/')?step.path.slice(0,step.path.lastIndexOf('/')):'';
        const parent=step.path===''?spec.parentId:ids.get(parentPath)!;
        let row=await env.DB.prepare('SELECT drive_id,state FROM project_storage_folders WHERE project_id=? AND path=?').bind(spec.id,step.path).first<{drive_id:string;state:string}>();
        if(!row){
          let id=step.id;
          // Preview is authoritative: newly appeared names require another review.
          if(!id&&await drive.match(parent,step.name))throw new ApiError(409,'storage_preview_changed');
          id??=await drive.generate();
          await env.DB.prepare('INSERT INTO project_storage_folders VALUES(?,?,?,?)').bind(spec.id,step.path,id,step.exists?'ready':'reserved').run();row={drive_id:id,state:step.exists?'ready':'reserved'};
        }
        let folder:Folder;
        if(row.state==='ready')folder=await drive.folder(row.drive_id);
        else{
          // A pre-generated Drive id makes retry safe after a lost HTTP response.
          try{folder=await drive.folder(row.drive_id);}catch(e){if(!(e instanceof ApiError&&e.code==='drive_folder_missing'&&e.status===404))throw e;folder=await drive.create(row.drive_id,parent,step.name);}
          await env.DB.prepare("UPDATE project_storage_folders SET state='ready' WHERE project_id=? AND path=?").bind(spec.id,step.path).run();
        }
        if(folder.name!==step.name||(step.path!==''&&!folder.parents?.includes(parent)))throw new ApiError(409,'storage_preview_changed');
        ids.set(step.path,folder.id);
      }
      const done=plan.progress_index+batch.length;await env.DB.prepare('UPDATE project_storage_plans SET progress_index=? WHERE id=?').bind(done,body.planId).run();
      if(done<preview.steps.length)return response({pending:true,planId:body.planId,completed:done,total:preview.steps.length},202);
      const layout=spec.preserveLayout
        ?spec.folders.map(f=>env.DB.prepare('INSERT OR IGNORE INTO project_storage_layout VALUES(?,?,?,?)').bind(spec.id,f.key,f.path,ids.get(f.path)!))
        :[
          env.DB.prepare("UPDATE projects SET name=?,provider='GoogleDrive',drive_folder_id=?,drive_folder_name=?,storage_state='ready' WHERE id=?").bind(spec.name,ids.get('')!,preview.rootName,spec.id),
          env.DB.prepare('DELETE FROM project_storage_layout WHERE project_id=?').bind(spec.id),
          ...spec.folders.map(f=>env.DB.prepare('INSERT INTO project_storage_layout VALUES(?,?,?,?)').bind(spec.id,f.key,f.path,ids.get(f.path)!))
        ];
      await env.DB.batch([
        ...layout,
        env.DB.prepare('UPDATE project_storage_plans SET completed=1 WHERE id=?').bind(body.planId),auditStatement(env,user.sub,'project.storage.configured',spec.id)
      ]);return response((await studioProjects(env)).find((p:any)=>p.id===spec.id));
    }finally{await env.DB.prepare('DELETE FROM project_storage_leases WHERE project_id=? AND owner=?').bind(spec.id,body.planId).run();}
  }
  return null;
}
