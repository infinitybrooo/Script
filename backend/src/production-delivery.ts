import {DELIVERY_EXPORTER,DELIVERY_PROFILE} from './production-export';
import {ApiError,hash,projectRole,jsonBody} from './security';
import {response,type User} from './administration';
export type DeliveryRow={project_id:string;document_id:string;delivery_key:string;workflow_version:number;content_revision:number;cgs_hash:string;fingerprint:string;profile:string;exporter:string;cgs_id:string;word_id:string;pdf_id:string;markdown_id:string;word_hash:string;pdf_hash:string;markdown_hash:string;actor_sub:string;created_at:number;permit_token:string};
type View={workflow:{stage:string;version:number}|null;revision:number};
export function deliveryReceipt(row:DeliveryRow){return {id:row.delivery_key,workflowVersion:row.workflow_version,revision:row.content_revision,hash:row.cgs_hash,fingerprint:row.fingerprint,profile:row.profile,exporter:row.exporter,at:row.created_at,author:row.actor_sub,files:{cgs:{id:row.cgs_id,sha256:row.cgs_hash},word:{id:row.word_id,sha256:row.word_hash},pdf:{id:row.pdf_id,sha256:row.pdf_hash},markdown:{id:row.markdown_id,sha256:row.markdown_hash}}};}
export async function currentDelivery(env:Env,project:string,document:string,view:View,cgsHash:string){
 if(view.workflow?.stage!=='final')return null;
 return env.DB.prepare('SELECT * FROM production_deliveries WHERE project_id=? AND document_id=? AND workflow_version=? AND content_revision=? AND cgs_hash=? AND profile=? AND exporter=? ORDER BY created_at DESC LIMIT 1').bind(project,document,view.workflow.version,view.revision,cgsHash,DELIVERY_PROFILE,DELIVERY_EXPORTER).first<DeliveryRow>();
}
export async function productionDelivery(request:Request,env:Env,user:User,path:string,http:typeof fetch):Promise<Response|null>{
 const route=/^\/v1\/projects\/([a-f0-9-]{36})\/documents\/([a-f0-9-]{36})\/delivery(?:\/(word|pdf|markdown|publish|review))?$/.exec(path);if(!route)return null;if(request.method!=='GET'&&!(request.method==='POST'&&route[3]==='publish'))throw new ApiError(405,'method_not_allowed');
 const [,project,document,format]=route;const access=await env.DB.prepare('SELECT pp.role FROM projects p LEFT JOIN project_permissions pp ON pp.project_id=p.id AND pp.user_sub=? WHERE p.id=?').bind(user.sub,project).first<{role:import('./security').Role|null}>();if(!access||!projectRole(user.role,access.role))throw new ApiError(403,'project_not_authorized');
 if(format==='review'){
  if(user.role!=='administrator')throw new ApiError(403,'administrator_required');
  const {deliveryReviewSource}=await import('./mcp');
  return response(await deliveryReviewSource(env,user,request.headers.get('Authorization')!.slice(7),project!,document!,http));
 }
 const published=await env.DB.prepare('SELECT hash FROM api_documents WHERE project_id=? AND document_id=?').bind(project,document).first<{hash:string}>();if(!published)throw new ApiError(404,'document_missing');
 const member={sub:user.sub,name:user.display_name,project:project!,document:document!,sessionHash:await hash(request.headers.get('Authorization')!.slice(7))},view=await env.SCRIPT_ROOMS.getByName(project+':'+document).workflowView(member);
 if(format==='publish'){
  if(user.role!=='administrator')throw new ApiError(403,'administrator_required');const body=await jsonBody(request,4096);if(!Number.isSafeInteger(body.expectedWorkflowVersion)||!Number.isSafeInteger(body.expectedRevision)||typeof body.expectedHash!=='string')throw new ApiError(400,'invalid_delivery_basis');
  const {publishCurrentDelivery}=await import('./mcp');return response(await publishCurrentDelivery(env,user,request.headers.get('Authorization')!.slice(7),project!,document!,{version:body.expectedWorkflowVersion as number,revision:body.expectedRevision as number,hash:body.expectedHash},http));
 }
 const row=await currentDelivery(env,project!,document!,view,published.hash);
 if(!format){const previous=(await env.DB.prepare('SELECT * FROM production_deliveries WHERE project_id=? AND document_id=? ORDER BY created_at DESC,workflow_version DESC LIMIT 20').bind(project,document).all<DeliveryRow>()).results;return response({current:row?deliveryReceipt(row):null,pending:view.workflow?.stage==='final'&&!row,stage:view.workflow?.stage??null,history:previous.map(deliveryReceipt)});}
 if(!row)throw new ApiError(409,'delivery_not_current');const wanted=new URL(request.url).searchParams.get('receipt');if(wanted&&wanted!==row.delivery_key)throw new ApiError(409,'delivery_not_current');
 const asset=format==='word'?{id:row.word_id,digest:row.word_hash,mime:'application/vnd.openxmlformats-officedocument.wordprocessingml.document',extension:'docx'}:format==='pdf'?{id:row.pdf_id,digest:row.pdf_hash,mime:'application/pdf',extension:'pdf'}:{id:row.markdown_id,digest:row.markdown_hash,mime:'text/markdown; charset=utf-8',extension:'md'};
 const {driveAccess}=await import('./drive');const token=await driveAccess(env,http),file=await http('https://www.googleapis.com/drive/v3/files/'+asset.id+'?alt=media',{headers:{Authorization:'Bearer '+token}});if(!file.ok)throw new ApiError(502,'drive_unavailable');
 // Immutable bytes have a receipt hash; clients verify the complete download.
 return new Response(file.body,{headers:{'Content-Type':asset.mime,'Cache-Control':'private, no-store','X-Content-SHA256':asset.digest,'Content-Disposition':`attachment; filename="${document}-entrega.${asset.extension}"`}});
}
