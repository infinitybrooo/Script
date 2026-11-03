using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace CheatGuys.Script;
internal sealed class StudioAccountWindow:Window
{
    readonly StudioAccount _account;
    readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,18)};
    readonly StackPanel _users=new();
    readonly WrapPanel _actions=new();
    readonly CancellationTokenSource _closed=new();
    bool _busy;
    public StudioAccountWindow(StudioAccount account)
    {
        _account=account;Title="Cuenta y administración · Infinity Brothers";Width=860;Height=700;MinWidth=680;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);
        var panel=new StackPanel {Margin=new Thickness(28)};Content=new ScrollViewer {Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        panel.Children.Add(new TextBlock {Text="Cuenta del estudio",FontSize=28});panel.Children.Add(new TextBlock {Text="Servicio independiente de pruebas. El trabajo local sigue disponible.",Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,8,0,12),TextWrapping=TextWrapping.Wrap});panel.Children.Add(_actions);
        Button("Configurar cliente Windows…",async()=>{var pick=new OpenFileDialog {Title="JSON OAuth de escritorio · almacenamiento protegido",Filter="Configuración OAuth|*.json"};if(pick.ShowDialog(this)==true){await _account.ImportClient(pick.FileName);_status.Text="Configuración protegida. Ya puedes iniciar sesión.";}});
        Button("Iniciar con Google",async()=>{using var timeout=CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);timeout.CancelAfter(TimeSpan.FromMinutes(3));_status.Text="Elige tu cuenta en el navegador. Esperando autorización…";await _account.SignIn(timeout.Token);await Refresh();});
        Button("Cerrar sesión",async()=>{await _account.SignOut(_closed.Token);await Refresh();});Button("Actualizar",Refresh);
        panel.Children.Add(_status);panel.Children.Add(new TextBlock {Text="Administración del estudio",FontSize=22,Margin=new Thickness(0,0,0,10)});panel.Children.Add(_users);
        Loaded+=async(_,_)=>await Run(Refresh);Closed+=(_,_)=>_closed.Cancel();
    }
    void Button(string title,Func<Task> action){var b=new Button {Content=title};b.Click+=async(_,_)=>await Run(action);_actions.Children.Add(b);}
    async Task Run(Func<Task> action)
    {
        if(_busy)return;_busy=true;_actions.IsEnabled=false;
        try{await action();}catch(OperationCanceledException){if(!_closed.IsCancellationRequested)_status.Text="Operación cancelada. Los documentos locales se conservan.";}catch(Exception ex){if(!_closed.IsCancellationRequested)_status.Text=ex.Message;}
        finally{_busy=false;_actions.IsEnabled=true;}
    }
    async Task Refresh()
    {
        _users.Children.Clear();var identity=await _account.Current(_closed.Token);
        if(identity==null){_status.Text="Sin sesión de colaborador. Importa el JSON Windows y entra con una cuenta fundadora para verificarla.";return;}
        _status.Text=$"{identity.DisplayName} · {identity.Role}\n"+(identity.FoundersReady?"Ambas identidades fundadoras verificadas. Las restricciones locales aún no se activan automáticamente.":"Verificación fundadora incompleta. No se activan restricciones locales.");
        if(identity.Role!="administrator"){_users.Children.Add(new TextBlock {Text="Esta cuenta no tiene permiso de administración."});return;}
        foreach(var user in await _account.Users(_closed.Token))
        {
            var row=new StackPanel {Margin=new Thickness(0,0,0,20)};row.Children.Add(new TextBlock {Text=user.Display_name+" · "+user.Email,FontWeight=FontWeights.SemiBold});var actions=new WrapPanel();row.Children.Add(actions);
            var role=new ComboBox {ItemsSource=new[]{"administrator","editor","commenter","reader"},SelectedItem=user.Role,Width=155};actions.Children.Add(role);var active=new CheckBox {Content="Activo",IsChecked=user.Active==1,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12)};actions.Children.Add(active);
            var save=new Button {Content="Guardar permisos"};actions.Children.Add(save);save.Click+=async(_,_)=>await Run(async()=>{await _account.UpdateUser(user,role.SelectedItem?.ToString()??user.Role,active.IsChecked==true,_closed.Token);await Refresh();});_users.Children.Add(row);
        }
        var events=new Button {Content="Consultar actividad administrativa",HorizontalAlignment=HorizontalAlignment.Left};_users.Children.Add(events);events.Click+=async(_,_)=>await Run(async()=>{var activity=await _account.Events(_closed.Token);var text=new TextBox {Text=activity.ToString(),IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=120};_users.Children.Add(text);});
    }
}
