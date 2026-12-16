using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 async Task ProductionDeliveryPage(WorkflowChapter chapter){
  var page=OutsidePage("Entrega a producción");var body=new VerticalStackLayout{Padding=22,Spacing=14};var message=OutsideText("Consultando entrega vigente…",13,true);WorkflowSnapshot? basis=null;ProductionDeliveryStatus? delivery=null;
  async Task Reload(){try{basis=await WorkflowService.Workflow(chapter.ProjectId,chapter.DocumentId);delivery=await WorkflowService.Delivery(chapter.ProjectId,chapter.DocumentId);message.Text="Estado confirmado por el estudio.";Render();}catch(Exception ex){message.Text=ex.Message;Render();}}
  void Render(){body.Clear();body.Add(OutsideText(chapter.Title,24,false,true));body.Add(message);body.Add(OutsideText("Archivos de la revisión confirmada, sin notas internas. El editable de trabajo conserva sus notas e historial.",14,true));body.Add(OutsideButton("Actualizar estado",Reload,"redo"));
   if(basis?.Workflow?.Stage!="final")body.Add(OutsideText("Este capítulo todavía no está en Final. Las entregas anteriores se conservan.",15,true));
   else if(delivery?.Current is {} current&&current.Matches(basis)){
    body.Add(OutsideText($"Entrega {current.WorkflowVersion}.{current.Revision}",18,false,true));body.Add(OutsideText(DateTimeOffset.FromUnixTimeMilliseconds(current.At).ToLocalTime().ToString("g"),12,true));
    foreach(var item in new[]{("Word DOCX","word","docx"),("Documento PDF","pdf","pdf"),("Markdown limpio","markdown","md")})body.Add(OutsideButton("Compartir "+item.Item1,async()=>{var bytes=await WorkflowService.DownloadDelivery(chapter.ProjectId,chapter.DocumentId,current,item.Item2);var directory=System.IO.Path.Combine(FileSystem.CacheDirectory,"ProductionDelivery",current.Id);Directory.CreateDirectory(directory);var path=System.IO.Path.Combine(directory,chapter.DocumentId+"-entrega."+item.Item3);await File.WriteAllBytesAsync(path,bytes);await Share.RequestAsync(new ShareFileRequest{Title=chapter.Title+" · entrega a producción",File=new ShareFile(path)});message.Text="Descarga verificada; archivo listo para compartir.";},"download"));
   }else body.Add(OutsideText("La revisión actual todavía no tiene una entrega confirmada. La anterior se conserva.",15,true));
   if(basis is {Capabilities.Administer:true,Workflow.Stage:"final"})body.Add(OutsideButton("Confirmar entrega de esta revisión",async()=>{var reviewed=basis;if(!await ConfirmDeliveryReview(chapter,reviewed))return;await WorkflowService.PublishDelivery(chapter.ProjectId,chapter.DocumentId,reviewed);await Reload();},null,true));
   if(delivery?.History.Count>0){body.Add(OutsideText("Historial de entregas",18,false,true));foreach(var old in delivery.History)body.Add(OutsideText($"{old.WorkflowVersion}.{old.Revision} · {DateTimeOffset.FromUnixTimeMilliseconds(old.At).ToLocalTime():g}"+(old.Id==delivery.Current?.Id?" · vigente":" · anterior"),13,true));}
  }
  page.Body=Scroll(body);await Navigation.PushAsync(page);await Reload();
 }
}
