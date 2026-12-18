using System.IO;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed partial class StudioAccount
{
 internal async Task<string?> QueueOwner()=> (await Session())?.User.Sub;
 internal async Task<(string Owner,string Token)?> QueueIdentity()=>await Session() is {} s?(s.User.Sub,s.Session):null;
}
public partial class MainWindow
{
 readonly PendingDriveQueue closedDriveQueue=new();DocumentSession? backgroundDriveSession;Task? closedDriveAttempt;DateTimeOffset nextClosedDriveScan;
 void WaitForClosedDrive(){if(closedDriveAttempt is {IsCompleted:false} attempt)SourceProgressWindow.Run(this,async token=>{await attempt.WaitAsync(token);return true;},"Terminando la transferencia del guion cerrado…");}
 string? lastQueueSession;
 async Task ProcessClosedDrive(bool force=false)
 {
  if(closedDriveAttempt is {IsCompleted:false})return;
  if(!force&&DateTimeOffset.UtcNow<nextClosedDriveScan)return;nextClosedDriveScan=DateTimeOffset.UtcNow.AddSeconds(10);
  var identity=await NativeAccount.QueueIdentity();if(identity==null){lastQueueSession=null;return;}var owner=identity.Value.Owner;
  var documents=Catalog.Read().Where(p=>Production(p.ProjectId)?.Mode=="api").SelectMany(p=>p.Documents).ToArray();
  // Any new sign-in (same or different account) ends this author's session holds at once; other authors' holds stay.
  if(identity.Value.Token!=lastQueueSession){PendingDriveQueue.ReleaseSessionHolds(documents.Select(d=>d.Location),owner);foreach(var open in _sessions)if(open.DriveSave?.Hold==DriveHold.Session&&PendingDriveQueue.BelongsTo(open.Path,owner))open.DriveSave.Release();lastQueueSession=identity.Value.Token;}
  foreach(var entry in documents.Where(d=>File.Exists(d.Location+".pending")&&!File.Exists(PendingDriveQueue.StatePath(d.Location))))try{PendingDriveQueue.Track(entry.Location,ProjectStore.Read(entry.Location),null);}catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException){/* Preserve damaged files for explicit recovery. */}
  closedDriveAttempt=closedDriveQueue.RunOne(documents.Select(d=>d.Location),path=>_sessions.Any(s=>string.Equals(s.Path,path,StringComparison.OrdinalIgnoreCase)),owner,async(path,job)=>{
   using var lease=LockFor(path);var read=_documentRepository.Read(path);var session=new DocumentSession{Path=path,Project=read.Project,DiskHash=read.Revision,QueueOwner=owner};backgroundDriveSession=session;
   try{if(!DriveState(session).Pending&&File.Exists(path+".pending"))DriveState(session).MarkChanged(DateTimeOffset.UtcNow);await QueueDriveSave(session,true);if(DriveState(session) is {Pending:true} held)throw held.Hold==DriveHold.None?new IOException(held.Error??"Confirmación de Drive pendiente"):new DriveHoldException(held.Hold,held.Hold==DriveHold.Session?"session":File.Exists(path+".conflict")?"conflict":"permission",held.Error??"Requiere revisión");return !File.Exists(path+".pending");}
   finally{backgroundDriveSession=null;if(!_sessions.Contains(session)){if(_live.Remove(job.DocumentId,out var link)){PersistLive(link);link.Socket?.Dispose();}}else{session.QueueOwner=null;session.Lock=LockForReopenedQueuedDocument(path,lease);}}
  },DateTimeOffset.UtcNow);try{await closedDriveAttempt;}finally{closedDriveAttempt=null;}
 }
 // The existing lease belongs to the background attempt. A reopened tab takes
 // its own lease after that attempt releases it; OpenProject handles the handoff.
 FileStream? LockForReopenedQueuedDocument(string path,FileStream lease){lease.Dispose();return LockFor(path);}
}
