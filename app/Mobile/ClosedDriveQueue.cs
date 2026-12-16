using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 readonly PendingDriveQueue closedDriveQueue=new();CancellationTokenSource? closedDriveCancellation;Task? closedDriveAttempt;DateTimeOffset nextClosedDriveScan;
 void TrackPendingDrive(){if(workspace.Document is {} doc&&workspace.Remote(doc.Id)!=null)PendingDriveQueue.Track(workspace.PathFor(doc.Id),doc,api.Session?.User.Sub);}
 async Task StopClosedDrive(){closedDriveCancellation?.Cancel();if(closedDriveAttempt is {} task)try{await task;}catch(OperationCanceledException){} }
 async Task ProcessClosedDrive(bool force=false)
 {
  if(!initialized||switchingDocument||!api.HasSession||!force&&DateTimeOffset.UtcNow<nextClosedDriveScan||!await publishing.WaitAsync(0))return;
  nextClosedDriveScan=DateTimeOffset.UtcNow.AddSeconds(5);
  using var stop=new CancellationTokenSource();closedDriveCancellation=stop;var user=api.Session!;
  try{
   var paths=workspace.DocumentPaths();foreach(var path in paths.Where(p=>File.Exists(p+".pending")&&!File.Exists(PendingDriveQueue.StatePath(p))))try{var doc=ProjectStore.Read(path);if(workspace.Remote(doc.Id)!=null)PendingDriveQueue.Track(path,doc,null);}catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException){}
   closedDriveAttempt=closedDriveQueue.RunOne(paths,path=>workspace.Document?.Id.ToString()+".cgs.json"==System.IO.Path.GetFileName(path),user.User.Sub,async(path,job)=>{
    var result=await new ClosedDrivePublisher(api,PublicationCast).Publish(workspace,path,job,()=>workspace.Document?.Id!=job.DocumentId&&!switchingDocument,stop.Token);
    if(result){driveStates.Remove(job.DocumentId);if(homeSaveId==job.DocumentId&&homeSaveStatus!=null)homeSaveStatus.Text=DriveState(ProjectStore.Read(path)).Label;}
    return result;
   },DateTimeOffset.UtcNow);await closedDriveAttempt;
  }finally{closedDriveAttempt=null;closedDriveCancellation=null;publishing.Release();}
 }
}
