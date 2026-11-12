namespace CheatGuys.Script.Core;

// Durable references only: documents, concurrency bases and receipts remain in
// their existing files. A queue entry never grants permissions or stores tokens.
public sealed record PendingDriveJob(Guid DocumentId,Guid ProjectId,string? Owner,string Generation,int Attempts,DateTimeOffset RetryAt,string Status);
public sealed class PendingDriveQueue
{
 readonly SemaphoreSlim processing=new(1,1);
 public static string StatePath(string path)=>path+".queue.json";
 public static PendingDriveJob? Read(string path)=>LocalStateFile.Read<PendingDriveJob>(StatePath(path),16384);
 public static void Track(string path,ScriptProject doc,string? owner)
 {
  if(doc.Identity?.ProjectId is not Guid project||!File.Exists(path+".pending"))return;
  var current=Read(path);if(current?.DocumentId==doc.Id&&current.ProjectId==project)owner??=current.Owner;
  // Track is called after a real local flush. A generation token avoids cloning
  // and hashing a long, image-heavy script on each debounce save.
  var generation=Guid.NewGuid().ToString("N");
  LocalStateFile.Write(StatePath(path),new PendingDriveJob(doc.Id,project,owner,generation,0,default,"En cola para Drive"));
 }
 public static void Complete(string path){if(!File.Exists(path+".pending"))File.Delete(StatePath(path));}
 public static void Retry(string path){if(Read(path) is {} job)LocalStateFile.Write(StatePath(path),job with{RetryAt=default});}
 public async Task<bool> RunOne(IEnumerable<string> paths,Func<string,bool> active,string? owner,Func<string,PendingDriveJob,Task<bool>> publish,DateTimeOffset now)
 {
  if(owner==null||!await processing.WaitAsync(0))return false;
  try{
   foreach(var path in paths.Distinct(StringComparer.OrdinalIgnoreCase)){
    if(active(path))continue;var job=Read(path);if(job==null)continue;
    if(!File.Exists(path+".pending")){Complete(path);continue;}
    if(job.RetryAt>now||job.Owner!=null&&job.Owner!=owner)continue;
    try{
     if(job.Owner==null){job=job with{Owner=owner};LocalStateFile.Write(StatePath(path),job);}
     if(!File.Exists(path)||File.Exists(path+".conflict"))throw new IOException(File.Exists(path)?"Conflicto por revisar":"No se encuentra la copia local");
     var doc=ProjectStore.Read(path);if(doc.Id!=job.DocumentId||doc.Identity?.ProjectId!=job.ProjectId)throw new IOException("La identidad local cambió; revisa el guion");
     if(await publish(path,job)&&!File.Exists(path+".pending")){
      var saved=ProjectStore.Read(path);var state=new DriveSaveState();state.Observe(DriveSaveState.Content(saved),now);
      if(DriveCheckpointStore.Restore(path+".drive.json",saved,state)){Complete(path);return true;}
      File.WriteAllText(path+".pending","Falta el recibo de Drive de esta revisión");throw new IOException("Falta confirmar el recibo de esta revisión");
     }
     throw new IOException("Pendiente; se volverá a intentar");
    }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or System.Net.WebSockets.WebSocketException){
     // A newer local generation must not inherit the previous attempt's result.
     if(Read(path) is {} latest&&latest.Generation==job.Generation){var attempts=Math.Min(job.Attempts+1,100);var finished=DateTimeOffset.UtcNow>now?DateTimeOffset.UtcNow:now;LocalStateFile.Write(StatePath(path),job with{Attempts=attempts,RetryAt=finished.AddSeconds(Math.Min(120,5*(1<<Math.Min(attempts-1,5)))),Status=ex is IOException?ex.Message:"Sin conexión o sesión; copia conservada"});}
     return true;
    }
   }return false;
  }finally{processing.Release();}
 }
}
