using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 readonly PendingDriveQueue closedDriveQueue=new();CancellationTokenSource? closedDriveCancellation;Task? closedDriveAttempt;DateTimeOffset nextClosedDriveScan;
 void TrackPendingDrive(){if(workspace.Document is {} doc&&workspace.Remote(doc.Id)!=null)PendingDriveQueue.Track(workspace.PathFor(doc.Id),doc,api.Session?.User.Sub??profile?.Sub);} // An expired session still names its author.
 async Task StopClosedDrive(){closedDriveCancellation?.Cancel();if(closedDriveAttempt is {} task)try{await task;}catch(OperationCanceledException){} }
 string? lastQueueSession;
 // The editor page that a background job can ask to process the queue (one per process).
 internal static WorkbenchPage? Running {get;private set;}
 // A destroyed window stops its timers so a recreated page is the only one publishing.
 internal void Retire(){Flush();saveTimer.Stop();cloudTimer.Stop();if(Running==this)Running=null;}
 internal async Task BackgroundDriveSync(){if(!initialized||!api.HasSession)return;Flush();await AutoPublish();await ProcessClosedDrive(true);}
 async Task ProcessClosedDrive(bool force=false)
 {
  if(!api.HasSession)lastQueueSession=null;
  if(!initialized||switchingDocument||!api.HasSession||!force&&DateTimeOffset.UtcNow<nextClosedDriveScan||!await publishing.WaitAsync(0))return;
  nextClosedDriveScan=DateTimeOffset.UtcNow.AddSeconds(5);
  using var stop=new CancellationTokenSource();closedDriveCancellation=stop;var user=api.Session!;
  try{
   // Any new sign-in ends this author's session holds; inside the try so an I/O error never keeps the semaphore.
   if(user.Session!=lastQueueSession){PendingDriveQueue.ReleaseSessionHolds(workspace.DocumentPaths(),user.User.Sub);foreach(var (id,state) in driveStates)if(state.Hold==DriveHold.Session&&PendingDriveQueue.BelongsTo(workspace.PathFor(id),user.User.Sub))state.Release();lastQueueSession=user.Session;}
   var paths=workspace.DocumentPaths();foreach(var path in paths.Where(p=>File.Exists(p+".pending")&&!File.Exists(PendingDriveQueue.StatePath(p))))try{var doc=ProjectStore.Read(path);if(workspace.Remote(doc.Id)!=null)PendingDriveQueue.Track(path,doc,null);}catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException){}
   closedDriveAttempt=closedDriveQueue.RunOne(paths,path=>workspace.Document?.Id.ToString()+".cgs.json"==System.IO.Path.GetFileName(path),user.User.Sub,async(path,job)=>{
    var result=await new ClosedDrivePublisher(api,PublicationCast).Publish(workspace,path,job,()=>workspace.Document?.Id!=job.DocumentId&&!switchingDocument,stop.Token);
    if(result){driveStates.Remove(job.DocumentId);if(homeSaveId==job.DocumentId&&homeSaveStatus!=null)homeSaveStatus.Text=DriveState(ProjectStore.Read(path)).Label;}
    return result;
   },DateTimeOffset.UtcNow);await closedDriveAttempt;
  }finally{closedDriveAttempt=null;closedDriveCancellation=null;publishing.Release();}
 }
}
