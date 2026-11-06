using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;

namespace CheatGuys.Script;

public sealed class DriveWindow:Window
{
    readonly DriveConnection _connection=new();
    readonly Func<ScriptProject> _snapshot;
    readonly Action<ScriptProject> _restore;
    readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,14)};
    readonly ListBox _backups=new(){MinHeight=180,MaxHeight=260};
    readonly Button _connect=new(){Content="Conectar con Google"};
    readonly Button _upload=new(){Content="Respaldar pestaña activa"};
    readonly Button _refresh=new(){Content="Ver respaldos"};
    readonly Button _download=new(){Content="Restaurar en otra pestaña"};
    readonly Button _cancel=new(){Content="Cancelar operación",IsEnabled=false};
    CancellationTokenSource? _operation;
    bool _closed;
    public DriveWindow(Func<ScriptProject> snapshot,Action<ScriptProject> restore)
    {
        WindowTheme.Apply(this);ExteriorUi.Apply(this);
        _snapshot=snapshot;_restore=restore;Title="Google Drive · CheatGuys Script";Width=730;Height=720;MinWidth=620;MinHeight=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new StackPanel {Margin=new Thickness(25)};
        root.Children.Add(new TextBlock {Text="Google Drive",FontSize=27,FontWeight=FontWeights.SemiBold});
        root.Children.Add(new TextBlock {Text="Conexión directa · OAuth de escritorio",Foreground=(Brush)Application.Current.FindResource("Muted"),Margin=new Thickness(0,5,0,12)});
        root.Children.Add(new TextBlock {Text="Carga el JSON de un cliente OAuth de tipo Aplicación de escritorio con Drive API habilitada. La conexión se autoriza en tu navegador. Las credenciales y tokens quedan protegidos para tu usuario de Windows, fuera de los guiones.",TextWrapping=TextWrapping.Wrap,LineHeight=21});
        var setup=new WrapPanel {Margin=new Thickness(0,14,0,0)};
        var import=new Button {Content="Cargar credenciales JSON"};
        import.Click+=async(_,_)=>
        {
            var dialog=new OpenFileDialog {Filter="Credenciales OAuth (*.json)|*.json",Title="Selecciona el JSON de OAuth de escritorio"};
            if(dialog.ShowDialog(this)!=true)return;
            await Run(async _=>{await _connection.ImportClientAsync(dialog.FileName);_status.Text="Configuración cargada. Pulsa Conectar con Google cuando quieras autorizar tu cuenta.";});
        };
        setup.Children.Add(import);setup.Children.Add(_connect);root.Children.Add(setup);
        _connect.Click+=async(_,_)=>await Run(async token=>{await _connection.ConnectAsync(token);_status.Text="Conectado: "+_connection.Account;});
        root.Children.Add(_status);
        root.Children.Add(new TextBlock {Text="Respaldos de proyectos",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,10,0,8)});
        root.Children.Add(new TextBlock {Text="Las cargas crean instantáneas nuevas en Mi unidad; no reemplazan tus biblias ni guiones originales. Se listan hasta los 100 respaldos más recientes creados por esta aplicación.",TextWrapping=TextWrapping.Wrap,Foreground=(Brush)Application.Current.FindResource("Muted"),FontSize=12,Margin=new Thickness(0,0,0,10)});
        root.Children.Add(_backups);
        var actions=new WrapPanel {Margin=new Thickness(0,12,0,0)};actions.Children.Add(_upload);actions.Children.Add(_refresh);actions.Children.Add(_download);root.Children.Add(actions);
        _upload.Click+=async(_,_)=>await Run(async token=>{var project=_snapshot();var backup=await _connection.Api!.UploadAsync(project,token);_status.Text="Drive confirmó el respaldo y su huella: "+backup.Name;_backups.ItemsSource=await _connection.Api.ListAsync(token);});
        _refresh.Click+=async(_,_)=>await Run(async token=>{_backups.ItemsSource=await _connection.Api!.ListAsync(token);_status.Text="Lista actualizada desde Drive: "+_connection.Account;});
        _download.Click+=async(_,_)=>
        {
            if(_backups.SelectedItem is not DriveBackup backup){_status.Text="Selecciona un respaldo para restaurarlo.";return;}
            await Run(async token=>{var project=await _connection.Api!.DownloadAsync(backup,token);_restore(project);_status.Text="Restaurado en una pestaña local nueva. Puedes cerrar esta ventana.";});
        };
        var footer=new WrapPanel {Margin=new Thickness(0,13,0,0)};
        _cancel.Click+=(_,_)=>_operation?.Cancel();footer.Children.Add(_cancel);
        var disconnect=new Button {Content="Desconectar"};disconnect.Click+=async(_,_)=>await Run(async _=>{await _connection.DisconnectAsync();_backups.ItemsSource=null;_status.Text="Sesión local desconectada. Tus proyectos y respaldos se conservan.";});footer.Children.Add(disconnect);
        var help=new Button {Content="Cómo preparar OAuth"};help.Click+=(_,_)=>Process.Start(new ProcessStartInfo("https://developers.google.com/identity/protocols/oauth2/native-app"){UseShellExecute=true});footer.Children.Add(help);root.Children.Add(footer);
        Content=new ScrollViewer {Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        _status.Text=_connection.HasConfiguration?"Credenciales configuradas. Pulsa Conectar con Google para autorizar o recuperar la sesión.":"Pendiente de configuración: todavía no se cargaron credenciales OAuth. No se ha conectado ninguna cuenta.";
        UpdateButtons(false);Closed+=(_,_)=>{_closed=true;_operation?.Cancel();};
    }
    async Task Run(Func<CancellationToken,Task> operation)
    {
        if(_operation!=null)return;
        _operation=new CancellationTokenSource(TimeSpan.FromMinutes(3));UpdateButtons(true);
        try{await operation(_operation.Token);}
        catch(OperationCanceledException){if(!_closed)_status.Text="Operación cancelada o tiempo agotado. El guardado local se conserva.";}
        catch(Exception ex){if(!_closed)_status.Text="No se completó la operación: "+ex.Message;}
        finally{_operation.Dispose();_operation=null;if(!_closed)UpdateButtons(false);}
    }
    void UpdateButtons(bool busy)
    {
        _connect.IsEnabled=!busy&&_connection.HasConfiguration;
        _upload.IsEnabled=_refresh.IsEnabled=_download.IsEnabled=!busy&&_connection.Api!=null;
        _cancel.IsEnabled=busy;
    }
}
