using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 WorkflowSnapshot? documentWorkflow;string? documentWorkflowOwner;Button? workflowBadge;
 string WorkflowOwner=>api.Session?.User.Sub??"";
 bool WorkflowCanEdit=>workspace.Document?.Identity?.ProjectId==null||documentWorkflowOwner==WorkflowOwner&&documentWorkflow?.Capabilities.Edit==true;
 bool WorkflowCanComment=>workspace.Document?.Identity?.ProjectId!=null&&documentWorkflowOwner==WorkflowOwner&&documentWorkflow?.Capabilities.Comment==true;
 void LoadCachedWorkflow(){documentWorkflow=null;documentWorkflowOwner=WorkflowOwner;if(workspace.Document?.Identity?.ProjectId is Guid project&&WorkflowOwner.Length>0)documentWorkflow=WorkflowCache.Read(workspace.PathFor(Doc.Id)+".workflow.json",WorkflowOwner,project,Doc.Id);}
 void RememberWorkflow(WorkflowSnapshot value){if(workspace.Document?.Identity?.ProjectId is not Guid project||WorkflowOwner.Length==0)return;var before=System.Text.Json.JsonSerializer.Serialize(documentWorkflow);var same=documentWorkflowOwner==WorkflowOwner&&before==System.Text.Json.JsonSerializer.Serialize(value);documentWorkflow=value;documentWorkflowOwner=WorkflowOwner;if(!same||!File.Exists(workspace.PathFor(Doc.Id)+".workflow.json"))WorkflowCache.Save(workspace.PathFor(Doc.Id)+".workflow.json",WorkflowOwner,project,Doc.Id,value);if(activeEditor!=null)activeEditor.IsReadOnly=!CanEdit;if(workflowBadge!=null){workflowBadge.Text=WorkflowBadgeText();PaintBadge();}if(!same)PermissionsChanged();}
 void PaintBadge()=>workflowBadge?.Paint(Microsoft.Maui.Controls.Button.TextColorProperty,StudioPaint.Stage(documentWorkflow?.Workflow?.Label)??Ink);
 string WorkflowBadgeText()=>documentWorkflow==null?"Etapa y permisos":(documentWorkflow.Workflow?.Label??"Sin incorporar")+" · "+documentWorkflow.AccessLabel;
 async Task RefreshDocumentWorkflow(){if(workspace.Document?.Identity?.ProjectId is not Guid project||!api.HasSession)return;var owner=WorkflowOwner;var id=Doc.Id;try{var value=await WorkflowService.Workflow(project.ToString(),id.ToString());if(workspace.Document?.Id==id&&WorkflowOwner==owner)RememberWorkflow(value);}catch(Exception ex)when(ex is IOException or HttpRequestException){if(workspace.Document?.Id==id)saveLabel.Text="Sin conexión de producción · copia local conservada";}}
 View WorkflowBadgeView(){workflowBadge=Button(WorkflowBadgeText(),async()=>{if(workspace.Document?.Identity?.ProjectId is not Guid project)return;await RefreshDocumentWorkflow();await WorkflowDetailPage(new(project.ToString(),"Producción del estudio",Doc.Id.ToString(),Doc.Title,Doc.Season,Doc.Episode,documentWorkflow?.Workflow?.Stage,documentWorkflow?.Version??0,documentWorkflow?.Revision??0,documentWorkflow?.Hash??"",documentWorkflow?.Workflow?.Editors.ToArray()??[]));});workflowBadge.FontSize=11;workflowBadge.Padding=new Thickness(6,0);workflowBadge.MinimumHeightRequest=40;PaintBadge();return workflowBadge;}
}
