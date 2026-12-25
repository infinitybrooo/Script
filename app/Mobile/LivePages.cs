using System.Text.Json;
using InfinityScript.Client;
using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 Action? refreshHistory;LiveSession? live;Guid? liveDocument;bool deferredRender;readonly SemaphoreSlim receiveGate=new(1);
 async Task DisconnectLive(){live?.Dispose();live=null;liveDocument=null;await Task.CompletedTask;}
 readonly SemaphoreSlim connectingLive=new(1);
 async Task ConnectLive(){await connectingLive.WaitAsync();try{if((live?.Ready==true||live?.Waiting==true)&&liveDocument==workspace.Document?.Id)return;await ConnectLiveCore();}finally{connectingLive.Release();}}
 async Task ConnectLiveCore(){if(!api.HasSession){if(api.Session!=null)api.Invalidate(api.Session);return;}if(workspace.Document?.Identity?.ProjectId==null)return;await DisconnectLive();var id=Doc.Id;await RefreshDocumentWorkflow();var link=api.OpenLiveSession(workspace.PathFor(id)+".live.json");link.ConfigureWorkflow(documentWorkflow,documentWorkflow?.EffectiveRole??"reader",WorkflowOwner);link.Bootstrap=async()=>await api.Download((await api.Documents(Doc.Identity!.ProjectId!.Value.ToString())).Single(r=>r.Document_id==id.ToString()));link.Unsaved=()=>workspace.Document?.Id!=id||workspace.Dirty;live=link;liveDocument=id;var expectedSession=api.Session;link.AuthenticationLost=()=>api.Invalidate(expectedSession);link.Disconnected=s=>MainThread.BeginInvokeOnMainThread(()=>saveLabel.Text=s);link.Message=msg=>MainThread.BeginInvokeOnMainThread(async()=>await ReceiveLive(link,id,msg));try{await link.Connect(api.Session!,Doc);}catch(StudioApiException ex)when(ex.Status==401){api.Invalidate(api.Session);await DisconnectLive();throw;}catch{await DisconnectLive();throw;}}
 ScriptProject? LiveDocument(LiveSession link,Guid id)=>live==link&&workspace.Document?.Id==id?workspace.Document:null;
 // El capítulo entero se compara fuera de la pantalla; aquí solo se muestra el resultado.
 async Task ReceiveLive(LiveSession link,Guid id,JsonElement msg)
 {
  await receiveGate.WaitAsync();
  try{
   if(LiveDocument(link,id)==null)return;
   var applied=false;
   await link.AcceptInBackground(msg,()=>LiveDocument(link,id),File.Exists(workspace.PathFor(id)+".pending"),updated=>{applied=true;workspace.AcceptRemote(updated);MarkDriveChanged();});
   if(LiveDocument(link,id)==null)return;
   if(link.Workflow!=null)RememberWorkflow(link.Workflow);
   if(applied){if(route=="editor")RefreshEditor();await SaveLocal();if(LiveDocument(link,id)!=null&&!workspace.Dirty)link.Settle(Doc);}
   if(LiveDocument(link,id)==null)return;
   RefreshSaveIndicator();refreshHistory?.Invoke();
  }catch(Exception ex){saveLabel.Text="Colaboración sin aplicar · copia conservada";System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}
  finally{receiveGate.Release();}
 }
 async Task SendLive(LiveSession link,Guid id)
 {
  await receiveGate.WaitAsync();
  try{await link.FlushInBackground(()=>LiveDocument(link,id));}finally{receiveGate.Release();}
 }
 // Un cambio de estructura: se anota ya si hay trabajo en curso, o se compara en segundo plano.
 void CaptureLive()
 {
  if(live is not {} link||liveDocument!=workspace.Document?.Id)return;var id=Doc.Id;
  if(!link.Ready||!receiveGate.Wait(0)){link.Capture(Doc);return;}
  async Task Work(){try{await link.CaptureInBackground(()=>LiveDocument(link,id));if(LiveDocument(link,id)!=null)RefreshSaveIndicator();}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}finally{receiveGate.Release();}}
  _=Work();
 }
 async Task FlushLive(){if(live==null||liveDocument!=Doc.Id)throw new IOException("Conecta la colaboración de este documento primero.");await SendLive(live,Doc.Id);for(var i=0;i<100&&live.Pending&&!live.Conflict&&!live.CastBlocked;i++){if(!live.InFlight)await SendLive(live,Doc.Id);await Task.Delay(100);}}
 async Task ShowHistory(){if(workspace.Document==null){await Notice("Historial","Abre un guion del estudio para consultar sus cambios.","Aceptar");return;}if(!api.HasSession){await Account();return;}if(Doc.Identity?.ProjectId==null){await Notice("Historial del estudio","El historial compartido está disponible para guiones del estudio con sesión iniciada. Deshacer y rehacer local están en el editor.","Aceptar");return;}if(live==null||!live.Ready)await ConnectLive();var page=Sheet("Cambios y comentarios");var body=new VerticalStackLayout{Spacing=16,Padding=20};void Render(){body.Clear();body.Add(Text("ACTIVIDAD COMPARTIDA",11,Accent));body.Add(Text(Doc.Title,24,bold:true));body.Add(Panel(Stack(Text(live?.Ready==true?"Conectado al estudio":"Estado de conexión",16,bold:true),Text((live?.Status??"Sin conectar")+"\n"+DriveLabel(),13,Muted))));body.Add(Button("Revisiones y observaciones",ShowSceneReviews));body.Add(Button("Actualizar conexión",async()=>{if(live?.Ready!=true)await ConnectLive();else await live.Send(new{type="refresh"});await Task.Delay(500);Render();}));if(live?.Ready==true)body.Add(Button("Guardar en Drive ahora",async()=>{if(!await AutoPublish(true))await Notice("Guardado pendiente",live?.Conflict==true?"Hay versiones distintas. Usa Comparar versiones y resolver para revisar las diferencias y respaldar ambas copias. No se sobrescribió ninguna versión.":DriveLabel(),"Aceptar");Render();},true));if(live?.Conflict==true||live?.Rejection!=null)body.Add(Button("Comparar versiones y resolver",ReviewConflict));foreach(var item in live?.History??[]){var row=item;var kind=row.GetProperty("kind").GetString();var section=Stack(Text(row.GetProperty("author").GetString()??"Colaborador",16,bold:true),Text(DateTimeOffset.FromUnixTimeMilliseconds(row.GetProperty("at").GetInt64()).ToLocalTime().ToString("g"),11,Muted));var text=row.GetProperty("text").GetString()??"";if(kind=="change"){try{foreach(var diff in JsonDocument.Parse(text).RootElement.EnumerateArray()){section.Add(Text("Antes: "+diff.GetProperty("before").GetString(),14,Muted));section.Add(Text("Después: "+diff.GetProperty("after").GetString(),15));}}catch(JsonException){section.Add(Text(text,14));}if(WorkflowCanComment)section.Add(Button("Comentar / añadir nota",async()=>{var comment=await AskText("Comentario del cambio","Se guardará con tu nombre","Enviar","Cancelar",maxLength:3000);if(string.IsNullOrWhiteSpace(comment))return;var category=await AskChoice("Tipo de anotación","Cancelar",null,"Comentario","Nota");if(category is not ("Comentario" or "Nota"))return;await receiveGate.WaitAsync();try{await live!.Comment(row.GetProperty("id").GetString()!,category=="Nota"?"note":"comment",comment);}finally{receiveGate.Release();}await Task.Delay(500);Render();}));}else{section.Add(Text(kind=="note"?"Nota":"Comentario",11,Accent));section.Add(Text(text,15));if(row.TryGetProperty("target",out var target))section.Add(Text("Cambio: "+target.GetString(),11,Muted));}body.Add(Panel(section));}if(live?.Ready==true&&live.History.Count==0)body.Add(Text("Los cambios aparecerán aquí con su autor y sus comentarios.",15,Muted));}Render();page.Appearing+=(_,_)=>{refreshHistory=Render;Render();};page.Disappearing+=(_,_)=>refreshHistory=null;page.Body=Scroll(body);await Navigation.PushAsync(page);}
}
