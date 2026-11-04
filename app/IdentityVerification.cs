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
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){Calls++;LastBody=request.Content==null?null:await request.Content.ReadAsStringAsync(token);return new HttpResponseMessage(Status){Content=new StringContent(Responses.GetValueOrDefault(request.RequestUri!.AbsolutePath,Body),Encoding.UTF8,"application/json")};}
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
            handler.Status=HttpStatusCode.Unauthorized;var unauthorized=false;try{await account.Current(CancellationToken.None);}catch(IOException){unauthorized=true;}Check(unauthorized&&await store.GetAsync<StudioSession>("session")==null,"revocación del servidor elimina sesión local");
            handler.Calls=0;await store.StoreAsync("session",new StudioSession(new string('b',64),1,new("old","Caducada","reader"),false));var expired=new StudioAccount(storage,handler);Check(await expired.Current(CancellationToken.None)==null&&handler.Calls==0,"sesión caducada no se reutiliza");
            handler.Status=HttpStatusCode.OK;handler.Body="{\"updated\":true}";
            handler.Responses["/v1/me"]="{\"sub\":\"test\",\"displayName\":\"Administrador de ensayo\",\"role\":\"administrator\",\"foundersReady\":false}";
            handler.Responses["/v1/admin/users"]="[{\"sub\":\"test\",\"email\":\"admin@example.test\",\"display_name\":\"Administrador de ensayo\",\"role\":\"administrator\",\"active\":1,\"verified_at\":1},{\"sub\":\"reader\",\"email\":\"reader@example.test\",\"display_name\":\"Lector de ensayo\",\"role\":\"reader\",\"active\":1,\"verified_at\":1}]";
            handler.Responses["/v1/admin/invitations"]="[{\"email\":\"pending@example.test\",\"role\":\"editor\",\"status\":\"pending\",\"created_at\":1,\"expires_at\":1900000000}]";
            var projectId=Guid.Parse("99999999-9999-4999-8999-999999999999");
            handler.Responses["/v1/admin/projects"]=JsonSerializer.Serialize(new[]{new {id=projectId.ToString(),name="Producción de ensayo",provider="Local"}});
            handler.Responses["/v1/admin/permissions"]="[]";
            handler.Responses["/v1/admin/drive/status"]="{\"configured\":true,\"connected\":false,\"connection\":null}";
            await store.StoreAsync("session",new StudioSession(new string('c',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new("test","Ensayo","administrator"),false));
            var activeAccount=new StudioAccount(storage,handler);var view=new StudioAccountWindow(activeAccount,[new StudioProject {Name="Proyecto local de ensayo"}]);
            view.Show();await view.Refresh();Check(view.AdminTabCount==5&&view.StatusText.Contains("segunda cuenta"),"panel administrativo muestra cinco secciones y verificación pendiente sin inventar fundadores");
            var tabs=((DockPanel)view.Content).Children.OfType<TabControl>().Single();
            foreach(var pair in new[]{(0,"colaboradores"),(1,"autorizar"),(2,"permisos"),(3,"drive")}){tabs.SelectedIndex=pair.Item1;view.UpdateLayout();CaptureOther(view,Path.Combine(folder,pair.Item2+"-ensayo.png"));}
            handler.Responses["/v1/admin/drive/status"]="{\"configured\":true,\"connected\":true,\"connection\":{\"email\":\"studio@example.test\",\"scope\":\"https://www.googleapis.com/auth/drive.readonly\",\"connected_at\":1}}";await view.Refresh();var drivePanel=(StackPanel)((ScrollViewer)((TabItem)tabs.Items[3]).Content).Content;Check(drivePanel.Children.OfType<CheckBox>().Single().IsChecked==true,"Drive refleja el permiso real de lectura ya concedido al reabrir el panel");
            await activeAccount.Authorize("new@example.test","commenter",CancellationToken.None);using(var body=JsonDocument.Parse(handler.LastBody!))Check(body.RootElement.GetProperty("role").GetString()=="commenter","autorización envía el rol elegido al servicio");
            await activeAccount.SetPermission(projectId.ToString(),"reader",null,CancellationToken.None);using(var body=JsonDocument.Parse(handler.LastBody!))Check(body.RootElement.GetProperty("role").ValueKind==JsonValueKind.Null,"quitar acceso de proyecto se envía explícitamente sin alterar roles globales");
            handler.Responses["/v1/admin/drive/authorize"]="{\"url\":\"https://wrong.example.test/collect\"}";var badDestination=false;try{await activeAccount.AuthorizeDrive(false,CancellationToken.None);}catch(IOException){badDestination=true;}Check(badDestination,"autorización de Drive rechaza destinos ajenos a Google antes de abrir navegador");
            handler.Status=HttpStatusCode.Conflict;handler.Responses["/v1/admin/drive/files"]="{\"error\":\"drive_reauthorization_required\"}";var reconnect=false;try{await activeAccount.DriveFiles("root",null,CancellationToken.None);}catch(IOException ex){reconnect=ex.Message.Contains("renovar el acceso a Drive");}handler.Status=HttpStatusCode.OK;Check(reconnect&&await activeAccount.Current(CancellationToken.None) is {Role:"administrator"},"caducidad de Drive pide renovar autorización sin eliminar la sesión del colaborador");
            handler.Responses["/v1/me"]="{\"sub\":\"reader\",\"displayName\":\"Lector\",\"role\":\"reader\",\"foundersReady\":false}";var before=handler.Calls;await view.Refresh();Check(view.AdminTabCount==1&&handler.Calls==before+1,"lector no muestra administración ni solicita listados administrativos");view.Close();
            var noSession=new StudioAccountWindow(new StudioAccount(Path.Combine(folder,"empty"),handler));await noSession.Refresh();Check(noSession.AdminTabCount==0&&noSession.StatusText.Contains("una sola vez"),"sin sesión no aparecen controles administrativos");noSession.Close();
            checks.Add($"RESULT: {checks.Count} identity checks passed.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex.Message);}
        await File.WriteAllLinesAsync(Path.Combine(folder,"identity-checks.txt"),checks);
    }
}
