using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 void AddPreview(VerticalStackLayout parent,string value){var text=Text(value,16);text.MaxLines=8;text.LineBreakMode=LineBreakMode.TailTruncation;parent.Add(text);if(value.Length>350||value.Count(c=>c=='\n')>=8){Button? toggle=null;toggle=Button("Leer texto completo",()=>{var expanded=text.MaxLines<0;text.MaxLines=expanded?8:-1;toggle!.Text=expanded?"Leer texto completo":"Mostrar menos";return Task.CompletedTask;});toggle.FontSize=12;parent.Add(toggle);}}
 async Task ReviewConflict()
 {
  var source=live;if(source?.Ready!=true||workspace.Document==null)return;
  await receiveGate.WaitAsync();receiveGate.Release();if(live!=source||workspace.Document==null)return;
  var documentId=Doc.Id;var review=source.Review(Doc);var choices=new Dictionary<string,bool>();var page=Sheet("Comparar versiones");var body=Stack(Text(Doc.Title,25,bold:true),Text("Elige qué conservar. Ambas versiones quedarán respaldadas.",13,Muted));body.Padding=20;
  var progress=Text($"0 de {review.Differences.Count} diferencias elegidas",13,Accent);var message=Text("",12,Muted);
  foreach(var diff in review.Differences){var content=Stack(Text(diff.Label,14,Accent,true));var localChoice=Button("Conservar local",()=>Task.CompletedTask);var sharedChoice=Button("Conservar compartida",()=>Task.CompletedTask);void Pick(bool local){choices[diff.Key]=local;foreach(var(choice,on) in new[]{(localChoice,local),(sharedChoice,!local)}){choice.Paint(BackgroundColorProperty,on?Accent:Raised);choice.Paint(Microsoft.Maui.Controls.Button.TextColorProperty,on?"OnAccent":Ink);}progress.Text=$"{choices.Count} de {review.Differences.Count} diferencias elegidas";message.Text="";}
   localChoice.Clicked+=(_,_)=>Pick(true);sharedChoice.Clicked+=(_,_)=>Pick(false);localChoice.Paint(BackgroundColorProperty,Raised);sharedChoice.Paint(BackgroundColorProperty,Raised);
   content.Add(Text("TU VERSIÓN",11,Muted));content.Add(localChoice);AddPreview(content,ReviewPresentation.Content(diff,true));content.Add(new BoxView{HeightRequest=1,Margin=new Thickness(0,6)}.Paint(BoxView.ColorProperty,"Line"));content.Add(Text("VERSIÓN DEL ESTUDIO",11,Muted));content.Add(sharedChoice);AddPreview(content,ReviewPresentation.Content(diff,false));
   var previous=Text(diff.Base??"La base no se guardó para este cambio antiguo.",13,Muted);previous.IsVisible=false;var toggle=Button("Ver base anterior",()=>{previous.IsVisible=!previous.IsVisible;return Task.CompletedTask;});toggle.FontSize=12;content.Add(toggle);content.Add(previous);body.Add(Panel(content));
  }
  async Task Choose(){if(!await publishing.WaitAsync(0)){message.Text="Espera a que termine el guardado actual y vuelve a intentarlo.";return;}await receiveGate.WaitAsync();try{
    if(live!=source||workspace.Document?.Id!=documentId||!review.IsCurrent(Doc,source.RemoteValues()))throw new IOException("Las versiones cambiaron. Cierra esta comparación y ábrela de nuevo.");
    var resolved=SelectiveResolution.Build(Doc,source.RemoteValues(),review,choices);var remote=SharedScript.Apply(Doc,source.RemoteValues());var folder=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery");var stamp=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+documentId;
    ProjectStore.Save(System.IO.Path.Combine(folder,stamp+"-local.cgs.json"),Doc);ProjectStore.Save(System.IO.Path.Combine(folder,stamp+"-shared.cgs.json"),remote);
    var before=ProjectCodec.Clone(Doc);workspace.ReplaceRemote(resolved);source.Resolve(before,review,choices);File.WriteAllText(workspace.PathFor(documentId)+".pending","Resolución pendiente de confirmación");MarkDriveChanged();
    File.Delete(workspace.PathFor(documentId)+".conflict");File.Delete(PendingDriveQueue.StatePath(workspace.PathFor(documentId)));TrackPendingDrive();if(workspace.Document?.Id==documentId)DriveState(Doc).Release();RefreshSaveIndicator();RenderEditor();await Navigation.PopAsync();
   }catch(Exception ex)when(ex is IOException or InvalidDataException){message.Text=ex.Message;}finally{receiveGate.Release();publishing.Release();}}
  var actions=Stack(progress,message,Button("Aplicar selección",Choose,true),Button("Cancelar",async()=>await Navigation.PopAsync()));actions.Padding=new Thickness(20,8);actions.Spacing=4;actions.Paint(BackgroundColorProperty,Surface);page.Footer=actions;page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
}
