using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

public partial class MainWindow
{
 async Task VerifySessionRecovery(string folder)
 {
  Directory.CreateDirectory(folder);var checks=new List<string>();
  void Check(bool condition,string text){if(!condition)throw new IOException(text);checks.Add("PASS "+text);}
  void Capture(FrameworkElement view,string name){view.UpdateLayout();var bitmap=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(view);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(Path.Combine(folder,name));encoder.Save(output);}
  try{
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(new RenderTargetBitmap(8,8,96,96,PixelFormats.Pbgra32)));using var portraitBytes=new MemoryStream();png.Save(portraitBytes);var picture=new StudioLibraryView.Row("Personaje","Prueba","PP","",()=>{},"",Guid.NewGuid(),ImageData:Convert.ToBase64String(portraitBytes.ToArray()));Check(picture.Portrait!=null&&picture.InitialsVisibility==Visibility.Collapsed,"portrait hides fallback initials instead of overlapping them");var fallback=new StudioLibraryView.Row("Personaje","Prueba","PP","",()=>{},"",Guid.NewGuid(),ImageData:"broken");Check(fallback.Portrait==null&&fallback.InitialsVisibility==Visibility.Visible,"missing or invalid portrait retains readable initials");
   _productionConfigOverride=Path.Combine(folder,"no-production.json");_studioCatalog=new StudioCatalog(Path.Combine(folder,"library"));_developmentLibrary=true;
   var project=Catalog.Create("Producción de ensayo · no canon");foreach(var ep in new[]{"01","2","10"})Catalog.CreateDocument(project.ProjectId,"Guion de ensayo "+ep,ScriptCategory.Episode,1,ep);Catalog.CreateDocument(project.ProjectId,"Otra temporada",ScriptCategory.Episode,2,"01");
   var fixtureIdentity=Path.Combine(folder,"library-identity");
   await new ProtectedTokenStore(fixtureIdentity).StoreAsync("session",
       new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds(),
           new StudioUser("fixture","Cuenta de ensayo","administrator"),true));
   var access = new IdentityHandler { Respond = (route, _) => route switch
   {
       "/v1/me" => System.Text.Json.JsonSerializer.Serialize(new StudioIdentity("fixture","Cuenta de ensayo","administrator",true)),
       "/v1/projects" => System.Text.Json.JsonSerializer.Serialize(Catalog.Read().Select(p =>
           new RemoteStudioProject(p.ProjectId.ToString(),p.Name,"Local"))),
       _ => "{}"
   }};
   _nativeAccountOverride=new StudioAccount(fixtureIdentity,access);
   Width=1360;Height=860;ShowStudioHome();UpdateLayout();Capture(this,"windows-biblioteca.png");
   var home=(StudioLibraryView)HomeSurface.Content;home.Library(project.ProjectId);UpdateLayout();Capture(this,"windows-temporadas.png");
   Width=1024;Height=700;UpdateLayout();Capture(this,"windows-compacto.png");Check(HomeSurface.ActualWidth>900,"library fits compact desktop window with embedded navigation");
   OpenProject(Catalog.Project(project.ProjectId).Documents[0].Location);HideHome();var retained=_session;OpenProject(Catalog.Project(project.ProjectId).Documents[1].Location);var closing=_session;SaveStatus.Foreground=ExteriorUi.Brush("#95DBB5");SaveStatus.ToolTip=closing.Path;CloseSession(closing);Check(ReferenceEquals(_session,retained)&&SaveStatus.ToolTip is string detail&&detail.EndsWith("\n"+retained.Path,StringComparison.Ordinal)&&SaveStatus.Text==DriveLabel(retained)&&((SolidColorBrush)SaveStatus.Foreground).Color==((SolidColorBrush)ExteriorUi.Brush("Muted")).Color,"closing a tab restores the remaining document status, path and color");Width=1360;Height=860;UpdateLayout();Capture(this,"windows-editor-herramientas.png");ShowToolbox();await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);ToolContent.UpdateLayout();Check(ToolContent.Children.Count>0,"grouped toolbox opens inside the editor");Capture((FrameworkElement)ToolsPopup.Child,"windows-panel-herramientas.png");ToolsPopup.IsOpen=false;
   var identityFolder=Path.Combine(folder,"identity");var store=new ProtectedTokenStore(identityFolder);var fake=new StudioSession(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new StudioUser("qa","Cuenta de ensayo","administrator"),false);await store.StoreAsync("session",fake);
   var account=new StudioAccount(identityFolder,new Recovery401());Check(await account.Current(CancellationToken.None)==null,"server 401 returns signed-out account instead of blocking the account screen");Check(await store.GetAsync<StudioSession>("session")==null,"revoked fixture session was removed from protected storage");
   var panel=new StudioAccountWindow(account){Owner=this};panel.Show();await panel.Refresh();panel.UpdateLayout();Check(panel.AdminTabCount==1,"signed-out account exposes its recovery view");Capture(panel,"windows-cuenta-recuperada.png");panel.Close();
   await VerifyExteriorViews(folder,checks);
   checks.Add("RESULT: recovery and native layout checks passed; no real accounts used.");
  }catch(Exception ex){checks.Add("FAILED "+ex.Message);}
  File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
 }
 sealed class Recovery401:HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized){Content=new StringContent("{}")});}
}
