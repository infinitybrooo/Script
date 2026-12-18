namespace CheatGuys.Script.Core;

// Durable references only: documents, concurrency bases and receipts remain in
// their existing files. A queue entry never grants permissions or stores tokens.
public sealed record PendingDriveJob(Guid DocumentId,Guid ProjectId,string? Owner,string Generation,int Attempts,DateTimeOffset RetryAt,string Status,DriveHold Hold=DriveHold.None,string? Code=null,DateTimeOffset? LastAttempt=null);
public sealed class PendingDriveQueue
{
 // One pass per process: a recreated page or a background job gets its own instance.
 static readonly SemaphoreSlim processing=new(1,1);
 public static bool BelongsTo(string path,string owner)=>Read(path)?.Owner is not {} author||author==owner;
 // Every publication of a device copy, automatic or by hand, belongs to the account that left it pending.
 public static string RequireAuthor(string path,string account)=>BelongsTo(path,account)?account:throw new DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor");
 public static string StatePath(string path)=>path+".queue.json";
 public static PendingDriveJob? Read(string path)=>LocalStateFile.Read<PendingDriveJob>(StatePath(path),16384);
 public static void Track(string path,ScriptProject doc,string? owner)
 {
  if(doc.Identity?.ProjectId is not Guid project||!File.Exists(path+".pending"))return;
  var current=Read(path);
  // Until the pending save is confirmed, the first author keeps it: another account
  // flushing the same device copy must not publish that author's changes as its own.
  if(current?.DocumentId==doc.Id&&current.ProjectId==project)owner=current.Owner??owner;
  // Track is called after a real local flush. A generation token avoids cloning
  // and hashing a long, image-heavy script on each debounce save.
  var generation=Guid.NewGuid().ToString("N");
  LocalStateFile.Write(StatePath(path),new PendingDriveJob(doc.Id,project,owner,generation,0,default,"En cola para Drive"));
 }
 public static void Complete(string path){if(!File.Exists(path+".pending"))File.Delete(StatePath(path));}
 public static void Retry(string path){if(Read(path) is {} job)LocalStateFile.Write(StatePath(path),job with{RetryAt=default,Hold=DriveHold.None,Code=null});}
 // A new sign-in by the same author ends a session hold; other accounts never release it.
 public static void ReleaseSessionHolds(IEnumerable<string> paths,string owner){foreach(var path in paths)if(Read(path) is {Hold:DriveHold.Session} job&&job.Owner==owner)LocalStateFile.Write(StatePath(path),job with{RetryAt=default,Hold=DriveHold.None,Code=null});}
 public static TimeSpan Backoff(int attempts,double jitter)=>TimeSpan.FromSeconds(Math.Min(120,Math.Round(5*(1<<Math.Min(Math.Max(attempts,1)-1,5))*Math.Clamp(jitter,0.8,1.2))));
 public async Task<bool> RunOne(IEnumerable<string> paths,Func<string,bool> active,string? owner,Func<string,PendingDriveJob,Task<bool>> publish,DateTimeOffset now)
 {
  if(owner==null||!await processing.WaitAsync(0))return false;
  try{
   foreach(var path in paths.Distinct(StringComparer.OrdinalIgnoreCase)){
    if(active(path))continue;var job=Read(path);if(job==null)continue;
    if(!File.Exists(path+".pending")){Complete(path);continue;}
    if(job.Hold==DriveHold.Person||job.RetryAt>now||job.Owner!=null&&job.Owner!=owner)continue;
    try{
     if(job.Owner==null){job=job with{Owner=owner};LocalStateFile.Write(StatePath(path),job);}
     if(!File.Exists(path)||File.Exists(path+".conflict"))throw File.Exists(path)?new DriveHoldException(DriveHold.Person,"conflict","Conflicto por revisar"):new DriveHoldException(DriveHold.Person,"local_missing","No se encuentra la copia local");
     var doc=ProjectStore.Read(path);if(doc.Id!=job.DocumentId||doc.Identity?.ProjectId!=job.ProjectId)throw new DriveHoldException(DriveHold.Person,"identity_changed","La identidad local cambió; revisa el guion");
     if(await publish(path,job)&&!File.Exists(path+".pending")){
      var saved=ProjectStore.Read(path);var state=new DriveSaveState();state.Observe(DriveSaveState.Content(saved),now);
      if(DriveCheckpointStore.Restore(path+".drive.json",saved,state)){Complete(path);return true;}
      File.WriteAllText(path+".pending","Falta el recibo de Drive de esta revisión");throw new IOException("Falta confirmar el recibo de esta revisión");
     }
     throw new IOException("Pendiente; se volverá a intentar");
    }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or System.Net.WebSockets.WebSocketException){
     // A newer local generation must not inherit the previous attempt's result.
     // A hold (conflict, permission, session) still applies to the newer generation the publisher itself saved.
     var hold=(ex as DriveHoldException)?.Hold??DriveHold.None;
     if(Read(path) is {} latest&&(latest.Generation==job.Generation||hold!=DriveHold.None&&latest.DocumentId==job.DocumentId&&latest.Owner==job.Owner)){
      job=latest;var attempts=Math.Min(job.Attempts+1,100);var finished=DateTimeOffset.UtcNow>now?DateTimeOffset.UtcNow:now;
      var retry=hold switch{DriveHold.Person=>DateTimeOffset.MaxValue,DriveHold.Session=>finished.AddMinutes(10),_=>finished+Backoff(attempts,Random.Shared.NextDouble()*0.4+0.8)};
      LocalStateFile.Write(StatePath(path),job with{Attempts=attempts,RetryAt=retry,Hold=hold,Code=(ex as DriveHoldException)?.Code,LastAttempt=finished,Status=ex is IOException?ex.Message:"Sin conexión o sesión; copia conservada"});
     }
     return true;
    }
   }return false;
  }finally{processing.Release();}
 }
}
