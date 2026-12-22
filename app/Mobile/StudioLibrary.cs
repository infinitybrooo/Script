using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;
using Microsoft.Maui.Layouts;
using StudioProject=InfinityScript.Client.StudioProject;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
 async Task StudioProjects()
 {
  if(!api.HasSession){await Account();return;}
  var page=OutsidePage("Producciones");
  var grid=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(20,8,20,12),RowSpacing=12};
  var status=OutsideText("Consultando tu biblioteca…",13,true);grid.Add(status);var list=OutsideRows([]);grid.Add(list,0,1);
  var loading=false;
  async Task Load(){
   if(loading)return;
   loading=true;
   try{
    profile=await api.Profile();var owner=profile.Sub;var rows=await api.Projects();
    foreach(var p in rows)Preferences.Set("role:"+owner+":"+p.Id,p.Effective_role??"reader");
    void Render(){
     if(profile?.Sub!=owner||!api.HasSession)return;
     list.ItemsSource=rows.Select(p=>new OutsideRow(p.Name,CatalogStatus(p,owner),
      OutsideInitials(p.Name),()=>StudioDocuments(p),ReferenceImage:p.Cover_image_base64)).ToList();
    }
    Render();status.Text=$"{rows.Count} producciones · Drive del estudio";
    await SyncAssignedProductions(rows,Render);
   }catch(Exception ex)when(ex is IOException or HttpRequestException){status.Text="Sin conexión con el estudio. Tus copias locales siguen disponibles.";}
   finally{loading=false;}
  }
  var actions=new FlexLayout{Direction=FlexDirection.Row,Wrap=FlexWrap.Wrap,AlignItems=FlexAlignItems.Start};actions.Add(OutsideButton("Reintentar",Load,"redo"));actions.Add(OutsideButton("Mi cuenta",Account,"circle_user_round"));foreach(var action in actions.Children.OfType<View>())action.Margin=new Thickness(0,0,8,8);
  grid.Add(actions,0,2);page.Body=grid;
  page.Appearing+=(_,_)=>{refreshVisibleProduction=Load;_ = Load();};
  page.Disappearing+=(_,_)=>{if(refreshVisibleProduction==Load)refreshVisibleProduction=null;};
  await Navigation.PushAsync(page);
 }

 async Task StudioDocuments(StudioProject project)
 {
  var session=api.Session;if(session==null)return;
  var id=Guid.Parse(project.Id);var owner=session.User.Sub;
  var page=OutsidePage(project.Name);
  var host=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star)}};
  var status=OutsideText("",14,true);status.Margin=new Thickness(20,8);host.Add(status);
  var actions=new FlexLayout{Direction=FlexDirection.Row,Wrap=FlexWrap.Wrap,AlignItems=FlexAlignItems.Start,Margin=new Thickness(20,0)};
  host.Add(actions,0,1);page.Body=host;
  ProductionLibraryCache.Inventory? rendered=null;
  Dictionary<string,string>? stages=null;
  var loading=false;
  void Render(){
   if(!ReferenceEquals(api.Session,session)){status.Text="Vuelve a iniciar sesión para consultar.";if(host.Children.Count>2)host.Children.RemoveAt(2);return;}
   status.Text=CatalogStatus(project,owner);
   var inventory=ProductionDocuments(owner).Read(id);
   if(inventory==null||rendered!=null&&rendered.Documents.SequenceEqual(inventory.Documents))return;
   rendered=inventory;
   if(host.Children.Count>2)host.Children.RemoveAt(2);
   host.Add(OutsideLibrary(inventory.Documents,OpenStudioDocument,stages:stages,cover:project.Cover_image_base64),0,2);
  }
  async Task Load(){
   if(loading)return;loading=true;
   try{
    Render();await SyncProduction(project);
    if(stages==null){
     try{
      stages=(await WorkflowService.Production()).Where(c=>c.ProjectId==project.Id)
       .ToDictionary(c=>c.DocumentId,c=>WorkflowState.LabelFor(c.Stage));
      if(stages.Count>0)rendered=null;
     }catch(Exception ex)when(ex is IOException or HttpRequestException){}
     // Open notes assigned to me appear next to each episode's stage; older studios show none.
     try{
      var assigned=await api.Assignments(id);stages??=[];
      foreach(var row in ProductionDocuments(owner).Read(id)?.Documents??[])if(Guid.TryParse(row.Document_id,out var doc)&&assigned.Count(doc)>0)
       stages[row.Document_id]=assigned.Label(stages.GetValueOrDefault(row.Document_id)??"Etapa por consultar",doc);
      rendered=null;
     }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException){}
    }
    Render();
   }
   catch(StudioApiException ex)when(ex.Status is 401 or 403){
    if(host.Children.Count>2)host.Children.RemoveAt(2);
    rendered=null;status.Text="Revisa la sesión y el acceso a esta producción.";
   }
   catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or InvalidDataException or JsonException){
    Render();status.Text+=" · sincronización pendiente";
   }finally{loading=false;}
  }
  actions.Add(OutsideButton("Personajes",()=>ProjectPeople(project)));
  actions.Add(OutsideButton("Buscar",()=>SeasonSearch(project)));
  actions.Add(OutsideButton("Actualizar",Load,"redo"));
  ((View)actions.Children[0]).AutomationId="ibs_project_people";
  ((View)actions.Children[1]).AutomationId="ibs_project_search";
  ((View)actions.Children[2]).AutomationId="ibs_project_refresh";
  foreach(var action in actions.Children.OfType<View>())action.Margin=new Thickness(0,0,8,8);
  page.Appearing+=(_,_)=>{refreshVisibleProduction=Load;_ = Load();};
  page.Disappearing+=(_,_)=>{if(refreshVisibleProduction==Load)refreshVisibleProduction=null;};
  await Navigation.PushAsync(page);
 }

 async Task<bool> OpenStudioDocument(RemoteDocument row)
 {
  var session=api.Session??throw new IOException("Inicia sesión para abrir la producción.");
  ScriptProject downloaded;
  try{var current=await api.DownloadCurrent(row);row=current.Row;downloaded=current.Document;}
  catch(Exception ex)when(ex is HttpRequestException or OperationCanceledException or StudioApiException {Status:>=500}){
   downloaded=ProductionDocuments(session.User.Sub).ReadDocument(row)??throw new IOException("El guion todavía no está descargado.",ex);
  }
  if(!ReferenceEquals(api.Session,session))return false;
  var existing=workspace.Read(downloaded.Id);
  if(existing!=null&&!ProjectEquivalence.SameContent(existing,downloaded)){
   var cached=workspace.Remote(downloaded.Id);
   if(File.Exists(workspace.PathFor(existing.Id)+".pending")||cached==null||StudioClient.Hash(ProjectCodec.Encode(existing))!=cached.Hash){
    var choice=await AskChoice("Hay una copia diferente en el teléfono","Cancelar",null,"Abrir mi copia local","Respaldar local y abrir Drive");
    if(choice=="Abrir mi copia local"){if(!await Open(existing))return false;await Navigation.PopToRootAsync();await ConnectLive();return true;}
    if(choice!="Respaldar local y abrir Drive")return false;
    var backup=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+existing.Id+".cgs.json");Directory.CreateDirectory(System.IO.Path.GetDirectoryName(backup)!);ProjectStore.Save(backup,existing);
   }
  }
  if(!await Open(downloaded))return false;workspace.RememberRemote(downloaded.Id,row);Flush();await Navigation.PopToRootAsync();await ConnectLive();return true;
 }

}
