using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
 StudioAccessSnapshot? studioAccess;
 async Task RefreshStudioAccess(){var refreshed=await StudioAccessSnapshot.Load(api);studioAccess=refreshed;profile=refreshed.Profile;UpdateAccountHeader();if(activeEditor!=null)activeEditor.IsReadOnly=!CanEdit;PermissionsChanged();}
 bool needsLogin,voluntarySignOut;
 ExteriorSheet? accountPage;Action? refreshAccountPage;
 void SessionEnded()
 {
  if(api.HasSession)return; // A late failure from an older request cannot clear a new login.
  closedDriveCancellation?.Cancel();Flush();profile=null;studioAccess=null;if(activeEditor!=null)activeEditor.IsReadOnly=!CanEdit;needsLogin=!voluntarySignOut;SecureStorage.Remove("studio-session");
  live?.Dispose();live=null;liveDocument=null;saveLabel.Text="Sesión finalizada · borrador local conservado";
  UpdateAccountHeader();refreshAccountPage?.Invoke();if(initialized&&route=="home")Home();
 }
 async Task ClearAccount()
 {
  voluntarySignOut=true;login?.Cancel();await DisconnectLive();
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(5));
  try{await api.Logout(timeout.Token);}catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException){}
  finally{api.Session=null;SessionEnded();}
 }
 async Task NewChapterSettings()
 {
  var page=OutsidePage("Etapa de capítulos nuevos");
  var body=Stack(OutsideText("Elige una producción",20,false,true));body.Padding=20;
  foreach(var project in await api.Projects()){
   body.Add(OutsideButton(project.Name,async()=>{
    var current=await api.NewChapterPolicy(project.Id);
    var action=current.NewDocuments?"Desactivar":"Activar";
    var choice=await AskChoice(project.Name+" · Borrador automático "+(current.NewDocuments?"activado":"desactivado"),"Cancelar",null,action);
    if(choice!=action)return;
    var updated=await api.SetNewChapterPolicy(project.Id,!current.NewDocuments);
    await Notice(project.Name,updated.NewDocuments?"Los próximos capítulos empezarán en Borrador.":"Los próximos capítulos tendrán incorporación manual.","Aceptar");
   }));
  }
  page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
 async Task Account()
 {
  if(accountPage!=null&&Navigation.NavigationStack.Contains(accountPage)){refreshAccountPage?.Invoke();return;}
  if(api.Session!=null&&!api.HasSession){api.Invalidate(api.Session);SessionEnded();}
  var page=OutsidePage("Mi cuenta");accountPage=page;var body=new VerticalStackLayout{AutomationId="ibs_account",Spacing=16,Padding=20};
  string status=needsLogin?"Tu sesión terminó. Entra de nuevo para continuar con el estudio.":"";
  void Render()
  {
   body.Clear();body.Add(OutsideAccountText("INFINITY BROTHERS STUDIOS",10,Accent,true));
   if(profile!=null&&api.HasSession){
    var hero=new Grid{ColumnDefinitions={new(new GridLength(58)),new(GridLength.Star)},ColumnSpacing=14};
    View portrait=SessionSafety.GooglePicture(profile.Picture_url)?new Image{Source=profile.Picture_url,Aspect=Aspect.AspectFill}:OutsideAccountText(string.IsNullOrWhiteSpace(profile.DisplayName)?"IB":profile.DisplayName[..1],25,Accent,true);
    hero.Add(new Border{Content=portrait,HeightRequest=58,WidthRequest=58,StrokeThickness=0,StrokeShape=new RoundRectangle{CornerRadius=29}}.Paint(BackgroundColorProperty,Raised),0,0);
    hero.Add(Stack(OutsideAccountText(profile.DisplayName,22,bold:true),OutsideAccountText(string.IsNullOrWhiteSpace(profile.Job_title)?"Equipo del estudio":profile.Job_title,13,Muted),OutsideAccountText(EpisodeLibrary.Role(profile.Role),12,Accent,true)),1,0);body.Add(hero);
    var permissions=Stack(OutsideAccountText("Acceso al estudio",16,bold:true));foreach(var permission in profile.Permissions??[])permissions.Add(OutsideAccountText("✓  "+permission,14,Muted));body.Add(OutsideCard(permissions));
    body.Add(OutsideAccountButton("Abrir producciones",StudioProjects,true));
    if(profile.Role=="administrator"){
     body.Add(OutsideButton("Administración del estudio",async()=>{await Browser.OpenAsync(new Uri(StudioClient.Endpoint,"admin"),BrowserLaunchMode.External);},"cloud"));
     body.Add(OutsideButton("Drive del estudio",StudioDrive,"cloud"));
     body.Add(OutsideButton("Etapa de capítulos nuevos",NewChapterSettings,"edit"));
    }
    body.Add(OutsideAccountButton("Editar mi cargo",async()=>{var title=await AskText("Cargo en el estudio","No cambia tus permisos.","Guardar","Cancelar",initialValue:profile?.Job_title??"",maxLength:100);if(title!=null){profile=await api.UpdateJobTitle(title);Render();}}));
   }else{
    body.Add(OutsideAccountText(needsLogin?"Volvamos al estudio.":"Tu estudio, contigo.",28,bold:true));
    body.Add(OutsideAccountText("Abre tus producciones con la cuenta de Google autorizada. Tus guiones locales están disponibles sin conexión.",15,Muted));
   }
   if(status.Length>0)body.Add(OutsideCard(OutsideAccountText(status,14,Muted)));
   var entry=OutsideAccountButton(api.HasSession?"Usar otra cuenta Google":"Iniciar con Google",async()=>{
    if(login!=null)return;if(api.Session!=null)await ClearAccount();voluntarySignOut=false;
    login=new CancellationTokenSource(TimeSpan.FromMinutes(5));status="Completa el acceso en Google. Volverás aquí al terminar.";Render();
    try{
     var proof=StudioClient.Proof();var start=await api.Start(proof,login.Token);
     if(!Uri.TryCreate(start.Url,UriKind.Absolute,out var authorization)||authorization.Scheme!="https"||authorization.Host!="accounts.google.com"||authorization.UserInfo.Length!=0)throw new IOException("La dirección de acceso recibida no es válida.");
     var auth=await WebAuthenticator.Default.AuthenticateAsync(authorization,new Uri("studio.infinitybrothers.script.auth://complete"),login.Token);
     if(!auth.Properties.TryGetValue("login_id",out var id)||id!=start.Id)throw new IOException("El retorno de acceso no corresponde a esta solicitud.");
     StudioSession? session=null;for(var attempt=0;session==null;attempt++){
      login.Token.ThrowIfCancellationRequested();
      try{session=await api.Poll(start.Id,proof,login.Token);}catch(Exception ex)when(attempt<4&&(ex is HttpRequestException||ex is IOException and not StudioApiException)){status="Recuperando la conexión…";Render();}
      if(session==null)await Task.Delay(1000,login.Token);
     }
     if(!SessionSafety.IsCurrent(session.Session,session.ExpiresAt))throw new IOException("No se recibió una sesión válida. Intenta entrar otra vez.");
     await SecureStorage.SetAsync("studio-session",JsonSerializer.Serialize(session));api.Session=session;needsLogin=false;
     try{await api.CompleteLogin(start.Id,proof,login.Token);}catch(Exception ex)when(ex is HttpRequestException or IOException or OperationCanceledException){}
     await RefreshStudioAccess();await Navigation.PopToRootAsync();Home();
    }catch(OperationCanceledException){status="Acceso cancelado. Puedes intentarlo otra vez.";}
    catch(StudioApiException ex)when(ex.Status==401){SessionEnded();status="No se completó la sesión. Intenta entrar otra vez.";}
    catch(Exception ex)when(ex is IOException or HttpRequestException){status=ex is StudioApiException apiError&&apiError.Status==403?"Esta cuenta no está autorizada para el estudio.":"No se completó el acceso. Revisa la conexión e inténtalo de nuevo.";}
    finally{login?.Dispose();login=null;if(Navigation.NavigationStack.Contains(page))Render();}
   },profile==null);entry.IsEnabled=login==null;body.Add(entry);
   if(login!=null)body.Add(OutsideAccountButton("Cancelar acceso",()=>{login.Cancel();return Task.CompletedTask;}));
   if(api.Session!=null)body.Add(OutsideAccountButton("Cerrar sesión",async()=>{await ClearAccount();status="Sesión cerrada. Tus borradores se conservan.";Render();}));
   body.Add(OutsideButton("Apariencia",()=>Navigation.PushAsync(new AppearancePage())));body.Add(OutsideButton("Actualizaciones",AndroidUpdates,"download"));
   body.Add(OutsideButton("Copias de recuperación",Recovery,"history"));body.Add(OutsideButton("En este dispositivo",LocalLibrary,"library"));
   body.Add(OutsideAccountText("Tus archivos y el acceso al estudio se guardan por separado.",12,Muted));body.Add(OutsideAccountText("Infinity Script · Android "+AppInfo.Current.VersionString,11,Muted));
  }
  refreshAccountPage=Render;Render();page.Body=Scroll(body);await Navigation.PushAsync(page); // Always expose sign-in before any network request.
  if(api.HasSession)try{await RefreshStudioAccess();if(Navigation.NavigationStack.Contains(page))Render();}
  catch(StudioApiException ex)when(ex.Status==401){SessionEnded();status="Tu sesión terminó. Puedes iniciar de nuevo.";Render();}
  catch(Exception ex)when(ex is IOException or HttpRequestException){status="Sin conexión con el estudio. Puedes reintentar o entrar con otra cuenta.";Render();}
 }
}
