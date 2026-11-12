using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
 static IEnumerable<System.Windows.DependencyObject> Descendants(System.Windows.DependencyObject root){for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);yield return child;foreach(var nested in Descendants(child))yield return nested;}}
 async Task VerifySyncReview(string folder)
 {
  Directory.CreateDirectory(folder);var results=new List<string>();
  void Check(bool ok,string text){if(!ok)throw new IOException(text);results.Add("PASS "+text);}
  try{
   _studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));_productionConfigOverride=Path.Combine(folder,"no-production.json");
   _session.Path=Path.Combine(folder,"review.cgs.json");_session.Project=new ScriptProject{Title="Revisión técnica · no canon",Identity=new(){ProjectId=Guid.NewGuid()}};
   var localText="Propuesta de este equipo\n"+string.Join("\n",Enumerable.Repeat("Texto largo de prueba para comprobar lectura y desplazamiento.",60));_session.Project.Scenes[0].Blocks[0].Text=localText;SaveSession(_session);
   var shared=ProjectCodec.Clone(_session.Project);shared.Scenes[0].Blocks[0].Text="Propuesta compartida";
   var live=new LiveDocument{Session=_session,Ready=true,Conflict=true,Known=SharedScript.Elements(shared).ToDictionary(p=>p.Key,p=>new SharedElement(p.Value,6))};_live[_session.Project.Id]=live;live.Bases["block:"+shared.Scenes[0].Blocks[0].Id]=5;
   _ = Dispatcher.InvokeAsync(()=>{var dialog=Application.Current.Windows.OfType<Window>().Single(w=>w.Title=="Comparar versiones del guion");var root=(DockPanel)dialog.Content;var actions=root.Children.OfType<StackPanel>().Single(p=>p.Orientation==Orientation.Horizontal);actions.Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(dialog.IsVisible,"incomplete selection stays open without replacing the document");actions.Children.OfType<Button>().First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));});
   ReviewNativeConflict(true);Check(live.Conflict&&_session.Project.Scenes[0].Blocks[0].Text==localText,"cancel preserves the unresolved document and conflict state");
   _ = Dispatcher.InvokeAsync(()=>{var dialog=Application.Current.Windows.OfType<Window>().Single(w=>w.Title=="Comparar versiones del guion");dialog.Width=620;dialog.Height=450;dialog.UpdateLayout();var bitmap=new RenderTargetBitmap((int)dialog.ActualWidth,(int)dialog.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(dialog);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(Path.Combine(folder,"comparar-windows.png")))encoder.Save(file);foreach(var picker in Descendants(dialog).OfType<RadioButton>().Where(r=>r.Tag as string=="shared"))picker.IsChecked=true;var root=(DockPanel)dialog.Content;var actions=root.Children.OfType<StackPanel>().Single(p=>p.Orientation==Orientation.Horizontal);actions.Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));});
   ReviewNativeConflict(true);Check(_session.Project.Scenes[0].Blocks[0].Text=="Propuesta compartida"&&!live.Conflict&&live.Bases.Count==0,"native comparison applies the explicitly chosen shared version");
   var backups=Directory.GetFiles(Path.Combine(Catalog.Root,"CollaborationBackups",_session.Project.Id.ToString()),"*.cgs.json");Check(backups.Length==2&&backups.Select(ProjectStore.Read).Select(d=>d.Scenes[0].Blocks[0].Text).Distinct().Count()==2,"both proposals remain in independent readable backups");
   Check(ProjectStore.Read(_session.Path).Scenes[0].Blocks[0].Id==shared.Scenes[0].Blocks[0].Id,"saved resolution preserves native identity");
   var compact=SharedScript.Elements(_session.Project).ToDictionary(p=>p.Key,p=>System.Text.Json.JsonSerializer.Serialize(System.Text.Json.JsonDocument.Parse(p.Value).RootElement));
   live.Known=compact.ToDictionary(p=>p.Key,p=>new SharedElement(p.Value,7));CaptureLiveChanges(_session);
   Check(live.Bases.Count==0&&SharedScript.Fingerprint(LiveWireElements(live,_session.Project))==SharedScript.Fingerprint(compact),"Work compact JSON creates neither phantom edits nor a different publication fingerprint on Windows");
   var op=Guid.NewGuid();var blockKey="block:"+_session.Project.Scenes[0].Blocks[0].Id;_session.Project.Scenes[0].Blocks[0].Text="Nueva propuesta local";live.Bases[blockKey]=7;live.Pending=System.Text.Json.JsonSerializer.SerializeToElement(new{type="edit",opId=op,changes=new[]{new{key=blockKey,@base=7,value=SharedScript.Elements(_session.Project)[blockKey]}}});
   ReceiveNative(live,System.Text.Json.JsonSerializer.SerializeToElement(new{type="ack",opId=op,status="forbidden",values=live.Known,history=Array.Empty<object>()}));
   Check(!live.Conflict&&live.Rejection!=null&&live.Pending!=null,"Windows permission rejection preserves pending edits without labelling them a concurrency conflict");
   Check(await StudioAccount.VerifyLateUnauthorized(Path.Combine(folder,"identity-race")),"late unauthorized response cannot delete a renewed Windows session");

  }catch(Exception ex){results.Add("FAILED "+ex.Message);}finally{_live.Clear();foreach(var session in _sessions)session.Dirty=false;}
  File.WriteAllLines(Path.Combine(folder,"checks.txt"),results);
 }
}

internal sealed partial class StudioAccount
{
 internal static async Task<bool> VerifyLateUnauthorized(string folder)
 {
  var before=new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds(),new("fixture","Fixture","editor"),false);var after=before with{Session=new string('b',64)};StudioAccount? account=null;
  account=new StudioAccount(folder,new LateUnauthorized(async()=>{account!._session=after;await account._store.StoreAsync("session",after);})){_session=before};await account._store.StoreAsync("session",before);
  try{await account.Current(CancellationToken.None);return false;}catch(OperationCanceledException){return account._session==after&&(await account._store.GetAsync<StudioSession>("session"))?.Session==after.Session;}
 }
 sealed class LateUnauthorized(Func<Task> renew):System.Net.Http.HttpMessageHandler
 {protected override async Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request,CancellationToken token){await renew();return new(System.Net.HttpStatusCode.Unauthorized){Content=new System.Net.Http.StringContent("{}")};}}
}
