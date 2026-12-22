using StudioProject=InfinityScript.Client.StudioProject;

using CheatGuys.Script.Core;

using InfinityScript.Client;

using System.Text.Json;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage

{

 CancellationTokenSource? login;

 static readonly SemaphoreSlim publishing=new(1);

 readonly SemaphoreSlim resumingSync=new(1);
 public async Task ResumeSync(){if(!await resumingSync.WaitAsync(0))return;try{if(api.HasSession){await RefreshStudioAccess();await SyncCharacterImages();if(await RefreshDocumentCast()&&route=="editor")RefreshEditor();}if(workspace.Document?.Identity?.ProjectId!=null&&api.HasSession&&workspace.Remote(Doc.Id)!=null){if(live?.Ready!=true)await ConnectLive();for(var i=0;i<50&&live?.Ready!=true;i++)await Task.Delay(100);await AutoPublish(true);}}catch(StudioApiException ex)when(ex.Status==401){SessionEnded();}catch{saveLabel.Text="Sin conexión · copia local conservada";}finally{resumingSync.Release();}}


 async Task Recovery()
 {
  var folder=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery");
  var page=Sheet("Copias de recuperación");
  var body=Stack(Text("Versiones conservadas",26,bold:true));
  body.Padding=20;
  foreach(var copy in RecoveryCopies.List(folder)){
   if(copy.Error!=null){
    body.Add(Text("Copia ilegible · "+System.IO.Path.GetFileName(copy.Path),15,Muted));
    continue;
   }
   var label=copy.Title+" · "+File.GetLastWriteTime(copy.Path).ToString("g");
   body.Add(Button(label,async()=>{
    var choice=await AskChoice("Copia de recuperación","Cancelar",null,"Compartir editable","Abrir como guion independiente");
    if(choice=="Compartir editable")await Share.RequestAsync(new ShareFileRequest{File=new ShareFile(copy.Path)});
    if(choice!="Abrir como guion independiente")return;
    var doc=ProjectStore.Read(copy.Path);
    doc.Id=Guid.NewGuid();doc.Identity=null;
    if(!await Open(doc))return;
    Flush();await Navigation.PopToRootAsync();
   }));
  }
  if(body.Children.Count==1)body.Add(Text("No hay copias de recuperación.",16,Muted));
  page.Body=Scroll(body);await Navigation.PushAsync(page);
 }

 async Task Publish(){if(!await publishing.WaitAsync(0))return;try{await PublishCore();}finally{publishing.Release();}}

 async Task PublishCore(){if(workspace.Document==null)return;if(!api.HasSession){await Account();return;}if(Doc.Identity?.ProjectId==null){var rows=await api.Projects();var names=ChoiceLabels.Unique(rows,r=>r.Name,r=>r.Id,"proyecto");var i=await AskChoiceIndex("Proyecto de destino","Cancelar",null,names);if(i<0)return;var categories=Enum.GetValues<ScriptCategory>();string[] labels=["Episodio","Minisodio","Especial","Sin numerar","Película"];var category=await AskChoice("Tipo de guion","Cancelar",null,labels);var ci=Array.IndexOf(labels,category);if(ci<0)return;Changed(p=>p.Identity=new(){ProjectId=Guid.Parse(rows[i].Id),Category=categories[ci],Season=p.Season,Episode=p.Episode});}

 var author=PendingDriveQueue.RequireAuthor(workspace.PathFor(Doc.Id),api.Session!.User.Sub);await SaveLocal();if(workspace.Remote(Doc.Id)!=null){if(live==null||!live.Ready){await ConnectLive();for(var n=0;n<100&&live?.Ready!=true;n++)await Task.Delay(100);if(live?.Ready!=true)throw new IOException("No se pudo confirmar el estado compartido. Tu copia local se conserva.");}await FlushLive();if(live.Pending||live.Conflict||live.Rejection!=null)throw new IOException("Hay operaciones colaborativas pendientes o un conflicto. La copia local se conserva; reconecta y resuelve antes de publicar.");}

 var state=DriveState(Doc);var stamp=state.Current;var snapshot=workspace.Snapshot();var link=live;saveLabel.Text="Enviando al Drive del estudio…";var settled=link?.Ready==true&&!link.Pending&&!link.Conflict;var version=link?.WorkflowVersion??documentWorkflow?.Version;var cast=PublicationCast(snapshot);var row=await Task.Run(()=>api.Publish(snapshot,workspace.Remote(snapshot.Id)?.Hash,settled?link!.Fingerprint(snapshot):null,workflowVersion:version,cast:cast,expectedSub:author));workspace.RememberRemote(snapshot.Id,row);state.Confirm(stamp,row.Updated_at>0?DateTimeOffset.FromUnixTimeSeconds(row.Updated_at):DateTimeOffset.UtcNow);if(workspace.Document?.Id!=snapshot.Id)return;if(state.Pending){saveLabel.Text="Drive recibió una revisión anterior · hay cambios locales nuevos";return;}File.Delete(workspace.PathFor(Doc.Id)+".pending");File.Delete(workspace.PathFor(Doc.Id)+".conflict");PendingDriveQueue.Complete(workspace.PathFor(Doc.Id));RefreshSaveIndicator();if(live==null)await ConnectLive();RefreshSaveIndicator();}

}
