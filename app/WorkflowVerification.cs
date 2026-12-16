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
  Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool yes,string text){if(!yes)throw new IOException(text);checks.Add("PASS "+text);}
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
   var request=(await service.WorkflowRequests(chapter.ProjectId,chapter.DocumentId)).Single();await service.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,"approve",WorkflowMutation.Create(basis,request.Target,request:request.Id));Check((await service.Workflow(chapter.ProjectId,chapter.DocumentId)).Workflow?.Stage=="review","Administration approves the requested stage through the same UI service contract");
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
}
