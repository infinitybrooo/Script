using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 IWorkflowService? workflowServiceOverride=null;
 IWorkflowService WorkflowService=>workflowServiceOverride??api;

 record BoardRow(WorkflowChapter? Chapter,WorkflowRequest? Request,bool Pending,string Group="",bool Inbox=false)
 {
  public string Stage=>Chapter?.Stage is {} stage?WorkflowState.LabelFor(stage):"Sin incorporar";
  public string? Who=>Inbox && Request is {} request
      ?$"{request.ActorName??"Colaborador"} · pide {WorkflowState.LabelFor(request.Target)} · {WorkflowRequestLabel(request.Status)}":null;
  public string Description=>Chapter==null?Group:ChapterCode(Chapter)+", "+Chapter.Title+", etapa "+Stage
      +(Who==null?"":", "+Who)+(Pending?", solicitud pendiente":"");
 }
 static string ChapterCode(WorkflowChapter c)=>$"T{c.Season} · "+(string.IsNullOrWhiteSpace(c.Episode)?"sin número":"E"+c.Episode);
 static string WorkflowRequestLabel(string status)=>status switch{"pending"=>"Pendiente","approved"=>"Aprobada","rejected"=>"Rechazada","canceled"=>"Cancelada",_=>"Superada"};

 static View ChapterHeading(WorkflowChapter chapter)
 {
  var code=new Span{Text=ChapterCode(chapter)+" ",FontFamily="InstrumentSansSemiBold",FontSize=16};code.SetDynamicResource(Span.TextColorProperty,"ibs.Accent");
  var name=new Span{Text=chapter.Title,FontFamily="InstrumentSansSemiBold",FontSize=16};name.SetDynamicResource(Span.TextColorProperty,"ibs.Ink");
  return new Label{FormattedText=new FormattedString{Spans={code,name}},LineBreakMode=LineBreakMode.WordWrap};
 }

 static View StageChange(string? from,string target,bool strong=false)
 {
  var row=new HorizontalStackLayout{Spacing=8};
  row.Add(StudioKit.Stage(from==null?"Sin incorporar":WorkflowState.LabelFor(from)));
  row.Add(StudioKit.Icon("ui_arrow_right",18,"Muted"));
  row.Add(StudioKit.Stage(WorkflowState.LabelFor(target),strong));
  return row;
 }

 Button PageCommand(string text,string? icon,ActionLook look,Func<Task> run)
 {
  var button=StudioKit.Action(text,icon,look);
  button.Clicked+=async(_,_)=>{if(!button.IsEnabled)return;button.IsEnabled=false;try{await Run(run);}finally{button.IsEnabled=true;}};return button;
 }

 static Border Footer(View content)=>new Border{Content=content,StrokeThickness=1,Padding=new Thickness(16,12,16,16),Margin=new Thickness(-1,0,-1,-1)}
  .Paint(VisualElement.BackgroundColorProperty,"Surface").Paint(Border.StrokeProperty,"Line");

 async Task ProductionPage(){
  if(!api.HasSession&&workflowServiceOverride==null){await Account();return;}
  var data=CurrentHome();var page=OutsidePage((data==null?null:HomeProject(data)?.Name)??"Inicio");
  var header=new VerticalStackLayout{Padding=new Thickness(16,0,16,4),Spacing=8};
  var titles=new VerticalStackLayout{Spacing=4,Margin=new Thickness(0,0,0,2)};var title=StudioKit.Text("Gestión de etapas",28,"Ink",600);SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);
  var message=StudioKit.Text("Consultando producción…",14,"Muted");titles.Add(title);titles.Add(message);header.Add(titles);
  var search=new Entry{Placeholder="Buscar capítulo o producción",ReturnType=ReturnType.Search};SemanticProperties.SetDescription(search,"Buscar capítulo o producción");header.Add(StudioKit.Search(search));
  var filters=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};header.Add(filters);
  var tabs=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=3};header.Add(StudioKit.Box(tabs,"Surface","Control",10,new Thickness(3)));
  var list=new CollectionView{SelectionMode=SelectionMode.None,ItemSizingStrategy=ItemSizingStrategy.MeasureAllItems,Margin=new Thickness(16,0),
   EmptyView=new ContentView{Padding=new Thickness(0,16)}};
  var emptyText=StudioKit.Text("No hay capítulos con estos filtros.",15);emptyText.HorizontalTextAlignment=TextAlignment.Center;
  ((ContentView)list.EmptyView).Content=StudioKit.Box(emptyText,padding:new Thickness(16,20));
  var detailHost=new ContentView();var master=StudioKit.HeaderAndList(header,list);
  bool inbox=false;List<WorkflowChapter> chapters=[];List<WorkflowInboxItem> requests=[];
  WorkflowProject[] projects=[];string? project=null;string stage="Todas";int season=0;
  Func<Task> load=()=>Task.CompletedTask;

  async Task Select(WorkflowChapter chapter,WorkflowRequest? request){
   if(page.Width>=840){detailHost.Content=await WorkflowDetails(chapter,load);return;}
   if(request?.Status=="pending")await RequestPreview(chapter,request,load);else await WorkflowDetailPage(chapter,load);
  }
  list.ItemTemplate=new DataTemplate(()=>{
   var host=new ContentView();
   var group=StudioKit.Text("",12,"Muted",700);
   group.Margin=new Thickness(4,12,4,4);
   SemanticProperties.SetHeadingLevel(group,SemanticHeadingLevel.Level2);
   var text=new VerticalStackLayout{Spacing=4};
   var who=StudioKit.Text("",12,"Muted");
   var pending=StudioKit.Pill("Solicitud pendiente","ui_pending","Pending","PendingWash",true);
   var badge=new ContentView();
   string? previousStage=null;
   Label? heading=null;
   var item=StudioKit.ListRow(text,badge,80,"",()=>
       host.BindingContext is BoardRow {Chapter:{} chapter} row?Run(()=>Select(chapter,row.Request)):Task.CompletedTask,
       nameof(BoardRow.Description));
   host.BindingContextChanged+=(_,_)=>{
    if(host.BindingContext is not BoardRow row)return;
    if(row.Chapter is not{} chapter){group.Text=row.Group;host.Content=group;return;}
    if(heading==null){
     heading=(Label)ChapterHeading(chapter);
     text.Add(heading);text.Add(who);text.Add(pending);
    }else{
     heading.FormattedText!.Spans[0].Text=ChapterCode(chapter)+" ";
     heading.FormattedText.Spans[1].Text=chapter.Title;
    }
    who.Text=row.Who;
    who.IsVisible=row.Who!=null;
    pending.IsVisible=row.Pending;
    if(previousStage!=row.Stage){previousStage=row.Stage;badge.Content=StudioKit.Stage(row.Stage);}
    host.Content=item;
   };
   return host;
  });

  View FilterChip(string name,string value,bool active,Func<Task> choose){
   var shown=StudioKit.Text(value,14,"Ink",600);shown.MaxLines=2;
   var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=2};
   row.Add(new VerticalStackLayout{VerticalOptions=LayoutOptions.Center,Children={StudioKit.Text(name,11,"Muted",600),shown}});row.Add(StudioKit.Icon("ui_down",16),1);
   var box=StudioKit.Box(row,active?"Selected":"Raised",active?"Accent":"Control",8,new Thickness(8,4,4,4));box.MinimumHeightRequest=48;
   return StudioKit.Tap(box,name+": "+value+". Toca para cambiar",()=>Run(choose));
  }
  void Filters(){
   filters.Clear();
   var chosen=projects.FirstOrDefault(p=>p.Id==project);
   filters.Add(FilterChip("Proyecto",chosen?.Id==null?"Todos":chosen.Name,project!=null,async()=>{
    var names=ChoiceLabels.Unique(projects,p=>p.Name,p=>p.Id??"","producción");
    var i=await AskChoiceIndex("Proyecto de producción","Cancelar",null,names);if(i<0)return;project=projects[i].Id;season=0;
    detailHost.Content=StudioKit.Text("Elige un capítulo para consultar etapa y permisos.",15,"Muted");Render();}));
   filters.Add(FilterChip("Etapa",stage,stage!="Todas",async()=>{
    var choice=await AskChoice("Etapa","Cancelar",null,"Todas","Borrador","Preliminar","Revisión","Final","Sin incorporar");if(choice=="Cancelar")return;stage=choice;Render();}),1);
   filters.Add(FilterChip("Temporada",season==0?"Todas":"Temporada "+season,season!=0,async()=>{
    var numbers=chapters.Where(c=>project==null||c.ProjectId==project).Select(c=>c.Season).Distinct().Order().ToList();
    var i=await AskChoiceIndex("Temporada","Cancelar",null,["Todas",..numbers.Select(n=>"Temporada "+n)]);if(i<0)return;season=i==0?0:numbers[i-1];Render();}),2);
  }
  void Tabs(){
   tabs.Clear();
   for(var i=0;i<2;i++){
    var requestsTab=i==1;var on=inbox==requestsTab;var name=requestsTab?"Solicitudes":"Capítulos";
    var line=new HorizontalStackLayout{Spacing=6,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,MinimumHeightRequest=37};
    if(on)line.Add(StudioKit.Icon("ui_ok",16,"Accent"));var text=StudioKit.Text(name,15,on?"Accent":"Ink",on?700:500);text.VerticalOptions=LayoutOptions.Center;line.Add(text);
    var cell=new VerticalStackLayout{Children={line,new BoxView{HeightRequest=3}.Paint(BoxView.ColorProperty,on?"Accent":"Transparent")}};
    var box=new Border{Content=cell,StrokeThickness=0,Padding=0,StrokeShape=new RoundRectangle{CornerRadius=7}}.Paint(VisualElement.BackgroundColorProperty,on?"Selected":"Transparent");
    tabs.Add(StudioKit.Tap(box,name+(on?", seleccionada":""),()=>{inbox=requestsTab;Render();return Task.CompletedTask;}),i);
   }
  }
  void Render(bool controls=true){
   if(controls){Filters();Tabs();}
   var term=search.Text??"";
   bool Matches(WorkflowChapter c)=>(project==null||c.ProjectId==project)&&(c.Title+" "+c.ProjectName+" "+c.Episode).Contains(term,StringComparison.CurrentCultureIgnoreCase)
    &&(stage=="Todas"||(c.Stage==null?"Sin incorporar":WorkflowState.LabelFor(c.Stage))==stage)&&(season==0||c.Season==season);
   var waiting=requests.Where(r=>r.Request.Status=="pending").GroupBy(r=>r.Chapter.DocumentId).ToDictionary(g=>g.Key,g=>g.First().Request);
   var found=inbox
    ?requests.Where(r=>Matches(r.Chapter)).OrderByDescending(r=>r.Request.Status=="pending").Select(r=>new BoardRow(r.Chapter,r.Request,r.Request.Status=="pending",Inbox:true)).ToList()
    :chapters.Where(Matches).OrderBy(c=>c.Season).ThenBy(c=>int.TryParse(c.Episode,out var n)?n:int.MaxValue).ThenBy(c=>c.Title)
      .Select(c=>new BoardRow(c,waiting.GetValueOrDefault(c.DocumentId),waiting.ContainsKey(c.DocumentId))).ToList();
   var groups=found.GroupBy(r=>r.Chapter!.ProjectId).OrderBy(g=>g.First().Chapter!.ProjectName).ToList();
   // Con varias producciones se conserva el grupo de cada una.
   list.ItemsSource=groups.Count<2?found:groups.SelectMany(g=>g.Prepend(new BoardRow(null,null,false,g.First().Chapter!.ProjectName))).ToList();
   emptyText.Text=inbox?"No hay solicitudes con estos filtros.":"No hay capítulos con estos filtros.";
  }
  load=async()=>{try{chapters=await WorkflowService.Production();requests=await WorkflowService.ProductionRequests();projects=WorkflowProject.Choices(chapters);
    if(projects.All(p=>p.Id!=project))project=null;
    message.Text=ChoiceLabels.Count(chapters.Count,"capítulo","capítulos")+" · "+ChoiceLabels.Count(requests.Count(r=>r.Request.Status=="pending"),"solicitud pendiente","solicitudes pendientes");Render();}
   catch(Exception ex){message.Text=ex.Message+" · Tus copias locales se conservan.";}};
  StudioKit.FilterOnTyping(search,()=>Render(false));
  var refresh=new ImageButton{AutomationId="ibs_board_refresh",Source="ui_refresh.png",WidthRequest=48,HeightRequest=48,Padding=13,BackgroundColor=Colors.Transparent};
  SemanticProperties.SetDescription(refresh,"Actualizar");refresh.Clicked+=async(_,_)=>await Run(load);page.Action=refresh;
  var layout=new Grid{ColumnSpacing=18};layout.Add(master);
  page.SizeChanged+=(_,_)=>{var wide=page.Width>=840;layout.ColumnDefinitions.Clear();layout.ColumnDefinitions.Add(new(wide?new GridLength(390):GridLength.Star));
   if(wide){layout.ColumnDefinitions.Add(new(GridLength.Star));if(!layout.Contains(detailHost)){layout.Add(detailHost,1);detailHost.Content=StudioKit.Text("Elige un capítulo para consultar etapa y permisos.",15,"Muted");}}else if(layout.Contains(detailHost))layout.Remove(detailHost);};
  Render();page.Body=layout;await Navigation.PushAsync(page);await load();
 }

 async Task RequestPreview(WorkflowChapter chapter,WorkflowRequest request,Func<Task>? changed)
 {
  var page=OutsidePage("Gestión de etapas");
  var body=new VerticalStackLayout{Padding=new Thickness(16,0,16,12),Spacing=4};
  var title=StudioKit.Text("Solicitud pendiente",28,"Ink",600);SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);body.Add(title);
  body.Add(ChapterHeading(chapter));
  var card=new VerticalStackLayout{Spacing=4};
  card.Add(StudioKit.Text("Cambio de etapa pedido",12,"Muted",600));card.Add(StageChange(chapter.Stage,request.Target));
  var who=StudioKit.Text("Pedida por",12,"Muted",600);who.Margin=new Thickness(0,8,0,0);card.Add(who);card.Add(StudioKit.Text(request.ActorName??"Colaborador"));
  var note=StudioKit.Text("Nota",12,"Muted",600);note.Margin=new Thickness(0,8,0,0);card.Add(note);card.Add(StudioKit.Text(string.IsNullOrWhiteSpace(request.Reason)?"Sin nota":request.Reason));
  var box=StudioKit.Box(card,padding:new Thickness(16));box.Margin=new Thickness(0,12,0,8);body.Add(box);
  var info=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=6};info.Add(StudioKit.Icon("ui_info",16,"Info"));info.Add(StudioKit.Text("Aprobar cambia solo la etapa y conserva los editores.",13,"Muted"),1);body.Add(info);
  var review=PageCommand("Revisar solicitud","ui_file_check",ActionLook.Primary,async()=>{await WorkflowDetailPage(chapter,changed);Navigation.RemovePage(page);});
  var grid=new Grid{RowDefinitions={new(GridLength.Star),new(GridLength.Auto)}};grid.Add(new ScrollView{Content=body});grid.Add(Footer(review),0,1);
  page.Body=grid;await Navigation.PushAsync(page);
 }

 async Task WorkflowDetailPage(WorkflowChapter chapter,Func<Task>? changed=null){var page=OutsidePage("Gestión de etapas");page.Body=await WorkflowDetails(chapter,changed);await Navigation.PushAsync(page);}

 async Task<View> WorkflowDetails(WorkflowChapter chapter,Func<Task>? changed=null){
  var body=new VerticalStackLayout{Spacing=8,Padding=new Thickness(16,0,16,16)};var footer=new ContentView();var toast=new ContentView{IsVisible=false,Padding=new Thickness(16,0,16,8),VerticalOptions=LayoutOptions.End};
  var frame=new Grid{RowDefinitions={new(GridLength.Star),new(GridLength.Auto)}};frame.Add(new ScrollView{Content=body});frame.Add(toast);frame.Add(footer,0,1);
  var message=StudioKit.Text("",13,"Muted");WorkflowSnapshot? basis=null;List<WorkflowRequest> requests=[];List<WorkflowPerson> editors=[];Dictionary<string,string>? known=null;WorkflowMutation? pending=null;string? pendingAction=null;string formReason="";int? formStage=null;HashSet<string>? formEditors=null;bool approved=false;
  async Task Reload(){try{basis=await WorkflowService.Workflow(chapter.ProjectId,chapter.DocumentId);requests=await WorkflowService.WorkflowRequests(chapter.ProjectId,chapter.DocumentId);editors=basis.Capabilities.Administer?await WorkflowService.WorkflowEditors(chapter.ProjectId):[];known=null;if(basis.Capabilities.Administer&&workflowServiceOverride==null){try{known=(await api.Members(Guid.Parse(chapter.ProjectId))).GroupBy(m=>m.Sub).ToDictionary(g=>g.Key,g=>g.First().Name);}catch(Exception ex)when(ex is not OperationCanceledException||ex is TaskCanceledException){}}Render();}catch(Exception ex){message.Text=ex.Message;basis=null;Render();}}
  var deciding=false;
  // Un solo diálogo o envío de decisión a la vez, aunque se toque dos veces o cambie de botón.
  async Task Decide(Func<Task> work){if(deciding)return;deciding=true;try{await work();}finally{deciding=false;}}
  async Task Send(string action,WorkflowMutation command){if(pending!=null&&pending.RequestId!=command.RequestId){message.Text="Confirma o actualiza la operación pendiente antes de crear otra.";return;}try{
   if(pending==null&&(action is "approve" or "transition")&&command.Stage=="final"&&basis!=null&&
      !await ConfirmDeliveryReview(chapter,basis))return;
   pending=command;pendingAction=action;await WorkflowService.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,action,command);pending=null;pendingAction=null;formReason="";formStage=null;formEditors=null;message.Text=action=="approve"?"":"Operación confirmada.";approved=action=="approve";await Reload();if(approved)ShowApproved();if(workspace.Document?.Id.ToString()==chapter.DocumentId)await RefreshDocumentWorkflow();if(changed!=null)await changed();}catch(Exception ex){message.Text=ex.Message;Render();}}
  void ShowApproved(){
   var label=basis?.Workflow?.Label??"";var row=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=10};
   var mark=StudioKit.Icon("ui_final",20,"Success");mark.VerticalOptions=LayoutOptions.Start;row.Add(mark);
   row.Add(StudioKit.Lead("Solicitud aprobada.","Success",$"El capítulo pasó a {label} y los editores guardados siguen igual."),1);
   var close=new ImageButton{Source="ui_close.png",WidthRequest=48,HeightRequest=48,Padding=14,Margin=new Thickness(0,-10,-10,-10),BackgroundColor=Colors.Transparent,VerticalOptions=LayoutOptions.Start};
   SemanticProperties.SetDescription(close,"Cerrar aviso");close.Clicked+=(_,_)=>toast.IsVisible=false;row.Add(close,2);
   toast.Content=StudioKit.Box(row,"SuccessWash","Success");toast.IsVisible=true;
   SemanticScreenReader.Default.Announce("Solicitud aprobada. El capítulo pasó a "+label);
   // Con las animaciones del teléfono apagadas el aviso espera a que lo cierren.
   if(new Animation().IsEnabled)frame.Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(4),()=>toast.IsVisible=false);
  }
  async Task Approve(WorkflowRequest request){
   var read=basis!;var assigned=formEditors??[];var plan=new EditorAssignments(editors,read.Workflow?.Editors,assigned,known);var target=WorkflowState.LabelFor(request.Target);
   var sheet=new StudioDialog<bool>("¿Aprobar la solicitud?",ChapterCode(chapter)+" "+chapter.Title,false,sheet:true);sheet.Stack();
   var to=new VerticalStackLayout{Spacing=6,Children={StudioKit.Text("Etapa de destino",12,"Muted",600),StageChange(read.Workflow?.Stage,request.Target,true)}};sheet.Items.Add(to);
   var keep=new VerticalStackLayout{Spacing=4,Margin=new Thickness(0,6,0,0),Children={StudioKit.Text("Quién queda con edición",12,"Muted",600)}};
   var saved=plan.Options.Where(p=>plan.ApprovalEditors.Contains(p.Sub)).ToList();
   foreach(var person in saved){var row=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=8};row.Add(StudioKit.Icon("ui_ok",16,"Success"));row.Add(StudioKit.Text(person.Name+(editors.Any(e=>e.Sub==person.Sub)?"":" (marcada, sin acceso)")),1);keep.Add(row);}
   if(saved.Count==0)keep.Add(StudioKit.Text("Sin editores asignados"));
   keep.Add(StudioKit.Text("Aprobar cambia solo la etapa. Los editores guardados se conservan.",13,"Muted"));sheet.Items.Add(keep);
   if(plan.Added.Length>0||plan.Removed.Length>0)sheet.Items.Add(StudioKit.Banner("ui_warning","Pending",StudioKit.Text("Tienes cambios de editores sin aplicar; no se guardarán al aprobar.",14,"Pending",600)));
   var yes=StudioDialog<bool>.Command("Aprobar y pasar a "+target,"ui_ok",ActionLook.Primary);yes.Clicked+=async(_,_)=>await sheet.Finish(true);
   var no=StudioDialog<bool>.Command("Cancelar","ui_close",ActionLook.Outline);no.Clicked+=async(_,_)=>await sheet.Finish(false);sheet.Actions.Add(yes);sheet.Actions.Add(no);
   if(!await sheet.Show(Navigation))return;
   await Send("approve",WorkflowCommands.Approve(read,request,plan));
  }
  Task Reject(WorkflowRequest request)=>Decide(async()=>{
   if(string.IsNullOrWhiteSpace(formReason)){var written=await AskText("Rechazar solicitud","Escribe el motivo del rechazo.","Rechazar","Cancelar",maxLength:3000);if(written==null)return;if(string.IsNullOrWhiteSpace(written)){message.Text="Escribe el motivo del rechazo.";return;}formReason=written;}
   await Send("reject",WorkflowMutation.Create(basis!,reason:formReason,request:request.Id));});
  Label Section(string text){var label=StudioKit.Text(text,17,"Ink",600);label.Margin=new Thickness(0,14,0,0);SemanticProperties.SetHeadingLevel(label,SemanticHeadingLevel.Level2);return label;}

  void Render(){
   body.Clear();footer.Content=null;if(!approved)toast.IsVisible=false;
   var title=StudioKit.Text(chapter.Title,28,"Ink",600);SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);
   body.Add(new VerticalStackLayout{Children={StudioKit.Text(ChapterCode(chapter),14,"Accent",600),title}});
   if(basis==null){body.Add(message);body.Add(PageCommand("Reintentar","ui_retry",ActionLook.Secondary,Reload));return;}
   var state=new HorizontalStackLayout{Spacing=8,Margin=new Thickness(0,2,0,0)};var now=StudioKit.Text("Etapa actual",13,"Muted");now.VerticalOptions=LayoutOptions.Center;state.Add(now);state.Add(StudioKit.Stage(basis.Workflow?.Label??"Sin incorporar"));body.Add(state);
   if(message.Text.Length>0)body.Add(message);
   var waiting=requests.FirstOrDefault(r=>r.Status=="pending");
   bool Fresh(WorkflowRequest r)=>r.Version==basis.Version&&r.Revision==basis.Revision&&r.Hash==basis.Hash;
   if(waiting!=null){
    var text=new VerticalStackLayout{Spacing=4,Children={StudioKit.Lead("Solicitud pendiente.","Pending",$"{waiting.ActorName??"Colaborador"} pide pasar de {basis.Workflow?.Label??"Sin incorporar"} a {WorkflowState.LabelFor(waiting.Target)}.")}};
    if(!Fresh(waiting))text.Add(StudioKit.Text("El capítulo cambió desde esta solicitud. Revisa la versión actual antes de decidir.",13,"Pending",600));
    var banner=StudioKit.Banner("ui_pending","Pending",text);banner.Margin=new Thickness(0,4,0,0);body.Add(banner);
   }
   var assigned=formEditors??new HashSet<string>(basis.Workflow?.Editors??[]);formEditors=assigned;
   var saved=new HashSet<string>(basis.Workflow?.Editors??[]);
   if(basis.Capabilities.Administer){
    body.Add(Section("Editores asignados"));body.Add(StudioKit.Text("Marca quién puede editar o leer este capítulo.",13,"Muted"));
    var people=new VerticalStackLayout{Spacing=0};
    foreach(var person in new EditorAssignments(editors,basis.Workflow?.Editors,assigned,known).Options){
     var on=assigned.Contains(person.Sub);var available=editors.Any(e=>e.Sub==person.Sub);var changedMark=on!=saved.Contains(person.Sub);
     var detail=available?"Cuenta …"+(person.Sub.Length>4?person.Sub[^4..]:person.Sub)
      :person.Name.EndsWith("ya no es editor",StringComparison.Ordinal)?"Se conserva hasta que la quites":"Ya no está en el equipo; se conserva hasta que la quites";
     if(changedMark)detail+=" · cambio sin aplicar";
     var check=StudioKit.Box(on?StudioKit.Icon("ui_ok",18,"OnAccent"):new ContentView(),on?"Accent":"Transparent",on?"Accent":"Control",6,new Thickness(0));check.StrokeThickness=2;check.WidthRequest=check.HeightRequest=28;check.VerticalOptions=LayoutOptions.Center;
     var text=new VerticalStackLayout{VerticalOptions=LayoutOptions.Center,Children={StudioKit.Text(person.Name,15,"Ink",600),StudioKit.Text(detail,12,"Muted")}};
     if(!available){var pill=StudioKit.Pill("Sin acceso","ui_warning","Error",strong:true);pill.Margin=new Thickness(0,4,0,0);text.Add(pill);}
     var row=new Grid{ColumnDefinitions={new(new GridLength(3)),new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=12,MinimumHeightRequest=56,Padding=new Thickness(0,4,12,4)};
     row.Paint(VisualElement.BackgroundColorProperty,on?"Selected":"Surface");
     if(changedMark){var bar=new BoxView{Margin=new Thickness(0,-4)}.Paint(BoxView.ColorProperty,"Pending");row.Add(bar);}
     row.Add(check,1);row.Add(text,2);
     var sub=person.Sub;
     people.Add(StudioKit.Tap(row,person.Name+", "+detail+(on?", marcada":", sin marcar"),()=>{if(!assigned.Remove(sub))assigned.Add(sub);approved=false;Render();return Task.CompletedTask;}));
     people.Add(StudioKit.Divider());
    }
    body.Add(StudioKit.Box(people,padding:new Thickness(0)));
    if(basis.Managed&&!assigned.SetEquals(saved)){
     var box=new VerticalStackLayout{Spacing=10};
     var head=new HorizontalStackLayout{Spacing=8,Children={StudioKit.Icon("ui_draft",20,"Pending"),StudioKit.Text("Cambios sin aplicar",14,"Pending",700)}};box.Add(head);
     var pair=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};
     pair.Add(PageCommand("Aplicar editores",null,ActionLook.Secondary,()=>Decide(async()=>{var read=basis;var marks=assigned.ToArray();if(!await Confirm("Aplicar etapa y asignaciones",new EditorAssignments(editors,read.Workflow?.Editors,marks,known).ApplyConfirmation(read.Workflow?.Stage,read.Workflow!.Stage),"Aplicar","Cancelar"))return;await Send("transition",WorkflowMutation.Create(read,read.Workflow!.Stage,marks,formReason));})));
     pair.Add(PageCommand("Descartar",null,ActionLook.Outline,()=>{formEditors=null;Render();return Task.CompletedTask;}),1);box.Add(pair);
     body.Add(StudioKit.Box(box,"PendingWash","Pending"));
    }
   }
   var target=new StudioPicker(PickFilter){Title="Etapa de destino",ItemsSource=WorkflowState.Stages.Select(WorkflowState.LabelFor).ToList(),SelectedIndex=formStage??Math.Max(0,Array.IndexOf(WorkflowState.Stages,basis.Workflow?.Stage??"draft"))};
   target.SelectedIndexChanged+=(_,_)=>formStage=target.SelectedIndex;
   var reason=new Editor{Text=formReason,Placeholder="Motivo de solicitud o decisión",MinimumHeightRequest=88,AutoSize=EditorAutoSizeOption.TextChanges,MaxLength=3000};
   reason.TextChanged+=(_,_)=>formReason=reason.Text??"";
   if(basis.Capabilities.RequestChange||basis.Capabilities.Administer){
    body.Add(Section("Cambio de etapa"));body.Add(StudioKit.Text("Etapa de destino",12,"Muted",600));body.Add(target);body.Add(StudioKit.Box(StudioKit.Borderless(reason),"Surface","Control",8,new Thickness(8,2)));
   }
   if(basis.Capabilities.Administer)body.Add(PageCommand(basis.Managed?"Aplicar etapa y asignaciones":"Incorporar como Borrador",null,ActionLook.Secondary,()=>Decide(async()=>{var read=basis;var stage=read.Managed?WorkflowState.Stages[target.SelectedIndex]:"draft";var marks=assigned.ToArray();if(read.Managed&&!await Confirm("Aplicar etapa y asignaciones",new EditorAssignments(editors,read.Workflow?.Editors,marks,known).ApplyConfirmation(read.Workflow?.Stage,stage),"Aplicar","Cancelar"))return;await Send(read.Managed?"transition":"enroll",WorkflowMutation.Create(read,stage,marks,reason.Text));})));
   else if(basis.Capabilities.RequestChange&&basis.Managed)body.Add(PageCommand("Solicitar cambio",null,ActionLook.Primary,()=>{if(string.IsNullOrWhiteSpace(reason.Text)){message.Text="Escribe el motivo de tu solicitud.";Render();return Task.CompletedTask;}return Send("request",WorkflowMutation.Create(basis,WorkflowState.Stages[target.SelectedIndex],reason:reason.Text));}));
   body.Add(Section("Guion"));body.Add(StudioKit.Text(chapter.ProjectName+" · "+basis.AccessLabel,13,"Muted"));
   body.Add(PageCommand("Abrir y revisar guion","ui_draft",ActionLook.Secondary,async()=>{if(workflowServiceOverride!=null)return;var row=(await api.Documents(chapter.ProjectId)).Single(c=>c.Document_id==chapter.DocumentId);await OpenStudioDocument(row);}));
   body.Add(PageCommand("Actualizar permisos","ui_refresh",ActionLook.Outline,async()=>{await Reload();pending=null;pendingAction=null;message.Text="Permisos y solicitudes actualizados.";Render();}));
   if(pending!=null&&pendingAction!=null){var command=pending;var action=pendingAction;body.Add(PageCommand("Reintentar la misma operación","ui_retry",ActionLook.Secondary,()=>Send(action,command)));}
   if(basis.Workflow?.Stage=="final")body.Add(PageCommand("Entrega a producción","ui_file_check",ActionLook.Secondary,()=>ProductionDeliveryPage(chapter)));
   body.Add(Section("Solicitudes y decisiones"));
   if(requests.Count==0)body.Add(StudioKit.Text("Sin solicitudes registradas.",13,"Muted"));
   foreach(var request in requests){var card=new VerticalStackLayout{Spacing=8};card.Add(StudioKit.Text($"{request.ActorName??"Colaborador"} · {WorkflowState.LabelFor(request.Target)}",15,"Ink",600));card.Add(StudioKit.Text(WorkflowRequestLabel(request.Status),12,"Muted"));card.Add(StudioKit.Text(request.Reason,14));if(request.Decision!=null)card.Add(StudioKit.Text("Decisión: "+request.Decision,13,"Muted"));
    if(request.Status=="pending"){
     var current=Fresh(request);if(!current)card.Add(StudioKit.Text("El capítulo cambió desde esta solicitud. Revisa la versión actual antes de decidir.",12,"Pending"));
     // La primera pendiente se decide abajo; las demás, en su propia tarjeta.
     if(basis.Capabilities.Administer&&request!=waiting){if(current)card.Add(PageCommand("Aprobar solicitud","ui_final",ActionLook.Secondary,()=>Decide(()=>Approve(request))));card.Add(PageCommand("Rechazar con motivo","ui_close",ActionLook.Outline,()=>Reject(request)));}
     if(request.Actor==WorkflowService.UserSub)card.Add(PageCommand("Cancelar mi solicitud","ui_close",ActionLook.Outline,()=>Send("cancel",WorkflowMutation.Create(basis,request:request.Id))));
    }body.Add(StudioKit.Box(card));
   }
   if(basis.Capabilities.Administer&&waiting!=null){
    var pair=new Grid{ColumnDefinitions={new(GridLength.Star),new(new GridLength(1.4,GridUnitType.Star))},ColumnSpacing=8};
    var reject=PageCommand("Rechazar con motivo",null,ActionLook.Outline,()=>Reject(waiting));pair.Add(reject);
    if(Fresh(waiting))pair.Add(PageCommand("Aprobar solicitud","ui_final",ActionLook.Primary,()=>Decide(()=>Approve(waiting))),1);else Grid.SetColumnSpan(reject,2);
    footer.Content=Footer(pair);
   }else if(approved){
    var done=StudioKit.Action("Solicitud aprobada","ui_final",ActionLook.Outline);done.IsEnabled=false;
    done.Paint(Microsoft.Maui.Controls.Button.TextColorProperty,"Success").Paint(StudioPaint.TintProperty,"Success").Paint(Microsoft.Maui.Controls.Button.BorderColorProperty,"Success");footer.Content=Footer(done);
   }
  }
  await Reload();return frame;
 }
}
