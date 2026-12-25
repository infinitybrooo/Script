using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed record ApiDocument(string Project_id,string Document_id,string Hash,string? Cgs_id,string? Word_id,string Title,int Season,long Updated_at);
internal sealed partial class StudioAccount
{
    internal async Task<ApiDocument> PublishDocument(Guid project,Guid id,string cgs,string word,string? baseHash,CancellationToken token,int retry=0,string? sharedFingerprint=null,long? workflowVersion=null,string? expectedSub=null)
    {
        DrivePublicationSize.Check(new FileInfo(cgs).Length, new FileInfo(word).Length);
        var cgsBytes = await File.ReadAllBytesAsync(cgs,token);
        var wordBytes = await File.ReadAllBytesAsync(word,token);
        DrivePublicationSize.Check(cgsBytes.LongLength,wordBytes.LongLength);
        using var reader = new StreamReader(new MemoryStream(cgsBytes, writable: false), detectEncodingFromByteOrderMarks: true);
        var document = ProjectCodec.Decode(reader.ReadToEnd());
        if(baseHash==null&&workflowVersion==null)workflowVersion=1;using var form=new MultipartFormDataContent();form.Add(new StringContent(JsonSerializer.Serialize(new {document.Id,document.Identity,document.Season,document.Title,sharedFingerprint,Scenes=new[]{new {}}})),"metadata");form.Add(new ByteArrayContent(cgsBytes),"cgs",id+".cgs.json");form.Add(new ByteArrayContent(wordBytes),"word",id+".docx");form.Add(new StringContent(baseHash??""),"baseHash");
        var session=await Session()??throw new IOException("Inicia sesión con Google en Cuenta del estudio.");
        if(expectedSub!=null&&session.User.Sub!=expectedSub)throw new DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor");
        using var request=new HttpRequestMessage(HttpMethod.Post,$"v1/projects/{project}/documents/{id}"){Content=form};request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",session.Session);if(workflowVersion.HasValue)request.Headers.Add("X-Workflow-Version",workflowVersion.Value.ToString());
        using var result=await _http.SendAsync(request,token);if(!result.IsSuccessStatusCode){string? code=null;try{code=(await result.Content.ReadFromJsonAsync<StudioApiError>(JsonOptions,token))?.Error;}catch(JsonException){code="temporary_service_error";}if(retry<3&&((int)result.StatusCode>=500||(int)result.StatusCode==429||code is "document_busy" or "folders_busy")){await Task.Delay(1000*(1<<retry),token);return await PublishDocument(project,id,cgs,word,baseHash,token,retry+1,sharedFingerprint,workflowVersion,expectedSub);}if(WorkflowMessages.IsWorkflow(code))throw new WorkflowApiException((int)result.StatusCode,code!);if(code=="document_conflict"){var latest=(await ApiDocuments(project,token)).SingleOrDefault(d=>d.Document_id==id.ToString());if(latest!=null){var bytes=await ApiDownload(latest,"cgs",token);var remote=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes));var digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();if(digest==latest.Hash&&remote.Id==id&&remote.Identity?.ProjectId==project&&ProjectEquivalence.SameContent(document,remote)){var remoteWord=await ApiDownload(latest,"word",token);if(ProjectCodec.Encode(ProjectStore.Read(cgs))!=ProjectCodec.Encode(document))throw new IOException("La copia local cambió durante la confirmación; se conserva sin reemplazar.");ProjectStore.Save(cgs,remote);var tempWord=word+"."+Guid.NewGuid().ToString("N")+".tmp";try{await File.WriteAllBytesAsync(tempWord,remoteWord,token);File.Move(tempWord,word,true);}finally{if(File.Exists(tempWord))File.Delete(tempWord);}return latest;}}}throw new IOException(code=="document_conflict"?"El guion cambió en Drive. Se conservó la copia local; resuelve el conflicto antes de subir.":code=="drive_reauthorization_required"?"Renueva la autorización del Drive oficial en Cuenta del estudio.":$"No se confirmó el guardado en Drive ({(int)result.StatusCode}, {code}). La copia local se conserva.");}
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
        var fingerprint=_live.TryGetValue(session.Project.Id,out var live)&&live.Ready&&live.Pending==null&&live.Bases.Count==0&&!live.Conflict?SharedScript.Fingerprint(LiveWireElements(live,session.Project)):null;var account=_apiAccountOverride??_identityAccount;var author=PendingDriveQueue.Read(session.Path)?.Owner;ApiDocument result;try{result=_verificationMode?Task.Run(()=>account.PublishDocument(session.Project.Identity!.ProjectId!.Value,session.Project.Id,session.Path,word,old?.Hash,CancellationToken.None,sharedFingerprint:fingerprint,workflowVersion:session.Workflow?.Version,expectedSub:author)).GetAwaiter().GetResult():SourceProgressWindow.Run(this,token=>account.PublishDocument(session.Project.Identity!.ProjectId!.Value,session.Project.Id,session.Path,word,old?.Hash,token,sharedFingerprint:fingerprint,workflowVersion:session.Workflow?.Version,expectedSub:author),"Guardando el editable y su Word en el Drive oficial…\nLa copia local se conserva hasta confirmar ambos archivos.");}catch(IOException ex)when(ex.Message.StartsWith("El guion cambió")){File.WriteAllText(session.Path+".conflict","Cambio remoto pendiente de revisión");Catalog.SetSyncState(session.Project.Identity!.ProjectId!.Value,session.Project.Id,"Conflicto · abre Sincronización en Inicio");throw;}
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
    static string CgsHash(string path)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    static void AtomicBytes(string path,byte[] bytes){Directory.CreateDirectory(Path.GetDirectoryName(path)!);var temporary=path+".download.tmp";try{File.WriteAllBytes(temporary,bytes);File.Move(temporary,path,true);}finally{if(File.Exists(temporary))File.Delete(temporary);}}
    readonly SemaphoreSlim _productionSync=new(1);
    internal async Task ReconcileApiProduction(Guid? requested=null,bool wait=false)
    {
        if(wait)await _productionSync.WaitAsync();
        else if(!await _productionSync.WaitAsync(0))return;
        var changed=false;
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var account=_apiAccountOverride??_identityAccount;
        var owner=_profile?.Sub;
        _apiNotice="Consultando el catálogo del estudio…";
        try{
            var authorized=await account.Projects(timeout.Token);
            if(owner!=_profile?.Sub)return;
            if(owner!=null){
                var readable=authorized.Where(p=>Guid.TryParse(p.Id,out _)).ToDictionary(p=>Guid.Parse(p.Id));
                changed=!studioReadable.SetEquals(readable.Keys);
                studioReadable.Clear();_studioRoles.Clear();
                foreach(var (id,remote) in readable){
                    studioReadable.Add(id);
                    if(remote.Effective_role!=null)_studioRoles[id]=remote.Effective_role;
                }
            }
            foreach(var remote in authorized){
                if(owner!=_profile?.Sub)break;
                var id=Guid.Parse(remote.Id);
                try{
                    Catalog.RegisterStudioProject(id,remote.Name,remote.System_key,remote.Drive_folder_id,
                        remote.Drive_folder_name,remote.Storage_state,remote.Folders??[],remote.System_key=="cheatguys"?_baseCharacters:null);
                    if(requested!=null&&requested!=id)continue;
                    if(Production(id) is {Mode:"api"} settings)changed|=await DownloadProduction(account,settings,owner,timeout.Token);
                    try{changed|=await PullProjectCharacters(account,id,timeout.Token);}
                    catch(Exception ex)when(ex is IOException or HttpRequestException or JsonException){
                        // A server without the new character endpoint still serves the document library.
                    }
                }catch(Exception ex)when(ex is IOException or HttpRequestException or JsonException or InvalidDataException){
                    _apiNotice="Catálogo pendiente · copia local conservada";
                }
            }
            if(_apiNotice=="Consultando el catálogo del estudio…")_apiNotice="Drive API del estudio · consulta confirmada";
        }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or JsonException){
            _apiNotice="Drive API pendiente · copia local conservada · revisa Cuenta del estudio";
        }finally{
            _productionSync.Release();
            if(HomeSurface.Content is StudioLibraryView home)home.RefreshAfterBackgroundSync(changed);
            // Las fichas descargadas en segundo plano pueden traer otro nombre o color.
            if(changed)RefreshStatistics();
        }
    }

    async Task<bool> DownloadProduction(StudioAccount account,ProductionSettings settings,string? owner,CancellationToken token)
    {
        var project=Catalog.Project(settings.ProjectId);
        var entries=project.Documents.ToDictionary(d=>d.DocumentId.ToString());
        var rows=await account.ApiDocuments(settings.ProjectId,token);
        if(owner!=_profile?.Sub)return false;
        var changed=Catalog.SetRemoteDocumentState(settings.ProjectId,rows.Count,
            rows.Any(row=>!entries.TryGetValue(row.Document_id,out var entry)||!File.Exists(entry.Location)));
        var pending=false;
        foreach(var remote in rows){
            if(owner!=_profile?.Sub)return changed;
            if(!Guid.TryParseExact(remote.Document_id,"D",out var documentId)||remote.Project_id!=settings.ProjectId.ToString()||
               remote.Season is <1 or >99)throw new IOException("Identidad remota inválida.");
            entries.TryGetValue(remote.Document_id,out var entry);
            try{
                var folder=CacheDestination(settings,remote.Season).Path;
                var file=entry?.Location??Path.Combine(folder,remote.Document_id+".cgs.json");
                var receipt=file+".api.json";
                var old=LocalStateFile.Read<ApiDocument>(receipt);
                var basis=File.Exists(file)?CgsHash(file):null;
                if(_sessions.Any(s=>s.Project.Id==documentId)||File.Exists(file+".pending")){
                    pending|=entry==null||basis==null;continue;
                }
                if(basis!=null&&basis!=remote.Hash&&old?.Hash==remote.Hash){
                    File.WriteAllText(file+".pending","Cambios locales pendientes de publicación");
                    if(entry!=null)Catalog.SetSyncState(settings.ProjectId,documentId,"Guardado local · subida pendiente");
                    continue;
                }
                if(basis!=null&&basis!=remote.Hash&&old?.Hash!=basis){
                    File.WriteAllText(file+".conflict","Cambio remoto pendiente de revisión");
                    if(entry!=null)Catalog.SetSyncState(settings.ProjectId,documentId,"Conflicto · conserva copia local");
                    _apiNotice="Conflicto de versiones: abre Sincronización";continue;
                }
                var published=!string.IsNullOrEmpty(remote.Word_id);
                var wordPath=file[..^9]+".docx";
                if(basis==remote.Hash&&old?.Hash==remote.Hash&&entry!=null&&(!published||File.Exists(wordPath)))continue;
                var bytes=await account.ApiDownload(remote,"cgs",token);
                var parsed=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes));
                if(parsed.Id!=documentId||parsed.Identity?.ProjectId!=settings.ProjectId||
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant()!=remote.Hash)
                    throw new IOException("Identidad o huella remota no coincidente.");
                var word=published?await account.ApiDownload(remote,"word",token):null;
                if(owner!=_profile?.Sub)return changed;
                if(_sessions.Any(s=>s.Project.Id==documentId)||File.Exists(file+".pending")||
                   (File.Exists(file)?CgsHash(file):null)!=basis){pending|=entry==null;continue;}
                if(word!=null)AtomicBytes(wordPath,word);
                AtomicBytes(file,bytes);AtomicBytes(receipt,JsonSerializer.SerializeToUtf8Bytes(remote));
                File.Delete(file+".conflict");
                Catalog.RememberRemoteDocument(parsed,file,published?"Confirmado en Drive por API":"Registrado en el estudio · Word pendiente");
                changed=true;
            }catch(Exception ex)when(ex is IOException or HttpRequestException or JsonException or InvalidDataException){pending=true;}
        }
        if(pending)_apiNotice="Descarga pendiente · copia local conservada";
        return Catalog.SetRemoteDocumentState(settings.ProjectId,rows.Count,pending)||changed;
    }
    StudioAccount? _apiAccountOverride;
}
