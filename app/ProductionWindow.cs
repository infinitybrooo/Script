using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

internal sealed class ProductionWindow:Window
{
 readonly IWorkflowService service;readonly Action<WorkflowChapter> open;readonly string? project;
 readonly DockPanel root=new(){Margin=new Thickness(26)};readonly StackPanel content=new();readonly TextBox search=new(){MinWidth=230,Margin=new Thickness(0,0,10,0)};
 readonly ComboBox projects=new(){MinWidth=170,MaxWidth=250,Margin=new Thickness(0,0,10,0),DisplayMemberPath=nameof(WorkflowProject.Name),SelectedValuePath=nameof(WorkflowProject.Id)};
 readonly ComboBox season=new(){MinWidth=130,Margin=new Thickness(0,0,10,0)};readonly ComboBox stage=new(){MinWidth=150};
 readonly TextBlock status=Text("Consultando producción…",13);readonly CancellationTokenSource stop=new();
 List<WorkflowChapter> chapters=[];List<WorkflowInboxItem> requests=[];bool inbox;int loading;
 internal ProductionWindow(IWorkflowService service,Action<WorkflowChapter> open,string? project=null)
 {
  this.service=service;this.open=open;this.project=project;Title="Producción · Infinity Script";Width=1240;Height=820;MinWidth=660;MinHeight=540;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);Content=root;
  var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);header.Children.Add(Text("PRODUCCIÓN DEL ESTUDIO",10));header.Children.Add(Text("Del primer borrador a la entrega.",27));
  var tabs=new WrapPanel{Margin=new Thickness(0,16,0,14)};tabs.Children.Add(Action("Tablero",()=>{inbox=false;Render();return Task.CompletedTask;}));tabs.Children.Add(Action("Solicitudes",()=>{inbox=true;Render();return Task.CompletedTask;}));tabs.Children.Add(Action("Actualizar",Load));header.Children.Add(tabs);
  header.Children.Add(Text("Buscar y filtrar capítulos",12));var filters=new WrapPanel{Margin=new Thickness(0,0,0,15)};search.ToolTip="Buscar título, producción o episodio";filters.Children.Add(search);filters.Children.Add(projects);filters.Children.Add(season);filters.Children.Add(stage);header.Children.Add(filters);
  System.Windows.Automation.AutomationProperties.SetName(projects,"Proyecto de producción");
  stage.ItemsSource=new[]{"Todas las etapas","Borrador","Revisión","Preliminar","Final","Sin incorporar"};stage.SelectedIndex=0;
  search.TextChanged+=(_,_)=>Render();season.SelectionChanged+=(_,_)=>Render();stage.SelectionChanged+=(_,_)=>Render();projects.SelectionChanged+=(_,_)=>{LoadSeasons();Render();};
  var footer=new StackPanel{Margin=new Thickness(0,14,0,0)};footer.Children.Add(status);footer.Children.Add(Text("Administración decide las etapas. Las solicitudes conservan la revisión que se revisó.",11));DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
  root.Children.Add(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});SizeChanged+=(_,_)=>Render();Loaded+=async(_,_)=>await Load();Closed+=(_,_)=>stop.Cancel();
 }
 internal static TextBlock Text(string value,int size=14)=>new(){Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=ExteriorUi.Brush(size<=11?"Muted":"Ink"),Margin=new Thickness(0,0,0,7),FontFamily=StudioAppearance.Font};
 internal Button Action(string label,Func<Task> run,bool primary=false){var b=new Button{Content=label,Style=StudioAppearance.ButtonStyle(primary),Padding=new Thickness(15,10,15,10),Margin=new Thickness(0,0,8,5)};b.Click+=async(_,_)=>{b.IsEnabled=false;try{await run();}catch(OperationCanceledException){}catch(Exception ex){status.Text=ex.Message;}finally{b.IsEnabled=true;}};return b;}
 string? CurrentProject=>project??(projects.SelectedItem as WorkflowProject)?.Id;
 void LoadSeasons(){var selected=season.SelectedItem as string;season.ItemsSource=new[]{"Todas las temporadas"}.Concat(chapters.Where(c=>CurrentProject==null||c.ProjectId==CurrentProject).Select(c=>c.Season).Distinct().Order().Select(n=>"Temporada "+n)).ToArray();season.SelectedItem=selected!=null&&season.Items.Contains(selected)?selected:"Todas las temporadas";}
 async Task Load(){var generation=++loading;status.Text="Consultando capítulos y solicitudes…";try{var data=await service.Production(stop.Token);var entries=await service.ProductionRequests(stop.Token);if(generation!=loading||stop.IsCancellationRequested)return;chapters=data;requests=entries;var selected=CurrentProject;var choices=WorkflowProject.Choices(chapters);projects.ItemsSource=choices;projects.SelectedItem=choices.FirstOrDefault(item=>item.Id==selected)??choices[0];projects.IsEnabled=project==null;LoadSeasons();status.Text=$"{data.Count} capítulos · {entries.Count(r=>r.Request.Status=="pending")} solicitudes pendientes";Render();}catch(Exception ex)when(ex is not OperationCanceledException){status.Text="No se pudo actualizar producción. "+ex.Message;}}
 bool Matches(WorkflowChapter c)=> (CurrentProject==null||c.ProjectId==CurrentProject)&&(season.SelectedIndex<=0||season.SelectedItem as string=="Temporada "+c.Season)&&(stage.SelectedIndex<=0||WorkflowState.LabelFor(c.Stage)==stage.SelectedItem as string)&&(c.Title+" "+c.ProjectName+" "+c.Episode+" T"+c.Season).Contains(search.Text,StringComparison.CurrentCultureIgnoreCase);
 internal void Render(){content.Children.Clear();if(inbox){foreach(var group in requests.Where(r=>Matches(r.Chapter)).GroupBy(r=>r.Chapter.ProjectId).OrderBy(g=>g.First().Chapter.ProjectName)){content.Children.Add(Text(group.First().Chapter.ProjectName,20));foreach(var entry in group){var row=new StackPanel();row.Children.Add(Text(entry.Chapter.Title,18));row.Children.Add(Text($"T{entry.Chapter.Season:00} / {entry.Chapter.Episode}",12));row.Children.Add(Text($"{entry.Request.ActorName??"Colaborador"} solicita {WorkflowState.LabelFor(entry.Request.Target)} · {RequestStatus(entry.Request.Status)}"));row.Children.Add(Text(entry.Request.Reason,13));row.Children.Add(Action("Revisar solicitud",()=>Detail(entry.Chapter)));content.Children.Add(Card(row));}}if(content.Children.Count==0)content.Children.Add(Text("No hay solicitudes con estos filtros."));return;}
  foreach(var group in chapters.Where(Matches).GroupBy(c=>c.ProjectId).OrderBy(g=>g.First().ProjectName)){
   content.Children.Add(Text(group.First().ProjectName,22));
   RenderProject(group.OrderBy(c=>c.Season).ThenBy(c=>int.TryParse(c.Episode,out var n)?n:int.MaxValue).ThenBy(c=>c.Title).ToList());
  }
  if(content.Children.Count==0)content.Children.Add(Text("No hay capítulos con estos filtros."));
 }
 void RenderProject(List<WorkflowChapter> rows){
  if(ActualWidth>=1050){var board=new Grid{Width=Math.Max(600,ActualWidth-110),HorizontalAlignment=HorizontalAlignment.Left};for(var i=0;i<4;i++)board.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});for(var i=0;i<4;i++){var key=WorkflowState.Stages[i];var list=new StackPanel{Margin=new Thickness(i==0?0:7,0,i==3?0:7,0)};list.Children.Add(Text($"{WorkflowState.LabelFor(key)} · {rows.Count(c=>c.Stage==key)}",19));foreach(var chapter in rows.Where(c=>c.Stage==key))list.Children.Add(ChapterCard(chapter));Grid.SetColumn(list,i);board.Children.Add(list);}content.Children.Add(board);foreach(var chapter in rows.Where(c=>c.Stage==null))content.Children.Add(ChapterCard(chapter));}
  else foreach(var chapter in rows)content.Children.Add(ChapterCard(chapter));
 }
 internal static string RequestStatus(string status)=>status switch{"pending"=>"Pendiente","approved"=>"Aprobada","rejected"=>"Rechazada","canceled"=>"Cancelada",_=>"Superada por otra decisión"};
 Border ChapterCard(WorkflowChapter chapter){var body=new StackPanel();body.Children.Add(Text($"T{chapter.Season:00} · {chapter.Episode} · {WorkflowState.LabelFor(chapter.Stage)}",11));body.Children.Add(Text(chapter.Title,17));body.Children.Add(Text(chapter.ProjectName,12));body.Children.Add(Action("Etapa y permisos",()=>Detail(chapter)));body.Children.Add(Action("Abrir guion",()=>{open(chapter);return Task.CompletedTask;}));return Card(body);}
 internal static Border Card(UIElement child)=>new(){Child=child,Background=ExteriorUi.Brush("Panel"),BorderBrush=ExteriorUi.Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15),Padding=new Thickness(18),Margin=new Thickness(0,0,0,13)};
 internal async Task Detail(WorkflowChapter chapter){var detail=new WorkflowDetailWindow(service,chapter,open){Owner=this};detail.Closed+=async(_,_)=>await Load();detail.Show();await detail.Reload();}
}

