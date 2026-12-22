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
 await CheckSlowAccess(folder,identity,store,project,path,Check);
 }catch(Exception ex){results.Add("FAILED "+ex);}finally{}File.WriteAllLines(Path.Combine(folder,"checks.txt"),results);
 }
 // Servidor lento, caído o que retira el permiso: la ventana nunca se detiene y el acceso se decide igual.
 async Task CheckSlowAccess(string folder,string identity,ProtectedTokenStore store,StudioProject project,string path,Action<bool,string> check){
  void Renew(char mark)=>store.StoreAsync("session",new StudioSession(new string(mark,64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Ensayo","administrator"),true)).GetAwaiter().GetResult();
  GatedFixture Server(int delay,bool denied=false,bool silent=false){Renew('f');var server=new GatedFixture(new AccessFixture(project.ProjectId,denied),delay,silent);_nativeAccountOverride=new StudioAccount(identity,server);return server;}
  async Task<(double Gap,bool Modal,bool Blocked,bool Result)> Pulse(Func<bool> work,Action<AccessWaitWindow>? seen=null){
   var clock=System.Diagnostics.Stopwatch.StartNew();double last=0,gap=0;bool modal=false,blocked=false;
   var timer=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send){Interval=TimeSpan.FromMilliseconds(20)};
   timer.Tick+=(_,_)=>{var at=clock.Elapsed.TotalMilliseconds;gap=Math.Max(gap,at-last);last=at;
    if(OwnedWindows.OfType<AccessWaitWindow>().FirstOrDefault() is {IsLoaded:true} wait){modal=true;blocked=!IsWindowEnabled(new System.Windows.Interop.WindowInteropHelper(this).Handle);seen?.Invoke(wait);}};
   timer.Start();await Task.Delay(60);var result=work();await Task.Delay(60);timer.Stop();return (gap,modal,blocked,result);}
  Server(0);var quick=await Pulse(()=>RequireStudioProject(project.ProjectId));check(quick.Result&&!quick.Modal,"Con respuesta rápida no aparece ninguna espera");
  var server=Server(900);var shot=false;var slow=await Pulse(()=>RequireStudioProject(project.ProjectId),wait=>{if(!shot&&wait.ActualHeight>0){shot=true;CaptureOther(wait,Path.Combine(folder,"espera.png"));}});
  check(slow.Result&&slow.Modal&&slow.Blocked,"Con red lenta aparece la espera, bloquea el resto y concede el acceso");check(slow.Gap<800,$"La ventana no se detiene con red lenta (pausa máxima {slow.Gap:0} ms)");check(server.Calls==2,"Una comprobación son dos consultas");
  server=Server(600);var open=await Pulse(()=>{var ok=OpenProject(path);HideHome();return ok;});
  check(open.Result&&EditorSurface.Visibility==System.Windows.Visibility.Visible&&_sessions.Count(s=>s.Path==Path.GetFullPath(path))==1,"El guion se abre una sola vez y llega al editor");check(open.Gap<1500&&server.Calls==2,$"Abrir un guion hace una sola comprobación ({server.Calls} consultas, pausa máxima {open.Gap:0} ms)");
  var opened=_session;server=Server(600);var tab=await Pulse(()=>{SwitchSession(opened);return true;});check(tab.Modal&&server.Calls==2,"Con otra cuenta o conexión no se reutiliza el permiso anterior");
  server.Delay=0;Renew('e');typeof(StudioAccount).GetField("_session",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.SetValue(_nativeAccountOverride,null);
  check(RequireStudioProject(project.ProjectId,false)&&server.Calls==4,"Otra sesión en la misma cuenta vuelve a consultar al servidor");
  server=Server(1500);var cancel=await Pulse(()=>RequireStudioProject(project.ProjectId),wait=>wait.Close());check(!cancel.Result&&cancel.Modal&&CanShowStudioProject(project.ProjectId),"Cancelar la espera no abre nada ni retira permisos conocidos");
  server=Server(700);var forced=await Pulse(()=>RequireStudioProject(project.ProjectId,false),wait=>wait.Close());check(forced.Result,"En la recuperación de pestañas la espera no se puede cerrar y no pierde pestañas");
  Server(700,denied:true);var revoked=await Pulse(()=>RequireStudioProject(project.ProjectId,false));check(!revoked.Result&&!CanShowStudioProject(project.ProjectId),"Con red lenta, un permiso retirado también cierra el acceso");
  Server(0);check(RequireStudioProject(project.ProjectId,false),"El acceso vuelve cuando el servidor lo confirma");
  AccessLimit=TimeSpan.FromSeconds(3);Server(0,silent:true);var clock=System.Diagnostics.Stopwatch.StartNew();var dead=await Pulse(()=>RequireStudioProject(project.ProjectId,false));AccessLimit=TimeSpan.FromSeconds(12);
  check(!dead.Result&&dead.Gap<800&&clock.Elapsed<TimeSpan.FromSeconds(5),$"Un servidor que no contesta termina en el límite sin detener la ventana ({clock.Elapsed.TotalSeconds:0.0} s)");
  var second=Catalog.CreateDocument(project.ProjectId,"Guion que cambia",ScriptCategory.Episode,1,"02");server=Server(700);var edited=false;
  var fresh=await Pulse(()=>OpenProject(second),_=>{if(edited)return;edited=true;var copy=ProjectStore.Read(second);copy.Title="Llegó durante la espera";ProjectStore.Save(second,copy);});
  check(fresh.Result&&edited&&_project.Title=="Llegó durante la espera"&&_session.DiskHash==LinkedProject.Fingerprint(second),"Si el archivo cambia durante la espera se abre la versión nueva");
  foreach(var session in _sessions)session.Dirty=false;
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowEnabled(nint window);
 sealed class GatedFixture(HttpMessageHandler inner,int delay,bool silent):DelegatingHandler(inner){
  internal int Calls;internal int Delay=delay;
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){Interlocked.Increment(ref Calls);if(silent)await new TaskCompletionSource().Task;if(Delay>0)await Task.Delay(Delay,token);return await base.SendAsync(request,token);}
 }
 sealed class AccessFixture(Guid project,bool denied=false,IReadOnlyList<WorkflowChapter>? chapters=null,IReadOnlyList<RemoteStudioProject>? projects=null,HttpStatusCode assignments=HttpStatusCode.OK):HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Task.FromResult(new HttpResponseMessage(denied?HttpStatusCode.Unauthorized:request.RequestUri!.AbsolutePath.EndsWith("/assignments")?assignments:HttpStatusCode.OK){Content=new StringContent(denied?"{}":request.RequestUri!.AbsolutePath.EndsWith("/me")?JsonSerializer.Serialize(new StudioIdentity("fixture","Ensayo","administrator",true)):request.RequestUri!.AbsolutePath.EndsWith("/assignments")?JsonSerializer.Serialize(new AssignmentPage([],[])):request.RequestUri!.AbsolutePath=="/v1/production"?JsonSerializer.Serialize(chapters??[]):JsonSerializer.Serialize(projects??[new RemoteStudioProject(project.ToString(),"Ensayo privado","drive")]))});}
}
