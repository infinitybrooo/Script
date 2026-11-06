using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using InfinityScript.Client;
using System.Security.Cryptography;
namespace InfinityScript.Mobile;

internal static class VerifiedApk
{
 internal static void Validate(string path,AndroidRelease release)
 {
  var context=Android.App.Application.Context;var pm=context.PackageManager??throw new IOException("Android no permite verificar la APK.");
  using var candidate=pm.GetPackageArchiveInfo(path,PackageInfoFlags.SigningCertificates)??throw new IOException("Android no reconoce la APK descargada.");
  using var installed=pm.GetPackageInfo(context.PackageName!,PackageInfoFlags.SigningCertificates);
  string[] Signers(PackageInfo? info)=>(info?.SigningInfo?.GetApkContentsSigners()??[]).Select(s=>Convert.ToHexString(SHA256.HashData(s.ToByteArray()!)).ToLowerInvariant()).Order().ToArray();
  var expected=new[]{AndroidUpdatePolicy.Certificate};
  if(candidate.PackageName!=AndroidUpdatePolicy.Package||candidate.LongVersionCode!=release.VersionCode||candidate.VersionName!=release.Version||!Signers(candidate).SequenceEqual(expected)||!Signers(installed).SequenceEqual(expected))throw new IOException("El paquete, versión o firma de la APK no coincide con Infinity Script. No se exportará.");
 }
 internal static Task<bool> Save(string path,string fileName)=>ApkSaveActivity.Save(path,fileName);
}

// SAF exports a verified APK to a location chosen by the user. It never installs it.
[Activity(Exported=false,Theme="@android:style/Theme.DeviceDefault.Dialog.NoActionBar",ConfigurationChanges=ConfigChanges.Orientation|ConfigChanges.ScreenSize)]
public sealed class ApkSaveActivity:Activity
{
 static TaskCompletionSource<bool>? pending;static string? source;const int SaveRequest=941;
 internal static Task<bool> Save(string path,string name)
 {
  if(pending!=null)throw new IOException("Ya hay una ventana para guardar la APK.");
  var allowed=Path.GetFullPath(Path.Combine(FileSystem.CacheDirectory,"Updates"))+Path.DirectorySeparatorChar;
  if(!Path.GetFullPath(path).StartsWith(allowed,StringComparison.Ordinal)||!File.Exists(path))throw new IOException("La APK no está en el espacio de descarga verificado.");
  source=path;pending=new(TaskCreationOptions.RunContinuationsAsynchronously);var task=pending.Task;
  try{var activity=Platform.CurrentActivity??throw new IOException("No hay una ventana Android disponible.");var intent=new Intent(activity,typeof(ApkSaveActivity));intent.PutExtra("name",name);activity.StartActivity(intent);return task;}catch{pending=null;source=null;throw;}
 }
 protected override void OnCreate(Bundle? savedInstanceState)
 {
  base.OnCreate(savedInstanceState);if(pending==null){Finish();return;}
  if(savedInstanceState==null){var picker=new Intent(Intent.ActionCreateDocument);picker.AddCategory(Intent.CategoryOpenable);picker.SetType("application/vnd.android.package-archive");picker.PutExtra(Intent.ExtraTitle,Intent?.GetStringExtra("name")??"Infinity-Script.apk");StartActivityForResult(picker,SaveRequest);}
 }
 protected override async void OnActivityResult(int requestCode,Result resultCode,Intent? data)
 {
  base.OnActivityResult(requestCode,resultCode,data);if(requestCode!=SaveRequest)return;
  try{if(resultCode!=Result.Ok||data?.Data==null||source==null){pending?.TrySetResult(false);return;}
   await using var input=File.OpenRead(source);await using var output=ContentResolver!.OpenOutputStream(data.Data,"w")??throw new IOException("No se pudo crear la copia de la APK.");await input.CopyToAsync(output);await output.FlushAsync();pending?.TrySetResult(true);
  }catch(Exception ex){pending?.TrySetException(new IOException("No se guardó la APK completa. Puedes repetir la exportación.",ex));}
  finally{pending=null;source=null;Finish();}
 }
}
