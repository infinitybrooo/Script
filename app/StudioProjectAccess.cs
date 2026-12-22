using System.IO;
using System.Windows;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
 void InitializeStudioAccessWatch(){var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};timer.Tick+=(_,_)=>{if(_verificationMode||_isClosing||studioReadable.Count==0||StudioSessionValid())return;studioReadable.Clear();_studioRoles.Clear();_profile=null;EditorSurface.Visibility=Visibility.Collapsed;HomeSurface.Visibility=Visibility.Visible;ShowStudioHome();};timer.Start();Closed+=(_,_)=>timer.Stop();}
 readonly HashSet<Guid> studioReadable=[];
 readonly Dictionary<Guid,string> _studioRoles=[];
 bool StudioSessionValid(){try{return Task.Run(()=>NativeAccount.HasCurrentSession()).GetAwaiter().GetResult();}catch{return false;}}
 internal bool CanShowStudioProject(Guid id)=>StudioSessionValid()&&studioReadable.Contains(id);
 internal bool KnowsStudioProject(Guid id)=>studioReadable.Contains(id);
 internal bool RequireStudioProject(Guid? id=null,bool notify=true){
  
  try{using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));var result=Task.Run(async()=>{var user=await NativeAccount.Current(timeout.Token);if(user==null)return (StudioIdentity?)null;var projects=await NativeAccount.Projects(timeout.Token);studioReadable.Clear();_studioRoles.Clear();foreach(var p in projects)if(Guid.TryParse(p.Id,out var key)){studioReadable.Add(key);if(p.Effective_role!=null)_studioRoles[key]=p.Effective_role;}return user;}).GetAwaiter().GetResult();_profile=result;if(result!=null&&(id==null||studioReadable.Contains(id.Value)))return true;}catch{ }
  studioReadable.Clear();_studioRoles.Clear();_profile=null;if(notify)StudioDialog.Show(this,"Inicia sesión con Google y verifica los permisos del proyecto desde Mi cuenta. La copia local se conserva.","Acceso al estudio",MessageBoxButton.OK,MessageBoxImage.Information);return false;
 }
 // Misma comprobación sin detener la ventana mientras responde el servidor.
 internal async Task<bool> RequireStudioProjectAsync(Guid? id=null,bool notify=true){
  try{
   using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));var account=NativeAccount;
   var (user,projects)=await Task.Run(async()=>{var u=await account.Current(timeout.Token);return (u,u==null?[]:await account.Projects(timeout.Token));});
   studioReadable.Clear();_studioRoles.Clear();foreach(var p in projects)if(Guid.TryParse(p.Id,out var key)){studioReadable.Add(key);if(p.Effective_role!=null)_studioRoles[key]=p.Effective_role;}
   _profile=user;if(user!=null&&(id==null||studioReadable.Contains(id.Value)))return true;
  }catch(Exception ex)when(ex is IOException or System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException){}
  studioReadable.Clear();_studioRoles.Clear();_profile=null;if(notify)StudioDialog.Show(this,"Inicia sesión con Google y verifica los permisos del proyecto desde Mi cuenta. La copia local se conserva.","Acceso al estudio",MessageBoxButton.OK,MessageBoxImage.Information);return false;
 }
 internal bool CanShowRecent(string path){try{var id=ProjectStore.Read(path).Identity?.ProjectId;return id==null||CanShowStudioProject(id.Value);}catch{return false;}}
}

internal sealed partial class StudioAccount {internal async Task<bool> HasCurrentSession()=>await Session()!=null;}
