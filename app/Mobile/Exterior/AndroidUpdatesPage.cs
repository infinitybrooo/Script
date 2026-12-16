using InfinityScript.Client;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 async Task AndroidUpdates()
 {
  Flush();var page=OutsidePage("Actualizaciones");var body=new VerticalStackLayout{Padding=20,Spacing=16};page.Body=new ScrollView{Content=body};
  body.Add(OutsideText("Infinity Script",26,false,true));body.Add(OutsideText($"Instalada: {AppInfo.Current.VersionString} · compilación {AppInfo.Current.BuildString}",13,true));
  body.Add(OutsideText("Canal privado · estable",13,true));body.Add(OutsideText("Descarga la actualización del estudio. Al verificarla abriremos el instalador de Android; confirma allí la instalación. Tus guiones se conservan.",15,true));
  var status=OutsideText("Pulsa Buscar actualizaciones.",15);body.Add(OutsideCard(status));var detail=OutsideText("",14,true);body.Add(detail);var bar=new ProgressBar{ProgressColor=OutsideAccent,IsVisible=false};body.Add(bar);
  AndroidRelease? release=null;string? verifiedPath=null;CancellationTokenSource? operation=null;var service=new AndroidUpdateClient(api);
  bool busy=false;Button check=null!,download=null!,save=null!,cancel=null!;
  check=OutsideButton("Buscar actualizaciones",async()=>await Check(),"redo",true,managedState:true);body.Add(check);
  download=OutsideButton("Descargar e instalar",async()=>await Guard(async ct=>{
   if(release==null)return;var selected=release;var latest=await service.Latest(ct);if(latest?.Id!=selected.Id)throw new IOException("El catálogo cambió. Comprueba la versión de nuevo.");
   bar.IsVisible=true;status.Text="Descargando… Puedes cancelar sin afectar tus guiones.";
   verifiedPath=await service.Download(selected,Path.Combine(FileSystem.CacheDirectory,"Updates"),new Progress<double>(v=>{bar.Progress=v;status.Text=$"Descargando APK · {v:P0}";}),ct);
   await AndroidUpdatePolicy.VerifyFile(verifiedPath,selected,ct);VerifiedApk.Validate(verifiedPath,selected);status.Text="APK verificada. Se abre el instalador de Android.";Flush();ApkInstallActivity.Begin(verifiedPath,selected);
  }),"download",managedState:true);download.IsEnabled=false;download.IsVisible=false;body.Add(download);
  save=OutsideButton("Guardar APK para instalar después",async()=>await Guard(async ct=>{
   if(release==null||verifiedPath==null)return;var current=await service.Latest(ct);if(current?.Id!=release.Id)throw new IOException("Esta versión fue retirada o reemplazada. Comprueba de nuevo.");
   await AndroidUpdatePolicy.VerifyFile(verifiedPath,release,ct);VerifiedApk.Validate(verifiedPath,release);Flush();
   var saved=await VerifiedApk.Save(verifiedPath,$"Infinity-Script-Android-{release.Version}.apk");status.Text=saved?"APK guardada. Ábrela desde Archivos cuando quieras instalarla. No desinstales la versión anterior.":"Guardado cancelado. La APK verificada sigue disponible aquí.";
  }),"download",managedState:true);save.IsEnabled=false;save.IsVisible=false;body.Add(save);
  cancel=OutsideButton("Cancelar descarga",()=>{operation?.Cancel();return Task.CompletedTask;});cancel.IsVisible=false;body.Add(cancel);
  body.Add(OutsideButton("Mi cuenta / iniciar sesión",Account,"circle_user_round"));
  async Task Guard(Func<CancellationToken,Task> action){if(busy)return;busy=true;operation=new();check.IsEnabled=download.IsEnabled=save.IsEnabled=false;cancel.IsVisible=true;try{await action(operation.Token);}catch(OperationCanceledException){status.Text="Operación cancelada. Tus guiones no cambiaron.";}catch(Exception ex)when(ex is IOException or HttpRequestException or System.Text.Json.JsonException){status.Text=ex.Message;if(ex is StudioApiException{Status:401}){release=null;verifiedPath=null;}}finally{operation.Dispose();operation=null;busy=false;cancel.IsVisible=bar.IsVisible=false;check.IsEnabled=true;download.IsEnabled=download.IsVisible=release!=null;save.IsEnabled=save.IsVisible=release!=null&&verifiedPath!=null;}}
  async Task Check()=>await Guard(async ct=>{
   release=null;verifiedPath=null;detail.Text="";status.Text="Comprobando el catálogo privado…";var latest=await service.Latest(ct);
   if(latest==null){status.Text="No hay una versión publicada en este canal.";return;}
   AndroidUpdatePolicy.Validate(latest,(int)Android.OS.Build.VERSION.SdkInt,Preferences.Get("ota-highest-stable",0));Preferences.Set("ota-highest-stable",latest.VersionCode);
   if(latest.VersionCode<=int.Parse(AppInfo.Current.BuildString)){status.Text="Ya tienes esta versión o una más reciente.";return;}
   release=latest;status.Text=$"Disponible: {latest.Version} · {latest.Size/1024d/1024d:F1} MB";detail.Text=latest.Notes;
  });
  page.Disappearing+=(_,_)=>operation?.Cancel();
  page.NavigatedFrom+=(_,_)=>{if(!Navigation.NavigationStack.Contains(page))service.Dispose();};
  await Navigation.PushAsync(page);
 }
}
