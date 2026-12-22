using System.IO;
using System.Windows;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
 void InitializeStudioAccessWatch(){var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};timer.Tick+=(_,_)=>{if(_verificationMode||_isClosing||OwnedWindows.OfType<AccessWaitWindow>().Any()||studioReadable.Count==0||StudioSessionValid())return;studioReadable.Clear();_studioRoles.Clear();_profile=null;EditorSurface.Visibility=Visibility.Collapsed;HomeSurface.Visibility=Visibility.Visible;ShowStudioHome();};timer.Start();Closed+=(_,_)=>timer.Stop();}
 readonly HashSet<Guid> studioReadable=[];
 readonly Dictionary<Guid,string> _studioRoles=[];
 bool StudioSessionValid(){try{return Task.Run(()=>NativeAccount.HasCurrentSession()).GetAwaiter().GetResult();}catch{return false;}}
 internal bool CanShowStudioProject(Guid id)=>StudioSessionValid()&&studioReadable.Contains(id);
 internal bool KnowsStudioProject(Guid id)=>studioReadable.Contains(id);
 // Un permiso que el servidor acaba de confirmar vale para los pasos de una misma apertura, solo con la misma cuenta y sesión.
 static readonly TimeSpan AccessReuse=TimeSpan.FromSeconds(5);
 (StudioAccount Account,string Token,long At)? _confirmedAccess;
 internal TimeSpan AccessLimit=TimeSpan.FromSeconds(12);
 string? StudioSessionToken(){try{return Task.Run(()=>NativeAccount.QueueIdentity()).GetAwaiter().GetResult()?.Token;}catch{return null;}}
 bool RecentlyConfirmed(Guid? id)=>_confirmedAccess is {} last&&ReferenceEquals(last.Account,NativeAccount)&&System.Diagnostics.Stopwatch.GetElapsedTime(last.At)<AccessReuse
  &&_profile!=null&&(id==null||studioReadable.Contains(id.Value))&&last.Token==StudioSessionToken();
 static async Task<(StudioIdentity? User,List<RemoteStudioProject> Projects)> QueryAccess(StudioAccount account,CancellationToken token)
 {var user=await account.Current(token);return (user,user==null?[]:await account.Projects(token));}
 // Siempre en el hilo de la interfaz: nadie ve la lista de permisos a medio rellenar.
 bool ApplyAccess((StudioIdentity? User,List<RemoteStudioProject> Projects)? answer,StudioAccount account,Guid? id,bool notify)
 {
  studioReadable.Clear();_studioRoles.Clear();_profile=null;_confirmedAccess=null;
  if(answer is {User:{} user} granted){
   foreach(var p in granted.Projects)if(Guid.TryParse(p.Id,out var key)){studioReadable.Add(key);if(p.Effective_role!=null)_studioRoles[key]=p.Effective_role;}
   _profile=user;
   if(StudioSessionToken() is {} token)_confirmedAccess=(account,token,System.Diagnostics.Stopwatch.GetTimestamp());
   if(id==null||studioReadable.Contains(id.Value))return true;
   studioReadable.Clear();_studioRoles.Clear();_profile=null;_confirmedAccess=null;
  }
  if(notify)StudioDialog.Show(this,"Inicia sesión con Google y verifica los permisos del proyecto desde Mi cuenta. La copia local se conserva.","Acceso al estudio",MessageBoxButton.OK,MessageBoxImage.Information);return false;
 }
 // Si el servidor tarda, una ventana de espera mantiene viva la aplicación y bloquea el resto hasta tener respuesta.
 internal bool RequireStudioProject(Guid? id=null,bool notify=true){
  if(RecentlyConfirmed(id))return true;
  var account=NativeAccount;using var timeout=new CancellationTokenSource(AccessLimit);
  var query=Task.Run(()=>QueryAccess(account,timeout.Token)).WaitAsync(timeout.Token);
  try{
   if(!((IAsyncResult)query).AsyncWaitHandle.WaitOne(400)&&IsLoaded&&IsVisible&&!_isClosing&&!Dispatcher.HasShutdownStarted&&
      !AccessWaitWindow.Wait(this,query,notify)){timeout.Cancel();return false;} // La persona canceló: los permisos ya conocidos no cambian.
   return ApplyAccess(query.GetAwaiter().GetResult(),account,id,notify);
  }catch(Exception ex)when(ex is IOException or System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or FormatException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException){return ApplyAccess(null,account,id,notify);}
 }
 // Misma comprobación para acciones que ya son asíncronas.
 internal async Task<bool> RequireStudioProjectAsync(Guid? id=null,bool notify=true){
  var account=NativeAccount;using var timeout=new CancellationTokenSource(AccessLimit);
  try{return ApplyAccess(await Task.Run(()=>QueryAccess(account,timeout.Token)).WaitAsync(timeout.Token),account,id,notify);}
  catch(Exception ex)when(ex is IOException or System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or FormatException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException){return ApplyAccess(null,account,id,notify);}
 }
 internal bool CanShowRecent(string path){try{var id=ProjectStore.Read(path).Identity?.ProjectId;return id==null||CanShowStudioProject(id.Value);}catch{return false;}}
}

internal sealed partial class StudioAccount {internal async Task<bool> HasCurrentSession()=>await Session()!=null;}
