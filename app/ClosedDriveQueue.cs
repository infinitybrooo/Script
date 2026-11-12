using System.IO;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed partial class StudioAccount
{
 internal async Task<string?> QueueOwner()=> (await Session())?.User.Sub;
}
public partial class MainWindow
{
 readonly PendingDriveQueue closedDriveQueue=new();DocumentSession? backgroundDriveSession;Task? closedDriveAttempt;DateTimeOffset nextClosedDriveScan;
 void WaitForClosedDrive(){if(closedDriveAttempt is {IsCompleted:false} attempt)SourceProgressWindow.Run(this,async token=>{await attempt.WaitAsync(token);return true;},"Terminando la transferencia del guion cerrado…");}
 async Task ProcessClosedDrive(bool force=false)
 {
  if(closedDriveAttempt is {IsCompleted:false})return;
  if(!force&&DateTimeOffset.UtcNow<nextClosedDriveScan)return;nextClosedDriveScan=DateTimeOffset.UtcNow.AddSeconds(10);
  var owner=await NativeAccount.QueueOwner();if(owner==null)return;
  var documents=Catalog.Read().Where(p=>Production(p.ProjectId)?.Mode=="api").SelectMany(p=>p.Documents).ToArray();
  foreach(var entry in documents.Where(d=>File.Exists(d.Location+".pending")&&!File.Exists(PendingDriveQueue.StatePath(d.Location))))try{PendingDriveQueue.Track(entry.Location,ProjectStore.Read(entry.Location),null);}catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException){/* Preserve damaged files for explicit recovery. */}
  closedDriveAttempt=closedDriveQueue.RunOne(documents.Select(d=>d.Location),path=>_sessions.Any(s=>string.Equals(s.Path,path,StringComparison.OrdinalIgnoreCase)),owner,async(path,job)=>{
   using var lease=LockFor(path);var read=_documentRepository.Read(path);var session=new DocumentSession{Path=path,Project=read.Project,DiskHash=read.Revision,QueueOwner=owner};backgroundDriveSession=session;
   try{if(!DriveState(session).Pending&&File.Exists(path+".pending"))DriveState(session).MarkChanged(DateTimeOffset.UtcNow);await QueueDriveSave(session,true);if(DriveState(session).Pending)throw new IOException(DriveState(session).Error??"Confirmación de Drive pendiente");return !File.Exists(path+".pending");}
   finally{backgroundDriveSession=null;if(!_sessions.Contains(session)){if(_live.Remove(job.DocumentId,out var link)){PersistLive(link);link.Socket?.Dispose();}}else{session.QueueOwner=null;session.Lock=LockForReopenedQueuedDocument(path,lease);}}
  },DateTimeOffset.UtcNow);try{await closedDriveAttempt;}finally{closedDriveAttempt=null;}
 }
 // The existing lease belongs to the background attempt. A reopened tab takes
 // its own lease after that attempt releases it; OpenProject handles the handoff.
 FileStream? LockForReopenedQueuedDocument(string path,FileStream lease){lease.Dispose();return LockFor(path);}
}
