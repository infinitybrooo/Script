using System.Text.Json;
namespace CheatGuys.Script.Core;
public sealed record WorkflowInboxItem(WorkflowChapter Chapter,WorkflowRequest Request);
public interface IWorkflowService
{
 string UserSub{get;}
 Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct=default);
 Task<ProductionDeliveryStatus> Delivery(string project,string document,CancellationToken ct=default)=>Task.FromResult(new ProductionDeliveryStatus(null,false,null,[]));
 Task PublishDelivery(string project,string document,WorkflowSnapshot basis,CancellationToken ct=default)=>throw new NotSupportedException();
 Task<byte[]> DownloadDelivery(string project,string document,ProductionDelivery receipt,string format,CancellationToken ct=default)=>throw new NotSupportedException();
 Task<List<WorkflowChapter>> Production(CancellationToken ct=default);
 Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default);
 Task<WorkflowSnapshot> Workflow(string project,string document,CancellationToken ct=default);
 Task<List<WorkflowRequest>> WorkflowRequests(string project,string document,CancellationToken ct=default);
 Task<List<WorkflowPerson>> WorkflowEditors(string project,CancellationToken ct=default);
 Task<JsonElement> WorkflowEvents(string project,string document,CancellationToken ct=default);
 Task<JsonElement> ChangeWorkflow(string project,string document,string action,WorkflowMutation command,CancellationToken ct=default);
}
