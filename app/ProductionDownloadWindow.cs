using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;
internal sealed class ProductionDownloadWindow:Window
{
 readonly IWorkflowService service;readonly WorkflowChapter chapter;readonly StackPanel body=new(){Margin=new Thickness(26)};readonly TextBlock status=ProductionWindow.Text("Consultando la entrega vigente…",13);WorkflowSnapshot? basis;ProductionDeliveryStatus? delivery;bool busy;
  readonly Action<Window>? extract;
 internal ProductionDownloadWindow(IWorkflowService service,WorkflowChapter chapter,Action<Window>? extract=null){this.extract=extract;this.service=service;this.chapter=chapter;Title="Entrega a producción · "+chapter.Title;Width=680;Height=640;MinWidth=540;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Loaded+=async(_,_)=>await Reload();}
 Button Button(string label,Func<Task> action){var button=new Button{Content=label,Style=StudioAppearance.ButtonStyle(false),Margin=new Thickness(0,4,0,4)};button.Click+=async(_,_)=>{if(busy)return;busy=true;button.IsEnabled=false;try{await action();}catch(Exception ex){status.Text=ex.Message;}finally{busy=false;button.IsEnabled=true;}};return button;}
 internal async Task Reload(){try{basis=await service.Workflow(chapter.ProjectId,chapter.DocumentId);delivery=await service.Delivery(chapter.ProjectId,chapter.DocumentId);status.Text="Estado confirmado por el estudio.";Render();}catch(Exception ex){status.Text=ex.Message;Render();}}
 void Render(){body.Children.Clear();body.Children.Add(ProductionWindow.Text("Entrega a producción",26));body.Children.Add(ProductionWindow.Text(chapter.Title,18));body.Children.Add(status);body.Children.Add(ProductionWindow.Text("Word, PDF y Markdown de la revisión confirmada, sin notas internas. El editable de trabajo conserva su contenido e historial.",13));body.Children.Add(Button("Actualizar estado",Reload));
  if(extract!=null)body.Children.Add(Button("Extraer líneas o copia de trabajo…",()=>{extract(this);return Task.CompletedTask;}));
  if(basis?.Workflow?.Stage!="final"){body.Children.Add(ProductionWindow.Text("Este capítulo todavía no está en Final. Continúa usando las copias de trabajo; las entregas anteriores se conservan en el historial.",14));}
  else if(delivery?.Current is {} current&&current.Matches(basis)){
   body.Children.Add(ProductionWindow.Text($"Entrega {current.WorkflowVersion}.{current.Revision} · {DateTimeOffset.FromUnixTimeMilliseconds(current.At).ToLocalTime():g}",17));
   foreach(var item in new[]{("Word DOCX","word","docx"),("Documento PDF","pdf","pdf"),("Markdown limpio","markdown","md")})body.Children.Add(Button("Guardar "+item.Item1,async()=>{var picker=new SaveFileDialog{Filter=$"{item.Item1}|*.{item.Item3}",FileName=string.Concat(chapter.Title.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c))+"-entrega."+item.Item3,DefaultExt="."+item.Item3};if(picker.ShowDialog(this)!=true)return;var bytes=await service.DownloadDelivery(chapter.ProjectId,chapter.DocumentId,current,item.Item2);var temporary=picker.FileName+"."+Guid.NewGuid().ToString("N")+".tmp";try{await File.WriteAllBytesAsync(temporary,bytes);File.Move(temporary,picker.FileName,true);}finally{if(File.Exists(temporary))File.Delete(temporary);}status.Text="Descarga verificada y guardada: "+Path.GetFileName(picker.FileName);}));
  }else body.Children.Add(ProductionWindow.Text("La revisión actual todavía no tiene una entrega confirmada. La anterior permanece conservada.",14));
  if(basis is {Capabilities.Administer:true,Workflow.Stage:"final"})body.Children.Add(Button("Confirmar la entrega de esta revisión",async()=>{var reviewed=basis;if(!await DeliveryReviewWindow.Confirm(this,service,chapter,reviewed))return;await service.PublishDelivery(chapter.ProjectId,chapter.DocumentId,reviewed);await Reload();}));
  if(delivery?.History.Count>0){body.Children.Add(ProductionWindow.Text("Historial de entregas",18));foreach(var previous in delivery.History)body.Children.Add(ProductionWindow.Text($"{previous.WorkflowVersion}.{previous.Revision} · {DateTimeOffset.FromUnixTimeMilliseconds(previous.At).ToLocalTime():g}"+(previous.Id==delivery.Current?.Id?" · vigente":" · anterior"),13));}
 }
}
