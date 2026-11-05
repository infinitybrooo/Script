using CheatGuys.Script;using System.Net;using System.Net.Sockets;using System.Runtime.InteropServices;using System.Text;
Native.EnumWindows((h,_)=>{var title=new StringBuilder(512);Native.GetWindowText(h,title,512);if(System.Text.RegularExpressions.Regex.IsMatch(title.ToString(),@"^Infinity Script (Control|Verified) [a-f0-9]{32}( - .*)?$"))Native.PostMessage(h,0x0010,0,0);return true;},0);
var probe=new TcpListener(IPAddress.Loopback,0);probe.Start();var port=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
using var server=new HttpListener();server.Prefixes.Add($"http://127.0.0.1:{port}/");server.Start();
var suffix=Guid.NewGuid().ToString("N");var controlTitle="Infinity Script Control "+suffix;var authTitle="Infinity Script Verified "+suffix;
var serve=Task.Run(async()=>{while(server.IsListening){try{var c=await server.GetContextAsync();var title=c.Request.Url!.AbsolutePath=="/auth"?authTitle:controlTitle;var html=Encoding.UTF8.GetBytes("<!doctype html><title>"+title+"</title><p>Prueba local de cierre; sin Google ni credenciales.</p>");c.Response.ContentType="text/html; charset=utf-8";await c.Response.OutputStream.WriteAsync(html);c.Response.Close();}catch(HttpListenerException){break;}}});
var control=new OAuthBrowserWindow($"http://127.0.0.1:{port}/control");await Wait(()=>Has(controlTitle));
var auth=new OAuthBrowserWindow($"http://127.0.0.1:{port}/auth");await Wait(()=>Has(authTitle));
await auth.CloseVerified(authTitle);await Wait(()=>!Has(authTitle));if(!Has(controlTitle))throw new Exception("Unrelated browser window was closed");
Console.WriteLine("PASS: verified window closed, unrelated control window preserved");await control.CloseVerified(controlTitle);await Wait(()=>!Has(controlTitle));server.Stop();await serve;
static async Task Wait(Func<bool> condition){for(var i=0;i<100;i++){if(condition())return;await Task.Delay(200);}throw new Exception("Window condition timed out");}
static bool Has(string title){bool found=false;Native.EnumWindows((h,_)=>{var b=new StringBuilder(512);Native.GetWindowText(h,b,512);if(b.ToString()==title||b.ToString().StartsWith(title+" - "))found=true;return true;},0);return found;}
static class Native{[DllImport("user32.dll")]internal static extern bool PostMessage(nint h,uint m,nint w,nint l);internal delegate bool Callback(nint h,nint p);[DllImport("user32.dll")]internal static extern bool EnumWindows(Callback callback,nint p);[DllImport("user32.dll",CharSet=CharSet.Unicode)]internal static extern int GetWindowText(nint h,StringBuilder text,int count);}
