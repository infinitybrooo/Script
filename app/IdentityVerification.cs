using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private sealed class IdentityHandler:HttpMessageHandler
    {
        internal int Calls;internal HttpStatusCode Status=HttpStatusCode.OK;internal string Body="";
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){Calls++;return Task.FromResult(new HttpResponseMessage(Status){Content=new StringContent(Body,Encoding.UTF8,"application/json")});}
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
            checks.Add($"RESULT: {checks.Count} identity checks passed.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex.Message);}
        await File.WriteAllLinesAsync(Path.Combine(folder,"identity-checks.txt"),checks);
    }
}
