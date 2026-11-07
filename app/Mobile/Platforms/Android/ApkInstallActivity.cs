using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using System.Text.Json;
using InfinityScript.Client;
namespace InfinityScript.Mobile;

// Only the user-triggered update flow can enter this non-exported activity.
// Android, including Play Protect, retains control of permission and installation.
[Activity(Exported=false,Theme="@android:style/Theme.DeviceDefault.NoActionBar",ConfigurationChanges=ConfigChanges.Orientation|ConfigChanges.ScreenSize)]
public sealed class ApkInstallActivity:Activity
{
 const int SourceRequest=952,InstallerRequest=953;
 internal static void Begin(string path,AndroidRelease release)
 {
  var activity=Platform.CurrentActivity??throw new IOException("No hay una ventana Android disponible.");
  var request=new Intent(activity,typeof(ApkInstallActivity));request.PutExtra("path",path);request.PutExtra("release",JsonSerializer.Serialize(release));activity.StartActivity(request);
 }
 protected override async void OnCreate(Bundle? state)
 {
  base.OnCreate(state);if(state!=null)return;
  var status=new Android.Widget.TextView(this){Text="Verificando la actualización de Infinity Script…",TextSize=19};status.SetTextColor(Android.Graphics.Color.White);status.SetPadding(30,60,30,30);status.SetBackgroundColor(Android.Graphics.Color.Rgb(20,21,25));SetContentView(status);
  if(!PackageManager!.CanRequestPackageInstalls()){
   var permission=new Intent(Android.Provider.Settings.ActionManageUnknownAppSources,Android.Net.Uri.Parse("package:"+PackageName));StartActivityForResult(permission,SourceRequest);
  }else await OpenInstaller();
 }
 async Task OpenInstaller()
 {
  try{
   var path=Intent?.GetStringExtra("path")??"";var release=JsonSerializer.Deserialize<AndroidRelease>(Intent?.GetStringExtra("release")??"")??throw new IOException("No hay una actualización verificada.");
   var allowed=Path.GetFullPath(Path.Combine(FileSystem.CacheDirectory,"Updates"))+Path.DirectorySeparatorChar;
   if(!Path.GetFullPath(path).StartsWith(allowed,StringComparison.Ordinal))throw new IOException("Ruta de actualización no válida.");
   AndroidUpdatePolicy.Validate(release,(int)Build.VERSION.SdkInt);await AndroidUpdatePolicy.VerifyFile(path,release);VerifiedApk.Validate(path,release);
   var uri=AndroidX.Core.Content.FileProvider.GetUriForFile(this,PackageName+".fileProvider",new Java.IO.File(path));
   var install=new Intent(Intent.ActionView);install.SetDataAndType(uri,"application/vnd.android.package-archive");install.AddFlags(ActivityFlags.GrantReadUriPermission);install.ClipData=ClipData.NewRawUri("APK de Infinity Script",uri);StartActivityForResult(install,InstallerRequest);
  }catch(Exception ex){Android.Widget.Toast.MakeText(this,"No se abrió el instalador: "+ex.Message,Android.Widget.ToastLength.Long)?.Show();Finish();}
 }
 protected override async void OnActivityResult(int requestCode,Result resultCode,Intent? data)
 {
  base.OnActivityResult(requestCode,resultCode,data);
  if(requestCode==SourceRequest){if(PackageManager!.CanRequestPackageInstalls())await OpenInstaller();else{Android.Widget.Toast.MakeText(this,"Instalación pospuesta. La APK verificada se conserva.",Android.Widget.ToastLength.Long)?.Show();Finish();}}
  else if(requestCode==InstallerRequest)Finish();
 }
}
