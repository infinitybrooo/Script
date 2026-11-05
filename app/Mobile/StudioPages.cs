using StudioProject=InfinityScript.Client.StudioProject;

using CheatGuys.Script.Core;

using InfinityScript.Client;

using System.Text.Json;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage

{

 CancellationTokenSource? login;

 readonly SemaphoreSlim publishing=new(1);

 public async Task ResumeSync(){try{if(workspace.Document?.Identity?.ProjectId!=null&&api.Session!=null&&workspace.Remote(Doc.Id)!=null){if(live?.Ready!=true)await ConnectLive();for(var i=0;i<50&&live?.Ready!=true;i++)await Task.Delay(100);await AutoPublish();}}catch{saveLabel.Text="Sin conexión · copia local conservada";}}
 public async Task AutoPublish(){if(workspace.Document?.Identity?.ProjectId==null||api.Session==null||workspace.Remote(Doc.Id)==null||live?.Ready!=true||liveDocument!=Doc.Id||live.Conflict||!File.Exists(workspace.PathFor(Doc.Id)+".pending"))return;if(!await publishing.WaitAsync(0))return;var id=Doc.Id;try{Flush();await FlushLive();if(workspace.Document?.Id!=id||live!.Pending||live.Conflict)return;var snapshot=ProjectCodec.Clone(Doc);var row=await api.Publish(snapshot,workspace.Remote(id)?.Hash);workspace.RememberRemote(id,row);if(workspace.Document?.Id==id&&StudioClient.Hash(ProjectCodec.Encode(Doc))==row.Hash){File.Delete(workspace.PathFor(id)+".pending");saveLabel.Text="Guardado en Drive del estudio";}}catch(Exception ex){saveLabel.Text="Drive pendiente · copia local conservada";System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}finally{publishing.Release();}}

 async Task Recovery(){var folder=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery");var page=Sheet("Copias de recuperación");var body=Stack(Text("Versiones conservadas",26,bold:true));body.Padding=20;if(Directory.Exists(folder))foreach(var file in Directory.EnumerateFiles(folder,"*.cgs.json").OrderDescending()){var path=file;var doc=ProjectStore.Read(path);body.Add(Button(doc.Title+" · "+File.GetLastWriteTime(path).ToString("g"),async()=>{var choice=await DisplayActionSheetAsync("Copia de recuperación","Cancelar",null,"Compartir editable","Abrir como guion independiente");if(choice=="Compartir editable")await Share.RequestAsync(new ShareFileRequest{File=new ShareFile(path)});if(choice=="Abrir como guion independiente"){doc.Id=Guid.NewGuid();doc.Identity=null;Open(doc);Flush();await Navigation.PopToRootAsync();}}));}if(body.Children.Count==1)body.Add(Text("No hay copias de recuperación.",16,Muted));page.Body=Scroll(body);await Navigation.PushAsync(page);}

 async Task Publish(){if(!await publishing.WaitAsync(0))return;try{await PublishCore();}finally{publishing.Release();}}

 async Task PublishCore(){if(workspace.Document==null)return;if(api.Session==null){await Account();return;}if(Doc.Identity?.ProjectId==null){var rows=await api.Projects();var names=rows.Select(r=>r.Name).ToArray();var choice=await DisplayActionSheetAsync("Proyecto de destino","Cancelar",null,names);var i=Array.IndexOf(names,choice);if(i<0)return;var categories=Enum.GetValues<ScriptCategory>();string[] labels=["Episodio","Minisodio","Especial","Sin numerar","Película"];var category=await DisplayActionSheetAsync("Tipo de guion","Cancelar",null,labels);var ci=Array.IndexOf(labels,category);if(ci<0)return;Changed(p=>p.Identity=new(){ProjectId=Guid.Parse(rows[i].Id),Category=categories[ci],Season=p.Season,Episode=p.Episode});}

 Flush();if(workspace.Remote(Doc.Id)!=null){if(live==null||!live.Ready){await ConnectLive();for(var n=0;n<100&&live?.Ready!=true;n++)await Task.Delay(100);if(live?.Ready!=true)throw new IOException("No se pudo confirmar el estado compartido. Tu copia local se conserva.");}await FlushLive();if(live.Pending||live.Conflict)throw new IOException("Hay operaciones colaborativas pendientes o un conflicto. La copia local se conserva; reconecta y resuelve antes de publicar.");}

 var snapshot=ProjectCodec.Clone(Doc);saveLabel.Text="Enviando al Drive del estudio…";var row=await api.Publish(snapshot,workspace.Remote(Doc.Id)?.Hash);workspace.RememberRemote(Doc.Id,row);if(StudioClient.Hash(ProjectCodec.Encode(Doc))!=row.Hash){saveLabel.Text="Drive recibió una revisión anterior · hay cambios locales nuevos";return;}File.Delete(workspace.PathFor(Doc.Id)+".pending");saveLabel.Text="Guardado en Drive del estudio";if(live==null)await ConnectLive();await DisplayAlertAsync("Guardado confirmado","Se guardaron el editable y su Word en el Drive oficial. Los originales no se modificaron.","Aceptar");}

}
