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
  Preferences.Set("home-production:"+owner,project.Id);
  var page=OutsidePage("Producciones");
  var host=new Grid();page.Body=host;
  var key=owner+":"+project.Id;
  var more=new ImageButton{Source="ui_more.png",WidthRequest=48,HeightRequest=48,Padding=12,BackgroundColor=Colors.Transparent};
  SemanticProperties.SetDescription(more,"Más: tipo de guion");more.Clicked+=async(_,_)=>await Run(()=>ChooseLibraryKind(key));page.Action=more;
  Dictionary<string,string>? stages=null;
  string? shown=null,problem=null;
  var loading=false;
  Task Load()=>Run(async()=>{
   if(loading)return;loading=true;
   try{
    problem=null;Render();await SyncProduction(project);
    if(stages==null){
     try{
      stages=(await WorkflowService.Production()).Where(c=>c.ProjectId==project.Id)
       .ToDictionary(c=>c.DocumentId,c=>WorkflowState.LabelFor(c.Stage));
     }catch(Exception ex)when(ex is IOException or HttpRequestException){}
     // Open notes assigned to me appear next to each episode's stage; older studios show none.
     try{
      var assigned=await api.Assignments(id);stages??=[];
      foreach(var row in ProductionDocuments(owner).Read(id)?.Documents??[])if(Guid.TryParse(row.Document_id,out var doc)&&assigned.Count(doc)>0)
       stages[row.Document_id]=assigned.Label(stages.GetValueOrDefault(row.Document_id)??"Etapa por consultar",doc);
     }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException){}
    }
    Render();
   }
   catch(StudioApiException ex)when(ex.Status is 401 or 403){
    shown=null;host.Clear();var message=OutsideText("Revisa la sesión y el acceso a esta producción.",15,true);message.Margin=20;host.Add(message);
   }
   catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or InvalidDataException or JsonException){
    problem="Sincronización pendiente · se muestran tus copias";Render();
   }finally{loading=false;}
  });
  void Render(){
   if(!ReferenceEquals(api.Session,session)){shown=null;host.Clear();var message=OutsideText("Vuelve a iniciar sesión para consultar.",15,true);message.Margin=20;host.Add(message);return;}
   var inventory=ProductionDocuments(owner).Read(id);
   var notice=problem??(inventory==null?CatalogStatus(project,owner):inventory.DownloadsPending?"Descarga pendiente · se conservan tus copias":null);
   var signature=notice+"#"+string.Join("|",inventory?.Documents??[])+"#"+string.Join("|",stages?.Select(p=>p.Key+p.Value)??[]);
   if(signature==shown)return;
   shown=signature;host.Clear();
   host.Add(NightLibrary(new(inventory?.Documents.ToList()??[],row=>OpenStudioDocument(row),key,project.Name){
    Stages=stages,Cover=project.Cover_image_base64,Notice=notice,People=()=>ProjectPeople(project),DeepSearch=()=>SeasonSearch(project),
    Refresh=()=>{stages=null;return Load();}}));
  }
  page.Appearing+=(_,_)=>{refreshVisibleProduction=Load;_ = Load();};
  page.Disappearing+=(_,_)=>{if(refreshVisibleProduction==Load)refreshVisibleProduction=null;};
  await Navigation.PushAsync(page);
 }

 async Task<bool> OpenStudioDocument(RemoteDocument row)
 {
  var session=api.Session??throw new IOException("Inicia sesión para abrir la producción.");
  ScriptProject downloaded;
  try{var asked=row;var current=await Task.Run(()=>api.DownloadCurrent(asked));row=current.Row;downloaded=current.Document;}
  catch(Exception ex)when(ex is HttpRequestException or OperationCanceledException or StudioApiException {Status:>=500}){
   var kept=row;downloaded=await Task.Run(()=>ProductionDocuments(session.User.Sub).ReadDocument(kept))??throw new IOException("El guion todavía no está descargado.",ex);
  }
  if(!ReferenceEquals(api.Session,session))return false;
  var (existing,differs,unpublished)=await Task.Run(()=>{
   var local=workspace.Read(downloaded.Id);
   if(local==null||ProjectEquivalence.SameContent(local,downloaded))return (local,false,false);
   var cached=workspace.Remote(downloaded.Id);
   return (local,true,File.Exists(workspace.PathFor(local.Id)+".pending")||cached==null||StudioClient.Hash(ProjectCodec.Encode(local))!=cached.Hash);
  });
  if(!ReferenceEquals(api.Session,session))return false;
  if(existing!=null&&differs){
   if(unpublished){
    var choice=await AskChoice("Hay una copia diferente en el teléfono","Cancelar",null,"Abrir mi copia local","Respaldar local y abrir Drive");
    if(choice=="Abrir mi copia local"){if(!await Open(existing))return false;await Navigation.PopToRootAsync();await ConnectLive();return true;}
    if(choice!="Respaldar local y abrir Drive")return false;
    var backup=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+existing.Id+".cgs.json");Directory.CreateDirectory(System.IO.Path.GetDirectoryName(backup)!);ProjectStore.Save(backup,existing);
   }
  }
  if(!await Open(downloaded))return false;workspace.RememberRemote(downloaded.Id,row);await SaveLocal();await Navigation.PopToRootAsync();await ConnectLive();return true;
 }

}
