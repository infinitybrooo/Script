using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
 async Task VerifyWindowsUpdates(string signedFile,string folder)
 {
  Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool value,string label){if(!value)throw new IOException(label);checks.Add("PASS "+label);}
  WindowsUpdatesWindow? window=null;
  try{
   var envelope=JsonSerializer.Deserialize<SignedWindowsRelease>(File.ReadAllText(signedFile),new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase})!;var manifest=WindowsUpdatePolicy.Verify(envelope,WindowsVersionCode);var catalog=new WindowsReleaseCatalog(Guid.NewGuid().ToString(),envelope);var source=Path.Combine(Path.GetDirectoryName(signedFile)!,"candidate.exe");await WindowsUpdatePolicy.VerifyFile(source,manifest);
   _studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));_productionConfigOverride=Path.Combine(folder,"no-production.json");_session.Project=new(){Title="Ensayo OTA · no canon"};_session.Path=Path.Combine(folder,"fixture.cgs.json");_session.Dirty=true;SaveSession(_session);
   var identity=Path.Combine(folder,"Identity");await new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds(),new("fixture","Fixture","editor"),false));
   var account=new StudioAccount(identity);using var client=new WindowsUpdateClient(account,new WindowsFixtureHandler(request=>{if(request.RequestUri!.AbsolutePath.EndsWith("/latest"))return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{release=catalog},new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase}))};var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new StreamContent(File.OpenRead(source))};response.Content.Headers.ContentType=new("application/octet-stream");response.Content.Headers.ContentLength=manifest.Size;return response;}),Path.Combine(folder,"catalog-state.json"));
   window=new WindowsUpdatesWindow(this,client);window.Show();for(var i=0;i<300&&!window.ReadyToInstall;i++)await Task.Delay(100);Check(window.ReadyToInstall,"native update screen downloads and verifies a signed candidate");
   var installer=WindowsUpdatePolicy.Installer(catalog.Id,manifest);await WindowsUpdatePolicy.VerifyFile(installer,manifest);Check(true,"downloaded candidate matches complete signed bytes");
   window.UpdateLayout();var bitmap=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(window);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(Path.Combine(folder,"windows-ota-ready.png")))png.Save(file);
   var launches=0;WindowsUpdateStartForVerification=_=>launches++;CancelEventHandler cancel=(_,e)=>e.Cancel=true;Closing+=cancel;
   try{try{ApplyWindowsUpdate(catalog);throw new IOException("Se aceptó un cierre cancelado.");}catch(IOException ex)when(ex.Message.Contains("cerrar de forma segura")){Check(launches==0&&IsVisible,"cancelled editor closing never launches the installer helper");}}finally{Closing-=cancel;WindowsUpdateStartForVerification=null;}
   Check(File.Exists(Path.Combine(WindowsUpdatePolicy.ReleaseFolder(catalog.Id),"cancel")),"cancelled update keeps a durable cancellation marker");
   var before=ProjectStore.Read(_session.Path);Check(before.Id==_session.Project.Id,"cancelled update preserves the saved local document");
   using var redirect=new WindowsUpdateClient(account,new WindowsFixtureHandler(_=>new(HttpStatusCode.Redirect){Headers={Location=new Uri("https://not-the-studio.invalid/file")}}),Path.Combine(folder,"redirect.json"));try{await redirect.Latest();throw new Exception("Redirect accepted");}catch(IOException){Check(true,"download client rejects redirects rather than forwarding credentials");}
   using var oversized=new WindowsUpdateClient(account,new WindowsFixtureHandler(_=>new(HttpStatusCode.OK){Content=new StringContent(new string('x',40000))}),Path.Combine(folder,"oversize.json"));try{await oversized.Latest();throw new Exception("Oversize accepted");}catch(IOException){Check(true,"catalog byte limit rejects oversized responses");}
  }catch(Exception ex){checks.Add("FAILED "+ex.Message);}finally{window?.Close();foreach(var session in _sessions)session.Dirty=false;}
  File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
 }
 async Task VerifyLiveWindowsOta(string folder)
 {
  Directory.CreateDirectory(folder);if(!string.Equals(Environment.ProcessPath,Path.Combine(WindowsUpdatePolicy.InstallRoot,"CheatGuys.Script.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException("La prueba OTA debe ejecutarse desde el editor instalado.");
  _studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));_productionConfigOverride=Path.Combine(folder,"no-production.json");_session.Project=new(){Title="Verificación de actualización · no canon"};_session.Path=Path.Combine(folder,"fixture.cgs.json");_session.Dirty=true;SaveSession(_session);
  using var client=new WindowsUpdateClient(NativeAccount);var catalog=await client.Latest()??throw new IOException("No hay actualización publicada.");var manifest=WindowsUpdatePolicy.Verify(catalog.Envelope,WindowsVersionCode,"stable");await client.Download(catalog,WindowsVersionCode);
  File.WriteAllText(Path.Combine(folder,"live-update-start.json"),JsonSerializer.Serialize(new{releaseId=catalog.Id,from=WindowsVersion,to=manifest.Version,installerVerified=true,request=Path.Combine(WindowsUpdatePolicy.ReleaseFolder(catalog.Id),"request.json")}));ApplyWindowsUpdate(catalog);
 }
 sealed class WindowsFixtureHandler(Func<HttpRequestMessage,HttpResponseMessage> response):HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Task.FromResult(response(request));}
}
