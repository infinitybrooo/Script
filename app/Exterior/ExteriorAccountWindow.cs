using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
using Microsoft.Win32;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;
namespace CheatGuys.Script;
internal sealed class ExteriorAccountWindow:Window
{
    readonly StudioAccount _account;readonly Action _admin;readonly StackPanel _body=new();readonly CancellationTokenSource _closed=new();bool _busy;
    internal ExteriorAccountWindow(StudioAccount account,Action admin)
    {
        _account=account;_admin=admin;Title="Mi cuenta · Infinity Script";Width=650;Height=760;MinWidth=480;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);Apply(this);
        Content=new ScrollViewer{Content=_body,Padding=new Thickness(28),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};Render(null,"Comprobando tu sesión…");Loaded+=async(_,_)=>await Run(Refresh);Closed+=(_,_)=>_closed.Cancel();
    }
    async Task Run(Func<Task> operation){if(_busy)return;_busy=true;_body.IsEnabled=false;try{await operation();}catch(OperationCanceledException){}catch(Exception ex){if(!_closed.IsCancellationRequested)Render(null,ex.Message);}finally{_busy=false;_body.IsEnabled=true;}}
    async Task Refresh(){var profile=await _account.Current(_closed.Token);if(!_closed.IsCancellationRequested)Render(profile,profile==null?"Tus guiones locales siguen disponibles sin sesión.":"Sesión del estudio verificada.");}
    void Render(StudioIdentity? profile,string status)
    {
        _body.Children.Clear();var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,24)};brand.Children.Add(Brand());brand.Children.Add(new TextBlock{Text="Infinity Script",FontSize=17,Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center});_body.Children.Add(brand);Label(_body,"Mi cuenta",28);Label(_body,"Tu perfil, acceso y conexión con el estudio.",14,true);
        var hero=new DockPanel{Margin=new Thickness(0,20,0,20)};var avatar=new Border{Width=64,Height=64,CornerRadius=new CornerRadius(32),Background=Brush("Selected"),Margin=new Thickness(0,0,18,0),Child=Text(profile?.DisplayName.FirstOrDefault().ToString()??"?",25)};DockPanel.SetDock(avatar,Dock.Left);hero.Children.Add(avatar);var identity=new StackPanel();Label(identity,profile?.DisplayName??"Trabajo local",22);Label(identity,profile?.Job_title??"Sin sesión del estudio",13,true);if(profile!=null)Label(identity,Role(profile.Role),13,true);hero.Children.Add(identity);_body.Children.Add(hero);if(profile!=null)_ = Photo(profile,avatar);
        _body.Children.Add(Card(Text(status,13,true)));
        if(profile!=null){Label(_body,"PERMISOS DEL ESTUDIO",11,true);foreach(var permission in profile.Permissions??[])Label(_body,"✓  "+permission,14);var job=Search("Cargo en el estudio");job.Text=profile.Job_title??"";job.MaxLength=100;job.Margin=new Thickness(0,16,0,8);_body.Children.Add(job);_body.Children.Add(Button("Guardar cargo",Symbol.Checkmark24,async()=>await Run(async()=>{await _account.UpdateJob(job.Text);await Refresh();})));if(profile.Role=="administrator")_body.Children.Add(Button("Administración del estudio",Symbol.People24,()=>{Close();_admin();}));}
        var actions=new WrapPanel{Margin=new Thickness(0,20,0,8)};_body.Children.Add(actions);actions.Children.Add(Button(profile==null?"Iniciar con Google":"Usar otra cuenta Google",Symbol.Person24,async()=>await Run(async()=>{await _account.SignIn(_closed.Token);await Refresh();}),profile==null));if(profile!=null)actions.Children.Add(Button("Cerrar sesión",Symbol.ArrowLeft24,async()=>await Run(async()=>{await _account.SignOut(_closed.Token);await Refresh();})));
        _body.Children.Add(Button("Actualizar estado",Symbol.ArrowClockwise24,async()=>await Run(Refresh)));var options=Button("Configurar cliente Windows…",Symbol.Settings24,async()=>await Run(async()=>{var pick=new OpenFileDialog{Filter="Configuración OAuth|*.json"};if(pick.ShowDialog(this)==true){await _account.ImportClient(pick.FileName);await Refresh();}}));_body.Children.Add(options);Label(_body,"Los archivos locales y la sesión del estudio se conservan por separado.",12,true);
    }
    static string Role(string role)=>role switch{"administrator"=>"Administrador","editor"=>"Editor","commenter"=>"Comentarista","reader"=>"Lector",_=>role};
    async Task Photo(StudioIdentity profile,Border avatar)
    {
        if(!SessionSafety.GooglePicture(profile.Picture_url))return;
        try{using var handler=new HttpClientHandler{AllowAutoRedirect=false};using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(8)};using var response=await client.GetAsync(profile.Picture_url,HttpCompletionOption.ResponseHeadersRead,_closed.Token);response.EnsureSuccessStatusCode();using var source=await response.Content.ReadAsStreamAsync(_closed.Token);using var bytes=new MemoryStream();var buffer=new byte[8192];int n;while((n=await source.ReadAsync(buffer,_closed.Token))>0){if(bytes.Length+n>512000)return;bytes.Write(buffer,0,n);}bytes.Position=0;var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=128;image.StreamSource=bytes;image.EndInit();image.Freeze();avatar.Background=new ImageBrush(image){Stretch=Stretch.UniformToFill};avatar.Child=null;}catch(Exception ex)when(ex is HttpRequestException or IOException or OperationCanceledException or NotSupportedException or ArgumentException){}
    }
}
