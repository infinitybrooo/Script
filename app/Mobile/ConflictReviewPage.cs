using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 async Task ReviewConflict()
 {
  var source=live;if(source?.Ready!=true||workspace.Document==null)return;
  var documentId=Doc.Id;var review=source.Review(Doc);var choices=new Dictionary<string,bool>();var page=Sheet("Comparar versiones");var body=Stack(Text(Doc.Title,25,bold:true),Text($"{review.Differences.Count} diferencias. Se respaldan ambas versiones antes de elegir.",14,Muted));body.Padding=20;
  foreach(var diff in review.Differences){var picker=new Picker{Title="Elegir versión",TextColor=Ink,ItemsSource=new[]{"Conservar local","Conservar compartida"}};picker.SelectedIndexChanged+=(_,_)=>{if(picker.SelectedIndex>=0)choices[diff.Key]=picker.SelectedIndex==0;};body.Add(Panel(Stack(Text(diff.Label,13,Accent),Text("BASE ANTERIOR",11,Muted),Text(diff.Base??"No disponible para este cambio antiguo",13,Muted),Text("EN ESTE DISPOSITIVO",11,Muted),Text(diff.Local,15),Text("COMPARTIDA EN EL ESTUDIO",11,Muted),Text(diff.Shared,15),picker)));}
  var message=Text("Elegir la local enviará una propuesta con control de revisión; no sobrescribe sin comprobar.",13,Muted);body.Add(message);
  async Task Choose(){if(!await publishing.WaitAsync(0)){message.Text="Espera a que termine el guardado actual y vuelve a intentarlo.";return;}await receiveGate.WaitAsync();try{
    if(live!=source||workspace.Document?.Id!=documentId||!review.IsCurrent(Doc,source.RemoteValues()))throw new IOException("Las versiones cambiaron. Cierra esta comparación y ábrela de nuevo.");
    var resolved=SelectiveResolution.Build(Doc,source.RemoteValues(),review,choices);var remote=SharedScript.Apply(Doc,source.RemoteValues());var folder=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery");var stamp=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+documentId;
    ProjectStore.Save(System.IO.Path.Combine(folder,stamp+"-local.cgs.json"),Doc);ProjectStore.Save(System.IO.Path.Combine(folder,stamp+"-shared.cgs.json"),remote);
    var before=ProjectCodec.Clone(Doc);workspace.ReplaceRemote(resolved);source.Resolve(before,review,choices);File.WriteAllText(workspace.PathFor(documentId)+".pending","Resolución pendiente de confirmación");MarkDriveChanged();
    File.Delete(workspace.PathFor(documentId)+".conflict");File.Delete(PendingDriveQueue.StatePath(workspace.PathFor(documentId)));TrackPendingDrive();RefreshSaveIndicator();RenderEditor();await Navigation.PopAsync();
   }catch(Exception ex)when(ex is IOException or InvalidDataException){message.Text=ex.Message;}finally{receiveGate.Release();publishing.Release();}}
  body.Add(Button("Respaldar y aplicar selección",Choose,true));body.Add(Button("Cancelar",async()=>await Navigation.PopAsync()));page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
}
