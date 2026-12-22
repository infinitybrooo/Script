using static CheatGuys.Script.ChapterUi;
using System.Windows.Markup;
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
 readonly ComboBox season=new(){MinWidth=130,Margin=new Thickness(0,0,10,0)};readonly ComboBox stage=new(){MinWidth=150,Margin=new Thickness(0,0,10,0)};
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
 readonly IWorkflowService service;readonly WorkflowChapter chapter;readonly Action<WorkflowChapter> open;readonly TextBlock status=ProductionWindow.Text("Consultando permisos…",13);readonly CancellationTokenSource stop=new();
 WorkflowSnapshot? basis;List<WorkflowRequest> requests=[];List<WorkflowPerson> people=[];readonly Dictionary<string,string> knownNames=[];WorkflowMutation? pending;string? pendingAction;bool busy;string formReason="";int? formStage;HashSet<string>? formEditors;internal Func<string,bool> Confirm;
 internal WorkflowDetailWindow(IWorkflowService service,WorkflowChapter chapter,Action<WorkflowChapter> open){this.service=service;this.chapter=chapter;this.open=open;Confirm=text=>StudioDialog.Show(this,text,"Etapa y permisos",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;Title=chapter.Title+" · Etapa y permisos";Width=1100;Height=860;MinWidth=550;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);Content=Space(ProductionWindow.Text("Consultando permisos…"),24,24);Closed+=(_,_)=>stop.Cancel();}
 Button Button(string label,Func<Task> run,bool enabled=true){var b=Btn(label,label=="Aprobar solicitud",label is "Abrir y revisar el guion" or "Actualizar permisos y solicitudes" or "Consultar auditoría");if(label is "Aprobar solicitud" or "Aplicar etapa y asignaciones")
    {
        var approve=label=="Aprobar solicitud";
        b.Content=Row(LibraryIcons.Draw(approve?"Final":"Aplicar",18,approve?"OnAccent":"Ink"),Space(Label(label,15,approve?"OnAccent":"Ink",true),8));
        System.Windows.Automation.AutomationProperties.SetName(b,label);
    }
    b.IsEnabled=enabled;b.Click+=async(_,_)=>{if(busy)return;busy=true;b.IsEnabled=false;try{await run();}catch(OperationCanceledException){}catch(Exception ex){status.Text=ex.Message;}finally{busy=false;if(IsVisible)b.IsEnabled=enabled;}};return b;}
 internal async Task Reload(){try{basis=await service.Workflow(chapter.ProjectId,chapter.DocumentId,stop.Token);requests=await service.WorkflowRequests(chapter.ProjectId,chapter.DocumentId,stop.Token);people=basis.Capabilities.Administer?await service.WorkflowEditors(chapter.ProjectId,stop.Token):[];foreach(var person in people)if(!string.IsNullOrWhiteSpace(person.Name))knownNames[person.Sub]=person.Name;foreach(var item in requests)if(!string.IsNullOrWhiteSpace(item.ActorName))knownNames[item.Actor]=item.ActorName;if(status.Text.StartsWith("Consultando"))status.Text="";Render();}catch(Exception ex){status.Text=ex.Message;Content=Scroll(Space(Stack(ProductionWindow.Text(ex.Message),Button("Reintentar",Reload)),24,24,24,24));}}
 async Task Send(string action,WorkflowMutation command){if(pending!=null&&pending.RequestId!=command.RequestId){status.Text="Confirma o actualiza la operación pendiente antes de crear otra.";return;}try{
  if(pending==null&&(action is "approve" or "transition")&&command.Stage=="final"&&basis!=null&&
     !await DeliveryReviewWindow.Confirm(this,service,chapter,basis,stop.Token))return;
  pending=command;pendingAction=action;await service.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,action,command,stop.Token);pending=null;pendingAction=null;formReason="";formStage=null;formEditors=null;status.Text="Operación confirmada.";await Reload();}catch(Exception ex){status.Text=ex.Message;Render();}}
 internal void Render(WorkflowSnapshot snapshot,List<WorkflowRequest> history,List<WorkflowPerson> team)
 {
    status.Text="";basis=snapshot;requests=history;people=team;Render();
 }
 void Render()
 {
    if(basis==null)return;
    var admin=basis.Capabilities.Administer;
    var currentStage=basis.Workflow?.Stage??"draft";
    var selectedStage=formStage??Math.Max(0,Array.IndexOf(WorkflowState.Stages,currentStage));
    var savedEditors=(basis.Workflow?.Editors??[]).ToArray();
    var markedEditors=formEditors??savedEditors.ToHashSet();
    var options=new EditorAssignments(people,savedEditors,markedEditors,knownNames).Options;
    var assigned=EditorList(options);
    foreach(var person in options.Where(p=>markedEditors.Contains(p.Sub)))assigned.SelectedItems.Add(person);
    var reason=new TextBox{Text=formReason,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=68,MaxLength=3000,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    var motive=Space(Stack(Label("Motivo de la solicitud o decisión",13,"Muted"),reason),top:6);
    var indicator=Row();
    var apply=Button(basis.Managed?"Aplicar etapa y asignaciones":"Incorporar como Borrador",()=>{var selected=basis.Managed?WorkflowState.Stages[selectedStage]:"draft";var chosen=assigned.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).ToArray();if(basis.Managed&&pending!=null){status.Text="Confirma o actualiza la operación pendiente antes de crear otra.";return Task.CompletedTask;}if(basis.Managed&&!Confirm(new EditorAssignments(people,savedEditors,chosen).ApplyConfirmation(basis.Workflow?.Stage,selected)))return Task.CompletedTask;return Send(basis.Managed?"transition":"enroll",WorkflowMutation.Create(basis,selected,chosen,reason.Text));});
    var stages=new WrapPanel();
    void Update()
    {
        var changed=WorkflowState.Stages[selectedStage]!=currentStage;
        var dirty=!basis.Managed||changed||!markedEditors.SetEquals(savedEditors);
        apply.IsEnabled=!basis.Managed||dirty;
        indicator.Children.Clear();
        indicator.Children.Add(LibraryIcons.Draw(dirty?"Borrador":"Marca",16,"Muted"));
        indicator.Children.Add(Space(Label(dirty?"Cambios sin aplicar":"Todo aplicado",15,"Muted"),8));
        motive.Visibility=changed||!admin||formReason.Length>0?Visibility.Visible:Visibility.Collapsed;
        foreach(Button b in stages.Children)
        {
            var chosen=(int)b.Tag==selectedStage;
            b.Background=chosen?ExteriorUi.Brush("Selected"):Brushes.Transparent;
            b.BorderBrush=ExteriorUi.Brush(chosen?"Accent":"Control");
        }
    }
    assigned.SelectionChanged+=(_,_)=>{formEditors=markedEditors=assigned.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).ToHashSet();Update();};
    reason.TextChanged+=(_,_)=>formReason=reason.Text;
    var phase=basis.Workflow?.Label??"Sin incorporar";
    var badge=Box(Row(LibraryIcons.Draw(basis.Managed?phase:"Borrador",14,"Muted"),Space(Label(phase,13,"Muted",true),6)),"Raised","Raised",14);
    badge.Padding=new Thickness(9,4,9,4);
    var chapterCard=Stack(Label("Capítulo seleccionado",13,"Muted"),Space(Label($"T{chapter.Season} · {EpisodeCode(chapter.Episode)} {chapter.Title}",20),top:5),
        Space(Row(Label("Etapa actual",13,"Muted"),Space(badge,10)),top:12));
    chapterCard.ToolTip=basis.AccessLabel;
    if(admin||basis.Capabilities.RequestChange)
    {
        chapterCard.Children.Add(Space(Label("Pasar a la etapa",13,"Muted"),top:18,bottom:8));
        foreach(var key in new[]{"draft","preliminary","review","final"})
        {
            var index=Array.IndexOf(WorkflowState.Stages,key);
            var b=Btn(WorkflowState.LabelFor(key)+(key==currentStage&&basis.Managed?" · actual":""),radius:22);
            b.Tag=index;b.FontSize=14;b.IsEnabled=basis.Managed;
            if(key==currentStage&&basis.Managed)b.Content=Row(LibraryIcons.Draw("Marca",14,"Ink"),Space(Label((string)b.Content,14,"Ink",true),6));
            b.Click+=(_,_)=>{formStage=selectedStage=index;Update();};
            stages.Children.Add(Space(b,right:8,bottom:8));
        }
        chapterCard.Children.Add(stages);chapterCard.Children.Add(motive);
        if(!admin)chapterCard.Children.Add(Button("Solicitar cambio de etapa",()=>{if(string.IsNullOrWhiteSpace(reason.Text)){status.Text="Escribe el motivo de tu solicitud.";return Task.CompletedTask;}return Send("request",WorkflowMutation.Create(basis,WorkflowState.Stages[selectedStage],reason:reason.Text));},basis.Managed));
    }
    Update();
    var history=Stack();
    var count=requests.Count(r=>r.Status=="pending");
    history.Children.Add(Label(count==1?"Solicitud pendiente":count>1?"Solicitudes pendientes":"Historial de decisiones",20));
    foreach(var request in requests.OrderByDescending(r=>r.Status=="pending"))
    {
        var card=Space(Stack(),top:10);
        var isPending=request.Status=="pending";
        var actor=request.ActorName??"Colaborador";
        var stage=WorkflowState.LabelFor(request.Target);
        card.Children.Add(Place(Space(LibraryIcons.Draw("Persona",17,isPending?"Pending":"Muted"),right:8),System.Windows.Controls.Dock.Left,
            Label(isPending?$"{actor} pide pasar a {stage}":$"{actor} · {stage} · {ProductionWindow.RequestStatus(request.Status)}",16)));
        card.Children.Add(Space(Label($"Motivo · {DateTimeOffset.FromUnixTimeMilliseconds(request.At).LocalDateTime:dd/MM/yyyy HH:mm}",13,"Muted"),top:5,bottom:4));
        var quote=Label("«"+request.Reason+"»");quote.LineHeight=22;card.Children.Add(quote);
        if(request.Decision!=null)card.Children.Add(Label("Decisión: "+request.Decision,13));
        if(isPending)
        {
    var current=request.Version==basis.Version&&request.Revision==basis.Revision&&request.Hash==basis.Hash;
    if(!current)card.Children.Add(ProductionWindow.Text("El capítulo cambió desde esta solicitud. Revisa el texto actual; puedes rechazarla o decidir una etapa directamente.",12));
            var actions=new WrapPanel();
            if(admin)card.Children.Add(Space(Label("Aprobar cambia solo la etapa. Los editores ya guardados se conservan.",13,"Muted"),top:14,bottom:10));
    if(basis.Capabilities.Administer){actions.Children.Add(Button("Aprobar solicitud",()=>{if(pending!=null){status.Text="Confirma o actualiza la operación pendiente antes de crear otra.";return Task.CompletedTask;}var plan=new EditorAssignments(people,savedEditors,assigned.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub),knownNames);if(!Confirm(plan.ApprovalConfirmation(request.Target)))return Task.CompletedTask;return Send("approve",WorkflowMutation.Create(basis,request.Target,plan.ApprovalEditors,request:request.Id));},current));actions.Children.Add(Button("Rechazar con motivo",()=>{if(string.IsNullOrWhiteSpace(reason.Text)){motive.Visibility=Visibility.Visible;reason.Focus();status.Text="Escribe el motivo del rechazo.";return Task.CompletedTask;}return Send("reject",WorkflowMutation.Create(basis,reason:reason.Text,request:request.Id));}));}
    if(request.Actor==service.UserSub)actions.Children.Add(Button("Cancelar mi solicitud",()=>Send("cancel",WorkflowMutation.Create(basis,request:request.Id))));
            foreach(Button b in actions.Children)b.Margin=new Thickness(0,0,8,6);
            card.Children.Add(actions);
        }
        history.Children.Add(card);
    }
    if(requests.Count==0)history.Children.Add(Label("Sin solicitudes",14,"Muted"));
  if(basis.Capabilities.Administer)history.Children.Add(Button("Consultar auditoría",async()=>{var events=await service.WorkflowEvents(chapter.ProjectId,chapter.DocumentId,stop.Token);var history=new Window{Owner=this,Title="Auditoría de etapas",Width=650,Height=580,Content=new ScrollViewer{Content=ProductionWindow.Text(string.Join("\n\n",events.EnumerateArray().Select(e=>$"{DateTimeOffset.FromUnixTimeMilliseconds(e.GetProperty("at").GetInt64()).LocalDateTime:g} · {WorkflowMessages.EventLabel(e.GetProperty("kind").GetString())} · {(e.TryGetProperty("actorName",out var name)?name.GetString():"Administración del estudio")}")),14),Margin=new Thickness(24)}};WindowTheme.Apply(history);history.Show();}));
    var top=Box(Scroll(chapterCard));top.MaxHeight=435;top.Padding=new Thickness(18,16,18,8);
    var left=Place(Space(top,bottom:12),System.Windows.Controls.Dock.Top,Box(Scroll(history),padding:18));
    var footer=Place(apply,System.Windows.Controls.Dock.Right,indicator);
    var rule=new Border{Child=footer,BorderThickness=new Thickness(0,1,0,0),BorderBrush=ExteriorUi.Brush("Line"),Padding=new Thickness(0,12,0,0)};
    var intro=Stack(Label("Editores asignados",20),Space(Label("Quienes pueden editar este capítulo. Las personas con el mismo nombre se distinguen por su cuenta.",14,"Muted"),top:4,bottom:13));
    var right=Box(Place(rule,System.Windows.Controls.Dock.Bottom,Place(intro,System.Windows.Controls.Dock.Top,assigned)),padding:18);
    var controls=new WrapPanel{VerticalAlignment=VerticalAlignment.Bottom};
    controls.Children.Add(Button("Abrir y revisar el guion",()=>{open(chapter);return Task.CompletedTask;}));controls.Children.Add(Button("Actualizar permisos y solicitudes",async()=>{await Reload();pending=null;pendingAction=null;Render();}));
    var flag=Box(Row(LibraryIcons.Draw("Solicitud",16,"Ink"),Space(Label(count==1?"1 solicitud":$"{count} solicitudes",14,"Ink",true),8)),"AppBackground","Control",16);
    flag.Padding=new Thickness(12,6,12,6);controls.Children.Add(flag);
    var heading=Stack(Label(chapter.ProjectName,13,"Muted"),Label("Gestión de etapas",28));
    var headingRow=Place(controls,System.Windows.Controls.Dock.Right,heading);
    headingRow.SizeChanged+=(_,e)=>DockPanel.SetDock(controls,e.NewSize.Width<860?System.Windows.Controls.Dock.Bottom:System.Windows.Controls.Dock.Right);
    var header=Stack(headingRow);
    var feedback=Label(status.Text,13,"Muted");
    feedback.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Text"){Source=status});
    HideEmpty(feedback);
    header.Children.Add(feedback);
  if(basis.Workflow?.Stage=="final")header.Children.Add(Button("Entrega a producción · Word / PDF / Markdown",()=>{new ProductionDownloadWindow(service,chapter){Owner=this}.Show();return Task.CompletedTask;}));
  if(pending!=null&&pendingAction!=null){var command=pending;var action=pendingAction;header.Children.Add(Button("Reintentar la misma operación",()=>Send(action,command)));}
  if(basis.ProjectionPending)header.Children.Add(ProductionWindow.Text("La decisión está registrada; su confirmación todavía está pendiente.",13));
    if(!admin)header.Children.Add(Label(basis.AccessLabel,13,"Muted"));
    Content=Page(Place(Space(new ScrollViewer{Content=header,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=210},bottom:12),System.Windows.Controls.Dock.Top,admin?Pair(left,right,440,970,660):left),460,700,970,admin?1250:820);
 }
 ListBox EditorList(WorkflowPerson[] options)
 {
    var list=new ListBox{SelectionMode=SelectionMode.Multiple,ItemsSource=options,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0)};
    ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
    var style=new Style(typeof(ListBoxItem));
    style.Setters.Add(new Setter(TemplateProperty,XamlReader.Parse("""
    <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ListBoxItem">
      <Border x:Name="Frame" CornerRadius="8" Background="{DynamicResource Raised}" BorderBrush="{DynamicResource Line}" BorderThickness="1" MinHeight="44" Padding="12,8" Margin="0,0,0,6">
        <Grid>
          <Border x:Name="Tint" Margin="-12,-8" CornerRadius="7" Background="{DynamicResource Pending}" Opacity="0.1" Visibility="Collapsed"/>
        <DockPanel>
          <Border x:Name="Tick" Width="20" Height="20" CornerRadius="4" BorderBrush="{DynamicResource Control}" BorderThickness="1" Margin="0,0,12,0">
            <Path x:Name="Mark" Visibility="Hidden" Stroke="{DynamicResource OnAccent}" StrokeThickness="2" Data="M4 9 L8 13 L15 5"/>
          </Border>
          <StackPanel VerticalAlignment="Center">
            <TextBlock Text="{Binding Name}" TextWrapping="Wrap" FontSize="15" FontWeight="Medium" Foreground="{DynamicResource Ink}"/>
            <DockPanel x:Name="Warning" Visibility="Collapsed" Margin="0,2,0,0">
              <Viewbox Width="14" Height="14" Margin="0,0,6,0" VerticalAlignment="Center">
                <Canvas Width="24" Height="24"><Path Stroke="{DynamicResource Pending}" StrokeThickness="1.75" StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round" Data="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2 M5 7a4 4 0 1 0 8 0a4 4 0 1 0-8 0 M17 8l5 5 M22 8l-5 5"/></Canvas>
              </Viewbox>
              <TextBlock x:Name="Note" TextWrapping="Wrap" FontSize="13" Foreground="{DynamicResource Pending}" Text="Ya no figura entre los editores disponibles."/>
            </DockPanel>
          </StackPanel>
        </DockPanel>
        </Grid>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsSelected" Value="True">
          <Setter TargetName="Tick" Property="Background" Value="{DynamicResource Accent}"/>
          <Setter TargetName="Tick" Property="BorderBrush" Value="{DynamicResource Accent}"/>
          <Setter TargetName="Mark" Property="Visibility" Value="Visible"/>
          <Setter TargetName="Frame" Property="Background" Value="{DynamicResource Selected}"/>
        </Trigger>
        <Trigger Property="Tag" Value="missing">
          <Setter TargetName="Frame" Property="BorderBrush" Value="{DynamicResource Pending}"/>
          <Setter TargetName="Warning" Property="Visibility" Value="Visible"/>
          <Setter TargetName="Tint" Property="Visibility" Value="Visible"/>
          <Setter TargetName="Frame" Property="Background" Value="{DynamicResource Surface}"/>
        </Trigger>
        <MultiTrigger>
          <MultiTrigger.Conditions><Condition Property="Tag" Value="missing"/><Condition Property="IsSelected" Value="True"/></MultiTrigger.Conditions>
          <Setter TargetName="Note" Property="Text" Value="Ya no figura entre los editores disponibles. Sigue asignada hasta que la quites."/>
        </MultiTrigger>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Frame" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
        <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Frame" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate>
    """)));
    foreach(var option in options.Where(o=>people.All(p=>p.Sub!=o.Sub)))
    {
        var trigger=new DataTrigger{Binding=new System.Windows.Data.Binding("Sub"),Value=option.Sub};
        trigger.Setters.Add(new Setter(TagProperty,"missing"));style.Triggers.Add(trigger);
    }
    list.ItemContainerStyle=style;
    return list;
 }
}
