using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private sealed class IdentityHandler:HttpMessageHandler
    {
        internal int Calls;internal HttpStatusCode Status=HttpStatusCode.OK;internal string Body="";
        internal Dictionary<string,string> Responses=[];
        internal string? LastBody;
        internal Func<string,string?,string?>? Respond;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){Calls++;LastBody=request.Content==null?null:await request.Content.ReadAsStringAsync(token);return new HttpResponseMessage(Status){Content=new StringContent(Respond?.Invoke(request.RequestUri!.AbsolutePath,LastBody)??Responses.GetValueOrDefault(request.RequestUri!.AbsolutePath,Body),Encoding.UTF8,"application/json")};}
    }
    private async Task RunIdentityChecks(string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS: "+label);}
        try
        {
            var storage=Path.Combine(folder,"protected");var handler=new IdentityHandler();var account=new StudioAccount(storage,handler);
            Check(await account.Current(CancellationToken.None)==null&&handler.Calls==0,"sin sesión no se envían credenciales ni se inventa identidad");
            var bad=Path.Combine(folder,"wrong-client.local.json");await File.WriteAllTextAsync(bad,"{\"installed\":{\"client_id\":\"wrong.apps.googleusercontent.com\",\"client_secret\":\"test-only\"}}");var rejected=false;try{await account.ImportClient(bad);}catch(IOException){rejected=true;}Check(rejected&&!Directory.Exists(storage),"cliente ajeno rechazado antes de persistir");
            var config=Path.Combine(folder,"test-client.local.json");const string fakeSecret="test-fixture-never-a-real-credential";await File.WriteAllTextAsync(config,JsonSerializer.Serialize(new {installed=new {client_id="942199313029-2aprtaacn915sgmqebu03dcu89gj10kb.apps.googleusercontent.com",client_secret=fakeSecret}}));await account.ImportClient(config);
            Check(Directory.GetFiles(storage).All(p=>p.EndsWith(".protected")&&!Encoding.UTF8.GetString(File.ReadAllBytes(p)).Contains(fakeSecret)),"configuración protegida con DPAPI; secreto de ensayo no queda en texto plano");
            var store=new ProtectedTokenStore(storage);await store.StoreAsync("session",new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new("test","Ensayo","administrator"),false));
            handler.Body="{\"sub\":\"test\",\"displayName\":\"Ensayo\",\"role\":\"administrator\",\"foundersReady\":false}";
            Check(await account.Current(CancellationToken.None) is {Role:"administrator",FoundersReady:false}&&handler.Calls==1,"estado de identidad y fundadores procede del servidor");
            handler.Status=HttpStatusCode.Unauthorized;Check(await account.Current(CancellationToken.None)==null&&await store.GetAsync<StudioSession>("session")==null,"revocación del servidor elimina sesión local");
            handler.Calls=0;await store.StoreAsync("session",new StudioSession(new string('b',64),1,new("old","Caducada","reader"),false));var expired=new StudioAccount(storage,handler);Check(await expired.Current(CancellationToken.None)==null&&handler.Calls==0,"sesión caducada no se reutiliza");
            handler.Status=HttpStatusCode.OK;handler.Body="{\"updated\":true}";
            handler.Responses["/v1/me"]="{\"sub\":\"test\",\"displayName\":\"Administrador de ensayo\",\"role\":\"administrator\",\"foundersReady\":false}";
            handler.Responses["/v1/admin/users"]="[{\"sub\":\"test\",\"email\":\"admin@example.test\",\"display_name\":\"Administrador de ensayo\",\"role\":\"administrator\",\"active\":1,\"verified_at\":1},{\"sub\":\"reader\",\"email\":\"reader@example.test\",\"display_name\":\"Lector de ensayo\",\"role\":\"reader\",\"active\":1,\"verified_at\":1}]";
            handler.Responses["/v1/admin/invitations"]="[{\"email\":\"pending@example.test\",\"role\":\"editor\",\"status\":\"pending\",\"created_at\":1,\"expires_at\":1900000000}]";
            var projectId=Guid.Parse("99999999-9999-4999-8999-999999999999");
            handler.Responses["/v1/projects"]=JsonSerializer.Serialize(new[]{new {id=projectId.ToString(),name="Producción de ensayo",provider="Local"}});
            handler.Responses["/v1/admin/projects"]=handler.Responses["/v1/projects"];
            handler.Responses["/v1/admin/permissions"]="[]";
            handler.Responses["/v1/admin/drive/status"]="{\"configured\":true,\"connected\":false,\"connection\":null}";
            await store.StoreAsync("session",new StudioSession(new string('c',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new("test","Ensayo","administrator"),false));
            var activeAccount=new StudioAccount(storage,handler);var view=new StudioAccountWindow(activeAccount,[new StudioProject {Name="Proyecto local de ensayo"}]);
            view.Show();await view.Refresh();Check(view.AdminTabCount==6&&view.StatusText.Contains("segunda cuenta"),"panel con seis secciones y navegación lateral conserva la verificación pendiente sin bloquear proyectos");
            var tabs=view.Sections;view.SelectSection("Mi cuenta");Check(tabs.SelectedIndex==0,"al iniciar como administrador la sección anterior de invitado cambia a Resumen sin dejar el panel vacío");
            foreach(var pair in new[]{(0,"resumen"),(1,"proyectos"),(2,"colaboradores"),(3,"autorizar"),(4,"drive")}){tabs.SelectedIndex=pair.Item1;view.UpdateLayout();CaptureOther(view,Path.Combine(folder,pair.Item2+"-ensayo.png"));}
            handler.Responses["/v1/admin/drive/status"]="{\"configured\":true,\"connected\":true,\"connection\":{\"email\":\"studio@example.test\",\"scope\":\"https://www.googleapis.com/auth/drive.readonly\",\"connected_at\":1}}";await view.Refresh();var drivePanel=(StackPanel)((ScrollViewer)((TabItem)tabs.Items[4]).Content).Content;Check(drivePanel.Children.OfType<CheckBox>().Single().IsChecked==true,"Drive refleja el permiso real de lectura ya concedido al reabrir el panel");
            await activeAccount.Authorize("new@example.test","commenter",CancellationToken.None);using(var body=JsonDocument.Parse(handler.LastBody!))Check(body.RootElement.GetProperty("role").GetString()=="commenter","autorización envía el rol elegido al servicio");
            await activeAccount.SetPermission(projectId.ToString(),"reader",null,CancellationToken.None);using(var body=JsonDocument.Parse(handler.LastBody!))Check(body.RootElement.GetProperty("role").ValueKind==JsonValueKind.Null,"quitar acceso de proyecto se envía explícitamente sin alterar roles globales");
            handler.Responses["/v1/admin/drive/authorize"]="{\"url\":\"https://wrong.example.test/collect\"}";var badDestination=false;try{await activeAccount.AuthorizeDrive(false,CancellationToken.None);}catch(IOException){badDestination=true;}Check(badDestination,"autorización de Drive rechaza destinos ajenos a Google antes de abrir navegador");
            handler.Status=HttpStatusCode.Conflict;handler.Responses["/v1/admin/drive/files"]="{\"error\":\"drive_reauthorization_required\"}";var reconnect=false;try{await activeAccount.DriveFiles("root",null,CancellationToken.None);}catch(IOException ex){reconnect=ex.Message.Contains("renovar el acceso a Drive");}handler.Status=HttpStatusCode.OK;Check(reconnect&&await activeAccount.Current(CancellationToken.None) is {Role:"administrator"},"caducidad de Drive pide renovar autorización sin eliminar la sesión del colaborador");
            RemoteStudioProject? registered=null;StorageRequest? sentSpec=null;
            handler.Respond=(route,body)=>{
                if(route=="/v1/admin/project-storage/preview"){sentSpec=JsonSerializer.Deserialize<StorageRequest>(body!,new JsonSerializerOptions {PropertyNameCaseInsensitive=true})!;return JsonSerializer.Serialize(new StoragePreview("plan-fixture",sentSpec.Id,sentSpec.Name,sentSpec.RootName,[new("",null,sentSpec.RootName,false),..sentSpec.Folders.Select(f=>new StorageStep(f.Path,null,f.Path,false))]));}
                if(route=="/v1/admin/project-storage/commit")return JsonSerializer.Serialize(new RemoteStudioProject(sentSpec!.Id,sentSpec.Name,"GoogleDrive",null,"fixture-root",sentSpec.RootName,"ready",[]));return null;
            };
            IEnumerable<T> Controls<T>(DependencyObject parent) where T:DependencyObject {if(parent is T match)yield return match;foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())foreach(var descendant in Controls<T>(child))yield return descendant;}
            var wizard=new StudioProjectWizard(activeAccount,p=>registered=p){Owner=this};Exception? wizardError=null;
            wizard.Loaded+=async(_,_)=>{
                try{
                    void Click(string label)=>Controls<Button>(wizard).First(b=>System.Windows.Automation.AutomationProperties.GetName(b)==label).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Controls<TextBox>(wizard).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Nombre del proyecto").Text="Producción: ensayo";Click("Elegir carpetas");Click("Atrás");Click("Elegir carpetas");
                    CaptureOther(wizard,Path.Combine(folder,"asistente-carpetas.png"));Click("Revisar estructura");await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    Check(sentSpec is {Name:"Producción: ensayo",RootName:"Producción - ensayo",Mode:"new"}&&sentSpec.Folders.Select(f=>f.Path).SequenceEqual(["01 Guiones","02 Personajes","03 Referencias","04 Exportaciones","05 Respaldos"])&&registered==null,"asistente conserva el nombre del proyecto, prepara una carpeta válida y revisa los cinco destinos sin crear archivos");CaptureOther(wizard,Path.Combine(folder,"asistente-revision.png"));Click("Crear proyecto y carpetas");
                }catch(Exception ex){wizardError=ex;wizard.Close();}
            };var accepted=wizard.ShowDialog();if(wizardError!=null)throw wizardError;Check(accepted==true&&registered?.Id==sentSpec?.Id&&registered?.Drive_folder_id=="fixture-root","confirmación del asistente registra el mismo ProjectId y su carpeta sin crear identidades duplicadas");handler.Respond=null;
            handler.Respond=(route,body)=>{if(route=="/v1/admin/project-storage/preview"){sentSpec=JsonSerializer.Deserialize<StorageRequest>(body!,new JsonSerializerOptions {PropertyNameCaseInsensitive=true})!;return JsonSerializer.Serialize(new StoragePreview("existing-plan",sentSpec.Id,sentSpec.Name,"CHEATGUYS!",[new("","existing-root","CHEATGUYS!",true)]));}return null;};
            var existingWizard=new StudioProjectWizard(activeAccount,_=>{},new RemoteStudioProject(projectId.ToString(),"CheatGuys!","GoogleDrive","cheatguys","existing-root","CHEATGUYS!","ready",[new("scripts","Guiones","existing-scripts")])){Owner=this};Exception? existingError=null;
            existingWizard.Loaded+=async(_,_)=>{try{var buttons=()=>Controls<Button>(existingWizard);buttons().First(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Elegir carpetas").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(Controls<RadioButton>(existingWizard).Count(r=>r.IsChecked==true)==1,"un proyecto vinculado selecciona únicamente reutilizar su carpeta existente");buttons().First(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Revisar estructura").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);Check(sentSpec?.Mode=="existing"&&sentSpec.ParentId=="existing-root","organizar un proyecto vinculado conserva la raíz y no solicita crear otra");}catch(Exception ex){existingError=ex;}finally{existingWizard.Close();}};existingWizard.ShowDialog();if(existingError!=null)throw existingError;handler.Respond=null;
            handler.Responses["/v1/me"]="{\"sub\":\"reader\",\"displayName\":\"Lector\",\"role\":\"reader\",\"foundersReady\":false}";var before=handler.Calls;await view.Refresh();Check(view.AdminTabCount==1&&handler.Calls==before+1,"lector no muestra administración ni solicita listados administrativos");view.Close();
            var noSession=new StudioAccountWindow(new StudioAccount(Path.Combine(folder,"empty"),handler));await noSession.Refresh();Check(noSession.AdminTabCount==1&&noSession.StatusText.Contains("una sola vez")&&Equals(((TabItem)noSession.Sections.Items[0]).Header,"Mi cuenta"),"sin sesión solo se muestra el acceso a la cuenta y no la administración");noSession.Close();
            {
                var probe=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);probe.Start();var port=((System.Net.IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
                var origin=$"http://127.0.0.1:{port}/";var listener=new System.Net.HttpListener();listener.Prefixes.Add(origin);listener.Start();
                var calls=new List<bool>();var serving=StudioAccount.ServeReturn(listener,"clave",true,retry=>{calls.Add(retry);return Task.CompletedTask;},CancellationToken.None);
                using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(10)};async Task<int> Get(string path){using var r=await client.GetAsync(origin+path);return (int)r.StatusCode;}
                Check(await Get("volver?k=otra")==404&&await Get("reintentar")==404&&await Get("?code=x&state=y")==404&&calls.Count==0,"el retorno local rechaza enlaces sin su clave");
                using(var post=await client.PostAsync(origin+"volver?k=clave",null))Check((int)post.StatusCode==404&&calls.Count==0,"el retorno local solo admite GET");
                Check(await Get("volver?k=clave")==204&&calls.SequenceEqual([false]),"Volver a la app avisa a la ventana y conserva la página");
                Check(await Get("reintentar?k=clave")==204&&calls.SequenceEqual([false,true]),"Intentar de nuevo pide repetir el acceso");
                await serving.WaitAsync(TimeSpan.FromSeconds(5));Check(!listener.IsListening,"el servidor local se cierra después de reintentar");
                var second=new System.Net.HttpListener();second.Prefixes.Add(origin);second.Start();using var end=new CancellationTokenSource();
                var done=StudioAccount.ServeReturn(second,"clave",false,_=>Task.CompletedTask,end.Token);Check(await Get("reintentar?k=clave")==404,"tras un acceso correcto no se admite reintentar");
                end.Cancel();await done.WaitAsync(TimeSpan.FromSeconds(5));Check(!second.IsListening,"un acceso nuevo cierra el servidor local anterior");
            }
            checks.Add($"RESULT: {checks.Count} identity checks passed.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex.Message);}
        await File.WriteAllLinesAsync(Path.Combine(folder,"identity-checks.txt"),checks);
    }
}
