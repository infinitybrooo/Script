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
  if(!api.HasSession){await Account();return;}
  profile=await api.Profile();var rows=await api.Projects();
  foreach(var project in rows)Preferences.Set("role:"+profile.Sub+":"+project.Id,project.Effective_role??"reader");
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

}
