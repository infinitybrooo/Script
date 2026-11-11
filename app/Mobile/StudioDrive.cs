using InfinityScript.Client;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
 async Task StudioDrive()
 {
  if(!api.HasSession){await Account();return;}
  await RefreshStudioAccess();if(profile?.Role!="administrator"){await Notice("Drive del estudio","Solo un administrador puede renovar la conexión oficial.","Aceptar");return;}
  var page=OutsidePage("Drive del estudio");var body=new VerticalStackLayout{Spacing=16,Padding=20};
  StudioDriveStatus? state=null;string message="Comprobando la conexión oficial…";bool busy=false;
  void Render(){
   body.Clear();body.Add(OutsideText("ALMACENAMIENTO DEL ESTUDIO",11,true));
   body.Add(OutsideCard(Stack(Text("Una conexión para todo el equipo",23,bold:true),Text("Drive permanece conectado en el servidor. Cerrar tu sesión o cambiar de cuenta no desconecta el almacenamiento del estudio.",15,Muted))));
   body.Add(OutsideCard(Stack(Text(state?.Connected==true?"Drive conectado":state?.ReauthorizationRequired==true?"Renovar autorización":"Estado de Drive",18,bold:true),Text(message,14,Muted),Text(state?.Connection?.Email??state?.ExpectedAccount??"Cuenta oficial de Infinity Brothers",13,Accent))));
   var refresh=OutsideButton("Comprobar conexión",Load,"redo");refresh.IsEnabled=!busy;body.Add(refresh);
   if(state?.Configured==true){
    var authorize=OutsideButton(state.Connected?"Revisar autorización en Google":"Renovar Drive del estudio",async()=>{
     if(busy)return;var account=state.Connection?.Email??state.ExpectedAccount??"la cuenta oficial";
     if(!await Confirm("Renovar Drive del estudio","Se abrirá Google. Selecciona "+account+". Se conservarán los permisos de producción actuales; tu sesión de colaborador no cambia.","Abrir Google","Cancelar"))return;
     busy=true;message="Completa la autorización con la cuenta oficial. Volverás aquí al terminar.";Render();
     try{
      var start=await api.AuthorizeStudioDrive(state.Connection?.Scope.Contains("/drive.readonly")==true);
      if(!Uri.TryCreate(start.Url,UriKind.Absolute,out var url)||url.Scheme!="https"||url.Host!="accounts.google.com"||url.UserInfo.Length!=0)throw new IOException("Dirección de autorización no válida.");
      using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(5));
      var result=await WebAuthenticator.Default.AuthenticateAsync(url,new Uri("studio.infinitybrothers.script.auth://complete"),timeout.Token);
      // The browser return carries status only. Always verify against the authenticated backend.
      if(!result.Properties.TryGetValue("drive_status",out var completed)||completed!="connected")message="No se completó la autorización. La conexión anterior se conserva.";
      else message="Autorización recibida. Comprobando Drive…";
     }catch(OperationCanceledException){message="Autorización cancelada. Puedes volver a intentarlo.";}
     catch(Exception ex)when(ex is IOException or HttpRequestException){message=ex is StudioApiException {Status:401}?"Tu sesión terminó. Vuelve a entrar desde Mi cuenta.":"No se completó la renovación. Tus guiones y la conexión anterior se conservan.";}
     finally{busy=false;Render();}
     await Load();
    },"cloud");authorize.IsEnabled=!busy;body.Add(authorize);
   }
   body.Add(Text("Solo los administradores pueden renovar esta conexión. Los permisos y credenciales de Drive permanecen en el servidor; no se guardan en este teléfono.",12,Muted));
   body.Add(Text("Si Google revoca el acceso, habrá que autorizarlo de nuevo. Un fallo de red se reintenta y no cierra tu cuenta.",12,Muted));
  }
  async Task Load(){if(busy)return;busy=true;Render();try{state=await api.DriveStatus();message=state.Connected?"Autorización comprobada. El equipo puede guardar en el Drive oficial.":state.ReauthorizationRequired?"Google requiere renovar la autorización de la cuenta oficial.":state.Retryable?"Google no responde temporalmente. Reintenta sin cerrar tu cuenta.":"Revisa la configuración del servidor. No se han cambiado tus archivos.";}
   catch(Exception ex)when(ex is IOException or HttpRequestException){message=ex is StudioApiException {Status:401}?"Inicia sesión de nuevo desde Mi cuenta.":ex is StudioApiException {Status:403}?"Tu cuenta ya no tiene permiso de administración.":"No se pudo comprobar Drive. Conserva tu copia y reintenta.";state=null;}
   finally{busy=false;Render();}}
  Render();page.Body=Scroll(body);await Navigation.PushAsync(page);await Load();
 }
}