internal sealed class WorkflowDetailWindow:Window
{
 readonly IWorkflowService service;readonly WorkflowChapter chapter;readonly Action<WorkflowChapter> open;readonly StackPanel body=new(){Margin=new Thickness(24)};readonly TextBlock status=ProductionWindow.Text("Consultando permisos…",13);readonly CancellationTokenSource stop=new();
 WorkflowSnapshot? basis;List<WorkflowRequest> requests=[];List<WorkflowPerson> people=[];WorkflowMutation? pending;string? pendingAction;bool busy;string formReason="";int? formStage;HashSet<string>? formEditors;
 internal WorkflowDetailWindow(IWorkflowService service,WorkflowChapter chapter,Action<WorkflowChapter> open){this.service=service;this.chapter=chapter;this.open=open;Title=chapter.Title+" · Etapa y permisos";Width=780;Height=790;MinWidth=550;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Closed+=(_,_)=>stop.Cancel();}
 Button Button(string label,Func<Task> run,bool enabled=true){var b=new Button{Content=label,Style=StudioAppearance.ButtonStyle(false),Padding=new Thickness(14,9,14,9),Margin=new Thickness(0,4,8,4),IsEnabled=enabled};b.Click+=async(_,_)=>{if(busy)return;busy=true;b.IsEnabled=false;try{await run();}catch(OperationCanceledException){}catch(Exception ex){status.Text=ex.Message;}finally{busy=false;if(IsVisible)b.IsEnabled=enabled;}};return b;}
 internal async Task Reload(){try{basis=await service.Workflow(chapter.ProjectId,chapter.DocumentId,stop.Token);requests=await service.WorkflowRequests(chapter.ProjectId,chapter.DocumentId,stop.Token);people=basis.Capabilities.Administer?await service.WorkflowEditors(chapter.ProjectId,stop.Token):[];if(status.Text.StartsWith("Consultando"))status.Text="Permisos y solicitudes actualizados.";Render();}catch(Exception ex){body.Children.Clear();body.Children.Add(status);status.Text=ex.Message;body.Children.Add(Button("Reintentar",Reload));}}
 async Task Send(string action,WorkflowMutation command){if(pending!=null&&pending.RequestId!=command.RequestId){status.Text="Confirma o actualiza la operación pendiente antes de crear otra.";return;}try{
  if(pending==null&&(action is "approve" or "transition")&&command.Stage=="final"&&basis!=null&&
     !await DeliveryReviewWindow.Confirm(this,service,chapter,basis,stop.Token))return;
  pending=command;pendingAction=action;await service.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,action,command,stop.Token);pending=null;pendingAction=null;formReason="";formStage=null;formEditors=null;status.Text="Operación confirmada.";await Reload();}catch(Exception ex){status.Text=ex.Message;Render();}}
 void Render(){body.Children.Clear();body.Children.Add(ProductionWindow.Text(chapter.Title,26));body.Children.Add(ProductionWindow.Text($"{chapter.ProjectName} · Temporada {chapter.Season} · Capítulo {chapter.Episode}",12));body.Children.Add(status);if(basis==null)return;
  body.Children.Add(ProductionWindow.Text($"{basis.Workflow?.Label??"Sin incorporar"} · {basis.AccessLabel}",18));body.Children.Add(Button("Abrir y revisar el guion",()=>{open(chapter);return Task.CompletedTask;}));body.Children.Add(Button("Actualizar permisos y solicitudes",async()=>{await Reload();pending=null;pendingAction=null;Render();}));
  if(pending!=null&&pendingAction!=null){var command=pending;var action=pendingAction;body.Children.Add(Button("Reintentar la misma operación",()=>Send(action,command)));}
  if(basis.ProjectionPending)body.Children.Add(ProductionWindow.Text("La decisión está registrada; su confirmación todavía está pendiente.",13));
  if(basis.Workflow?.Stage=="final")body.Children.Add(Button("Entrega a producción · Word / PDF / Markdown",()=>{new ProductionDownloadWindow(service,chapter){Owner=this}.Show();return Task.CompletedTask;}));
  var target=new ComboBox{ItemsSource=WorkflowState.Stages.Select(WorkflowState.LabelFor).ToArray(),SelectedIndex=formStage??Math.Max(0,Array.IndexOf(WorkflowState.Stages,basis.Workflow?.Stage??"draft")),Margin=new Thickness(0,10,0,10)};
  target.SelectionChanged+=(_,_)=>formStage=target.SelectedIndex;var reason=new TextBox{Text=formReason,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=76,MaxLength=3000,Margin=new Thickness(0,8,0,10)};
  reason.TextChanged+=(_,_)=>formReason=reason.Text;if(basis.Capabilities.RequestChange||basis.Capabilities.Administer){body.Children.Add(ProductionWindow.Text("Etapa de destino",14));body.Children.Add(target);body.Children.Add(ProductionWindow.Text("Motivo de la solicitud o decisión",13));body.Children.Add(reason);}
  var assigned=new ListBox{SelectionMode=SelectionMode.Multiple,ItemsSource=people,DisplayMemberPath="Name",MaxHeight=170};
  if(basis.Capabilities.Administer){body.Children.Add(ProductionWindow.Text("Editores asignados a este capítulo",14));body.Children.Add(assigned);foreach(var person in people.Where(p=>(formEditors??basis.Workflow?.Editors.ToHashSet()??[]).Contains(p.Sub)))assigned.SelectedItems.Add(person);assigned.SelectionChanged+=(_,_)=>formEditors=assigned.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).ToHashSet();
   body.Children.Add(Button(basis.Managed?"Aplicar etapa y asignaciones":"Incorporar como Borrador",()=>{var selected=basis.Managed?WorkflowState.Stages[target.SelectedIndex]:"draft";return Send(basis.Managed?"transition":"enroll",WorkflowMutation.Create(basis,selected,assigned.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).ToArray(),reason.Text));}));}
  else if(basis.Capabilities.RequestChange)body.Children.Add(Button("Solicitar cambio de etapa",()=>{if(string.IsNullOrWhiteSpace(reason.Text)){status.Text="Escribe el motivo de tu solicitud.";return Task.CompletedTask;}return Send("request",WorkflowMutation.Create(basis,WorkflowState.Stages[target.SelectedIndex],reason:reason.Text));},basis.Managed));
  body.Children.Add(ProductionWindow.Text("Solicitudes e historial de decisiones",19));
  foreach(var request in requests){var card=new StackPanel();card.Children.Add(ProductionWindow.Text($"{request.ActorName??"Colaborador"} · {WorkflowState.LabelFor(request.Target)} · {ProductionWindow.RequestStatus(request.Status)}",15));card.Children.Add(ProductionWindow.Text(request.Reason));if(request.Decision!=null)card.Children.Add(ProductionWindow.Text("Decisión: "+request.Decision,13));
   if(request.Status=="pending"){
    var current=request.Version==basis.Version&&request.Revision==basis.Revision&&request.Hash==basis.Hash;
    if(!current)card.Children.Add(ProductionWindow.Text("El capítulo cambió desde esta solicitud. Revisa el texto actual; puedes rechazarla o decidir una etapa directamente.",12));
    if(basis.Capabilities.Administer){card.Children.Add(Button("Aprobar solicitud",()=>Send("approve",WorkflowMutation.Create(basis,request.Target,assigned.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).ToArray(),request:request.Id)),current));card.Children.Add(Button("Rechazar con motivo",()=>{if(string.IsNullOrWhiteSpace(reason.Text)){status.Text="Escribe el motivo del rechazo.";return Task.CompletedTask;}return Send("reject",WorkflowMutation.Create(basis,reason:reason.Text,request:request.Id));}));}
    if(request.Actor==service.UserSub)card.Children.Add(Button("Cancelar mi solicitud",()=>Send("cancel",WorkflowMutation.Create(basis,request:request.Id))));
   }body.Children.Add(ProductionWindow.Card(card));
  }
  if(basis.Capabilities.Administer)body.Children.Add(Button("Consultar auditoría",async()=>{var events=await service.WorkflowEvents(chapter.ProjectId,chapter.DocumentId,stop.Token);var history=new Window{Owner=this,Title="Auditoría de etapas",Width=650,Height=580,Content=new ScrollViewer{Content=ProductionWindow.Text(string.Join("\n\n",events.EnumerateArray().Select(e=>$"{DateTimeOffset.FromUnixTimeMilliseconds(e.GetProperty("at").GetInt64()).LocalDateTime:g} · {WorkflowMessages.EventLabel(e.GetProperty("kind").GetString())} · {(e.TryGetProperty("actorName",out var name)?name.GetString():"Administración del estudio")}")),14),Margin=new Thickness(24)}};WindowTheme.Apply(history);history.Show();}));
 }
}
