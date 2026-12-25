using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;
public partial class MainWindow
{
 void Tools_Click(object sender,RoutedEventArgs e)=>ShowToolbox();
 void ShowToolbox()
 {
  ToolContent.Children.Clear();StudioUi.Label(ToolContent,"Herramientas del guion",22);StudioUi.Label(ToolContent,_project.Title,13,true);
  StudioUi.Label(ToolContent,"Buscar herramientas",11,true);var query=new TextBox{ToolTip="Buscar una herramienta",Margin=new Thickness(0,4,0,18)};System.Windows.Automation.AutomationProperties.SetName(query,"Buscar herramientas");ToolContent.Children.Add(query);
  var results=new StackPanel();ToolContent.Children.Add(results);
  var groups=new (string Title,(string Name,string Hint,Symbol Icon,Action Run)[] Commands)[]{
   ("ESCRIBIR",[("Acción","Insertar bloque",Symbol.Document24,()=>InsertKind(BlockKind.Action)),("Diálogo","Añadir un parlamento",Symbol.People24,()=>InsertKind(BlockKind.Dialogue)),("Acotación","Intención del parlamento",Symbol.Document24,()=>Parenthetical_Click(this,new())),("Añadir bloque","Ctrl+Enter",Symbol.Add24,AddBlock)]),
   ("ORGANIZAR ESCENAS",[("Nueva escena","Añadir al guion",Symbol.Add24,()=>AddScene_Click(this,new())),("Fusionar escenas","Conservar sus bloques",Symbol.Board24,()=>MergeScenes_Click(this,new())),("Subir escena","Cambiar de posición",Symbol.ArrowClockwise24,()=>MoveScene(-1)),("Bajar escena","Cambiar de posición",Symbol.ArrowClockwise24,()=>MoveScene(1))]),
   ("REVISAR",[("Revisar entrega","Preparar Word, PDF y Markdown",Symbol.Checkmark24,ShowDeliveryReview),("Buscar y reemplazar","Ctrl+F / Ctrl+H",Symbol.Document24,ShowFind),("Revisar estructura","Secuencias y parlamentos",Symbol.Checkmark24,ShowValidation),("Estadísticas y duración","Personajes, escenas y ritmo",Symbol.Board24,ShowStatistics),("Fichas de personajes","Voz y actuación",Symbol.People24,()=>Characters_Click(this,new())),("Todos los comandos","Ctrl+Mayús+P",Symbol.BookOpen24,ShowPalette)]),
   ("VISTA Y ENTREGA",[("Concentración","F11",Symbol.Document24,()=>Focus_Click(FocusButton,new())),("Lectura","Vista del guion",Symbol.BookOpen24,()=>ViewPicker.SelectedIndex=1),("Exportar copia","Word, PDF, Markdown, FDX, Fountain y CSV",Symbol.Document24,()=>Export_Click(this,new())),("Exportar líneas de personajes","Solo quienes elijas",Symbol.People24,()=>OpenExport(this,true)),("Cuenta del estudio","Acceso y administración",Symbol.Cloud24,ShowStudioAccount)])
  };
  void Render(){results.Children.Clear();foreach(var group in groups){var commands=group.Commands.Where(c=>(c.Name+" "+c.Hint).Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)).ToList();if(commands.Count==0)continue;StudioUi.Label(results,group.Title,10,true);var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,0,0,16)};foreach(var c in commands){var button=StudioUi.Button(c.Name,c.Icon,()=>{ToolsPopup.IsOpen=false;try{c.Run();}catch(Exception ex){Error(ex.Message);}});var text=new StackPanel();text.Children.Add(new TextBlock{Text=c.Name,FontSize=14,FontWeight=FontWeights.SemiBold});text.Children.Add(new TextBlock{Text=c.Hint,FontSize=11,Foreground=StudioUi.Brush("Muted"),Margin=new Thickness(0,5,0,0),TextWrapping=TextWrapping.Wrap});var row=new DockPanel();var icon=StudioUi.Icon(c.Icon,20);icon.Margin=new Thickness(0,0,12,0);DockPanel.SetDock(icon,Dock.Left);row.Children.Add(icon);row.Children.Add(text);button.Content=row;button.Background=StudioUi.Brush("Input");button.HorizontalAlignment=HorizontalAlignment.Stretch;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.MinHeight=66;grid.Children.Add(button);}results.Children.Add(grid);}if(results.Children.Count==0)StudioUi.Label(results,"No hay herramientas con ese nombre.",14,true);}
  query.TextChanged+=(_,_)=>Render();Render();ToolsPopup.IsOpen=true;
 }
}
