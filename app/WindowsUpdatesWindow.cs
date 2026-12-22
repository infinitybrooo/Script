using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;
internal sealed class WindowsUpdatesWindow:Window
{
 readonly MainWindow editor;readonly WindowsUpdateClient client;readonly CancellationTokenSource stop=new();readonly StackPanel body=new(){Margin=new Thickness(26)};readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};readonly ProgressBar progress=new(){Height=6,Minimum=0,Maximum=1,Margin=new Thickness(0,16,0,16)};readonly Button install;WindowsReleaseCatalog? candidate;bool busy;
 internal WindowsUpdatesWindow(MainWindow editor,WindowsUpdateClient client)
 {
  this.editor=editor;this.client=client;Owner=editor;Title="Actualizaciones · Infinity Script";Width=620;Height=460;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  body.Children.Add(StudioUi.Text("ACTUALIZACIONES DE WINDOWS",11,true));body.Children.Add(StudioUi.Text("Tu editor, al día.",28));body.Children.Add(StudioUi.Text("Versión instalada: "+MainWindow.WindowsVersion,14,true));body.Children.Add(status);progress.Foreground=ExteriorUi.Brush("Accent");progress.Background=ExteriorUi.Brush("Line");body.Children.Add(progress);var check=ExteriorUi.Button("Comprobar versiones",Symbol.ArrowClockwise24,async()=>await Load());body.Children.Add(check);install=ExteriorUi.Button("Actualizar y reiniciar",Symbol.ArrowClockwise24,async()=>await Apply(),true);install.IsEnabled=false;install.HorizontalAlignment=HorizontalAlignment.Stretch;body.Children.Add(install);body.Children.Add(StudioUi.Text("El editor guardará y cerrará normalmente antes de instalar. Si no puede guardar, la actualización se cancela. Tus guiones se conservan en sus ubicaciones actuales.",13,true));
  Loaded+=async(_,_)=>await Load();Closed+=(_,_)=>stop.Cancel();
 }
 internal bool ReadyToInstall=>install.IsEnabled;
 async Task Load(){if(busy)return;busy=true;install.IsEnabled=false;try{status.Text="Comprobando el canal privado…";candidate=await client.Latest(stop.Token);if(candidate==null){status.Text="No hay una actualización publicada en este canal.";return;}var manifest=WindowsUpdatePolicy.Verify(candidate.Envelope,channel:"stable");if(manifest.VersionCode<=MainWindow.WindowsVersionCode){status.Text="Ya tienes la versión más reciente.";candidate=null;return;}status.Text="Disponible: "+manifest.Version+"\n"+manifest.Notes+"\nDescargando y verificando…";var reporter=new Progress<double>(value=>progress.Value=value);await client.Download(candidate,MainWindow.WindowsVersionCode,reporter,stop.Token);status.Text="Versión "+manifest.Version+" lista para instalar.\n"+manifest.Notes;install.IsEnabled=true;}catch(OperationCanceledException){}catch(Exception ex)when(ex is IOException or JsonException or HttpRequestException){status.Text=ex.Message;}finally{busy=false;}}
 async Task Apply(){if(busy||candidate==null)return;busy=true;install.IsEnabled=false;try{var latest=await client.Latest(stop.Token);if(latest==null||latest.Id!=candidate.Id||latest.Envelope!=candidate.Envelope)throw new IOException("La versión publicada cambió. Comprueba el catálogo otra vez.");var manifest=WindowsUpdatePolicy.Verify(candidate.Envelope,MainWindow.WindowsVersionCode,"stable");var installer=await client.Download(candidate,MainWindow.WindowsVersionCode,token:stop.Token);await WindowsUpdatePolicy.VerifyFile(installer,manifest,stop.Token);editor.ApplyWindowsUpdate(candidate);}catch(OperationCanceledException){}catch(Exception ex)when(ex is IOException or JsonException or HttpRequestException){status.Text=ex.Message;install.IsEnabled=true;}finally{busy=false;}}
}
public partial class MainWindow
{
 internal static string WindowsVersion {get{var version=typeof(MainWindow).Assembly.GetName().Version!;return $"{version.Major}.{version.Minor}.{version.Build}";}}
 internal static int WindowsVersionCode=>WindowsUpdatePolicy.Code(WindowsVersion);
 WindowsUpdateClient? windowsUpdateClient;WindowsUpdatesWindow? windowsUpdatesWindow;
 internal void ShowWindowsUpdates(){if(windowsUpdatesWindow is {IsVisible:true}){windowsUpdatesWindow.Activate();return;}windowsUpdateClient??=new(NativeAccount);windowsUpdatesWindow=new(this,windowsUpdateClient);windowsUpdatesWindow.Show();}
 async Task CheckWindowsUpdates(){if(_verificationMode)return;try{await Task.Delay(7000);if(_isClosing)return;windowsUpdateClient??=new(NativeAccount);var release=await windowsUpdateClient.Latest();if(release==null||WindowsUpdatePolicy.Verify(release.Envelope).VersionCode<=WindowsVersionCode)return;ProfileButton.ToolTip="Actualización disponible · Mi cuenta → Actualizaciones";await windowsUpdateClient.Download(release,WindowsVersionCode);}catch(Exception ex)when(ex is IOException or HttpRequestException or JsonException or OperationCanceledException){/* Local writing and login remain available offline. */}}
 internal Action<ProcessStartInfo>? WindowsUpdateStartForVerification;
 internal void ApplyWindowsUpdate(WindowsReleaseCatalog release)
 {
  var folder=WindowsUpdatePolicy.ReleaseFolder(release.Id);var requestPath=Path.Combine(folder,"request.json");var canceled=Path.Combine(folder,"cancel");if(File.Exists(canceled))File.Delete(canceled);
  if(Process.GetProcessesByName("InfinityScript.Updater").Any(p=>{using(p){try{return p.MainModule?.FileName?.Equals(Path.Combine(folder,"InfinityScript.Updater.exe"),StringComparison.OrdinalIgnoreCase)==true;}catch(System.ComponentModel.Win32Exception){return true;}}}))throw new IOException("El actualizador anterior aún está terminando. Espera un momento.");
  var helper=Path.Combine(AppContext.BaseDirectory,"InfinityScript.Updater.exe");if(!File.Exists(helper))throw new IOException("Falta el actualizador. Reinstala una vez desde el instalador oficial.");var cachedHelper=Path.Combine(folder,"InfinityScript.Updater.exe");File.Copy(helper,cachedHelper,true);
  using var current=Process.GetCurrentProcess();LocalStateFile.Write(requestPath,new WindowsInstallRequest(release.Envelope,current.Id,current.StartTime.ToUniversalTime().Ticks,true));var start=new ProcessStartInfo(cachedHelper){UseShellExecute=false,WorkingDirectory=folder};start.ArgumentList.Add(requestPath);bool closed=false;Exception? failure=null;EventHandler onClosed=(_,_)=>{closed=true;try{if(_verificationMode&&WindowsUpdateStartForVerification!=null)WindowsUpdateStartForVerification(start);else using(var launched=Process.Start(start)??throw new IOException("No se pudo iniciar el actualizador.")){} }catch(Exception ex){failure=ex;}};
  Closed+=onClosed;try{Close();}finally{Closed-=onClosed;}if(!closed){_isClosing=false;File.WriteAllText(canceled,"El editor canceló el cierre para conservar el trabajo.");throw new IOException("La actualización se canceló porque el editor no pudo cerrar de forma segura.");}if(failure!=null)StudioDialog.Show("El trabajo está guardado, pero no se inició la instalación. Vuelve a abrir el editor e inténtalo de nuevo.\n"+failure.Message,"Infinity Script · Actualización");
 }
}
