using CheatGuys.Script.Core;
using System.Net.Http;
using System.Text.Json;
namespace CheatGuys.Script;
internal sealed partial class StudioAccount
{
 internal Task<List<StudioMember>> Members(Guid project,CancellationToken ct=default)=>Request<List<StudioMember>>(HttpMethod.Get,$"v1/projects/{project}/members",null,ct);
 internal Task<AssignmentPage> Assignments(Guid project,CancellationToken ct=default)=>Request<AssignmentPage>(HttpMethod.Get,$"v1/projects/{project}/assignments?mine=1",null,ct);
 internal async Task<UsagePage> Usage(Guid project,int season,SeasonCursor? cursor,CancellationToken ct)
 {
  try{return await Request<UsagePage>(HttpMethod.Post,$"v1/projects/{project}/season/usage",new{season,cursor},ct);}
  catch(WorkflowApiException ex) when(ex.Status==404&&ex.Code=="not_found"){throw new System.IO.IOException("Estadísticas de temporada no disponibles.");}
  catch(WorkflowApiException ex) when(ex.Status==403){throw new System.IO.IOException("Acceso denegado a esta producción.");}
 }
 internal Task<SeasonPage> SeasonSearch(Guid project,SeasonQuery query,SeasonCursor? cursor,CancellationToken ct=default)=>Request<SeasonPage>(HttpMethod.Post,$"v1/projects/{project}/season/search",query.Body(cursor),ct);
 public SceneReviews Reviews(Guid project,Guid document)=>new(async body=>{
  try{return await Request<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/documents/{document}/workflow/reviews",body,CancellationToken.None);}
  catch(WorkflowApiException ex) when(ex.Status==400&&ex.Code=="invalid_review_action"&&
   JsonSerializer.SerializeToElement(body).GetProperty("action").GetString()=="impact"){
   throw new System.IO.IOException("Impacto de producción no disponible en este servidor.");
  }
 });
 internal Task<WorkflowRollout> NewChapterPolicy(string project,CancellationToken ct)=>Request<WorkflowRollout>(HttpMethod.Get,$"v1/admin/projects/{project}/workflow-rollout",null,ct);
 internal Task<WorkflowRollout> SetNewChapterPolicy(string project,bool enabled,CancellationToken ct)=>Request<WorkflowRollout>(HttpMethod.Post,$"v1/admin/projects/{project}/workflow-rollout",new {newDocuments=enabled},ct);
 internal Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct)=>Request<DeliveryReviewSource>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/delivery/review",null,ct);
 internal Task<ProductionDeliveryStatus> Delivery(Guid project,Guid document,CancellationToken ct=default)=>Request<ProductionDeliveryStatus>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/delivery",null,ct);
 internal async Task PublishDelivery(Guid project,Guid document,WorkflowSnapshot basis,CancellationToken ct=default)=>await Request<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/documents/{document}/delivery/publish",new{expectedWorkflowVersion=basis.Version,expectedRevision=basis.Revision,expectedHash=basis.Hash},ct);
 internal async Task<byte[]> DownloadDelivery(Guid project,Guid document,ProductionDelivery receipt,string format,CancellationToken ct=default){if(format is not ("word" or "pdf" or "markdown"))throw new ArgumentException("Formato inválido.");var session=await Session()??throw new StudioSessionExpiredException();using var request=new HttpRequestMessage(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/delivery/{format}?receipt={Uri.EscapeDataString(receipt.Id)}");request.Headers.Authorization=new("Bearer",session.Session);using var response=await _http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);if(!response.IsSuccessStatusCode)throw new System.IO.IOException("La entrega cambió o no está disponible. Actualiza antes de descargar.");using var output=new System.IO.MemoryStream();await using var stream=await response.Content.ReadAsStreamAsync(ct);var buffer=new byte[65536];int n;while((n=await stream.ReadAsync(buffer,ct))>0){if(output.Length+n>24*1024*1024)throw new System.IO.IOException("Entrega demasiado grande.");output.Write(buffer,0,n);}if(!ReferenceEquals(session,_session))throw new OperationCanceledException("La cuenta cambió.");var bytes=output.ToArray();receipt.Verify(format,bytes);return bytes;}
 internal async Task<ScriptProject> CurrentScript(Guid project,Guid document){var row=(await ApiDocuments(project,CancellationToken.None)).Single(r=>r.Document_id==document.ToString());var bytes=await ApiDownload(row,"cgs",CancellationToken.None);if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant()!=row.Hash)throw new System.IO.IOException("La revisión oficial no coincide con su huella.");var result=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes));if(result.Id!=document||result.Identity?.ProjectId!=project)throw new System.IO.IOException("La revisión pertenece a otro capítulo.");return result;}
 internal Task<List<WorkflowChapter>> Production(CancellationToken ct=default)=>Request<List<WorkflowChapter>>(HttpMethod.Get,"v1/production",null,ct);
 internal Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default)=>Request<List<WorkflowInboxItem>>(HttpMethod.Get,"v1/production/requests",null,ct);
 internal Task<WorkflowSnapshot> Workflow(Guid project,Guid document,CancellationToken ct=default)=>Request<WorkflowSnapshot>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/workflow",null,ct);
 internal Task<List<WorkflowRequest>> WorkflowRequests(Guid project,Guid document,CancellationToken ct=default)=>Request<List<WorkflowRequest>>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/workflow/requests",null,ct);
 internal Task<List<WorkflowPerson>> WorkflowEditors(Guid project,CancellationToken ct=default)=>Request<List<WorkflowPerson>>(HttpMethod.Get,$"v1/projects/{project}/workflow-editors",null,ct);
 internal Task<JsonElement> WorkflowEvents(Guid project,Guid document,CancellationToken ct=default)=>Request<JsonElement>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/workflow/events",null,ct);
 internal Task<JsonElement> ChangeWorkflow(Guid project,Guid document,string action,WorkflowMutation command,CancellationToken ct=default)=>Request<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/documents/{document}/workflow/{action}",command,ct);
}
internal sealed class WorkflowApiException(int status,string code):System.IO.IOException(WorkflowMessages.Describe(code)){internal int Status=>status;internal string Code=>code;}
internal sealed class DesktopWorkflowService(StudioAccount account,string sub):IWorkflowService
{
 public string UserSub=>sub;
 public Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct=default)=>account.ReviewDelivery(project,document,ct);
 public Task<ProductionDeliveryStatus> Delivery(string project,string document,CancellationToken ct=default)=>account.Delivery(Guid.Parse(project),Guid.Parse(document),ct);
 public Task PublishDelivery(string project,string document,WorkflowSnapshot basis,CancellationToken ct=default)=>account.PublishDelivery(Guid.Parse(project),Guid.Parse(document),basis,ct);
 public Task<byte[]> DownloadDelivery(string project,string document,ProductionDelivery receipt,string format,CancellationToken ct=default)=>account.DownloadDelivery(Guid.Parse(project),Guid.Parse(document),receipt,format,ct);
 public Task<List<WorkflowChapter>> Production(CancellationToken ct=default)=>account.Production(ct);
 public Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default)=>account.ProductionRequests(ct);
 public Task<WorkflowSnapshot> Workflow(string project,string document,CancellationToken ct=default)=>account.Workflow(Guid.Parse(project),Guid.Parse(document),ct);
 public Task<List<WorkflowRequest>> WorkflowRequests(string project,string document,CancellationToken ct=default)=>account.WorkflowRequests(Guid.Parse(project),Guid.Parse(document),ct);
 public Task<List<WorkflowPerson>> WorkflowEditors(string project,CancellationToken ct=default)=>account.WorkflowEditors(Guid.Parse(project),ct);
 public Task<JsonElement> WorkflowEvents(string project,string document,CancellationToken ct=default)=>account.WorkflowEvents(Guid.Parse(project),Guid.Parse(document),ct);
 public Task<JsonElement> ChangeWorkflow(string project,string document,string action,WorkflowMutation command,CancellationToken ct=default)=>account.ChangeWorkflow(Guid.Parse(project),Guid.Parse(document),action,command,ct);
}
