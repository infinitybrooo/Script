using CheatGuys.Script.Core;using InfinityScript.Client;
static class PendingDriveTests
{
 sealed class SwitchingCast(Action switchAccount):IReadOnlyList<Character>
 {
  public int Count=>0;
  public Character this[int index]=>throw new ArgumentOutOfRangeException(nameof(index));
  public IEnumerator<Character> GetEnumerator(){switchAccount();yield break;}
  System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>GetEnumerator();
 }
 public static async Task Run(string root,Action<bool,string> check)
 {
  root=Path.Combine(root,"closed-queue");Directory.CreateDirectory(root);var now=DateTimeOffset.UtcNow.AddMinutes(5);var owner="author";var project=Guid.NewGuid();
  (string Path,ScriptProject Doc) New(string name){var doc=new ScriptProject{Title=name,Identity=new(){ProjectId=project,Category=ScriptCategory.Episode,Season=1,Episode=name}};var path=Path.Combine(root,doc.Id+".cgs.json");ProjectStore.Save(path,doc);File.WriteAllText(path+".pending","local");PendingDriveQueue.Track(path,doc,owner);return(path,doc);}
  void Receipt(string path){var doc=ProjectStore.Read(path);var state=new DriveSaveState();var stamp=DriveSaveState.Content(doc);state.Observe(stamp,now);DriveCheckpointStore.Confirm(path+".drive.json",doc,state,stamp,new(new string('a',64),SharedScript.Fingerprint(SharedScript.Elements(doc)),DateTimeOffset.UtcNow.ToUnixTimeSeconds()));File.Delete(path+".pending");}
  var a=New("A");var b=New("B");var c=New("C");var attempts=new List<string>();
  await new PendingDriveQueue().RunOne([a.Path,b.Path,c.Path],p=>p==b.Path,owner,(p,j)=>{attempts.Add(p);throw new HttpRequestException("offline");},now);
  check(PendingDriveQueue.Read(a.Path)?.Attempts==1&&File.Exists(a.Path+".pending"),"Closed queue persists a failed attempt and keeps the editable pending");
  var diagnostic=SyncDiagnostics.Inspect(a.Path,false,StudioSync.Offline,null,"sensitive-cgs","sensitive-word",now.ToUnixTimeSeconds(),PendingDriveQueue.Read(a.Path));
  check(diagnostic is {Device:DeviceSync.Saved,Studio:StudioSync.Offline,Drive:DriveSync.Pending,Word:true,Attempts:1,RetryAt:not null},"Offline draft retains a historical pair and retry time separately");
  var report=diagnostic.Report(new Version(1,2,3),now,Guid.NewGuid());
  check(!report.Contains("sensitive")&&!report.Contains(owner)&&!report.Contains(root)&&!report.Contains(a.Doc.Id.ToString())&&report.Contains("studio=Offline"),"Diagnostic contains only typed codes, version and anonymous operation data");
  check(SyncDiagnostics.Collaboration(true,true,false,false,true)==StudioSync.Rejected&&SyncDiagnostics.Collaboration(true,true,false,true,true)==StudioSync.Conflict&&SyncDiagnostics.Collaboration(false,true,false,false,false)==StudioSync.Unknown,"Rejections, conflicts and closed rooms never count as live confirmations");
  var dirty=SyncDiagnostics.Inspect(a.Path,true,StudioSync.Confirmed,null,"cgs",null,long.MaxValue,null);
  check(dirty is {Device:DeviceSync.Unsaved,Studio:StudioSync.Waiting,Published:null,Word:false},"Unsaved edits and malformed timestamps cannot invent confirmation");
  check(SyncDiagnostics.Catalog(null,false,null).Contains("por descargar")&&SyncDiagnostics.Catalog(0,false,new(){RemoteCharactersLoaded=true}).Contains("vacía · 0 fichas"),"Not downloaded differs from empty production");
  var closed=New("closed");File.Delete(closed.Path+".pending");File.WriteAllText(closed.Path+".conflict","review");
  check(SyncDiagnostics.Inspect(closed.Path,false,StudioSync.Unknown,null,"cgs","word",1,null).Drive==DriveSync.Conflict,"Conflict without pending marker wins over a historical pair");
  File.Delete(closed.Path+".conflict");
  check(SyncDiagnostics.Inspect(closed.Path,false,StudioSync.Confirmed,null,"cgs",null,1,null).Drive==DriveSync.Editable,"Studio confirmation and editable receipt do not imply Word publication");
  var restarted=new PendingDriveQueue();await restarted.RunOne([a.Path,b.Path,c.Path],p=>p==b.Path,owner,(p,j)=>{attempts.Add(p);Receipt(p);return Task.FromResult(true);},now.AddSeconds(1));
  check(attempts.SequenceEqual([a.Path,c.Path])&&!File.Exists(PendingDriveQueue.StatePath(c.Path))&&File.Exists(b.Path+".pending"),"Restarted queue skips the active chapter and backoff without starving another closed chapter");
  var called=false;await restarted.RunOne([a.Path],_=>false,"other-account",(p,j)=>{called=true;return Task.FromResult(true);},now.AddMinutes(1));
  check(!called&&File.Exists(a.Path+".pending"),"Account switch cannot silently publish another author's queued work");
  await restarted.RunOne([a.Path],_=>false,owner,(p,j)=>{File.Delete(p+".pending");return Task.FromResult(true);},now.AddMinutes(1));
  check(File.Exists(a.Path+".pending")&&PendingDriveQueue.Read(a.Path)!.Status.Contains("recibo"),"An upload callback without a matching Drive receipt cannot report saved");
  File.WriteAllText(a.Path+".conflict","review");PendingDriveQueue.Retry(a.Path);called=false;await restarted.RunOne([a.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now.AddMinutes(2));
  check(!called&&File.Exists(a.Path+".conflict")&&File.Exists(a.Path+".pending"),"Retry never resolves a conflict or overwrites either version automatically");
  var changed=New("changed");var oldJob=PendingDriveQueue.Read(changed.Path)!;await restarted.RunOne([changed.Path],_=>false,owner,(p,j)=>{var doc=ProjectStore.Read(p);doc.Scenes[0].Blocks[0].Text="New edit during the upload";ProjectStore.Save(p,doc);PendingDriveQueue.Track(p,doc,owner);throw new IOException("old failure");},now);
  check(PendingDriveQueue.Read(changed.Path) is {Attempts:0} current&&current.Generation!=oldJob.Generation,"An old transfer failure cannot replace the queue entry for a newer edit");
  var gate=New("serialized");var entered=new TaskCompletionSource();var release=new TaskCompletionSource();var running=restarted.RunOne([gate.Path],_=>false,owner,async(p,j)=>{entered.SetResult();await release.Task;Receipt(p);return true;},now);await entered.Task;
  called=false;var duplicate=await restarted.RunOne([gate.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now);release.SetResult();await running;
  check(!duplicate&&!called&&!File.Exists(gate.Path+".pending")&&!File.Exists(PendingDriveQueue.StatePath(gate.Path)),"Only one queue pass uploads a chapter and a verified receipt clears its durable entry");
  var wrong=New("wrong-id");var other=ProjectCodec.Clone(wrong.Doc);other.Id=Guid.NewGuid();ProjectStore.Save(wrong.Path,other);called=false;await restarted.RunOne([wrong.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now);
  check(!called&&File.Exists(wrong.Path+".pending"),"A changed document identity is rejected before network publication");
  var damaged=New("damaged");File.WriteAllText(PendingDriveQueue.StatePath(damaged.Path),"{");check(PendingDriveQueue.Read(damaged.Path)==null&&Directory.GetFiles(root,"*.queue.json.damaged-*").Length==1&&ProjectStore.Read(damaged.Path).Id==damaged.Doc.Id,"Damaged queue metadata is quarantined without altering the script");
  var missing=New("missing");File.Delete(missing.Path);called=false;await restarted.RunOne([missing.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now);
  check(!called&&File.Exists(PendingDriveQueue.StatePath(missing.Path)),"A missing local document retains its recovery record");

  var held=New("held");File.WriteAllText(held.Path+".conflict","review");called=false;
  await restarted.RunOne([held.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now);
  await restarted.RunOne([held.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now.AddDays(3));
  check(!called&&PendingDriveQueue.Read(held.Path) is {Hold:DriveHold.Person,Code:"conflict"} h&&h.RetryAt==DateTimeOffset.MaxValue,"A conflict is held for a person and never retried by time");
  File.Delete(held.Path+".conflict");PendingDriveQueue.Retry(held.Path);
  await restarted.RunOne([held.Path],_=>false,owner,(p,j)=>{Receipt(p);return Task.FromResult(true);},now);
  check(!File.Exists(held.Path+".pending")&&PendingDriveQueue.Read(held.Path)==null,"Resolving the conflict and retrying releases the hold and publishes");

  var session=New("session");await restarted.RunOne([session.Path],_=>false,owner,(p,j)=>throw new DriveHoldException(DriveHold.Session,"session","Inicia sesión de nuevo"),now);
  check(PendingDriveQueue.Read(session.Path) is {Hold:DriveHold.Session} s&&s.RetryAt>=now.AddMinutes(10)&&s.LastAttempt!=null,"A session hold waits ten minutes instead of the short backoff");
  PendingDriveQueue.ReleaseSessionHolds([session.Path],"other-account");check(PendingDriveQueue.Read(session.Path)!.Hold==DriveHold.Session,"Another account cannot release a held job");
  PendingDriveQueue.ReleaseSessionHolds([session.Path],owner);check(PendingDriveQueue.Read(session.Path) is {Hold:DriveHold.None} r&&r.RetryAt==default,"Signing in again releases session holds immediately");

  check(PendingDriveQueue.Backoff(1,1)==TimeSpan.FromSeconds(5)&&PendingDriveQueue.Backoff(10,1)==TimeSpan.FromSeconds(120)&&PendingDriveQueue.Backoff(3,0.8)==TimeSpan.FromSeconds(16)&&PendingDriveQueue.Backoff(3,1.2)==TimeSpan.FromSeconds(24)&&PendingDriveQueue.Backoff(10,1.2)==TimeSpan.FromSeconds(120),"Transient backoff is exponential, capped at 120 s and jittered within ±20%");

  var legacy=New("legacy");File.WriteAllText(PendingDriveQueue.StatePath(legacy.Path),$$"""{"DocumentId":"{{legacy.Doc.Id}}","ProjectId":"{{project}}","Owner":"{{owner}}","Generation":"g","Attempts":2,"RetryAt":"0001-01-01T00:00:00+00:00","Status":"En cola para Drive"}""");
  check(PendingDriveQueue.Read(legacy.Path) is {Hold:DriveHold.None,Code:null,Attempts:2},"Queue entries written by 1.10 load without the new fields");

  var heldDiag=SyncDiagnostics.Inspect(session.Path,false,StudioSync.Unknown,null,null,null,0,PendingDriveQueue.Read(session.Path)! with{Hold=DriveHold.Person,RetryAt=DateTimeOffset.MaxValue});
  check(heldDiag.Hold==DriveHold.Person&&heldDiag.RetryAt==null&&heldDiag.Details().Contains("requiere tu revisión"),"Diagnostics show a person hold without a misleading retry time");

  check(DriveHolds.FromApi(new StudioApiException(401,"x")) is DriveHoldException{Hold:DriveHold.Session,Code:"session"}
   &&DriveHolds.FromApi(new StudioApiException(503,"x","drive_reauthorization_required")) is DriveHoldException{Hold:DriveHold.Session,Code:"drive_admin"}
   &&DriveHolds.FromApi(new StudioApiException(409,"x","document_conflict")) is DriveHoldException{Hold:DriveHold.Person,Code:"conflict"}
   &&DriveHolds.FromApi(new StudioApiException(403,"x")) is DriveHoldException{Hold:DriveHold.Person,Code:"permission"}
   &&DriveHolds.FromApi(new StudioApiException(409,"x","workflow_edit_forbidden")) is DriveHoldException{Hold:DriveHold.Person,Code:"permission"}
   &&DriveHolds.FromApi(new StudioApiException(503,"x")) is StudioApiException{Status:503}
   &&DriveHolds.FromApi(new StudioApiException(409,"x","shared_document_changed")) is StudioApiException{Status:409}
   &&DriveHolds.FromApi(new StudioApiException(409,"x","workflow_publication_busy")) is StudioApiException
   &&DriveHolds.FromApi(new StudioApiException(503,"x","workflow_projection_pending")) is StudioApiException
   &&DriveHolds.FromApi(new StudioApiException(409,"x","workflow_publication_expired")) is StudioApiException
   &&DriveHolds.FromApi(new StudioApiException(409,"x","workflow_request_stale")) is StudioApiException
   &&DriveHolds.FromApi(new StudioApiException(409,"x","episode_number_busy")) is StudioApiException,
   "Closed-queue API errors map to session, person or transient handling");

  string Foreign(){var f=New("foreign");File.Delete(PendingDriveQueue.StatePath(f.Path));PendingDriveQueue.Track(f.Path,f.Doc,"someone-else");return f.Path;}
  var shared=new PendingDriveQueue();var job=New("worker-and-page");var pageGate=new TaskCompletionSource();int publishes=0;
  var page=shared.RunOne([job.Path],_=>false,owner,async(p,j)=>{Interlocked.Increment(ref publishes);await pageGate.Task;Receipt(p);return true;},now);
  var worker=await new PendingDriveQueue().RunOne([job.Path],_=>false,owner,(p,j)=>{Interlocked.Increment(ref publishes);return Task.FromResult(true);},now);
  pageGate.SetResult();await page;
  check(!worker&&publishes==1&&!File.Exists(job.Path+".pending"),"Background worker and a recreated page share one queue pass per process");
  check(PendingDriveQueue.BelongsTo(job.Path,owner)&&!PendingDriveQueue.BelongsTo(Foreign(),owner)&&PendingDriveQueue.BelongsTo(Path.Combine(root,"untracked.cgs.json"),owner),"Only the author's (or untracked) open documents count as theirs");

  var inherited=New("inherited");var firstGeneration=PendingDriveQueue.Read(inherited.Path)!.Generation;PendingDriveQueue.Track(inherited.Path,inherited.Doc,"other");
  check(PendingDriveQueue.Read(inherited.Path) is {} kept&&kept.Owner==owner&&kept.Generation!=firstGeneration&&!PendingDriveQueue.BelongsTo(inherited.Path,"other"),"Another account saving the same device copy does not take over its pending author");
  var foreignAuthor=false;try{PendingDriveQueue.RequireAuthor(inherited.Path,"other");}catch(DriveHoldException ex){foreignAuthor=ex is {Hold:DriveHold.Session,Code:"account_changed"};}
  check(foreignAuthor&&PendingDriveQueue.RequireAuthor(inherited.Path,owner)==owner&&PendingDriveQueue.RequireAuthor(Path.Combine(root,"none.cgs.json"),"other")=="other","Saving by hand requires the pending author too");
  File.Delete(inherited.Path+".pending");PendingDriveQueue.Complete(inherited.Path);File.WriteAllText(inherited.Path+".pending","local");PendingDriveQueue.Track(inherited.Path,inherited.Doc,"other");
  check(PendingDriveQueue.Read(inherited.Path)?.Owner=="other","Once the author's pending save is confirmed, the next account owns its own edits");

  var regenerated=New("regenerated");await restarted.RunOne([regenerated.Path],_=>false,owner,(p,j)=>{PendingDriveQueue.Track(p,ProjectStore.Read(p),owner);throw new DriveHoldException(DriveHold.Person,"permission","Tu cuenta no puede editar este proyecto");},now);
  check(PendingDriveQueue.Read(regenerated.Path) is {Hold:DriveHold.Person,Code:"permission"},"A hold survives the publisher saving a newer generation during the same attempt");

  var openState=new DriveSaveState();openState.Observe("open",now);openState.Held(DriveHold.Person,"conflicto",now,"conflict");
  var activeDiag=SyncDiagnostics.Inspect(session.Path,false,StudioSync.Unknown,openState,null,null,0,PendingDriveQueue.Read(session.Path) with{Hold=DriveHold.None,RetryAt=default});
  check(activeDiag.Hold==DriveHold.Person&&activeDiag.RetryAt==null,"Diagnostics prefer the open document's hold over the queue entry");

  var author=new StudioSession(new string('a',64),now.ToUnixTimeSeconds(),new(owner,"Autor","editor"));
  var secondSession=author with{Session=new string('b',64),User=author.User with{Sub="other"}};
  var row=new RemoteDocument(project.ToString(),a.Doc.Id.ToString(),new string('c',64),"A",1);
  var calls=0;string? bearer=null;
  var client=new StudioClient(new ResponseHandler(request=>{
   calls++;bearer=request.Headers.Authorization?.Parameter;
   return new(System.Net.HttpStatusCode.OK){Content=new StringContent(System.Text.Json.JsonSerializer.Serialize(row))};
  })){Session=secondSession};
  async Task<bool> Held(IReadOnlyList<Character>? cast=null){
   try{await client.Publish(a.Doc,null,cast:cast,expectedSub:owner);return false;}
   catch(DriveHoldException ex){return ex is {Hold:DriveHold.Session,Code:"account_changed",Message:"La cuenta cambió; pendiente para su autor"}&&calls==0;}
  }
  check(await Held(),"A different account cannot send the open document");
  client.Session=author;
  check(await Held(new SwitchingCast(()=>client.Session=secondSession))&&client.Session==secondSession,"Switching accounts during Word generation prevents HTTP publication");
  client.Session=author;
  check(await client.Publish(a.Doc,null,expectedSub:owner)==row&&calls==1&&bearer==author.Session,"The author publishes once with their own token");
 }
}
