using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    sealed class SyncHandler:HttpMessageHandler
    {
        internal string ProjectName="Ensayo API";internal Guid Project;internal byte[]? Cgs,Word;internal ApiDocument? Row;internal bool Offline;internal int Uploads;internal Action? DuringDownload;
        internal void Remote(ScriptProject doc){Cgs=Encoding.UTF8.GetBytes(ProjectCodec.Encode(doc));Row=new(Project.ToString(),doc.Id.ToString(),Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Cgs)).ToLowerInvariant(),"cgs","word",doc.Title,doc.Season,DateTimeOffset.UtcNow.ToUnixTimeSeconds());}
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            if(Offline)throw new HttpRequestException("Offline fixture");
            var path=request.RequestUri!.AbsolutePath;object result=new{};
            if(path.EndsWith("/catalog/characters"))return new(HttpStatusCode.NotFound){Content=new StringContent("{}")};
            if(path=="/v1/projects")result=new[]{new RemoteStudioProject(Project.ToString(),ProjectName,"GoogleDrive",null,"fixture","Ensayo API","ready",[])};
            else if(path.EndsWith("/documents"))result=Row==null?Array.Empty<ApiDocument>():new[]{Row};
            else if(request.Method==HttpMethod.Post){Uploads++;var form=(MultipartFormDataContent)request.Content!;var fields=form.ToDictionary(p=>p.Headers.ContentDisposition!.Name!.Trim('"'));var baseHash=await fields["baseHash"].ReadAsStringAsync(token);if(Row!=null&&baseHash!=Row.Hash)return new(HttpStatusCode.Conflict){Content=new StringContent("{\"error\":\"document_conflict\"}")};Cgs=await fields["cgs"].ReadAsByteArrayAsync(token);Word=await fields["word"].ReadAsByteArrayAsync(token);Remote(ProjectCodec.Decode(Encoding.UTF8.GetString(Cgs)));result=Row!;}
            else if(path.EndsWith("/cgs")||path.EndsWith("/word")){if(path.EndsWith("/word")&&DuringDownload is {} callback){DuringDownload=null;callback();}return new(HttpStatusCode.OK){Content=new ByteArrayContent(path.EndsWith("/cgs")?Cgs!:Word!)};}
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(result),Encoding.UTF8,"application/json")};
        }
    }
    async Task RunApiSyncChecks(string folder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();void Check(bool ok,string label){if(!ok)throw new IOException(label);results.Add("PASS "+label);}
        DocumentSession? session=null;
        // This legacy scenario explicitly publishes each mutation; emulate the editor dirty notification.
        bool PublishFixture(){if(session==null)throw new IOException("Missing fixture session");MarkDriveChanged(session);return SaveProductionCopy(session);}
        try{
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));var p=Catalog.Create("Ensayo API");Catalog.RegisterStudioProject(p.ProjectId,p.Name,null,"fixture","Ensayo API","ready",[]);
            _productionConfigOverride=Path.Combine(folder,"production.json");File.WriteAllText(_productionConfigOverride,JsonSerializer.Serialize(new ProductionSettings(p.ProjectId,[],"api")));
            var storage=Path.Combine(folder,"Identity");await new ProtectedTokenStore(storage).StoreAsync("session",new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new("test","Fixture","administrator"),false));var handler=new SyncHandler {Project=p.ProjectId};_apiAccountOverride=new StudioAccount(storage,handler);
            var source=Catalog.CreateDocument(p.ProjectId,"Guion de ensayo",ScriptCategory.Episode,2,"03");var original=File.ReadAllBytes(source);session=new(){Project=ProjectStore.Read(source),Path=source};session.Project.Scenes[0].Blocks[0].Text="Acción inicial";
            Check(PublishFixture()&&handler.Uploads==1&&File.Exists(session.Path[..^9]+".docx")&&File.Exists(session.Path+".api.json")&&!File.Exists(session.Path+".pending"),"cierre publica editable y Word, registra confirmación y retira pendiente");Check(original.SequenceEqual(File.ReadAllBytes(source)),"la incorporación conserva el documento de origen");
            session.Project.Scenes[0].Blocks[0].Text="Cambio local publicado";ProjectStore.Save(session.Path,session.Project);Check(PublishFixture()&&ProjectCodec.Decode(Encoding.UTF8.GetString(handler.Cgs!)).Scenes[0].Blocks[0].Text=="Cambio local publicado","segunda publicación conserva identidad y actualiza el contenido remoto");
            var sameContent=ProjectCodec.Clone(session.Project);sameContent.UpdatedAt=sameContent.UpdatedAt.AddMinutes(1);sameContent.Revision+=3;handler.Remote(sameContent);Check(PublishFixture()&&JsonSerializer.Deserialize<ApiDocument>(File.ReadAllText(session.Path+".api.json"))!.Hash==handler.Row!.Hash&&CgsHash(session.Path)==handler.Row.Hash,"segundo cierre adopta la pareja remota idéntica salvo fecha/revisión, sin sobrescribirla");
            var changed=ProjectCodec.Clone(session.Project);changed.Scenes[0].Blocks[0].Text="Nueva versión del otro equipo";handler.Remote(changed);await ReconcileApiProduction();Check(ProjectStore.Read(session.Path).Scenes[0].Blocks[0].Text=="Nueva versión del otro equipo","reapertura recupera cambios remotos cuando la caché no se modificó");
            var local=ProjectStore.Read(session.Path);local.Scenes[0].Blocks[0].Text="Cambio local que se conserva";ProjectStore.Save(session.Path,local);changed.Scenes[0].Blocks[0].Text="Cambio remoto simultáneo";handler.Remote(changed);await ReconcileApiProduction();Check(File.Exists(session.Path+".conflict")&&ProjectStore.Read(session.Path).Scenes[0].Blocks[0].Text=="Cambio local que se conserva","conflicto simultáneo preserva la copia local y queda visible");
            session.Project=local;var conflict=false;try{PublishFixture();}catch(IOException ex){conflict=ex.Message.StartsWith("El guion cambió");}Check(conflict&&File.Exists(session.Path+".pending")&&handler.Row!.Hash!=CgsHash(session.Path),"una base obsoleta no reemplaza la versión de Drive");
            await ResolveApiConflict(Catalog.Project(p.ProjectId).Documents.Single(),this,false);Check(ProjectStore.Read(session.Path).Scenes[0].Blocks[0].Text=="Cambio remoto simultáneo"&&!File.Exists(session.Path+".conflict")&&Directory.GetFiles(Path.Combine(Catalog.Root,"SyncBackups"),"local.cgs.json",SearchOption.AllDirectories).Any(f=>ProjectStore.Read(f).Scenes[0].Blocks[0].Text=="Cambio local que se conserva"),"elegir Drive respalda el local y resuelve el conflicto sin perderlo");
            local=ProjectStore.Read(session.Path);local.Scenes[0].Blocks[0].Text="Versión local elegida";ProjectStore.Save(session.Path,local);changed.Scenes[0].Blocks[0].Text="Otro cambio remoto";handler.Remote(changed);await ResolveApiConflict(Catalog.Project(p.ProjectId).Documents.Single(),this,true);Check(ProjectCodec.Decode(Encoding.UTF8.GetString(handler.Cgs!)).Scenes[0].Blocks[0].Text=="Versión local elegida"&&Directory.GetFiles(Path.Combine(Catalog.Root,"SyncBackups"),"drive.cgs.json",SearchOption.AllDirectories).Any(f=>ProjectStore.Read(f).Scenes[0].Blocks[0].Text=="Otro cambio remoto"),"elegir el local publica con base vigente y conserva respaldo remoto");
            var beforeDownload=ProjectStore.Read(session.Path);changed=ProjectCodec.Clone(beforeDownload);changed.Scenes[0].Blocks[0].Text="Versión remota descargada en segundo plano";handler.Remote(changed);
            handler.DuringDownload=()=>{var editing=ProjectStore.Read(session.Path);editing.Scenes[0].Blocks[0].Text="Edición local durante la descarga";ProjectStore.Save(session.Path,editing);};
            await ReconcileApiProduction();Check(ProjectStore.Read(session.Path).Scenes[0].Blocks[0].Text=="Edición local durante la descarga","la sincronización de fondo no sobrescribe una edición realizada durante la descarga");
            handler.Offline=true;await ReconcileApiProduction();Check(File.Exists(session.Path)&&ProductionStatus.Contains("pendiente"),"sin internet se conserva la caché y se informa que falta confirmar");
            handler.Offline=false;handler.Row=null;
            var peerProject=Guid.NewGuid();handler.Project=peerProject;handler.ProjectName="Ensayo API desde otro cliente";
            await ReconcileApiProduction(peerProject,wait:true);
            Check(Catalog.Project(peerProject).RemoteDocumentCount==0&&Catalog.Project(peerProject).Documents.Count==0,"una producción recién vinculada confirma catálogo vacío");
            var peer=new ScriptProject{Title="Creado por otro cliente",Episode="01",Identity=new(){ProjectId=peerProject,Season=1,Episode="01",Category=ScriptCategory.Episode}};
            handler.Remote(peer);await ReconcileApiProduction(peerProject,wait:true);
            var received=Catalog.Project(peerProject);
            Check(received.RemoteDocumentCount==1&&received.Documents.Single().DocumentId==peer.Id&&File.Exists(received.Documents[0].Location[..^9]+".docx"),"descarga automática descubre otro cliente y actualiza el contador, incluso con un guion vacío");
            results.Add("RESULT "+results.Count+" sync checks passed");
        }catch(Exception ex){results.Add("FAILED "+ex.Message);}finally{session?.Lock?.Dispose();}File.WriteAllLines(Path.Combine(folder,"sync-checks.txt"),results);
    }
}
