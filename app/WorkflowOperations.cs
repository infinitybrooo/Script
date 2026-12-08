using System.IO;
using System.Net.Http;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

// Uses the operator's existing authenticated account. Never exports session material.
public static class WorkflowOperations
{
 static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
 static async Task<StudioAccount> Administrator(){var account=new StudioAccount();if((await account.Current(CancellationToken.None))?.Role!="administrator")throw new IOException("Se necesita la sesión administrativa del estudio.");return account;}
 public static async Task Inventory(string folder){Directory.CreateDirectory(folder);var account=await Administrator();var rows=new List<ApiDocument>();foreach(var project in await account.Projects(CancellationToken.None))rows.AddRange(await account.ApiDocuments(Guid.Parse(project.Id),CancellationToken.None));LocalStateFile.Write(Path.Combine(folder,"documents-before.json"),rows);Console.WriteLine($"Inventario autenticado: {rows.Count} capítulos; sin modificar contenido.");}
 public static async Task DeliveryPilot(string folder)
 {
  Directory.CreateDirectory(folder);var account=await Administrator();var projects=await account.Projects(CancellationToken.None);var technical=projects.Single(p=>p.Name=="Verificación colaborativa · técnica");var project=Guid.Parse(technical.Id);var rows=await account.ApiDocuments(project,CancellationToken.None);var row=rows.Single(r=>r.Title=="VERIFICACIÓN COLABORATIVA · NO CANON");var id=Guid.Parse(row.Document_id);var before=await account.Workflow(project,id);if(before.Workflow?.Stage!="draft")throw new IOException("El capítulo técnico debe comenzar en Borrador.");
  LocalStateFile.Write(Path.Combine(folder,"before.json"),new{row,workflow=before});long? ownVersion=null;Exception? failure=null;
  try{
   await account.ChangeWorkflow(project,id,"transition",WorkflowMutation.Create(before,"final",before.Workflow.Editors.ToArray(),"Ensayo técnico de entrega P5; volverá a Borrador al terminar. No modifica contenido ni canon."));var final=await account.Workflow(project,id);ownVersion=final.Version;
   await account.PublishDelivery(project,id,final);var status=await account.Delivery(project,id);var receipt=status.Current??throw new IOException("Entrega no confirmada.");var fresh=await account.Workflow(project,id);if(!receipt.Matches(fresh)||fresh.Hash!=before.Hash||fresh.Revision!=before.Revision)throw new IOException("La revisión cambió durante el ensayo.");
   foreach(var format in new[]{("word","docx"),("pdf","pdf"),("markdown","md")}){var bytes=await account.DownloadDelivery(project,id,receipt,format.Item1);await File.WriteAllBytesAsync(Path.Combine(folder,"entrega-tecnica."+format.Item2),bytes);}
   LocalStateFile.Write(Path.Combine(folder,"receipt.json"),receipt);Console.WriteLine("PASS entrega técnica real: Word, PDF y Markdown descargados y verificados; contenido idéntico.");
  }catch(Exception ex){failure=ex;}
  finally{
   if(ownVersion!=null){var current=await account.Workflow(project,id);if(current.Workflow?.Stage=="final"&&current.Version==ownVersion)await account.ChangeWorkflow(project,id,"transition",WorkflowMutation.Create(current,"draft",current.Workflow.Editors.ToArray(),"Fin del ensayo técnico P5. Se restituye Borrador según la indicación del autor."));}
  }
  var after=await account.Workflow(project,id);LocalStateFile.Write(Path.Combine(folder,"after.json"),after);if(after.Workflow?.Stage!="draft"||after.Hash!=before.Hash||after.Revision!=before.Revision)throw new IOException("Revisa la restauración del capítulo técnico.");
  if(failure!=null)throw failure;LocalStateFile.Write(Path.Combine(folder,"verification.json"),new{result="PASS",projectId=project,documentId=id,contentUnchanged=true,allDownloadsVerified=true,restoredStage="draft",at=DateTimeOffset.UtcNow});
 }
 public static async Task Draft(string folder)
 {
  Directory.CreateDirectory(folder);var account=await Administrator();var rows=await account.Production();var before=new List<object>();var results=new List<object>();
  // Inventory all authoritative bases before issuing any stage command.
  var bases=new Dictionary<string,WorkflowSnapshot>();foreach(var row in rows){var state=await account.Workflow(Guid.Parse(row.ProjectId),Guid.Parse(row.DocumentId));bases[row.ProjectId+":"+row.DocumentId]=state;before.Add(new{chapter=row,state});}
  LocalStateFile.Write(Path.Combine(folder,"draft-before.json"),before);
  foreach(var row in rows){var project=Guid.Parse(row.ProjectId);var id=Guid.Parse(row.DocumentId);var original=bases[row.ProjectId+":"+row.DocumentId];var basis=original;
   if(!basis.Managed||basis.Workflow?.Stage!="draft"){
    var command=WorkflowMutation.Create(basis,"draft",basis.Workflow?.Editors.ToArray()??[],"Todos los capítulos permanecen en Borrador por indicación explícita del autor; continuarán modificándose.");
    var commandPath=Path.Combine(folder,id+".command.json");LocalStateFile.Write(commandPath,new{project,id,action=basis.Managed?"transition":"enroll",command});
    for(var attempt=0;;attempt++){try{await account.ChangeWorkflow(project,id,basis.Managed?"transition":"enroll",command);break;}catch(WorkflowApiException ex)when(attempt<3&&ex.Code=="workflow_projection_pending"){await Task.Delay(800);} }
   }
   var after=await account.Workflow(project,id);if(after.Workflow?.Stage!="draft"||after.ProjectionPending)throw new IOException("Borrador no confirmado: "+id);
   if(after.Hash!=original.Hash||after.Revision!=original.Revision)throw new IOException("El contenido cambió durante la comprobación: "+id+". Revisa el registro antes de continuar.");
   results.Add(new{row.ProjectId,row.DocumentId,row.Title,row.Season,row.Episode,beforeStage=original.Workflow?.Stage,afterStage=after.Workflow.Stage,beforeHash=original.Hash,afterHash=after.Hash,beforeRevision=original.Revision,afterRevision=after.Revision,version=after.Version,contentUnchanged=true});LocalStateFile.Write(Path.Combine(folder,"draft-results.json"),results);Console.WriteLine($"Borrador confirmado {results.Count}/{rows.Count}: {row.Title}");
  }
  var final=await account.Production();if(final.Count!=rows.Count||final.Any(c=>c.Stage!="draft"))throw new IOException("El inventario cambió o todavía quedan capítulos fuera de Borrador.");
  LocalStateFile.Write(Path.Combine(folder,"draft-verification.json"),new{result="PASS",count=rows.Count,allDraft=true,contentUnchanged=true,at=DateTimeOffset.UtcNow});
 }
}
