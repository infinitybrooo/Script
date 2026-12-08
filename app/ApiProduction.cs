using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed record ApiDocument(string Project_id,string Document_id,string Hash,string Cgs_id,string Word_id,string Title,int Season,long Updated_at);
internal sealed partial class StudioAccount
{
    internal async Task<ApiDocument> PublishDocument(Guid project,Guid id,string cgs,string word,string? baseHash,CancellationToken token,int retry=0,string? sharedFingerprint=null,long? workflowVersion=null)
    {
        var session=await Session()??throw new IOException("Inicia sesión con Google en Cuenta del estudio.");
        DrivePublicationSize.Check(new FileInfo(cgs).Length, new FileInfo(word).Length);
        var cgsBytes = await File.ReadAllBytesAsync(cgs,token);
        var wordBytes = await File.ReadAllBytesAsync(word,token);
        DrivePublicationSize.Check(cgsBytes.LongLength,wordBytes.LongLength);
        using var reader = new StreamReader(new MemoryStream(cgsBytes, writable: false), detectEncodingFromByteOrderMarks: true);
        var document = ProjectCodec.Decode(reader.ReadToEnd());
        if(baseHash==null&&workflowVersion==null)workflowVersion=1;using var form=new MultipartFormDataContent();form.Add(new StringContent(JsonSerializer.Serialize(new {document.Id,document.Identity,document.Season,document.Title,sharedFingerprint,Scenes=new[]{new {}}})),"metadata");form.Add(new ByteArrayContent(cgsBytes),"cgs",id+".cgs.json");form.Add(new ByteArrayContent(wordBytes),"word",id+".docx");form.Add(new StringContent(baseHash??""),"baseHash");
        using var request=new HttpRequestMessage(HttpMethod.Post,$"v1/projects/{project}/documents/{id}"){Content=form};request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",session.Session);if(workflowVersion.HasValue)request.Headers.Add("X-Workflow-Version",workflowVersion.Value.ToString());
        using var result=await _http.SendAsync(request,token);if(!result.IsSuccessStatusCode){string? code=null;try{code=(await result.Content.ReadFromJsonAsync<StudioApiError>(JsonOptions,token))?.Error;}catch(JsonException){code="temporary_service_error";}if(retry<3&&((int)result.StatusCode>=500||(int)result.StatusCode==429||code is "document_busy" or "folders_busy")){await Task.Delay(1000*(1<<retry),token);return await PublishDocument(project,id,cgs,word,baseHash,token,retry+1,sharedFingerprint,workflowVersion);}if(WorkflowMessages.IsWorkflow(code))throw new WorkflowApiException((int)result.StatusCode,code!);if(code=="document_conflict"){var latest=(await ApiDocuments(project,token)).SingleOrDefault(d=>d.Document_id==id.ToString());if(latest!=null){var bytes=await ApiDownload(latest,"cgs",token);var remote=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes));var digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();if(digest==latest.Hash&&remote.Id==id&&remote.Identity?.ProjectId==project&&ProjectEquivalence.SameContent(document,remote)){var remoteWord=await ApiDownload(latest,"word",token);if(ProjectCodec.Encode(ProjectStore.Read(cgs))!=ProjectCodec.Encode(document))throw new IOException("La copia local cambió durante la confirmación; se conserva sin reemplazar.");ProjectStore.Save(cgs,remote);var tempWord=word+"."+Guid.NewGuid().ToString("N")+".tmp";try{await File.WriteAllBytesAsync(tempWord,remoteWord,token);File.Move(tempWord,word,true);}finally{if(File.Exists(tempWord))File.Delete(tempWord);}return latest;}}}throw new IOException(code=="document_conflict"?"El guion cambió en Drive. Se conservó la copia local; resuelve el conflicto antes de subir.":code=="drive_reauthorization_required"?"Renueva la autorización del Drive oficial en Cuenta del estudio.":$"No se confirmó el guardado en Drive ({(int)result.StatusCode}, {code}). La copia local se conserva.");}
        return (await result.Content.ReadFromJsonAsync<ApiDocument>(JsonOptions,token))!;
    }
    internal Task<List<ApiDocument>> ApiDocuments(Guid project,CancellationToken token)=>Request<List<ApiDocument>>(HttpMethod.Get,$"v1/projects/{project}/documents",null,token);
    internal async Task<byte[]> ApiDownload(ApiDocument row,string format,CancellationToken token){
        var session=await Session()??throw new IOException("Inicia sesión con Google.");using var request=new HttpRequestMessage(HttpMethod.Get,$"v1/projects/{row.Project_id}/documents/{row.Document_id}/{format}?hash={row.Hash}");request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",session.Session);
        using var response=await _http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);if(!response.IsSuccessStatusCode)throw new IOException("El archivo cambió o Drive no está disponible. Se conserva la copia local.");
        using var stream=await response.Content.ReadAsStreamAsync(token);using var bytes=new MemoryStream();var buffer=new byte[65536];int read;while((read=await stream.ReadAsync(buffer,token))>0){if(bytes.Length+read>5*1024*1024)throw new IOException("Archivo remoto demasiado grande.");bytes.Write(buffer,0,read);}return bytes.ToArray();
    }

}
public partial class MainWindow
{
    void PublishApiCopy(DocumentSession session,string word)
    {
        var receipt=session.Path+".api.json";var old=File.Exists(receipt)?JsonSerializer.Deserialize<ApiDocument>(File.ReadAllText(receipt)):null;
        var pending=session.Path+".pending";File.WriteAllText(pending,"Pendiente de confirmación por Drive API");
        var fingerprint=_live.TryGetValue(session.Project.Id,out var live)&&live.Ready&&live.Pending==null&&live.Bases.Count==0&&!live.Conflict?SharedScript.Fingerprint(LiveWireElements(live,session.Project)):null;var account=_apiAccountOverride??_identityAccount;ApiDocument result;try{result=_verificationMode?Task.Run(()=>account.PublishDocument(session.Project.Identity!.ProjectId!.Value,session.Project.Id,session.Path,word,old?.Hash,CancellationToken.None,sharedFingerprint:fingerprint,workflowVersion:session.Workflow?.Version)).GetAwaiter().GetResult():SourceProgressWindow.Run(this,token=>account.PublishDocument(session.Project.Identity!.ProjectId!.Value,session.Project.Id,session.Path,word,old?.Hash,token,sharedFingerprint:fingerprint,workflowVersion:session.Workflow?.Version),"Guardando el editable y su Word en el Drive oficial…\nLa copia local se conserva hasta confirmar ambos archivos.");}catch(IOException ex)when(ex.Message.StartsWith("El guion cambió")){File.WriteAllText(session.Path+".conflict","Cambio remoto pendiente de revisión");Catalog.SetSyncState(session.Project.Identity!.ProjectId!.Value,session.Project.Id,"Conflicto · abre Sincronización en Inicio");throw;}
        session.Project=ProjectStore.Read(session.Path);session.DiskHash=LinkedProject.Fingerprint(session.Path);File.WriteAllText(receipt,JsonSerializer.Serialize(result));File.Delete(pending);File.Delete(session.Path+".conflict");DriveState(session).Confirm(DriveState(session).Current,DateTimeOffset.FromUnixTimeSeconds(result.Updated_at));session.SaveStatus=DriveState(session).Label;RefreshDriveIndicator(session);Catalog.SetSyncState(session.Project.Identity!.ProjectId!.Value,session.Project.Id,session.SaveStatus);
    }
    void MigrateProductionApi(string receipt,string configuration)
    {
        var results=new List<string>();try{
            _productionConfigOverride=configuration;var home=Path.GetDirectoryName(configuration)!;_studioCatalog=new StudioCatalog(Path.Combine(home,"Library"));_apiAccountOverride=new StudioAccount(Path.Combine(home,"Identity"));
            var settings=Production()!;foreach(var doc in Catalog.Project(settings.ProjectId).Documents){var session=new DocumentSession {Project=ProjectStore.Read(doc.Location),Path=doc.Location};try{if(!SaveProductionCopy(session))throw new IOException("Publicación no completada");results.Add("OK "+doc.DocumentId);File.WriteAllLines(receipt,results);}catch(Exception ex){results.Add("FAILED "+doc.DocumentId+" "+ex.Message);break;}}
        }catch(Exception ex){results.Add("FAILED "+ex.Message);}File.WriteAllLines(receipt,results);
    }

