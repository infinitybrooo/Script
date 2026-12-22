using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow {
 // Local checks never open the identity stored for this Windows user; only modes that sign in to the studio on purpose do.
 static readonly string[] RealAccountModes=["--verify-real-","--verify-api-production","--verify-collaboration-official","--verify-windows-ota-live","--verify-studio-cast"];
 internal static bool UsesIsolatedAccount(string[] args)=>args.Any(a=>a.StartsWith("--verify-")||a=="--ui-self-test")&&!args.Any(a=>RealAccountModes.Any(a.StartsWith));
 void UseFixtureAccount(string folder,params StudioProject[] projects){
  var identity=Path.Combine(folder,"identity");
  new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Ensayo","administrator"),true)).GetAwaiter().GetResult();
  _nativeAccountOverride=_apiAccountOverride=new StudioAccount(identity,new AccessFixture(Guid.Empty,projects:projects.Select(p=>new RemoteStudioProject(p.ProjectId.ToString(),p.Name,"drive")).ToList()));
 }
 async Task VerifyStudioAccess(string folder){Directory.CreateDirectory(folder);var results=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);results.Add("PASS "+text);File.AppendAllText(Path.Combine(folder,"progress.txt"),text+"\n");}
 try{
 File.AppendAllText(Path.Combine(folder,"progress.txt"),"Started\n");_studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));_productionConfigOverride=Path.Combine(folder,"no-production.json");
 var project=Catalog.Create("Ensayo privado");var path=Catalog.CreateDocument(project.ProjectId,"Guion privado",ScriptCategory.Episode,1,"01");var hash=LinkedProject.Fingerprint(path);
 var identity=Path.Combine(folder,"identity");_nativeAccountOverride=new StudioAccount(identity);
 Check(!RequireStudioProject(project.ProjectId,false),"Invitado no obtiene acceso a produccion");Check(!OpenProject(path,true),"Abrir copia CGS de produccion sin sesion queda bloqueado");Check(!CanShowRecent(path),"Recientes no exponen guiones protegidos");Check(LinkedProject.Fingerprint(path)==hash,"El rechazo no altera la copia del guion");
 var store=new ProtectedTokenStore(identity);await store.StoreAsync("session",new StudioSession(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Ensayo","administrator"),true));
 _nativeAccountOverride=new StudioAccount(identity,new AccessFixture(project.ProjectId));Check(RequireStudioProject(project.ProjectId,false),"Sesion verificada abre solo proyectos concedidos por servidor");Check(CanShowStudioProject(project.ProjectId),"Proyecto autorizado visible");Check(!RequireStudioProject(Guid.NewGuid(),false),"Otro proyecto sin concesion queda bloqueado");
 _nativeAccountOverride=new StudioAccount(identity,new AccessFixture(project.ProjectId,true));Check(!RequireStudioProject(project.ProjectId,false),"Revocacion 401 retira acceso previamente concedido");Check(!CanShowStudioProject(project.ProjectId),"Catalogo anterior no mantiene acceso tras revocacion");
 }catch(Exception ex){results.Add("FAILED "+ex);}finally{}File.WriteAllLines(Path.Combine(folder,"checks.txt"),results);
 }
 sealed class AccessFixture(Guid project,bool denied=false,IReadOnlyList<WorkflowChapter>? chapters=null,IReadOnlyList<RemoteStudioProject>? projects=null,HttpStatusCode assignments=HttpStatusCode.OK):HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Task.FromResult(new HttpResponseMessage(denied?HttpStatusCode.Unauthorized:request.RequestUri!.AbsolutePath.EndsWith("/assignments")?assignments:HttpStatusCode.OK){Content=new StringContent(denied?"{}":request.RequestUri!.AbsolutePath.EndsWith("/me")?JsonSerializer.Serialize(new StudioIdentity("fixture","Ensayo","administrator",true)):request.RequestUri!.AbsolutePath.EndsWith("/assignments")?JsonSerializer.Serialize(new AssignmentPage([],[])):request.RequestUri!.AbsolutePath=="/v1/production"?JsonSerializer.Serialize(chapters??[]):JsonSerializer.Serialize(projects??[new RemoteStudioProject(project.ToString(),"Ensayo privado","drive")]))});}
}
