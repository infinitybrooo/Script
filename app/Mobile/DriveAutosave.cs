using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
 readonly Dictionary<Guid,DriveSaveState> driveStates=[];
 bool leavingDocument;
 DriveSaveState DriveState(ScriptProject doc)
 {
  if(!driveStates.TryGetValue(doc.Id,out var state))driveStates[doc.Id]=state=ReadDriveState(doc);
  return state;
 }
 // Compara el guion entero con el último recibo: al abrir se llama fuera de la pantalla.
 DriveSaveState ReadDriveState(ScriptProject doc)
 {
  var state=new DriveSaveState();state.Observe(DriveSaveState.Content(doc),DateTimeOffset.UtcNow);
  if(DriveCheckpointStore.Restore(workspace.PathFor(doc.Id)+".drive.json",doc,state))return state;
  var receipt=workspace.Remote(doc.Id);
  if(receipt?.Word_id!=null&&StudioClient.Hash(ProjectCodec.Encode(doc))==receipt.Hash)state.Confirm(state.Current,receipt.Updated_at>0?DateTimeOffset.FromUnixTimeSeconds(receipt.Updated_at):DateTimeOffset.UnixEpoch);
  return state;
 }
 void MarkDriveChanged(){if(workspace.Document?.Identity?.ProjectId!=null)DriveState(Doc).MarkChanged(DateTimeOffset.UtcNow);}
 (DriveSaveReceipt Receipt,string Change,int State)? checkedReceipt;
 // El recibo se comprueba una vez por versión del guion y fuera de la pantalla.
 async Task ApplyDriveReceipt()
 {
  if(workspace.Document is not {Identity.ProjectId:not null} doc||live is not {DriveReceipt:{} receipt} link||liveDocument!=doc.Id)return;
  var state=DriveState(doc);bool Eligible()=>state.Pending&&!link.Pending&&!link.Conflict&&!File.Exists(workspace.PathFor(doc.Id)+".pending");
  var key=(receipt,state.Current,link.Exchanges);
  if(checkedReceipt==key||!Eligible())return;checkedReceipt=key;
  var copy=workspace.Snapshot();var signature=state.Current;
  if(await Task.Run(()=>link.Fingerprint(copy))!=receipt.Fingerprint||live!=link||workspace.Document?.Id!=doc.Id||state.Current!=signature||!Eligible())return;
  state.Confirm(signature,DateTimeOffset.FromUnixTimeSeconds(receipt.At));ShowSaveIndicator();
 }
 string DriveLabel()=>workspace.Document is not {Identity.ProjectId:not null} doc?workspace.Status:SaveStatusPresentation.Describe(workspace.Dirty,liveDocument==doc.Id&&live?.Ready==true,live?.Pending??true,live?.Conflict==true,DriveState(doc))+(liveDocument==doc.Id&&live?.CastNotice is {} notice?"\n"+notice:"");
 void RefreshSaveIndicator(){_=ApplyDriveReceipt();ShowSaveIndicator();}
 void ShowSaveIndicator(){var label=DriveLabel();var changed=saveLabel.Text!=label;saveLabel.Text=label;if(homeSaveStatus!=null&&homeSaveId==workspace.Document?.Id)homeSaveStatus.Text=label;saveLabel.Paint(Label.TextColorProperty,workspace.Document?.Identity?.ProjectId==null?Muted:DriveState(Doc).Pending?"Pending":"Success");if(changed)refreshHistory?.Invoke();}

 async Task ConfirmDrive(Guid id,ScriptProject snapshot,DriveSaveState state,string signature,DriveSaveReceipt receipt)
 {
  await Task.Run(()=>DriveCheckpointStore.Confirm(workspace.PathFor(id)+".drive.json",snapshot,new DriveSaveState(),signature,receipt));
  state.Confirm(signature,DateTimeOffset.FromUnixTimeSeconds(receipt.At));
 }

 public async Task<bool> AutoPublish(bool force=false)
 {
  if(workspace.Document?.Identity?.ProjectId==null)return true;await ApplyDriveReceipt();if(workspace.Document?.Identity?.ProjectId==null)return true;
  var state=DriveState(Doc);if(liveDocument==Doc.Id&&live?.Ready==true)state.ReleaseResolvedConflict(live.Conflict);if(!state.Pending){RefreshSaveIndicator();return true;}
  if(!force&&!state.Due(DateTimeOffset.UtcNow))return false;
  if(force)await publishing.WaitAsync();else if(!await publishing.WaitAsync(0))return false;
  var id=Doc.Id;state=DriveState(Doc);
  try{
   if(!state.Pending)return true;
   state.Begin();RefreshSaveIndicator();
   var author=PendingDriveQueue.Read(workspace.PathFor(id))?.Owner??api.Session?.User.Sub;
   if(author!=null&&author!=api.Session?.User.Sub)throw new DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor");
   await SaveLocal();if(workspace.Document?.Id!=id)throw new IOException("se cambió de guion; se reintentará");
   if(author==null||!api.HasSession){api.Invalidate(api.Session);throw new IOException("inicia sesión para continuar");}
   if(studioAccess==null)await RefreshStudioAccess();
   if(!CanEdit)throw new IOException("revisa los permisos de este guion");
   var previous=workspace.Remote(id);if(previous==null)throw new IOException("elige el proyecto desde Guardar en Drive");
   if(live?.Ready!=true||liveDocument!=id)await ConnectLive();
   for(var i=0;i<100&&live?.Ready!=true;i++)await Task.Delay(100);
   if(workspace.Document?.Id!=id||live?.Ready!=true)throw new IOException("sin conexión; se reintentará");
   await FlushLive();
   if(live.Conflict)throw new IOException("conflicto; conserva ambas versiones");
   if(live.Rejection!=null)throw new IOException(live.Rejection);
   if(live.CastBlocked)throw new IOException(SharedScript.CharactersTooLarge);
   if(live.Pending)throw new IOException("esperando confirmación compartida");
   var link=live;var snapshot=workspace.Snapshot();var signature=state.Current;
   var fingerprint=await Task.Run(()=>link.Fingerprint(snapshot));
   // A Work revision can already be in Drive while this device still remembers the old hash.
   // Confirm only after downloading and comparing the complete document (including profiles).
   if(live.DriveReceipt is {} confirmed&&confirmed.Fingerprint==fingerprint){
    var latest=(await api.Documents(snapshot.Identity!.ProjectId!.Value.ToString())).SingleOrDefault(r=>r.Document_id==id.ToString());
    if(latest!=null&&latest.Hash==confirmed.Hash&&await Task.Run(async()=>ProjectEquivalence.SameContent(snapshot,await api.Download(latest)))){
     workspace.RememberRemote(id,latest);await ConfirmDrive(id,snapshot,state,signature,confirmed);
     if(!state.Pending){File.Delete(workspace.PathFor(id)+".pending");File.Delete(workspace.PathFor(id)+".conflict");}PendingDriveQueue.Complete(workspace.PathFor(id));return !state.Pending;
    }
   }
   if(author!=api.Session?.User.Sub)throw new DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor");
   var cast=PublicationCast(snapshot);var version=link.WorkflowVersion;
   var row=await Task.Run(()=>api.Publish(snapshot,workspace.Remote(id)?.Hash,fingerprint,workflowVersion:version,cast:cast,expectedSub:author));
   workspace.RememberRemote(id,row);
   await ConfirmDrive(id,snapshot,state,signature,new(row.Hash,fingerprint,row.Updated_at));if(!state.Pending){File.Delete(workspace.PathFor(id)+".pending");File.Delete(workspace.PathFor(id)+".conflict");}
   PendingDriveQueue.Complete(workspace.PathFor(id));return !state.Pending;
  }catch(DriveHoldException ex){state.Held(ex.Hold,ex.Message,DateTimeOffset.UtcNow,ex.Code);return false;}
  catch(Exception ex){
   var now=DateTimeOffset.UtcNow;var message=ex is StudioApiException{Code:"drive_reauthorization_required" or "drive_not_connected"}?"el administrador debe renovar Drive del estudio":ex is StudioApiException{Status:401}?"sesión finalizada":ex is StudioApiException{Status:409,Code:"shared_document_changed"}?"hay cambios compartidos nuevos; se reintentará":ex is StudioApiException{Status:409}?"revisión remota por comprobar":ex is HttpRequestException or System.Net.WebSockets.WebSocketException?"sin conexión; se reintentará":ex is IOException?ex.Message:"no se confirmó; se reintentará";
   // Same hold policy as the closed queue: people resolve conflicts and permissions, a new sign-in ends session holds.
   var hold=ex switch{StudioApiException api=>DriveHoldPolicy.ForApiError(api.Status,api.Code),
    IOException io when io.Message.StartsWith("conflicto",StringComparison.Ordinal)||io.Message.StartsWith("revisa los permisos",StringComparison.Ordinal)=>DriveHold.Person,
    IOException io when io.Message.StartsWith("inicia sesión",StringComparison.Ordinal)=>DriveHold.Session,_=>DriveHold.None};
   var code=ex is IOException io2&&io2.Message.StartsWith("conflicto",StringComparison.Ordinal)?"conflict":ex is StudioApiException{Code:"document_conflict"}?"drive_conflict":null;
   state.Held(hold,message,now,code);return false;}
  finally{state.End();publishing.Release();if(workspace.Document?.Id==id)RefreshSaveIndicator();}
 }
 async Task ReturnHome()
 {
  if(leavingDocument)return;leavingDocument=true;
  try{
   await SaveLocal();if(!await AutoPublish(true)&&!await Confirm("Guardado en Drive pendiente",DriveLabel()+". Tu copia local está guardada; se reintentará con la aplicación abierta o al volver a ella.","Ir al inicio","Seguir editando"))return;
   Clear("home");ExteriorHome();
  }finally{leavingDocument=false;}
 }
 protected override bool OnBackButtonPressed()
 {
  if (route != "editor") return base.OnBackButtonPressed();
  _ = Run(reading ? ToggleReading : ReturnHome);
  return true;
 }
}
