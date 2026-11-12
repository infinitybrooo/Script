using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 async Task ShowDriveQueue()
 {
  if(!api.HasSession){await Account();return;}
  var page=OutsidePage("Guardado en Drive");var body=new VerticalStackLayout{Spacing=16,Padding=20};page.Body=Scroll(body);
  void Render(){
   body.Clear();body.Add(OutsideText("Guardados pendientes",24,false,true));body.Add(OutsideText("Se reintentan con la aplicación abierta o al volver a ella. Los conflictos conservan ambas versiones.",13,true));
   body.Add(OutsideButton("Actualizar y reintentar",async()=>{foreach(var path in workspace.DocumentPaths())PendingDriveQueue.Retry(path);await AutoPublish(true);await ProcessClosedDrive(true);Render();},"cloud",true));
   var pending=0;foreach(var path in workspace.DocumentPaths().Where(p=>File.Exists(p+".pending"))){
    var job=PendingDriveQueue.Read(path);if(job?.Owner!=null&&job.Owner!=api.Session?.User.Sub)continue;
    try{var doc=ProjectStore.Read(path);var status=workspace.Document?.Id==doc.Id?DriveLabel():File.Exists(path+".conflict")?"Conflicto por revisar":job?.Status??"En cola para Drive";
     var content=new VerticalStackLayout{Spacing=6};content.Add(OutsideText(doc.Title,17,false,true));content.Add(OutsideText(status,13,true));
     content.Add(OutsideButton("Abrir y revisar",async()=>{if(await Open(ProjectStore.Read(path),true))await Navigation.PopToRootAsync();}));body.Add(OutsideCard(content));pending++;
    }catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException){body.Add(OutsideText("Hay una copia que requiere recuperación local.",13,true));pending++;}
   }if(pending==0)body.Add(OutsideText("No hay guardados pendientes en este dispositivo.",16,false,true));
  }
  Render();await Navigation.PushAsync(page);
 }
}
