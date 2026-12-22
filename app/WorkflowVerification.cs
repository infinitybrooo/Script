using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
using InfinityScript.Verification;
namespace CheatGuys.Script;
public partial class MainWindow
{
 async Task VerifyWorkflow(string folder)
 {
  Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool yes,string text){if(!yes)throw new IOException(text);checks.Add("PASS "+text);File.AppendAllText(Path.Combine(folder,"progress.txt"),"PASS "+text+"\n");}
  async Task Capture(Window window,string name){await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);await Task.Delay(150);window.UpdateLayout();var view=(FrameworkElement)VisualTreeHelper.GetChild(window,0);var bitmap=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);var background=new DrawingVisual();using(var draw=background.RenderOpen())draw.DrawRectangle(window.Background,null,new Rect(0,0,bitmap.PixelWidth,bitmap.PixelHeight));bitmap.Render(background);bitmap.Render(view);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(Path.Combine(folder,name+".png"));png.Save(output);}
  var opened=new List<Window>();try{
   var service=new WorkflowFixtureService();var rows=await service.Production();var chapter=rows[0];service.Role="editor";var basis=await service.Workflow(chapter.ProjectId,chapter.DocumentId);var command=WorkflowMutation.Create(basis,"review",reason:"Revisar continuidad antes de pasar a Preliminar.");await service.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,"request",command);await service.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,"request",command);Check((await service.ProductionRequests()).Count==1,"An identical request retry creates one pending item in the native service contract");
   var editor=new WorkflowDetailWindow(service,chapter,_=>{}){Owner=this};opened.Add(editor);editor.Show();await editor.Reload();await Capture(editor,"03-editor-solicitud");
   service.Role="administrator";var board=new ProductionWindow(service,_=>{}){Owner=this};opened.Add(board);board.Show();await Capture(board,"01-tablero-windows");
   IEnumerable<T> Controls<T>(DependencyObject parent) where T:DependencyObject
   {if(parent is T match)yield return match;foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())foreach(var item in Controls<T>(child))yield return item;}
   var picker=Controls<ComboBox>(board).Single(control=>System.Windows.Automation.AutomationProperties.GetName(control)=="Proyecto de producción");
   Check(picker.Items.Count==3,"El selector identifica ambos proyectos además de la vista conjunta");
   picker.SelectedItem=picker.Items.Cast<WorkflowProject>().Single(item=>item.Name.StartsWith("Órbita"));
   var visible=Controls<TextBlock>(board).Select(text=>text.Text).ToArray();
   Check(visible.Contains("La estación de ensayo")&&!visible.Contains(chapter.Title),"El filtro de proyecto deja solo los capítulos de la producción seleccionada");
   board.Width=760;board.Height=620;await Capture(board,"02-tablero-compacto");board.Close();editor.Close();
   var detail=new WorkflowDetailWindow(service,chapter,_=>{}){Owner=this};opened.Add(detail);detail.Show();await detail.Reload();await Capture(detail,"04-administracion-permisos");detail.Close();
   {
    // X-01: aprobar conserva los editores guardados; las marcas sin aplicar no se envían.
    var target=rows[4];service.Role="administrator";var rec=new RecordingWorkflow(service);
    var seed=await service.Workflow(target.ProjectId,target.DocumentId);
    await service.ChangeWorkflow(target.ProjectId,target.DocumentId,"transition",WorkflowMutation.Create(seed,"draft",["u-2000","gone-1"]));
    service.Role="editor";var asked=await service.Workflow(target.ProjectId,target.DocumentId);
    await service.ChangeWorkflow(target.ProjectId,target.DocumentId,"request",WorkflowMutation.Create(asked,"review",reason:"Pasar a Preliminar."));service.Role="administrator";
    async Task Settle(){for(var i=0;i<8;i++){await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);await Task.Delay(60);}}
    IEnumerable<T> Found<T>(DependencyObject parent) where T:DependencyObject
    {if(parent is T match)yield return match;foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())foreach(var item in Found<T>(child))yield return item;}
    var answers=new List<string>();var accept=false;
    async Task<ListBox> Editors(WorkflowDetailWindow w){w.Confirm=text=>{answers.Add(text);return accept;};w.Show();await w.Reload();await Settle();return Found<ListBox>(w).Single();}
    void Click(WorkflowDetailWindow w,string name)=>Found<Button>(w).First(x=>x.Content as string==name||System.Windows.Automation.AutomationProperties.GetName(x)==name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    var first=new WorkflowDetailWindow(rec,target,_=>{}){Owner=this};opened.Add(first);var marks=await Editors(first);
    var labels=marks.Items.Cast<WorkflowPerson>().Select(p=>p.Name).ToArray();
    Check(labels.Distinct().Count()==labels.Length&&labels.Any(n=>n.StartsWith("Cuenta no disponible"))&&labels.Count(n=>n.StartsWith("Ana"))==2,"Editors with the same name are told apart and an absent account stays listed");
    Check(marks.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).OrderBy(x=>x).SequenceEqual(["gone-1","u-2000"]),"Saved editors, including the absent one, appear marked");
    marks.SelectedItems.Clear();foreach(var person in marks.Items.Cast<WorkflowPerson>().Where(p=>p.Sub is "u-1000" or "u-3000"))marks.SelectedItems.Add(person);
    var before=rec.Commands.Count;accept=false;Click(first,"Aprobar solicitud");await Settle();
    Check(rec.Commands.Count==before&&answers.Count==1&&answers[0].Contains("Se conservan los editores")&&answers[0].Contains("Los cambios de editores sin aplicar no se guardarán."),"Cancelling the approval sends nothing and names who stays");
    Check(marks.SelectedItems.Cast<WorkflowPerson>().Select(p=>p.Sub).OrderBy(x=>x).SequenceEqual(["u-1000","u-3000"]),"Cancelling keeps the unapplied marks");
    accept=true;Click(first,"Aprobar solicitud");await Settle();
    var approve=rec.Commands.Skip(before).Single();
    Check(approve.Action=="approve"&&approve.Command.Stage=="review"&&approve.Command.Editors!.SequenceEqual(["u-2000","gone-1"]),"Approving sends only the saved editors, never the unapplied marks");
    first.Close();
    var applyWindow=new WorkflowDetailWindow(rec,target,_=>{}){Owner=this};opened.Add(applyWindow);marks=await Editors(applyWindow);
    marks.SelectedItems.Clear();foreach(var person in marks.Items.Cast<WorkflowPerson>().Where(p=>p.Sub is "u-1000" or "gone-1"))marks.SelectedItems.Add(person);
    answers.Clear();before=rec.Commands.Count;accept=false;Click(applyWindow,"Aplicar etapa y asignaciones");await Settle();
    Check(rec.Commands.Count==before&&answers.Count==1&&answers[0].Contains("cuenta …1000")&&answers[0].Contains("cuenta …2000"),"Applying between same-name people names each one and waits for confirmation");
    accept=true;Click(applyWindow,"Aplicar etapa y asignaciones");await Settle();
    var apply=rec.Commands.Skip(before).Single();
    Check(apply.Action=="transition"&&apply.Command.Editors!.OrderBy(x=>x).SequenceEqual(["gone-1","u-1000"]),"Apply stage and assignments is still the way to change editors");
    applyWindow.Close();
    // Rechazar con motivo y aprobar hacia Final, por la misma ventana.
    var other=rows[8];service.Role="editor";var s0=await service.Workflow(other.ProjectId,other.DocumentId);
    await service.ChangeWorkflow(other.ProjectId,other.DocumentId,"request",WorkflowMutation.Create(s0,"review",reason:"Primera solicitud."));service.Role="administrator";
    var denied=(await service.WorkflowRequests(other.ProjectId,other.DocumentId)).Single(r=>r.Status=="pending");
    var rejectWindow=new WorkflowDetailWindow(rec,other,_=>{}){Owner=this};opened.Add(rejectWindow);await Editors(rejectWindow);
    Found<TextBox>(rejectWindow).First().Text="Falta continuidad.";before=rec.Commands.Count;Click(rejectWindow,"Rechazar con motivo");await Settle();
    var rejected=rec.Commands.Skip(before).Single();
    Check(rejected.Action=="reject"&&rejected.Command.Request==denied.Id&&rejected.Command.Reason=="Falta continuidad."&&rejected.Command.Stage==null,"Rejecting with a reason sends reject for that request");
    rejectWindow.Close();
    service.Role="editor";var s1=await service.Workflow(other.ProjectId,other.DocumentId);
    await service.ChangeWorkflow(other.ProjectId,other.DocumentId,"request",WorkflowMutation.Create(s1,"final",reason:"Lista para entrega."));service.Role="administrator";
    var finalWindow=new WorkflowDetailWindow(rec,other,_=>{}){Owner=this};opened.Add(finalWindow);await Editors(finalWindow);accept=true;answers.Clear();
    async Task<bool> ApproveFinal(bool accepted){
     var dialogs=0;DeliveryReviewWindow? last=null;var run=Dispatcher.InvokeAsync(()=>Click(finalWindow,"Aprobar solicitud"));
     for(var i=0;i<60&&!run.Task.IsCompleted;i++){
      if(Application.Current.Windows.OfType<DeliveryReviewWindow>().FirstOrDefault() is {} review&&review!=last){last=review;dialogs++;
       var wanted=accepted?Found<Button>(review).FirstOrDefault(x=>x.Content is string s&&(s=="Continuar"||s.StartsWith("Confirmar pendientes"))):null;
       if(accepted&&wanted==null)return false;
       // Cerrar is the IsCancel button: a raised Click event never runs its OnClick, so cancelling sets the result as Esc does.
       if(wanted==null)review.DialogResult=false;else wanted.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
      await Task.Delay(50);}
     if(!run.Task.IsCompleted){foreach(var stuck in Application.Current.Windows.OfType<DeliveryReviewWindow>().ToList())stuck.DialogResult=false;throw new IOException("The delivery review did not close; the dialog was released.");}
     await run.Task;await Settle();return dialogs==1;
    }
    before=rec.Commands.Count;
    Check(await ApproveFinal(false)&&rec.Commands.Count==before,"Cancelling the delivery review of an approval to Final sends nothing");
    Check(await ApproveFinal(true)&&rec.Commands.Skip(before).Single() is {Action:"approve",Command.Stage:"final"}&&answers.Count==2,"Approving to Final asks the delivery review once, after the confirmation, and then sends");
    finalWindow.Close();
   }
   _workflowTestPolicy=true;_profile=new("qa-editor","Ensayo","editor",true);_session.Project=DocumentWorkspaceFixture();_session.WorkflowOwner="qa-editor";_session.Workflow=new(true,new("final",3,[]),7,"hash",ProductionPolicy.Evaluate("editor","qa-editor",new(ProductionStage.Final,3,[])));RenderAll();Check(ScriptEditor.IsReadOnly&&HeadingInput.IsReadOnly&&!TypePicker.IsEnabled&&!CanWriteDocument(),"Final locks writing, headings and metadata without changing editor layout");
   var text=ProjectCodec.Encode(_project);Mutate(()=>_project.Title="Forbidden");Check(ProjectCodec.Encode(_project)==text,"Mutation commands cannot bypass the native read-only policy");
   _session.Workflow=_session.Workflow with{Workflow=new("draft",4,[]),Capabilities=ProductionPolicy.Evaluate("editor","qa-editor",new(ProductionStage.Draft,4,[]))};ApplyWorkflowEditorState();Check(!ScriptEditor.IsReadOnly&&CanWriteDocument(),"Returning to Draft restores the effective editor's writing controls");
   HomeSurface.Visibility=Visibility.Collapsed;EditorSurface.Visibility=Visibility.Visible;RenderAll();await Capture(this,"05-editor-borrador");_session.WorkflowOwner="another-account";ApplyWorkflowEditorState();Check(ScriptEditor.IsReadOnly,"Switching accounts cannot reuse another owner's cached editing permissions");
   service.Role="administrator";var finalChapter=rows.First(r=>r.Stage=="final");var output=new ProductionDownloadWindow(service,finalChapter){Owner=this};opened.Add(output);output.Show();await output.Reload();await Capture(output,"06-entrega-confirmada");Check((await service.Delivery(finalChapter.ProjectId,finalChapter.DocumentId)).Current!.Matches(await service.Workflow(finalChapter.ProjectId,finalChapter.DocumentId)),"Official output identifies the current stage version and content revision");service.DeliveryPending=true;await output.Reload();await Capture(output,"07-entrega-pendiente");Check((await service.Delivery(finalChapter.ProjectId,finalChapter.DocumentId)).Current==null,"An earlier output remains history and is not presented as a current delivery");output.Close();
   var sample=DocumentWorkspaceFixture();
   sample.Scenes[0].Blocks.Add(new(){Kind=BlockKind.Dialogue,Text="Ya llegamos."});
   sample.Scenes[0].Blocks.Add(new(){Kind=BlockKind.Screen,Text="Salida 🚀"});
   var findings=DeliveryReview.Check(sample);
   var reviewWindow=new DeliveryReviewWindow(this,sample.Title,findings,true,true);
   opened.Add(reviewWindow);reviewWindow.Show();
   var panel=(DockPanel)reviewWindow.Content;
   var list=panel.Children.OfType<ListBox>().Single();
   var buttons=panel.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToList();
   list.SelectedIndex=0;
   Check(findings.Any(f=>f.BlocksExport)&&buttons.All(b=>!b.Content.ToString()!.Contains("continuar",StringComparison.OrdinalIgnoreCase)),"An unprintable glyph prevents confirming a Final delivery");
   Check(buttons.Single(b=>Equals(b.Content,"Ir al texto")).IsEnabled,"A selected finding enables navigation to the affected text");
   await Capture(reviewWindow,"08-revisar-entrega");reviewWindow.Close();
  }catch(Exception ex){checks.Add("FAILED "+ex);}finally{foreach(var window in opened)if(window.IsVisible)window.Close();_workflowTestPolicy=false;_session.Dirty=false;}
  File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
 }
 static ScriptProject DocumentWorkspaceFixture()=>new(){Title="El mapa del regreso · ensayo",Identity=new(){ProjectId=Guid.Parse(WorkflowFixtureService.Project),Category=ScriptCategory.Episode,Season=1,Episode="01"},Scenes=[new(){Heading="EXT. ESTACIÓN — AMANECER",Blocks=[new(){Text="La primera luz atraviesa el andén. Una señal anuncia el siguiente viaje."}]}]};

 sealed class RecordingWorkflow(WorkflowFixtureService inner):IWorkflowService
 {
  internal readonly List<(string Action,WorkflowMutation Command)> Commands=[];
  public string UserSub=>inner.UserSub;
  public Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct=default)=>inner.ReviewDelivery(project,document,ct);
  public Task<ProductionDeliveryStatus> Delivery(string project,string document,CancellationToken ct=default)=>inner.Delivery(project,document,ct);
  public Task PublishDelivery(string project,string document,WorkflowSnapshot basis,CancellationToken ct=default)=>inner.PublishDelivery(project,document,basis,ct);
  public Task<List<WorkflowChapter>> Production(CancellationToken ct=default)=>inner.Production(ct);
  public Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default)=>inner.ProductionRequests(ct);
  public Task<WorkflowSnapshot> Workflow(string project,string document,CancellationToken ct=default)=>inner.Workflow(project,document,ct);
  public Task<List<WorkflowRequest>> WorkflowRequests(string project,string document,CancellationToken ct=default)=>inner.WorkflowRequests(project,document,ct);
  public Task<List<WorkflowPerson>> WorkflowEditors(string project,CancellationToken ct=default)=>Task.FromResult(new List<WorkflowPerson>{new("u-1000","Ana"),new("u-2000","Ana"),new("u-3000","Sol")});
  public Task<System.Text.Json.JsonElement> WorkflowEvents(string project,string document,CancellationToken ct=default)=>inner.WorkflowEvents(project,document,ct);
  public Task<System.Text.Json.JsonElement> ChangeWorkflow(string project,string document,string action,WorkflowMutation command,CancellationToken ct=default){Commands.Add((action,command));return inner.ChangeWorkflow(project,document,action,command,ct);}
 }
}
