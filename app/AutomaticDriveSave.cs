using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Threading;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

public partial class MainWindow
{
 readonly DispatcherTimer driveTimer=new(){Interval=TimeSpan.FromSeconds(1)};
 readonly Dictionary<Guid,Task> driveJobs=[];
 readonly HashSet<Guid> closingDrive=[];
 bool driveTickBusy;
 DriveSaveState DriveState(DocumentSession session)
 {
  if(session.DriveSave!=null)return session.DriveSave;
  var state=new DriveSaveState();session.DriveSave=state;state.Observe(DriveSaveState.Content(session.Project),DateTimeOffset.UtcNow);
  if(DriveCheckpointStore.Restore(session.Path+".drive.json",session.Project,state))return state;
  var path=session.Path+".api.json";
  if(File.Exists(path)){
   var receipt=LocalStateFile.Read<ApiDocument>(path);
   var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ProjectCodec.Encode(session.Project)))).ToLowerInvariant();
   if(receipt?.Hash==hash&&!string.IsNullOrEmpty(receipt.Word_id))state.Confirm(state.Current,receipt.Updated_at>0?DateTimeOffset.FromUnixTimeSeconds(receipt.Updated_at):DateTimeOffset.UnixEpoch);
  }
  return state;
 }
 // When the other author settles a live conflict (both versions match again) autosave resumes; Drive conflicts still wait.
 void ReleaseSettledLiveConflict(DocumentSession session){if(session.DriveSave is {HoldCode:"conflict"} state&&_live.TryGetValue(session.Project.Id,out var l)&&l.Ready&&!l.Conflict){state.ReleaseResolvedConflict(false);File.Delete(session.Path+".conflict");RefreshDriveIndicator(session);}}
 void MarkDriveChanged(DocumentSession session){if(session.Project.Identity?.ProjectId!=null)DriveState(session).MarkChanged(DateTimeOffset.UtcNow);}
 void ApplyNativeDriveReceipt(DocumentSession session){if(DriveState(session).Pending&&_live.TryGetValue(session.Project.Id,out var l)&&l.DriveReceipt is {} receipt&&l.Pending==null&&l.Bases.Count==0&&!l.Conflict&&!File.Exists(session.Path+".pending")&&receipt.Fingerprint==SharedScript.Fingerprint(LiveWireElements(l,session.Project)))DriveState(session).Confirm(DriveState(session).Current,DateTimeOffset.FromUnixTimeSeconds(receipt.At));}
 string DriveLabel(DocumentSession session)=>session.Project.Identity?.ProjectId!=null&&Production(session.Project.Identity.ProjectId)?.Mode=="api"?session.Dirty?"Guardando en este equipo… · "+DriveState(session).Label:DriveState(session).Label:session.SaveStatus;
 void RefreshDriveIndicator(DocumentSession session)
 {
  ApplyNativeDriveReceipt(session);if(session!=_session)return;
  SaveStatus.Text=DriveLabel(session);SaveStatus.ToolTip=SaveStatusPresentation.Describe(session.Dirty,_live.TryGetValue(session.Project.Id,out var detailLive)&&detailLive.Ready,detailLive==null||detailLive.Pending!=null||detailLive.Bases.Count>0,detailLive?.Conflict==true,DriveState(session))+"\n"+session.Path;SaveStatus.Foreground=ExteriorUi.Brush(session.DriveSave is {Pending:false}?"Success":"Muted");
 }
 void InitializeDriveAutosave()
 {
  if(_verificationMode)return;
  driveTimer.Tick+=async(_,_)=>{
   if(driveTickBusy||_isClosing)return;driveTickBusy=true;
   try{if(_profile!=null&&DateTimeOffset.UtcNow>=nextCoverSync){await SyncProjectCovers();_ = ReconcileApiProduction();}foreach(var session in _sessions.ToArray()){ReleaseSettledLiveConflict(session);if(session.Project.Identity?.ProjectId!=null&&!closingDrive.Contains(session.Project.Id)&&DriveState(session).Due(DateTimeOffset.UtcNow))await QueueDriveSave(session);}await ProcessClosedDrive();}
   catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException or OperationCanceledException or System.Net.Http.HttpRequestException){/* Pending sidecars remain authoritative for the next attempt. */}
   finally{driveTickBusy=false;}
  };driveTimer.Start();Closed+=(_,_)=>driveTimer.Stop();
 }
 Task QueueDriveSave(DocumentSession session,bool force=false)
 {
  if(driveJobs.TryGetValue(session.Project.Id,out var running))return running;
  var task=SaveAutomaticDrive(session,force);driveJobs[session.Project.Id]=task;
  return Finish();
  async Task Finish(){try{await task;}finally{driveJobs.Remove(session.Project.Id);}}
 }
 async Task SaveAutomaticDrive(DocumentSession session,bool force)
 {
  var id=session.Project.Id;var project=session.Project.Identity?.ProjectId;
  if(project==null||Production(project)?.Mode!="api"||!Catalog.Project(project.Value).Documents.Any(d=>d.DocumentId==id))return;
  var state=DriveState(session);if(!state.Due(DateTimeOffset.UtcNow,force))return;
  state.Begin();RefreshDriveIndicator(session);var folder=Path.Combine(Path.GetTempPath(),"ibs-drive-"+Guid.NewGuid().ToString("N"));
  try{
   var author=session.QueueOwner??PendingDriveQueue.Read(session.Path)?.Owner;
   if(!SaveSession(session))throw new IOException("no se pudo guardar la copia local");
   if(!_live.TryGetValue(id,out var live)||!live.Ready||live.Socket?.Connected!=true)await ConnectNativeScript(session);
   live=_live.GetValueOrDefault(id);
   for(var n=0;n<100&&live?.Ready!=true;n++)await Task.Delay(100);
   if(live?.Ready!=true)throw new IOException("sin conexión; se reintentará");
   await FlushLive(live);
   for(var n=0;n<100&&(live.Pending!=null||live.Bases.Count>0)&&!live.Conflict&&!live.CastBlocked;n++)await Task.Delay(100);
   if(live.Conflict)throw new IOException("conflicto; conserva ambas versiones");
   if(live.Rejection!=null)throw new IOException(live.Rejection);
   if(live.CastBlocked)throw new IOException(SharedScript.CharactersTooLarge);
   if(live.Pending!=null||live.Bases.Count>0)throw new IOException("esperando confirmación compartida");
   var stamp=state.Current;var snapshot=ProjectCodec.Clone(session.Project);var signature=SharedScript.Fingerprint(LiveWireElements(live,snapshot));
   Directory.CreateDirectory(folder);var cgs=Path.Combine(folder,id+".cgs.json");var word=Path.Combine(folder,id+".docx");var cast=PublicationCast(snapshot);await Task.Run(()=>{ProjectStore.Save(cgs,snapshot);ScriptExport.Docx(snapshot,cast,word);});
   var owner=await NativeAccount.QueueOwner()??throw new IOException("Inicia sesión de nuevo");
   if((author!=null&&owner!=author)||!PendingDriveQueue.BelongsTo(session.Path,owner))throw new DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor");
   var previous=LocalStateFile.Read<ApiDocument>(session.Path+".api.json");
   var row=await (_apiAccountOverride??_identityAccount).PublishDocument(project.Value,id,cgs,word,previous?.Hash,CancellationToken.None,sharedFingerprint:signature,workflowVersion:session.Workflow?.Version,expectedSub:owner);
   LocalStateFile.Write(session.Path+".api.json",row);DriveCheckpointStore.Confirm(session.Path+".drive.json",snapshot,state,stamp,new(row.Hash,signature,row.Updated_at));
   if(!state.Pending)FinishDriveConfirmation(session,project.Value,state,cgs);
  }catch(Exception ex){
   var now=DateTimeOffset.UtcNow;var liveConflict=_live.GetValueOrDefault(id)?.Conflict==true;var conflict=liveConflict||ex is IOException&&ex.Message.StartsWith("El guion cambió en Drive",StringComparison.Ordinal);
   // Conflicts and permissions wait for a person; an expired sign-in waits for the account.
   if(conflict){File.WriteAllText(session.Path+".conflict","Conflicto; conserva ambas versiones");state.Held(DriveHold.Person,"conflicto; conserva ambas versiones",now,liveConflict?"conflict":"drive_conflict");}
   else if(ex is WorkflowApiException workflow&&DriveHoldPolicy.ForApiError(workflow.Status,workflow.Code)==DriveHold.Person)state.Held(DriveHold.Person,ex.Message,now,"permission");
   else if(ex is DriveHoldException held)state.Held(held.Hold,held.Message,now,held.Code);
   else if(ex is StudioSessionExpiredException||ex is IOException&&ex.Message.StartsWith("Inicia sesión",StringComparison.Ordinal))state.Held(DriveHold.Session,"inicia sesión de nuevo",now);
   else state.Failed(ex is System.Net.Http.HttpRequestException?"sin conexión; se reintentará":ex is IOException?ex.Message:"no se confirmó; se reintentará",now);
  }
  finally{state.End();try{foreach(var file in Directory.Exists(folder)?Directory.EnumerateFiles(folder):[])File.Delete(file);if(Directory.Exists(folder))Directory.Delete(folder);}catch(IOException){}catch(UnauthorizedAccessException){}RefreshDriveIndicator(session);RefreshLivePanel();}
 }
 void FinishDriveConfirmation(DocumentSession session,Guid project,DriveSaveState state,string cgs)
 {
  session.Project=ProjectStore.Read(cgs);session.Dirty=true;if(!SaveSession(session))throw new IOException("Drive confirmado; revisa la copia local");File.Delete(session.Path+".pending");File.Delete(session.Path+".conflict");PendingDriveQueue.Complete(session.Path);session.SaveStatus=state.Label;Catalog.SetSyncState(project,session.Project.Id,state.Label);
  if(HomeSurface.Content is StudioLibraryView home)home.RefreshAfterBackgroundSync();
 }
 async Task ConnectOpenedStudio(DocumentSession session){try{await ConnectNativeScript(session);}catch(Exception ex){DriveState(session).Failed(ex is StudioSessionExpiredException?"inicia sesión de nuevo":"sin conexión; se reintentará",DateTimeOffset.UtcNow);RefreshDriveIndicator(session);}}
 void WaitForAutomaticDrive(DocumentSession session)
 {
  if(driveJobs.TryGetValue(session.Project.Id,out var job)&&!job.IsCompleted)SourceProgressWindow.Run(this,async token=>{await job.WaitAsync(token);return true;},"Terminando el guardado automático en Drive…");
 }
}
