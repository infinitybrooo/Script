using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

// Authenticated operator for editorial classification. Uses the native APIs and
// block revision checks; it never reads or exports account tokens.
public static class ScriptReviewOperations
{
 static readonly Guid Project=Guid.Parse("c4ea7001-11f1-4111-8111-000000000001");
 static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
 static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
 static async Task<StudioAccount> Account(){var account=new StudioAccount();if((await account.Current(CancellationToken.None))?.Role!="administrator")throw new IOException("Inicia sesión con tu cuenta administradora en Cuenta del estudio.");return account;}
 static void Write(string path,object value)=>File.WriteAllText(path,JsonSerializer.Serialize(value,Json),new UTF8Encoding(false));
 static JsonObject Reconstruct(byte[] raw,JsonElement snapshot)
 {
  var doc=JsonNode.Parse(raw)!.AsObject();
  if(snapshot.TryGetProperty("importMetadata",out var meta)&&meta.ValueKind==JsonValueKind.String&&meta.GetString() is string encoded){foreach(var field in JsonNode.Parse(encoded)!.AsObject())doc[field.Key]=field.Value?.DeepClone();}
  var values=snapshot.GetProperty("values");if(!values.EnumerateObject().Any())return doc;
  JsonObject Value(string key)=>JsonNode.Parse(values.GetProperty(key).GetProperty("value").GetString()!)!.AsObject();
  foreach(var field in Value("metadata"))doc[field.Key]=field.Value?.DeepClone();
  var layout=JsonNode.Parse(values.GetProperty("layout").GetProperty("value").GetString()!)!.AsArray();var scenes=new JsonArray();
  foreach(var item in layout){var id=item!["Id"]!.GetValue<string>();var scene=Value("scene:"+id);scene["Id"]=id;var blocks=new JsonArray();foreach(var b in item["Blocks"]!.AsArray())blocks.Add(Value("block:"+b!.GetValue<string>()));scene["Blocks"]=blocks;scenes.Add(scene);}doc["Scenes"]=scenes;
  if(values.TryGetProperty(SharedScript.CharactersKey,out var cast))doc["Characters"]=JsonNode.Parse(cast.GetProperty("value").GetString()!);
  return doc;
 }
 public static async Task Audit(string folder)
 {
  Directory.CreateDirectory(folder);var account=await Account();var rows=await account.ApiDocuments(Project,CancellationToken.None);Write(Path.Combine(folder,"inventory.json"),rows);using var gate=new SemaphoreSlim(3);int done=0;
  await Task.WhenAll(rows.Select(async row=>{await gate.WaitAsync();try{
   var dir=Path.Combine(folder,row.Document_id);Directory.CreateDirectory(dir);var raw=await account.ApiDownload(row,"cgs",CancellationToken.None);if(Digest(raw)!=row.Hash)throw new IOException("Huella oficial distinta: "+row.Document_id);var id=Guid.Parse(row.Document_id);var workflow=await account.Workflow(Project,id);Write(Path.Combine(dir,"workflow.json"),workflow);await File.WriteAllBytesAsync(Path.Combine(dir,"official.cgs.json"),raw);
   var ready=new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);using var socket=await account.OpenScript(Project,id,m=>{if(m.TryGetProperty("type",out var t)&&t.GetString()=="snapshot")ready.TrySetResult(m);},_=>{});var snapshot=await ready.Task.WaitAsync(TimeSpan.FromSeconds(40));Write(Path.Combine(dir,"snapshot.json"),snapshot);var current=Reconstruct(raw,snapshot);if(current["Id"]!.GetValue<string>()!=row.Document_id||current["Identity"]?["ProjectId"]?.GetValue<string>()!=Project.ToString())throw new IOException("Identidad distinta.");await File.WriteAllTextAsync(Path.Combine(dir,"current.cgs.json"),current.ToJsonString(Json));Console.WriteLine($"Leído {Interlocked.Increment(ref done)}/{rows.Count}: {row.Title}");
  }finally{gate.Release();}}));Write(Path.Combine(folder,"audit-verification.json"),new{result="PASS",count=rows.Count,readOnly=true,at=DateTimeOffset.UtcNow});
 }
 static Dictionary<string,string> Elements(JsonObject doc)
 {
  var values=new Dictionary<string,string>();var meta=new JsonObject();foreach(var key in new[]{"Title","Authors","Season","Episode"})meta[key]=doc[key]?.DeepClone();meta["SceneNumberOffset"]=doc["SceneNumberOffset"]?.DeepClone()??JsonValue.Create(0);values["metadata"]=meta.ToJsonString();var layout=new JsonArray();
  foreach(var scene in doc["Scenes"]!.AsArray()){var id=scene!["Id"]!.GetValue<string>();var blocks=new JsonArray();values["scene:"+id]=new JsonObject{["Heading"]=scene["Heading"]?.DeepClone(),["SourceHeading"]=scene["SourceHeading"]?.DeepClone()}.ToJsonString();foreach(var b in scene["Blocks"]!.AsArray()){var bid=b!["Id"]!.GetValue<string>();blocks.Add(bid);values["block:"+bid]=b.ToJsonString();}layout.Add(new JsonObject{["Id"]=id,["Blocks"]=blocks});}values["layout"]=layout.ToJsonString();return values;
 }
 static Dictionary<string,string> Active(JsonElement snapshot)
 {
  var values=snapshot.GetProperty("values");var result=new Dictionary<string,string>();void Add(string key)=>result[key]=values.GetProperty(key).GetProperty("value").GetString()!;foreach(var key in SharedScript.SingletonKeys)if(key!=SharedScript.CharactersKey||values.TryGetProperty(key,out _))Add(key);foreach(var s in JsonNode.Parse(result["layout"])!.AsArray()){Add("scene:"+s!["Id"]!.GetValue<string>());foreach(var b in s["Blocks"]!.AsArray())Add("block:"+b!.GetValue<string>());}return result;
 }
 static bool Same(string a,string b)=>JsonNode.DeepEquals(JsonNode.Parse(a),JsonNode.Parse(b));
 public static async Task Apply(string folder,string? only=null)
 {
  var account=await Account();var rows=await account.ApiDocuments(Project,CancellationToken.None);var failures=new List<string>();int done=0;var files=Directory.GetFiles(Path.Combine(folder,"plans"),"*.json").Where(p=>only==null||Path.GetFileNameWithoutExtension(p)==only).ToArray();if(files.Length==0)throw new IOException("No hay planes revisados.");
  foreach(var file in files){var plan=JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsObject();var id=Guid.Parse(plan["documentId"]!.GetValue<string>());var output=Path.Combine(folder,"applied",id.ToString());Directory.CreateDirectory(output);
   if(File.Exists(Path.Combine(output,"verified.json"))){Console.WriteLine("Ya verificado: "+plan["title"]);continue;}
   try{
    var row=rows.Single(r=>r.Document_id==id.ToString());var audit=Path.Combine(folder,"remote",id.ToString());var original=await File.ReadAllBytesAsync(Path.Combine(audit,"official.cgs.json"));if(Digest(original)!=row.Hash)throw new IOException("La revisión Drive cambió desde la lectura; releer sin forzar.");
    var workflow=await account.Workflow(Project,id);var version=plan["workflowVersion"]!.GetValue<long>();if(workflow.Workflow?.Stage!="draft"||workflow.Version!=version||!workflow.Capabilities.Edit)throw new IOException("Cambió la etapa o el acceso; no se modifica.");
    var messages=Channel.CreateUnbounded<JsonElement>();using var socket=await account.OpenScript(Project,id,m=>messages.Writer.TryWrite(m),_=>{});
    async Task<JsonElement> Next(Func<JsonElement,bool> predicate){using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(50));while(true){var m=await messages.Reader.ReadAsync(deadline.Token);if(predicate(m))return m;}}
    var snapshot=await Next(m=>m.TryGetProperty("type",out var t)&&t.GetString()=="snapshot");var current=Reconstruct(original,snapshot);var expectedRead=JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(audit,"current.cgs.json")));if(!JsonNode.DeepEquals(current,expectedRead))throw new IOException("El guion compartido cambió desde la revisión; no se reemplaza.");
    async Task<JsonElement> Send(object command,string label){var op=JsonSerializer.SerializeToElement(command);var opId=op.GetProperty("opId").GetString()!;Write(Path.Combine(output,label+"-command.json"),op);await socket.Send(command);var ack=await Next(m=>m.TryGetProperty("type",out var t)&&t.GetString()=="ack"&&m.TryGetProperty("opId",out var oid)&&oid.GetString()==opId);Write(Path.Combine(output,label+"-ack.json"),ack);if(ack.GetProperty("status").GetString() is not ("accepted" or "duplicate" or "exists"))throw new IOException("Cambio no confirmado: "+ack.GetProperty("status").GetString());return ack;}
    if(!snapshot.GetProperty("values").EnumerateObject().Any()){snapshot=await Send(new{type="init",opId=Guid.NewGuid().ToString(),workflowVersion=version,values=Elements(JsonNode.Parse(original)!.AsObject())},"00-init");if(!JsonNode.DeepEquals(Reconstruct(original,snapshot),expectedRead))throw new IOException("La sala se inició con otra base; detener.");}
    // A new profile added only to the document would never match a room that already holds the cast.
    if(plan["addCharacters"] is JsonArray{Count:>0}&&snapshot.GetProperty("values").TryGetProperty(SharedScript.CharactersKey,out _))throw new IOException("La sala ya tiene fichas compartidas; añade el personaje desde su ficha y vuelve a preparar el plan sin addCharacters.");
    var expected=Active(snapshot);var changes=plan["changes"]!.AsArray().OrderBy(c=>c!["key"]!.GetValue<string>()=="layout"?1:0).ToArray();
    // Validate every existing node and revision before the first editorial mutation.
    foreach(var c in changes){var key=c!["key"]!.GetValue<string>();var before=c["before"];var exists=snapshot.GetProperty("values").TryGetProperty(key,out var entry);if(before==null){if(exists)throw new IOException("El ID nuevo ya existe.");}else if(!exists||!Same(entry.GetProperty("value").GetString()!,before.ToJsonString()))throw new IOException("Cambió un bloque revisado.");if((exists?entry.GetProperty("revision").GetInt64():0)!=c["base"]!.GetValue<long>())throw new IOException("Cambió la revisión del bloque; releer.");expected[key]=c["after"]!.ToJsonString();}
    int batch=0;foreach(var part in changes.Chunk(450)){var patch=part.Select(c=>new{key=c!["key"]!.GetValue<string>(),@base=c["base"]!.GetValue<long>(),value=c["after"]!.ToJsonString()}).ToArray();snapshot=await Send(new{type="edit",opId=Guid.NewGuid().ToString(),workflowVersion=version,changes=patch},$"{++batch:00}-edit");}
    var actual=Active(snapshot);if(actual.Count!=expected.Count||expected.Any(p=>!actual.TryGetValue(p.Key,out var value)||!Same(p.Value,value)))throw new IOException("Hay cambios concurrentes adicionales; registrados, revisar antes de publicar.");
    var document=Reconstruct(original,snapshot);if(plan["addCharacters"] is JsonArray additions)foreach(var c in additions){var charId=c!["Id"]!.GetValue<string>();if(document["Characters"]!.AsArray().Any(x=>x!["Id"]!.GetValue<string>()==charId))throw new IOException("El personaje ya existe; revisar el catálogo.");document["Characters"]!.AsArray().Add(c.DeepClone());}
    document["Revision"]=(document["Revision"]?.GetValue<long>()??0)+1;document["UpdatedAt"]=DateTimeOffset.UtcNow.ToString("O");var cgs=Path.Combine(output,"published.cgs.json");await File.WriteAllTextAsync(cgs,document.ToJsonString(Json),new UTF8Encoding(false));var typed=ProjectStore.Read(cgs);var word=Path.Combine(output,"published.docx");ScriptExport.Docx(typed,typed.Characters,word);
    Write(Path.Combine(output,"registered.json"),new{result="REGISTERED",documentId=id,workflowVersion=version,changes=changes.Length,sharedFingerprint=SharedScript.Fingerprint(actual)});
    var receipt=await account.PublishDocument(Project,id,cgs,word,row.Hash,CancellationToken.None,sharedFingerprint:SharedScript.Fingerprint(actual),workflowVersion:version);Write(Path.Combine(output,"drive-receipt.json"),receipt);
    var verified=await account.ApiDownload(receipt,"cgs",CancellationToken.None);if(Digest(verified)!=receipt.Hash)throw new IOException("La descarga CGS no coincide.");var downloaded=JsonNode.Parse(verified)!.AsObject();foreach(var key in new[]{"Id","Identity","Title","Authors","Season","Episode","Scenes","Characters","SourceFileName","SourceSha256","ImportWarnings"})if(!JsonNode.DeepEquals(document[key],downloaded[key]))throw new IOException("La publicación no coincide con el plan: "+key);
    var downloadedWord=await account.ApiDownload(receipt,"word",CancellationToken.None);if(Digest(downloadedWord)!=Digest(await File.ReadAllBytesAsync(word)))throw new IOException("La descarga Word no coincide.");await File.WriteAllBytesAsync(Path.Combine(output,"downloaded.cgs.json"),verified);await File.WriteAllBytesAsync(Path.Combine(output,"downloaded.docx"),downloadedWord);var after=await account.Workflow(Project,id);if(after.Workflow?.Stage!="draft"||after.Version!=version)throw new IOException("La etapa cambió durante la comprobación.");Write(Path.Combine(output,"verified.json"),new{result="PASS",documentId=id,title=typed.Title,guardadoDrive=true,stage="draft",workflowVersion=version,hash=receipt.Hash,wordSha256=Digest(downloadedWord),at=DateTimeOffset.UtcNow});Console.WriteLine($"Publicado y verificado {++done}/{files.Length}: {typed.Title}");
   }catch(Exception ex){Write(Path.Combine(output,"attention.json"),new{result="REVIEW",message=ex.Message,at=DateTimeOffset.UtcNow});failures.Add(id+": "+ex.Message);Console.WriteLine("REVISAR "+plan["title"]+": "+ex.Message);if(ex.Message.Contains("(500, operation_failed)")||ex.Message=="No se completó la operación con el servicio del estudio.")break;}
  }
  Write(Path.Combine(folder,only==null?"apply-summary.json":"pilot-summary.json"),new{processed=files.Length,published=done,failures});if(failures.Count>0)throw new IOException("Hay documentos que requieren revisión; ver recibos, sin forzar revisiones.");
 }
 public static async Task ResumePublication(string folder,string documentId)
 {
  var id=Guid.Parse(documentId);var output=Path.Combine(folder,"applied",id.ToString());if(File.Exists(Path.Combine(output,"verified.json")))return;
  var registered=JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(output,"registered.json")))!;var version=registered["workflowVersion"]!.GetValue<long>();var expectedFingerprint=registered["sharedFingerprint"]!.GetValue<string>();var cgs=Path.Combine(output,"published.cgs.json");var word=Path.Combine(output,"published.docx");var bytes=await File.ReadAllBytesAsync(cgs);var expected=JsonNode.Parse(bytes)!.AsObject();var account=await Account();var workflow=await account.Workflow(Project,id);if(workflow.Workflow?.Stage!="draft"||workflow.Version!=version)throw new IOException("Cambió la etapa; revisar antes de guardar.");
  var ready=new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);using var socket=await account.OpenScript(Project,id,m=>{if(m.TryGetProperty("type",out var t)&&t.GetString()=="snapshot")ready.TrySetResult(m);},_=>{});var snapshot=await ready.Task.WaitAsync(TimeSpan.FromSeconds(40));if(SharedScript.Fingerprint(Active(snapshot))!=expectedFingerprint)throw new IOException("Hay cambios compartidos posteriores. No se repite ni reemplaza la edición.");
  var row=(await account.ApiDocuments(Project,CancellationToken.None)).Single(r=>r.Document_id==documentId);var original=await File.ReadAllBytesAsync(Path.Combine(folder,"remote",documentId,"official.cgs.json"));if(row.Hash!=Digest(original)&&row.Hash!=Digest(bytes))throw new IOException("La revisión Drive cambió; comparar antes de publicar.");
  if(row.Hash!=Digest(bytes))row=await account.PublishDocument(Project,id,cgs,word,row.Hash,CancellationToken.None,sharedFingerprint:expectedFingerprint,workflowVersion:version);
  var downloaded=await account.ApiDownload(row,"cgs",CancellationToken.None);var actual=JsonNode.Parse(downloaded)!.AsObject();if(Digest(downloaded)!=row.Hash)throw new IOException("La descarga CGS no coincide.");foreach(var key in new[]{"Id","Identity","Title","Authors","Season","Episode","Scenes","Characters","SourceFileName","SourceSha256","ImportWarnings"})if(!JsonNode.DeepEquals(expected[key],actual[key]))throw new IOException("La publicación no coincide con los cambios registrados.");var downloadedWord=await account.ApiDownload(row,"word",CancellationToken.None);if(Digest(downloadedWord)!=Digest(await File.ReadAllBytesAsync(word)))throw new IOException("El Word no coincide.");await File.WriteAllBytesAsync(Path.Combine(output,"downloaded.cgs.json"),downloaded);await File.WriteAllBytesAsync(Path.Combine(output,"downloaded.docx"),downloadedWord);Write(Path.Combine(output,"drive-receipt.json"),row);Write(Path.Combine(output,"verified.json"),new{result="PASS",documentId=id,title=expected["Title"]!.GetValue<string>(),guardadoDrive=true,stage="draft",workflowVersion=version,hash=row.Hash,wordSha256=Digest(downloadedWord),at=DateTimeOffset.UtcNow});Console.WriteLine("Publicación recuperada sin repetir la edición: "+expected["Title"]);
 }
}
