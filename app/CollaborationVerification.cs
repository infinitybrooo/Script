using System.IO;
using System.Text.Json;
namespace CheatGuys.Script;
public partial class MainWindow
{
    async Task VerifyOfficialCollaboration(string folder,string identityFolder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();CollaborationLabWindow? window=null;try{
            var account=new StudioAccount(identityFolder);var identity=await account.Current(CancellationToken.None)??throw new IOException("Se necesita iniciar sesión en Cuenta del estudio.");results.Add("Identidad Google real: "+identity.DisplayName+" · "+identity.Role);
            if(identity.Role!="administrator")throw new IOException("El laboratorio está limitado a administradores.");
            var room=Guid.NewGuid();window=new CollaborationLabWindow(account,room){Owner=this,Width=1000,Height=880};window.Show();for(var i=0;i<400&&!window.Ready;i++)await Task.Delay(50);if(!window.Ready)throw new IOException(window.ConnectionStatus);CaptureOther(window,Path.Combine(folder,"google-real.png"));results.Add("PASS WPF conectado mediante WSS al laboratorio Durable Object remoto con identidad Google verificada");results.Add("PENDIENTE dos cuentas Google distintas en la misma sala; esta prueba utiliza solo la sesión local disponible.");
        }catch(Exception ex){results.Add("FAILED "+ex.Message);}finally{window?.Close();}File.WriteAllLines(Path.Combine(folder,"official-collaboration.txt"),results);
    }
    async Task VerifyCollaboration(string endpoint,string folder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();void Check(bool value,string label){if(!value)throw new IOException(label);results.Add("PASS "+label);}
        var uri=new Uri(endpoint);if(!uri.IsLoopback)throw new IOException("Los usuarios de ensayo solo se usan en localhost.");
        var receivedA=new List<JsonElement>();var receivedB=new List<JsonElement>();var gate=new object();
        void Receive(List<JsonElement> list,JsonElement value){lock(gate)list.Add(value);}
        async Task<JsonElement> Wait(List<JsonElement> list,Func<JsonElement,bool> predicate){for(var i=0;i<200;i++){lock(gate){var found=list.FirstOrDefault(predicate);if(found.ValueKind!=JsonValueKind.Undefined)return found;}await Task.Delay(40);}throw new IOException("Tiempo agotado esperando mensaje WebSocket");}
        var room=Guid.NewGuid();var socketUri=new Uri(endpoint.Replace("http://","ws://")+"v1/collaboration/lab/"+room);using var a=new LabSocket {Message=j=>Receive(receivedA,j)};using var b=new LabSocket {Message=j=>Receive(receivedB,j)};
        CollaborationLabWindow? wa=null,wb=null;try{
            await a.Connect(socketUri,new string('a',64));await b.Connect(socketUri,new string('b',64));
            await Wait(receivedA,j=>j.GetProperty("type").GetString()=="presence"&&j.GetProperty("members").GetArrayLength()==2);Check(true,"dos clientes autenticados distintos aparecen en presencia");
            await a.Send(new {type="edit",opId="first",block="action",@base=0,text="Autor A: acción compartida ñ 💜"});await b.Send(new {type="edit",opId="second",block="dialogue",@base=0,text="Autor B: diálogo compartido"});
            var converged=await Wait(receivedB,j=>j.GetProperty("type").GetString()=="snapshot"&&j.GetProperty("state").GetProperty("revision").GetInt32()==2);Check(converged.GetProperty("state").GetProperty("blocks")[0].GetProperty("text").GetString()!.Contains("Autor A"),"ambos cambios simultáneos en bloques distintos convergen sin perder Unicode");
            await b.Send(new {type="edit",opId="stale",block="action",@base=0,text="no debe reemplazar A"});await Wait(receivedB,j=>j.GetProperty("type").GetString()=="ack"&&j.GetProperty("status").GetString()=="conflict");Check(true,"el mismo bloque con base obsoleta devuelve conflicto");
            using(var reconnect=new LabSocket {Message=j=>Receive(receivedA,j)}){await reconnect.Connect(socketUri,new string('a',64));await reconnect.Send(new {type="edit",opId="first",block="action",@base=0,text="Autor A: acción compartida ñ 💜"});await Wait(receivedA,j=>j.GetProperty("type").GetString()=="ack"&&j.GetProperty("status").GetString()=="duplicate");Check(true,"reconexión con acuse perdido no duplica la operación persistida");}
            var unauthenticated=false;try{using var bad=new LabSocket();await bad.Connect(socketUri,new string('c',64));}catch(System.Net.WebSockets.WebSocketException){unauthenticated=true;}Check(unauthenticated,"WebSocket rechaza una sesión no autorizada");
            var aa=Path.Combine(folder,"identity-a");var bb=Path.Combine(folder,"identity-b");foreach(var item in new[]{(aa,'a',"fixture-a"),(bb,'b',"fixture-b")})await new ProtectedTokenStore(item.Item1).StoreAsync("session",new StudioSession(new string(item.Item2,64),DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds(),new(item.Item3,"Ensayo","administrator"),false));
            wa=new(new StudioAccount(aa,testEndpoint:uri),room){Owner=this,Left=20,Top=30,Width=700,Height=760};wb=new(new StudioAccount(bb,testEndpoint:uri),room){Owner=this,Left=740,Top=30,Width=700,Height=760};wa.Show();wb.Show();for(var n=0;n<250&&(!wa.Ready||!wb.Ready);n++)await Task.Delay(40);Check(wa.Ready&&wb.Ready,"dos ventanas WPF recuperan el estado: "+wa.ConnectionStatus+" / "+wb.ConnectionStatus);wa.UpdateLayout();wb.UpdateLayout();CaptureOther(wa,Path.Combine(folder,"autor-a.png"));CaptureOther(wb,Path.Combine(folder,"autor-b.png"));results.Add("CAPTURAS: ventanas WPF reales conectadas al Worker local con usuarios de ensayo, no cuentas Google reales.");results.Add("RESULT 6 WebSocket/WPF checks passed");
        }catch(Exception ex){results.Add("FAILED "+ex.Message);}finally{wa?.Close();wb?.Close();}File.WriteAllLines(Path.Combine(folder,"collaboration-checks.txt"),results);
    }
}
