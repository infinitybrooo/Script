using CheatGuys.Script.Core;
using System.Net.Http.Json;
using System.Text.Json;
namespace InfinityScript.Client;
public sealed partial class StudioClient:IWorkflowService
{
 public Task<WorkflowRollout> NewChapterPolicy(string project,CancellationToken ct=default)=>JsonRequest<WorkflowRollout>(HttpMethod.Get,$"v1/admin/projects/{project}/workflow-rollout",ct:ct);
 public Task<WorkflowRollout> SetNewChapterPolicy(string project,bool enabled,CancellationToken ct=default)=>JsonRequest<WorkflowRollout>(HttpMethod.Post,$"v1/admin/projects/{project}/workflow-rollout",new {newDocuments=enabled},ct);
 public Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct=default)=>JsonRequest<DeliveryReviewSource>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/delivery/review",ct:ct);
 public Task<ProductionDeliveryStatus> Delivery(string project,string document,CancellationToken ct=default)=>JsonRequest<ProductionDeliveryStatus>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/delivery",ct:ct);
 public async Task PublishDelivery(string project,string document,WorkflowSnapshot basis,CancellationToken ct=default)=>await JsonRequest<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/documents/{document}/delivery/publish",new{expectedWorkflowVersion=basis.Version,expectedRevision=basis.Revision,expectedHash=basis.Hash},ct);
 public async Task<byte[]> DownloadDelivery(string project,string document,ProductionDelivery receipt,string format,CancellationToken ct=default){if(format is not ("word" or "pdf" or "markdown"))throw new ArgumentException("Formato de entrega inválido.");using var response=await Send(new(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/delivery/{format}?receipt={Uri.EscapeDataString(receipt.Id)}"),ct);await using var stream=await response.Content.ReadAsStreamAsync(ct);using var data=new MemoryStream();var buffer=new byte[65536];int n;while((n=await stream.ReadAsync(buffer,ct))>0){if(data.Length+n>24*1024*1024)throw new IOException("Entrega demasiado grande.");data.Write(buffer,0,n);}var bytes=data.ToArray();receipt.Verify(format,bytes);return bytes;}
 public string UserSub=>Session?.User.Sub??"";
 public Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default)=>JsonRequest<List<WorkflowInboxItem>>(HttpMethod.Get,"v1/production/requests",ct:ct);
 public Task<List<WorkflowChapter>> Production(CancellationToken ct=default)=>JsonRequest<List<WorkflowChapter>>(HttpMethod.Get,"v1/production",ct:ct);
 public Task<WorkflowSnapshot> Workflow(string project,string document,CancellationToken ct=default)=>JsonRequest<WorkflowSnapshot>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/workflow",ct:ct);
 public Task<List<WorkflowRequest>> WorkflowRequests(string project,string document,CancellationToken ct=default)=>JsonRequest<List<WorkflowRequest>>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/workflow/requests",ct:ct);
 public Task<List<WorkflowPerson>> WorkflowEditors(string project,CancellationToken ct=default)=>JsonRequest<List<WorkflowPerson>>(HttpMethod.Get,$"v1/projects/{project}/workflow-editors",ct:ct);
 public Task<JsonElement> WorkflowEvents(string project,string document,CancellationToken ct=default)=>JsonRequest<JsonElement>(HttpMethod.Get,$"v1/projects/{project}/documents/{document}/workflow/events",ct:ct);
 public Task<JsonElement> ChangeWorkflow(string project,string document,string action,WorkflowMutation command,CancellationToken ct=default)=>JsonRequest<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/documents/{document}/workflow/{action}",command,ct);
 public Task<List<StudioMember>> Members(Guid project,CancellationToken ct=default)=>JsonRequest<List<StudioMember>>(HttpMethod.Get,$"v1/projects/{project}/members",ct:ct);
 public Task<AssignmentPage> Assignments(Guid project,CancellationToken ct=default)=>JsonRequest<AssignmentPage>(HttpMethod.Get,$"v1/projects/{project}/assignments?mine=1",ct:ct);
 public async Task<UsagePage> Usage(Guid project,int season,SeasonCursor? cursor,CancellationToken ct)
 {
  try{return await JsonRequest<UsagePage>(HttpMethod.Post,$"v1/projects/{project}/season/usage",new{season,cursor},ct);}
  catch(StudioApiException ex) when(ex.Status==404&&ex.Code=="not_found"){throw new System.IO.IOException("Estadísticas de temporada no disponibles.");}
  catch(StudioApiException ex) when(ex.Status==403){throw new System.IO.IOException("Acceso denegado a esta producción.");}
 }
 public Task<SeasonPage> SeasonSearch(Guid project,SeasonQuery query,SeasonCursor? cursor,CancellationToken ct=default)=>JsonRequest<SeasonPage>(HttpMethod.Post,$"v1/projects/{project}/season/search",query.Body(cursor),ct);
 public SceneReviews Reviews(Guid project,Guid document)=>new(async body=>{
  try{return await JsonRequest<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/documents/{document}/workflow/reviews",body);}
  catch(StudioApiException ex) when(ex.Status==400&&ex.Code=="invalid_review_action"&&
   JsonSerializer.SerializeToElement(body).GetProperty("action").GetString()=="impact"){
   throw new System.IO.IOException("Impacto de producción no disponible en este servidor.");
  }
 });
}