    string _apiNotice="Drive API del estudio · caché local disponible";
    async Task AuditProductionApi(string receipt,string configuration)
    {
        var results=new List<string>();try{
            var home=Path.GetDirectoryName(configuration)!;var account=new StudioAccount(Path.Combine(home,"Identity"));var settings=JsonSerializer.Deserialize<ProductionSettings>(File.ReadAllText(configuration))!;var catalog=new StudioCatalog(Path.Combine(home,"Library"));var local=catalog.Project(settings.ProjectId);using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(15));
            var status=await account.DriveStatus(timeout.Token);if(status.Connection?.Email!="infinitybrooothers@gmail.com")throw new IOException("La cuenta de almacenamiento no es la oficial.");results.Add("Cuenta oficial confirmada");
            var roots=await account.DriveFiles(local.DriveFolderId!,null,timeout.Token);var root=roots.Files.Single(f=>f.Name=="Producción Script Editor");results.Add("Folder=https://drive.google.com/drive/folders/"+root.Id);
            var remote=await account.ApiDocuments(settings.ProjectId,timeout.Token);if(remote.Count!=local.Documents.Count)throw new IOException("Cantidad remota diferente del catálogo local.");
            foreach(var row in remote){var cgs=await account.ApiDownload(row,"cgs",timeout.Token);var doc=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(cgs));if(doc.Id.ToString()!=row.Document_id||doc.Identity?.ProjectId!=settings.ProjectId||Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(cgs)).ToLowerInvariant()!=row.Hash)throw new IOException("Identidad o hash no coincidente: "+row.Document_id);var word=await account.ApiDownload(row,"word",timeout.Token);using var zip=new System.IO.Compression.ZipArchive(new MemoryStream(word));if(zip.GetEntry("word/document.xml")==null)throw new IOException("Word inválido: "+row.Document_id);catalog.SetSyncState(settings.ProjectId,doc.Id,"Confirmado en Drive por API");results.Add("OK "+row.Document_id+" T"+row.Season);File.WriteAllLines(receipt,results);}
            results.Add("PASS "+remote.Count+" editables y "+remote.Count+" Word descargados y verificados por API");
        }catch(Exception ex){results.Add("FAILED "+ex.Message);}File.WriteAllLines(receipt,results);
    }
    internal string ProductionStatus=>Production()?.Mode=="api"?_apiNotice:"Trabajo local disponible. Consulta tu cuenta y Drive en Cuenta del estudio.";
    static string CgsHash(string path)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(path)))).ToLowerInvariant();
    static void AtomicBytes(string path,byte[] bytes){Directory.CreateDirectory(Path.GetDirectoryName(path)!);var temporary=path+".download.tmp";try{File.WriteAllBytes(temporary,bytes);File.Move(temporary,path,true);}finally{if(File.Exists(temporary))File.Delete(temporary);}}
    bool _apiReconciling;
    async Task ReconcileApiProduction()
    {
        if(_apiReconciling)return;_apiReconciling=true;
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try{
            var account=_apiAccountOverride??_identityAccount;var reconcileOwner=_profile?.Sub;
            var authorized=await account.Projects(timeout.Token);foreach(var remoteProject in authorized)Catalog.RegisterStudioProject(Guid.Parse(remoteProject.Id),remoteProject.Name,remoteProject.System_key,remoteProject.Drive_folder_id,remoteProject.Drive_folder_name,remoteProject.Storage_state,remoteProject.Folders??[],remoteProject.System_key=="cheatguys"?_baseCharacters:null);
            await SyncProjectCovers();foreach(var production in Catalog.Read().Where(p=>authorized.Any(r=>r.Id==p.ProjectId.ToString()))){
            var settings=Production(production.ProjectId);if(settings?.Mode!="api")continue;
            var project=Catalog.Project(settings.ProjectId);if(_profile?.Sub!=reconcileOwner)break;
            foreach(var local in project.Documents.Where(d=>File.Exists(d.Location+".pending"))){
                if(File.Exists(local.Location+".conflict")||_sessions.Any(s=>s.Project.Id==local.DocumentId))continue;
                var doc=ProjectStore.Read(local.Location);var word=local.Location[..^9]+".docx";ScriptExport.Docx(doc,doc.Characters.Concat(project.Characters).GroupBy(c=>c.Id).Select(g=>g.First()),word);
                var localBasis=CgsHash(local.Location);
                var receipt=local.Location+".api.json";var old=File.Exists(receipt)?JsonSerializer.Deserialize<ApiDocument>(File.ReadAllText(receipt)):null;
                try{var workflow=await account.Workflow(settings.ProjectId,doc.Id,timeout.Token);if(workflow.Managed){Catalog.SetSyncState(settings.ProjectId,doc.Id,"Etapa protegida · la cola colaborativa confirmará el envío");continue;}if(_profile?.Sub!=reconcileOwner||_sessions.Any(s=>s.Project.Id==local.DocumentId)||CgsHash(local.Location)!=localBasis)continue;var sent=await account.PublishDocument(settings.ProjectId,doc.Id,local.Location,word,old?.Hash,timeout.Token);File.WriteAllText(receipt,JsonSerializer.Serialize(sent));if(_profile?.Sub==reconcileOwner&&!_sessions.Any(s=>s.Project.Id==local.DocumentId)&&CgsHash(local.Location)==localBasis)File.Delete(local.Location+".pending");}catch(IOException ex)when(ex.Message.StartsWith("El guion cambió")){File.WriteAllText(local.Location+".conflict","Cambio remoto pendiente de revisión");Catalog.SetSyncState(settings.ProjectId,doc.Id,"Conflicto · conserva copia local");}
            }
            foreach(var remote in await account.ApiDocuments(settings.ProjectId,timeout.Token)){
                var entry=project.Documents.SingleOrDefault(d=>d.DocumentId.ToString()==remote.Document_id);
                var folder=CacheDestination(settings,remote.Season).Path;
                var file=entry?.Location??Path.Combine(folder,remote.Document_id+".cgs.json");var receipt=file+".api.json";var old=File.Exists(receipt)?JsonSerializer.Deserialize<ApiDocument>(File.ReadAllText(receipt)):null;
                if(_sessions.Any(s=>s.Project.Id.ToString()==remote.Document_id))continue;
                if(File.Exists(file)&&CgsHash(file)!=remote.Hash&&old?.Hash==remote.Hash){File.WriteAllText(file+".pending","Cambios locales pendientes de publicación");if(entry!=null)Catalog.SetSyncState(settings.ProjectId,entry.DocumentId,"Guardado local · subida pendiente");continue;}
                if(File.Exists(file)&&CgsHash(file)!=remote.Hash&&old?.Hash!=CgsHash(file)){File.WriteAllText(file+".conflict","Cambio remoto pendiente de revisión");if(entry!=null)Catalog.SetSyncState(settings.ProjectId,entry.DocumentId,"Conflicto · conserva copia local");_apiNotice="Conflicto de versiones: abre Sincronización";continue;}
                if(!File.Exists(file)||CgsHash(file)!=remote.Hash||old?.Hash!=remote.Hash){
                    var downloadBasis=File.Exists(file)?CgsHash(file):null;
                    var bytes=await account.ApiDownload(remote,"cgs",timeout.Token);var parsed=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes));
                    if(parsed.Id.ToString()!=remote.Document_id||parsed.Identity?.ProjectId!=settings.ProjectId||Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant()!=remote.Hash)throw new IOException("Identidad o huella remota no coincidente.");
                    var word=await account.ApiDownload(remote,"word",timeout.Token);
                    // A document can be opened or edited while this background download is awaiting the network.
                    if(_profile?.Sub!=reconcileOwner||_sessions.Any(s=>s.Project.Id.ToString()==remote.Document_id)||File.Exists(file+".pending")||(File.Exists(file)?CgsHash(file):null)!=downloadBasis)continue;
                    AtomicBytes(file,bytes);AtomicBytes(file[..^9]+".docx",word);File.WriteAllText(receipt,JsonSerializer.Serialize(remote));
                }
                if(File.Exists(file+".conflict")&&CgsHash(file)==remote.Hash)File.Delete(file+".conflict");
            }
            DiscoverProductionCopies();foreach(var entry in Catalog.Project(settings.ProjectId).Documents)if(File.Exists(entry.Location+".api.json")&&!File.Exists(entry.Location+".pending")){var saved=JsonSerializer.Deserialize<ApiDocument>(File.ReadAllText(entry.Location+".api.json"));if(saved?.Hash==CgsHash(entry.Location))Catalog.SetSyncState(settings.ProjectId,entry.DocumentId,"Confirmado en Drive por API");}_apiNotice=_apiNotice.StartsWith("Conflicto")?_apiNotice:"Drive API del estudio · consulta confirmada";
            }
        }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or JsonException){_apiNotice="Drive API pendiente · copia local conservada · revisa Cuenta del estudio";}
        finally{_apiReconciling=false;}
    }
    StudioAccount? _apiAccountOverride;
}
