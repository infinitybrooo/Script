using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;
using StudioProject=InfinityScript.Client.StudioProject;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
 View LibraryRows(IEnumerable<RemoteDocument> source,Func<RemoteDocument,Task> open)
 {
  var rows=EpisodeLibrary.Order(source).ToList();
  var seasons=rows.Select(r=>r.Season).Distinct().ToArray();
  var body=new VerticalStackLayout{Spacing=16};
  if(seasons.Length==0){body.Add(Text("Todavía no hay guiones en esta biblioteca.",16,Muted));return body;}
  var tabs=new HorizontalStackLayout{Spacing=8};
  var list=new VerticalStackLayout{Spacing=10};
  var count=Text("",12,Muted);
  var buttons=new Dictionary<int,Button>();
  void Show(int season){
   foreach(var pair in buttons){pair.Value.BackgroundColor=pair.Key==season?Accent:Surface;pair.Value.TextColor=pair.Key==season?Bg:Muted;SemanticProperties.SetDescription(pair.Value,$"Temporada {pair.Key}"+(pair.Key==season?", seleccionada":""));}
   list.Clear();var selectedRows=rows.Where(r=>r.Season==season).ToList();count.Text=$"TEMPORADA {season}   ·   {selectedRows.Count} {(selectedRows.Count==1?"guion":"guiones")}";
   foreach(var row in selectedRows){var content=new Grid{ColumnDefinitions={new(new GridLength(58)),new(GridLength.Star),new(new GridLength(20))},Padding=new Thickness(14,14),ColumnSpacing=10};
    var badge=Text(EpisodeLibrary.Number(row),20,Accent,true);badge.VerticalOptions=LayoutOptions.Center;content.Add(badge,0,0);
    content.Add(Stack(Text(row.Title,17,bold:true),Text(EpisodeLibrary.Code(row)+"   ·   Editable",11,Muted)),1,0);
    content.Add(new Label{Text="›",FontSize=28,TextColor=Muted,VerticalOptions=LayoutOptions.Center},2,0);
    var hit=Button("",()=>open(row));hit.BackgroundColor=Colors.Transparent;SemanticProperties.SetDescription(hit,$"Abrir {EpisodeLibrary.Code(row)}: {row.Title}");
    AutomationProperties.SetIsInAccessibleTree(content,false);
    var layer=new Grid();layer.Add(content);layer.Add(hit);list.Add(Panel(layer,new Thickness(0)));
   }
  }
  foreach(var season in seasons){var b=Button($"Temporada {season}",()=>{Show(season);return Task.CompletedTask;});buttons[season]=b;tabs.Add(b);}
  body.Add(new ScrollView{Orientation=ScrollOrientation.Horizontal,HorizontalScrollBarVisibility=ScrollBarVisibility.Never,Content=tabs});body.Add(count);body.Add(list);Show(seasons[0]);return body;
 }

 async Task StudioProjects()
 {
  if(api.Session==null){await Account();return;}
  profile=await api.Profile();var rows=await api.Projects();
  foreach(var project in rows)Preferences.Set("role:"+project.Id,project.Effective_role??"reader");
  var page=Sheet("Biblioteca del estudio");
  var body=Stack(Text("TUS PRODUCCIONES",11,Accent),Text("Elige una historia.",28,bold:true),Text("Guiones del Drive oficial, organizados por temporada y capítulo.",15,Muted));body.Padding=20;
  foreach(var row in rows){var card=Stack(Text(row.Name,24,bold:true),Text(EpisodeLibrary.Role(row.Effective_role??"reader")+" · Drive del estudio",12,Muted),Button("Explorar temporadas",()=>StudioDocuments(row),true));body.Add(Panel(card));}
  if(rows.Count==0)body.Add(Text("Tu cuenta no tiene proyectos asignados. Actualiza tus permisos con un administrador.",16,Muted));
  page.Body=Scroll(body);await Navigation.PushAsync(page);
 }

 async Task StudioDocuments(StudioProject project)
 {
  var rows=await api.Documents(project.Id);var page=Sheet(project.Name);
  var body=Stack(Text("GUIONES DEL ESTUDIO",11,Accent),Text(project.Name,28,bold:true),Text("Selecciona una temporada para continuar.",14,Muted),LibraryRows(rows,OpenStudioDocument));body.Padding=20;page.Body=Scroll(body);await Navigation.PushAsync(page);
 }

 async Task OpenStudioDocument(RemoteDocument row)
 {
  var downloaded=await api.Download(row);var existing=workspace.Documents().FirstOrDefault(d=>d.Document.Id==downloaded.Id).Document;
  if(existing!=null&&!ProjectEquivalence.SameContent(existing,downloaded)){
   var cached=workspace.Remote(downloaded.Id);
   if(cached==null||StudioClient.Hash(ProjectCodec.Encode(existing))!=cached.Hash){
    var choice=await DisplayActionSheetAsync("Hay una copia diferente en el teléfono","Cancelar",null,"Abrir mi copia local","Respaldar local y abrir Drive");
    if(choice=="Abrir mi copia local"){Open(existing);await Navigation.PopToRootAsync();return;}
    if(choice!="Respaldar local y abrir Drive")return;
    var backup=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+existing.Id+".cgs.json");Directory.CreateDirectory(System.IO.Path.GetDirectoryName(backup)!);ProjectStore.Save(backup,existing);
   }
  }
  Open(downloaded);workspace.RememberRemote(downloaded.Id,row);Flush();await Navigation.PopToRootAsync();await ConnectLive();
 }

 async Task Account()
 {
  if(api.Session!=null)profile=await api.Profile();
  var page=Sheet("Cuenta del estudio");var body=new VerticalStackLayout{Spacing=20,Padding=20};
  if(profile!=null){
   var hero=new Grid{ColumnDefinitions={new(new GridLength(64)),new(GridLength.Star)},ColumnSpacing=16};
   View portrait=string.IsNullOrEmpty(profile.Picture_url)?Text(profile.DisplayName[..1],28,Accent,true):new Image{Source=profile.Picture_url,Aspect=Aspect.AspectFill};
   hero.Add(new Border{Content=portrait,HeightRequest=64,WidthRequest=64,StrokeThickness=0,StrokeShape=new RoundRectangle{CornerRadius=32},BackgroundColor=Raised},0,0);
   hero.Add(Stack(Text(profile.DisplayName,23,bold:true),Text(string.IsNullOrWhiteSpace(profile.Job_title)?"Infinity Brothers Studios":profile.Job_title,13,Muted),Text(EpisodeLibrary.Role(profile.Role),13,Accent,true)),1,0);body.Add(hero);
   body.Add(Text("TUS PERMISOS",11,Muted));
   foreach(var permission in profile.Permissions??[])body.Add(Panel(Text("✓  "+permission,15),new Thickness(14,12)));
   body.Add(Button("Abrir proyectos del estudio",StudioProjects,true));
   body.Add(Button("Editar mi cargo",async()=>{var title=await DisplayPromptAsync("Cargo en el estudio","No cambia tu rol ni tus permisos.","Guardar","Cancelar",initialValue:profile.Job_title??"",maxLength:100);if(title==null)return;profile=await api.UpdateJobTitle(title);await Navigation.PopAsync();await Account();}));
   body.Add(Button("Actualizar perfil y permisos",async()=>{profile=await api.Profile();await Navigation.PopAsync();await Account();}));
   body.Add(Button("Cerrar sesión",async()=>{await DisconnectLive();try{await api.Logout();}finally{SecureStorage.Remove("studio-session");profile=null;await Navigation.PopToRootAsync();Home();}}));
  }else{
   body.Add(Text("TU ESTUDIO, CONTIGO",11,Accent));body.Add(Text("Entra y continúa escribiendo.",28,bold:true));
   body.Add(Text("Usa tu cuenta autorizada de Google para abrir las producciones del estudio.",16,Muted));
   var state=Text("También puedes trabajar como invitado con archivos locales.",14,Muted);body.Add(state);
   body.Add(Button("Iniciar con Google",async()=>{
    if(login!=null)return;login=new CancellationTokenSource(TimeSpan.FromMinutes(5));
    try{
     var proof=StudioClient.Proof();var start=await api.Start(proof,login.Token);state.Text="Verificando tu cuenta…";
     var auth=await WebAuthenticator.Default.AuthenticateAsync(new Uri(start.Url),new Uri("studio.infinitybrothers.script.auth://complete"),login.Token);
     if(!auth.Properties.TryGetValue("login_id",out var id)||id!=start.Id)throw new IOException("El retorno de acceso no corresponde a esta solicitud.");
     StudioSession? session=null;
     for(var attempt=0;session==null;attempt++){
      login.Token.ThrowIfCancellationRequested();
      try{session=await api.Poll(start.Id,proof,login.Token);}catch(Exception ex)when(attempt<4&&(ex is HttpRequestException||ex is IOException and not StudioApiException)){state.Text="Recuperando la conexión…";}
      if(session==null)await Task.Delay(1000,login.Token);
     }
     await SecureStorage.SetAsync("studio-session",JsonSerializer.Serialize(session));api.Session=session;
     try{await api.CompleteLogin(start.Id,proof,login.Token);}catch(Exception ex)when(ex is HttpRequestException||ex is IOException and not StudioApiException){/* Encrypted result expires server-side; session is already saved. */}
     profile=await api.Profile();await Navigation.PopToRootAsync();Home();
    }catch(OperationCanceledException){state.Text="Acceso cancelado. Puedes intentarlo otra vez.";}
    finally{login?.Dispose();login=null;}
   },true));
   body.Add(Text("Google se cerrará al verificar tu identidad y volverás a la aplicación. El Drive personal no se usa para guardar proyectos.",13,Muted));
  }
  body.Add(Text("Infinity Script · Android privado 0.1.2\nLa sesión dura hasta 8 horas. Tus borradores permanecen en este dispositivo.",12,Muted));
  page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
}
