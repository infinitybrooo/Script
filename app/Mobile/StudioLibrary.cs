using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;
using StudioProject=InfinityScript.Client.StudioProject;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
 async Task StudioProjects()
 {
  if(!api.HasSession){await Account();return;}
  var page=OutsidePage("Producciones");var grid=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(20,8,20,12),RowSpacing=12};var status=OutsideText("Consultando tu biblioteca…",13,true);grid.Add(status);var list=OutsideRows([]);grid.Add(list,0,1);
  async Task Load(){status.Text="Consultando tu biblioteca…";try{profile=await api.Profile();var rows=await api.Projects();foreach(var p in rows)Preferences.Set("role:"+profile.Sub+":"+p.Id,p.Effective_role??"reader");list.ItemsSource=rows.Select(p=>new OutsideRow(p.Name,EpisodeLibrary.Role(p.Effective_role??"reader")+" · Drive del estudio",string.Concat(p.Name.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s=>s[0])),()=>StudioDocuments(p),ReferenceImage:p.Cover_image_base64)).ToList();status.Text=rows.Count==0?"Tu cuenta aún no tiene producciones asignadas.":$"{rows.Count} producciones · Drive oficial del estudio";}catch(Exception ex)when(ex is HttpRequestException or IOException){status.Text=ex is StudioApiException e&&e.Status==401?"Tu sesión terminó. Vuelve a entrar desde Mi cuenta.":"Sin conexión con el estudio. Tus copias locales siguen disponibles.";}}
  var actions=new HorizontalStackLayout{Spacing=8};actions.Add(OutsideButton("Reintentar",Load,"redo"));actions.Add(OutsideButton("Mi cuenta",Account,"circle_user_round"));grid.Add(actions,0,2);page.Body=grid;await Navigation.PushAsync(page);await Load();
 }
 async Task StudioDocuments(StudioProject project)
 {
  var page=OutsidePage(project.Name);var host=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};var status=OutsideText("Cargando temporadas…",14,true);status.Margin=new Thickness(20,8);host.Add(status);page.Body=host;await Navigation.PushAsync(page);
  async Task Load(){try{var rows=await api.Documents(project.Id);Dictionary<string,string>? stages=null;try{stages=(await WorkflowService.Production()).Where(c=>c.ProjectId==project.Id).ToDictionary(c=>c.DocumentId,c=>WorkflowState.LabelFor(c.Stage));}catch(Exception ex)when(ex is IOException or HttpRequestException){}status.Text=$"{rows.Count} guiones · Drive del estudio";if(host.Children.Count>1)host.Children.RemoveAt(1);host.Add(OutsideLibrary(rows,OpenStudioDocument,stages:stages,cover:project.Cover_image_base64),0,1);}catch(Exception ex)when(ex is HttpRequestException or IOException){status.Text="No se pudo cargar la producción. Revisa tu conexión o vuelve a iniciar sesión.";if(host.Children.Count==1)host.Add(OutsideButton("Reintentar",Load,"redo"),0,1);}}
  await Load();
 }

 async Task<bool> OpenStudioDocument(RemoteDocument row)
 {
  var current=await api.DownloadCurrent(row);row=current.Row;var downloaded=current.Document;var existing=workspace.Read(downloaded.Id);
  if(existing!=null&&!ProjectEquivalence.SameContent(existing,downloaded)){
   var cached=workspace.Remote(downloaded.Id);
   if(cached==null||StudioClient.Hash(ProjectCodec.Encode(existing))!=cached.Hash){
    var choice=await AskChoice("Hay una copia diferente en el teléfono","Cancelar",null,"Abrir mi copia local","Respaldar local y abrir Drive");
    if(choice=="Abrir mi copia local"){if(!await Open(existing))return false;await Navigation.PopToRootAsync();await ConnectLive();return true;}
    if(choice!="Respaldar local y abrir Drive")return false;
    var backup=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+existing.Id+".cgs.json");Directory.CreateDirectory(System.IO.Path.GetDirectoryName(backup)!);ProjectStore.Save(backup,existing);
   }
  }
  if(!await Open(downloaded))return false;workspace.RememberRemote(downloaded.Id,row);Flush();await Navigation.PopToRootAsync();await ConnectLive();return true;
 }

}
