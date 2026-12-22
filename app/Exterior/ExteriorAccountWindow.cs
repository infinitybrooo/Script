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
        Content=new ScrollViewer{Content=_body,Padding=new Thickness(28),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};Render(null,"Comprobando tu sesión…","checking");Loaded+=async(_,_)=>await Run(Refresh);Closed+=(_,_)=>_closed.Cancel();
    }
    async Task Run(Func<Task> operation){if(_busy)return;_busy=true;_body.IsEnabled=false;try{await operation();}catch(OperationCanceledException){}catch(Exception ex){if(!_closed.IsCancellationRequested)Render(null,ex.Message+" No se pudo comprobar la sesión; pulsa Reintentar.","failed");}finally{_busy=false;_body.IsEnabled=true;}}
    async Task SignIn(){await _account.SignIn(_closed.Token,Returned);await Refresh();}
    async void Returned(bool retry){if(BringToFront(this,_closed.IsCancellationRequested)&&retry)await Run(SignIn);}
    async Task Refresh(){var profile=await _account.Current(_closed.Token);if(!_closed.IsCancellationRequested)Render(profile,profile==null?"Tus guiones locales siguen disponibles sin sesión.":"Sesión del estudio verificada.");}
    // mode: checking (query running), failed (query failed: identity unknown), ok (answer received).
    void Render(StudioIdentity? profile,string status,string mode="ok")
    {
        _body.Children.Clear();var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,24)};brand.Children.Add(Brand());brand.Children.Add(new TextBlock{Text="Infinity Script",FontSize=17,Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center});_body.Children.Add(brand);Label(_body,"Mi cuenta",28);Label(_body,"Tu perfil, acceso y conexión con el estudio.",15,true);
        var hero=new DockPanel{Margin=new Thickness(0,20,0,20)};var avatar=new Border{Width=64,Height=64,CornerRadius=new CornerRadius(32),Background=Brush("Selected"),Margin=new Thickness(0,0,18,0),Child=new TextBlock{Text=profile?.DisplayName.FirstOrDefault().ToString()??"?",FontSize=25,FontWeight=FontWeights.SemiBold,Foreground=Brush("Accent"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};DockPanel.SetDock(avatar,Dock.Left);hero.Children.Add(avatar);var identity=new StackPanel();Label(identity,profile?.DisplayName??(mode=="checking"?"Comprobando tu cuenta…":mode=="failed"?"Cuenta sin comprobar":"Trabajo local"),22);Label(identity,profile==null?(mode=="checking"?"Un momento":mode=="failed"?"No se pudo comprobar la sesión del estudio":"Sin sesión del estudio"):string.IsNullOrWhiteSpace(profile.Job_title)?"Cargo sin asignar":profile.Job_title,13,true);if(profile!=null)Label(identity,Role(profile.Role),13,true);hero.Children.Add(identity);_body.Children.Add(hero);if(profile!=null)_ = Photo(profile,avatar);
        _body.Children.Add(Card(Text(status,13,true)));
        if(profile!=null){Label(_body,"PERMISOS DEL ESTUDIO",12,true);foreach(var permission in profile.Permissions??[])Label(_body,"✓  "+permission,15);var job=Search("Cargo en el estudio");job.Text=profile.Job_title??"";job.MaxLength=100;job.Margin=new Thickness(0,16,0,8);_body.Children.Add(job);_body.Children.Add(Button("Guardar cargo",Symbol.Checkmark24,async()=>await Run(async()=>{await _account.UpdateJob(job.Text);await Refresh();})));if(profile.Role=="administrator")_body.Children.Add(Button("Administración del estudio",Symbol.People24,()=>{Close();_admin();}));}
        var actions=new WrapPanel{Margin=new Thickness(0,20,0,8)};_body.Children.Add(actions);actions.Children.Add(Button(profile==null?"Iniciar con Google":"Usar otra cuenta Google",Symbol.Person24,async()=>await Run(SignIn),profile==null));if(profile!=null)actions.Children.Add(Button("Cerrar sesión",Symbol.ArrowLeft24,async()=>await Run(async()=>{await _account.SignOut(_closed.Token);await Refresh();})));
        _body.Children.Add(Button(mode=="failed"?"Reintentar":"Actualizar estado",Symbol.ArrowClockwise24,async()=>await Run(Refresh)));var options=Button("Configurar cliente Windows…",Symbol.Settings24,async()=>await Run(async()=>{var pick=new OpenFileDialog{Filter="Configuración OAuth|*.json"};if(pick.ShowDialog(this)==true){await _account.ImportClient(pick.FileName);await Refresh();}}));_body.Children.Add(options);Label(_body,"Los archivos locales y la sesión del estudio se conservan por separado.",12,true);
    }
    static string Role(string role)=>role switch{"administrator"=>"Administrador","editor"=>"Editor","commenter"=>"Comentarista","reader"=>"Lector",_=>role};
    Task Photo(StudioIdentity profile,Border avatar)=>AccountPhoto.Load(profile.Picture_url,avatar,_closed.Token);
}
