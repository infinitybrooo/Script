using System.Text.Json;
using System.Threading.Channels;
using CheatGuys.Script.Core;
namespace InfinityScript.Client;

// A separate document/link is used; the editor's active workspace is never
// switched to another episode to empty the queue.
public sealed class ClosedDrivePublisher(StudioClient api,Func<ScriptProject,IReadOnlyList<Character>>? cast=null)
{
 public async Task<bool> Publish(DocumentWorkspace workspace,string path,PendingDriveJob job,Func<bool> stillClosed,CancellationToken token)
 {
  try{return await PublishCore(workspace,path,job,stillClosed,token);}
  catch(StudioApiException ex){throw DriveHolds.FromApi(ex);}
 }
 async Task<bool> PublishCore(DocumentWorkspace workspace,string path,PendingDriveJob job,Func<bool> stillClosed,CancellationToken token)
 {
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(35));token=timeout.Token;
  var account=api.Session??throw new StudioApiException(401,"Inicia sesión de nuevo");
  void Guard(){token.ThrowIfCancellationRequested();if(!stillClosed()||!ReferenceEquals(account,api.Session))throw new OperationCanceledException("El guion se abrió o la cuenta cambió");}
  Guard();var access=await StudioAccessSnapshot.Load(api,token);Guard();if(!access.CanEdit(job.ProjectId))throw new DriveHoldException(DriveHold.Person,"permission","Tu cuenta no puede editar este proyecto");
  var repository=new LocalDocumentRepository();var read=repository.Read(path);var doc=read.Project;var diskHash=read.Revision;
  if(doc.Id!=job.DocumentId||doc.Identity?.ProjectId!=job.ProjectId)throw new DriveHoldException(DriveHold.Person,"identity_changed","La identidad local cambió");
  var previous=workspace.Remote(doc.Id)??throw new IOException("Falta el destino oficial; abre el capítulo desde el estudio");
  var state=new DriveSaveState();state.Observe(DriveSaveState.Content(doc),DateTimeOffset.UtcNow);
  if(DriveCheckpointStore.Restore(path+".drive.json",doc,state)){Guard();File.Delete(path+".pending");return true;}
  var incoming=Channel.CreateBounded<JsonElement>(new BoundedChannelOptions(16){SingleReader=true,SingleWriter=true});
  using var link=api.OpenLiveSession(path+".live.json");link.AuthenticationLost=()=>api.Invalidate(account);
  link.Bootstrap=async()=>await api.Download((await api.Documents(job.ProjectId.ToString(),token)).Single(r=>r.Document_id==doc.Id.ToString()),token);link.Message=message=>{if(!incoming.Writer.TryWrite(message))incoming.Writer.TryComplete(new IOException("Demasiados mensajes; se reintentará"));};
  link.Disconnected=message=>incoming.Writer.TryComplete(new IOException(message));
  var workflow=await api.Workflow(job.ProjectId.ToString(),doc.Id.ToString(),token);if(!workflow.Capabilities.Edit)throw new DriveHoldException(DriveHold.Person,"permission",WorkflowMessages.Describe("workflow_edit_forbidden"));link.ConfigureWorkflow(workflow,access.Projects.FirstOrDefault(p=>p.Id==job.ProjectId.ToString())?.Effective_role??access.Profile.Role,account.User.Sub);
  await link.Connect(account,doc,token);
  while(true){
   JsonElement msg;try{msg=await incoming.Reader.ReadAsync(token);}catch(ChannelClosedException ex){throw new IOException("Colaboración desconectada; se reintentará",ex);}Guard();var updated=await link.Accept(msg,doc,File.Exists(path+".pending"));
   if(updated!=null){Guard();diskHash=repository.Save(path,updated,diskHash);doc=updated;link.Settle(doc);PendingDriveQueue.Track(path,doc,account.User.Sub);}
   if(link.Conflict){File.WriteAllText(path+".conflict","Conflicto colaborativo; ambas versiones conservadas");throw new DriveHoldException(DriveHold.Person,"conflict","Conflicto por revisar");}
   if(link.Rejection!=null)throw new IOException(link.Rejection);
   if(!link.Ready)continue;await link.Flush(doc);if(!link.Pending)break;
   // Nothing else will arrive for a cast that cannot be sent: wait for its author instead of timing out.
   if(link.CastBlocked)throw new DriveHoldException(DriveHold.Person,"cast_too_large",SharedScript.CharactersTooLarge);
  }
  Guard();var fingerprint=link.Fingerprint(doc);var stamp=DriveSaveState.Content(doc);state.Observe(stamp,DateTimeOffset.UtcNow);
  RemoteDocument? row=null;
  if(link.DriveReceipt is {} receipt&&receipt.Fingerprint==fingerprint){
   var latest=(await api.Documents(job.ProjectId.ToString(),token)).SingleOrDefault(r=>r.Document_id==doc.Id.ToString());
   if(latest?.Hash==receipt.Hash&&ProjectEquivalence.SameContent(doc,await api.Download(latest,token)))row=latest;
  }
  Guard();try{row??=await api.Publish(doc,previous.Hash,fingerprint,token,link.WorkflowVersion,cast?.Invoke(doc),account.User.Sub);}catch(StudioApiException ex)when(ex.Status==409&&ex.Code=="document_conflict"){File.WriteAllText(path+".conflict","La revisión de Drive cambió; compara antes de publicar");throw DriveHolds.FromApi(ex);}Guard();
  // Another process must not have replaced this local file during the upload.
  if(repository.Read(path).Revision!=diskHash)throw new IOException("La copia local cambió durante el envío; pendiente conservado");
  workspace.RememberRemote(doc.Id,row);DriveCheckpointStore.Confirm(path+".drive.json",doc,state,stamp,new(row.Hash,fingerprint,row.Updated_at));
  File.Delete(path+".pending");File.Delete(path+".conflict");return true;
 }
}
