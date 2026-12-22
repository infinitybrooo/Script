using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Text.Json;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 IWorkflowService? workflowServiceOverride=null;
 IWorkflowService WorkflowService=>workflowServiceOverride??api;
 async Task ProductionPage(){
  if(!api.HasSession&&workflowServiceOverride==null){await Account();return;}
  var page=OutsidePage("Producción");var grid=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)},Padding=new Thickness(18,8),RowSpacing=12};
  var header=Stack(OutsideText("Del borrador a la entrega",25,false,true),OutsideText("Etapas, permisos y solicitudes del estudio.",13,true));var message=OutsideText("Consultando producción…",12,true);header.Add(message);
  var controls=new VerticalStackLayout{Spacing=8};var search=new SearchBar{Placeholder="Buscar capítulo o producción",TextColor=Ink,BackgroundColor=Surface};controls.Add(search);
  var projects=new Picker{Title="Proyecto de producción",TextColor=Ink,ItemDisplayBinding=new Binding(nameof(WorkflowProject.Name))};controls.Add(projects);
  var filters=WrappingRow();var stages=new Picker{Title="Etapa",TextColor=Ink,ItemsSource=new[]{"Todas las etapas","Borrador","Revisión","Preliminar","Final","Sin incorporar"},SelectedIndex=0};var seasons=new Picker{Title="Temporada",TextColor=Ink};filters.Add(Wrapped(stages));filters.Add(Wrapped(seasons));controls.Add(filters);
  var tabs=WrappingRow();controls.Add(tabs);var layout=new Grid{ColumnSpacing=18};grid.Add(layout,0,1);
  // Cabecera y filtros comparten un desplazamiento: con texto grande no dejan la lista sin sitio.
  var top=new ScrollView{Content=Stack(header,controls)};grid.Add(top,0,0);var list=OutsideRows([]);var detailHost=new ContentView();layout.Add(list);bool inbox=false;List<WorkflowChapter> chapters=[];List<WorkflowInboxItem> requests=[];
  list.IsGrouped=true;list.GroupHeaderTemplate=new DataTemplate(()=>{var label=OutsideText("",12,true,true);label.SetBinding(Label.TextProperty,nameof(OutsideGroup.Name));return label;});
  async Task Select(WorkflowChapter chapter){if(page.Width>=840){detailHost.Content=Scroll(await WorkflowDetails(chapter,Load));}else await WorkflowDetailPage(chapter,Load);}
  string? ProjectId()=>(projects.SelectedItem as WorkflowProject)?.Id;
  void LoadSeasons(){var selected=seasons.SelectedItem as string;var options=new[]{"Todas las temporadas"}.Concat(chapters.Where(c=>ProjectId()==null||c.ProjectId==ProjectId()).Select(c=>c.Season).Distinct().Order().Select(n=>"T"+n)).ToArray();seasons.ItemsSource=options;seasons.SelectedItem=selected!=null&&options.Contains(selected)?selected:options[0];}
  void Render(){var term=search.Text??"";var project=ProjectId();bool Matches(WorkflowChapter c)=> (project==null||c.ProjectId==project)&&(c.Title+" "+c.ProjectName+" "+c.Episode).Contains(term,StringComparison.CurrentCultureIgnoreCase)&&(stages.SelectedIndex<=0||WorkflowState.LabelFor(c.Stage)==stages.SelectedItem as string)&&(seasons.SelectedIndex<=0||seasons.SelectedItem as string=="T"+c.Season);
   list.ItemsSource=inbox
    ?requests.Where(r=>Matches(r.Chapter)).GroupBy(r=>r.Chapter.ProjectId).OrderBy(g=>g.First().Chapter.ProjectName).Select(g=>new OutsideGroup(g.First().Chapter.ProjectName,g.Select(r=>new OutsideRow(r.Chapter.Title,$"{r.Request.ActorName??"Colaborador"} · {WorkflowState.LabelFor(r.Request.Target)} · {WorkflowRequestLabel(r.Request.Status)}",$"T{r.Chapter.Season:00}",()=>Select(r.Chapter))))).ToList()
    :chapters.Where(Matches).GroupBy(c=>c.ProjectId).OrderBy(g=>g.First().ProjectName).Select(g=>new OutsideGroup(g.First().ProjectName,g.OrderBy(c=>c.Season).ThenBy(c=>int.TryParse(c.Episode,out var n)?n:int.MaxValue).ThenBy(c=>c.Title).Select(c=>new OutsideRow(c.Title,WorkflowState.LabelFor(c.Stage),$"T{c.Season:00}\n{c.Episode}",()=>Select(c))))).ToList();}
  async Task Load(){try{var selected=ProjectId();chapters=await WorkflowService.Production();requests=await WorkflowService.ProductionRequests();var choices=WorkflowProject.Choices(chapters);projects.ItemsSource=choices;projects.SelectedItem=choices.FirstOrDefault(item=>item.Id==selected)??choices[0];LoadSeasons();message.Text=ChoiceLabels.Count(chapters.Count,"capítulo","capítulos")+" · "+ChoiceLabels.Count(requests.Count(r=>r.Request.Status=="pending"),"solicitud pendiente","solicitudes pendientes");Render();}catch(Exception ex){message.Text=ex.Message+" · Tus copias locales se conservan.";}}
  tabs.Add(Wrapped(OutsideButton("Capítulos",()=>{inbox=false;Render();return Task.CompletedTask;})));tabs.Add(Wrapped(OutsideButton("Solicitudes",()=>{inbox=true;Render();return Task.CompletedTask;})));tabs.Add(Wrapped(OutsideButton("Actualizar",Load,"redo")));
  search.TextChanged+=(_,_)=>Render();stages.SelectedIndexChanged+=(_,_)=>Render();seasons.SelectedIndexChanged+=(_,_)=>Render();
  projects.SelectedIndexChanged+=(_,_)=>{detailHost.Content=OutsideText("Elige un capítulo para consultar etapa y permisos.",15,true);LoadSeasons();Render();};
  page.SizeChanged+=(_,_)=>{var wide=page.Width>=840;if(page.Height>0)top.MaximumHeightRequest=page.Height*.6;layout.ColumnDefinitions.Clear();layout.ColumnDefinitions.Add(new(wide?new GridLength(340):GridLength.Star));if(wide){layout.ColumnDefinitions.Add(new(GridLength.Star));if(!layout.Contains(detailHost)){layout.Add(detailHost,1);detailHost.Content=OutsideText("Elige un capítulo para consultar etapa y permisos.",15,true);}}else if(layout.Contains(detailHost))layout.Remove(detailHost);};
  page.Body=grid;await Navigation.PushAsync(page);await Load();
 }
 static FlexLayout WrappingRow()=>new(){Wrap=Microsoft.Maui.Layouts.FlexWrap.Wrap,AlignItems=Microsoft.Maui.Layouts.FlexAlignItems.Center};
 static View Wrapped(View view){view.Margin=new Thickness(0,0,8,8);return view;}
 static string WorkflowRequestLabel(string status)=>status switch{"pending"=>"Pendiente","approved"=>"Aprobada","rejected"=>"Rechazada","canceled"=>"Cancelada",_=>"Superada"};
 async Task WorkflowDetailPage(WorkflowChapter chapter,Func<Task>? changed=null){var page=OutsidePage("Etapa y permisos");page.Body=Scroll(await WorkflowDetails(chapter,changed));await Navigation.PushAsync(page);}
 async Task<VerticalStackLayout> WorkflowDetails(WorkflowChapter chapter,Func<Task>? changed=null){
  var body=new VerticalStackLayout{Spacing=12,Padding=12};var message=OutsideText("Consultando permisos…",13,true);WorkflowSnapshot? basis=null;List<WorkflowRequest> requests=[];List<WorkflowPerson> editors=[];Dictionary<string,string>? known=null;WorkflowMutation? pending=null;string? pendingAction=null;string formReason="";int? formStage=null;HashSet<string>? formEditors=null;
  async Task Reload(){try{basis=await WorkflowService.Workflow(chapter.ProjectId,chapter.DocumentId);requests=await WorkflowService.WorkflowRequests(chapter.ProjectId,chapter.DocumentId);editors=basis.Capabilities.Administer?await WorkflowService.WorkflowEditors(chapter.ProjectId):[];known=null;if(basis.Capabilities.Administer&&workflowServiceOverride==null){try{known=(await api.Members(Guid.Parse(chapter.ProjectId))).GroupBy(m=>m.Sub).ToDictionary(g=>g.Key,g=>g.First().Name);}catch(Exception ex)when(ex is not OperationCanceledException||ex is TaskCanceledException){}}if(message.Text.StartsWith("Consultando"))message.Text="Permisos y solicitudes actualizados.";Render();}catch(Exception ex){message.Text=ex.Message;body.Clear();body.Add(message);body.Add(OutsideButton("Reintentar",Reload));}}
  var deciding=false;
  // Un solo diálogo o envío de decisión a la vez, aunque se toque dos veces o cambie de botón.
  async Task Decide(Func<Task> work){if(deciding)return;deciding=true;try{await work();}finally{deciding=false;}}
  async Task Send(string action,WorkflowMutation command){if(pending!=null&&pending.RequestId!=command.RequestId){message.Text="Confirma o actualiza la operación pendiente antes de crear otra.";return;}try{
   if(pending==null&&(action is "approve" or "transition")&&command.Stage=="final"&&basis!=null&&
      !await ConfirmDeliveryReview(chapter,basis))return;
   pending=command;pendingAction=action;await WorkflowService.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,action,command);pending=null;pendingAction=null;formReason="";formStage=null;formEditors=null;message.Text="Operación confirmada.";await Reload();if(workspace.Document?.Id.ToString()==chapter.DocumentId)await RefreshDocumentWorkflow();if(changed!=null)await changed();}catch(Exception ex){message.Text=ex.Message;Render();}}
  void Render(){body.Clear();body.Add(OutsideText(chapter.Title,24,false,true));body.Add(OutsideText($"{chapter.ProjectName} · T{chapter.Season:00} · {chapter.Episode}",12,true));body.Add(message);if(basis==null)return;
   body.Add(OutsideText((basis.Workflow?.Label??"Sin incorporar")+" · "+basis.AccessLabel,17,false,true));body.Add(OutsideButton("Actualizar permisos",async()=>{await Reload();pending=null;pendingAction=null;Render();},"redo"));body.Add(OutsideButton("Abrir y revisar guion",async()=>{if(workflowServiceOverride!=null)return;var row=(await api.Documents(chapter.ProjectId)).Single(c=>c.Document_id==chapter.DocumentId);await OpenStudioDocument(row);},"edit"));
   if(pending!=null&&pendingAction!=null){var command=pending;var action=pendingAction;body.Add(OutsideButton("Reintentar la misma operación",()=>Send(action,command)));}
   if(basis.Workflow?.Stage=="final")body.Add(OutsideButton("Entrega a producción",()=>ProductionDeliveryPage(chapter),"download"));
   var target=new Picker{Title="Etapa de destino",TextColor=Ink,ItemsSource=WorkflowState.Stages.Select(WorkflowState.LabelFor).ToArray(),SelectedIndex=formStage??Math.Max(0,Array.IndexOf(WorkflowState.Stages,basis.Workflow?.Stage??"draft"))};
   target.SelectedIndexChanged+=(_,_)=>formStage=target.SelectedIndex;var reason=new Editor{Text=formReason,Placeholder="Motivo de solicitud o decisión",TextColor=Ink,BackgroundColor=Surface,MinimumHeightRequest=110,AutoSize=EditorAutoSizeOption.TextChanges,MaxLength=3000};
   reason.TextChanged+=(_,_)=>formReason=reason.Text??"";if(basis.Capabilities.RequestChange||basis.Capabilities.Administer){body.Add(target);body.Add(reason);}
   var assigned=formEditors??new HashSet<string>(basis.Workflow?.Editors??[]);formEditors=assigned;
   if(basis.Capabilities.Administer){body.Add(OutsideText("Editores asignados al capítulo",16,false,true));foreach(var person in new EditorAssignments(editors,basis.Workflow?.Editors,assigned,known).Options){var toggle=new CheckBox{IsChecked=assigned.Contains(person.Sub),Color=Accent};toggle.CheckedChanged+=(_,e)=>{if(e.Value)assigned.Add(person.Sub);else assigned.Remove(person.Sub);};var row=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)}};row.Add(toggle);row.Add(OutsideText(person.Name,14),1);body.Add(row);}
    body.Add(OutsideButton(basis.Managed?"Aplicar etapa y asignaciones":"Incorporar como Borrador",()=>Decide(async()=>{var read=basis;var stage=read.Managed?WorkflowState.Stages[target.SelectedIndex]:"draft";var marks=assigned.ToArray();if(read.Managed&&!await Confirm("Aplicar etapa y asignaciones",new EditorAssignments(editors,read.Workflow?.Editors,marks,known).ApplyConfirmation(read.Workflow?.Stage,stage),"Aplicar","Cancelar"))return;await Send(read.Managed?"transition":"enroll",WorkflowMutation.Create(read,stage,marks,reason.Text));}),null,true));}
   else if(basis.Capabilities.RequestChange&&basis.Managed)body.Add(OutsideButton("Solicitar cambio",()=>{if(string.IsNullOrWhiteSpace(reason.Text)){message.Text="Escribe el motivo de tu solicitud.";return Task.CompletedTask;}return Send("request",WorkflowMutation.Create(basis,WorkflowState.Stages[target.SelectedIndex],reason:reason.Text));},null,true));
   body.Add(OutsideText("Solicitudes y decisiones",18,false,true));
   foreach(var request in requests){var card=new VerticalStackLayout{Spacing=8};card.Add(OutsideText($"{request.ActorName??"Colaborador"} · {WorkflowState.LabelFor(request.Target)}",15,false,true));card.Add(OutsideText(WorkflowRequestLabel(request.Status),12,true));card.Add(OutsideText(request.Reason,14));if(request.Decision!=null)card.Add(OutsideText("Decisión: "+request.Decision,13,true));
    if(request.Status=="pending"){
     var current=request.Version==basis.Version&&request.Revision==basis.Revision&&request.Hash==basis.Hash;if(!current)card.Add(OutsideText("El capítulo cambió desde esta solicitud. Revisa la versión actual antes de decidir.",12,true));
     if(basis.Capabilities.Administer){if(current)card.Add(OutsideButton("Aprobar solicitud",()=>Decide(async()=>{var read=basis;var plan=new EditorAssignments(editors,read.Workflow?.Editors,assigned,known);if(!await Confirm("Aprobar solicitud",plan.ApprovalConfirmation(request.Target),"Aprobar","Cancelar"))return;await Send("approve",WorkflowCommands.Approve(read,request,plan));})));card.Add(OutsideButton("Rechazar con motivo",()=>{if(string.IsNullOrWhiteSpace(reason.Text)){message.Text="Escribe el motivo del rechazo.";return Task.CompletedTask;}return Send("reject",WorkflowMutation.Create(basis,reason:reason.Text,request:request.Id));}));}
     if(request.Actor==WorkflowService.UserSub)card.Add(OutsideButton("Cancelar mi solicitud",()=>Send("cancel",WorkflowMutation.Create(basis,request:request.Id))));
    }body.Add(OutsideCard(card));
   }
  }
  await Reload();return body;
 }
}
