using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CheatGuys.Script.Core;
using TextSearch=CheatGuys.Script.Core.TextSearch;

namespace CheatGuys.Script;
public partial class MainWindow
{
    private void BuildCommandMenu()
    {
        MenuItem Group(string title){var item=new MenuItem {Header=title};CommandMenu.Items.Add(item);return item;}
        void Item(MenuItem group,string title,string shortcut,Action action){var item=new MenuItem {Header=title,InputGestureText=shortcut};item.Click+=(_,_)=>action();group.Items.Add(item);}
        void Command(MenuItem group,string title,ICommand command){group.Items.Add(new MenuItem {Header=title,Command=command});}
        var file=Group("_Archivo");Item(file,"Biblioteca del estudio…","",ShowStudioHome);Item(file,"Incorporar copia a un proyecto…","",IncorporateActive);Item(file,"Datos del guion…","",ShowMetadata);Item(file,"Inicio","Alt+Inicio",ShowHome);Item(file,"Nuevo guion","Ctrl+N",()=>New_Click(this,new()));Item(file,"Abrir documento o proyecto…","Ctrl+O",()=>Open_Click(this,new()));
        Item(file,"Importar guion independiente…","",ImportIndependent);
        file.Items.Add(new Separator());Item(file,"Guardar proyecto","Ctrl+S",()=>{if(!SaveNow())Error("No se pudo guardar. Conserva la pestaña y guarda una copia.");});Item(file,"Guardar copia…","",()=>SaveAs_Click(this,new()));Item(file,"Exportar Word / PDF / MD / FDX / Fountain / CSV…","",()=>Export_Click(this,new()));Item(file,"Exportar líneas de personajes…","",()=>OpenExport(this,true));Item(file,"Vista previa e impresión","",()=>Print_Click(this,new()));Item(file,"Cerrar pestaña","Ctrl+W",()=>CloseSession(_session));
        var edit=Group("_Editar");Item(edit,"Deshacer","Ctrl+Z",()=>Undo(false));Item(edit,"Rehacer","Ctrl+Y / Ctrl+Mayús+Z",()=>Undo(true));edit.Items.Add(new Separator());Command(edit,"Cortar",ApplicationCommands.Cut);Command(edit,"Copiar",ApplicationCommands.Copy);Command(edit,"Pegar",ApplicationCommands.Paste);Command(edit,"Seleccionar todo",ApplicationCommands.SelectAll);edit.Items.Add(new Separator());Item(edit,"Buscar y reemplazar…","Ctrl+F / Ctrl+H",ShowFind);
        var view=Group("_Ver");foreach(var index in new[]{0,1,2}){var selected=index;Item(view,new[]{"Escritura continua","Lectura","Estructura"}[index],"",()=>ViewPicker.SelectedIndex=selected);}view.Items.Add(new Separator());Item(view,"Apariencia…","",ShowAppearance);Item(view,"Acercar","Ctrl++",()=>SetZoom(_preferences.Zoom+10));Item(view,"Alejar","Ctrl+−",()=>SetZoom(_preferences.Zoom-10));Item(view,"Zoom 100 %","Ctrl+0",()=>SetZoom(100));
        var fonts=new MenuItem {Header="Fuente de visualización"};view.Items.Add(fonts);foreach(var font in new[]{"Courier New","Consolas","Segoe UI","Georgia","Arial"})Item(fonts,font,"",()=>FontPicker.SelectedItem=font);
        Item(view,"Escenas","",()=>Navigation_Click(this,new()));Item(view,"Contexto","",()=>Context_Click(this,new()));Item(view,"Concentración","F11",()=>Focus_Click(FocusButton,new()));
        var insert=Group("_Insertar");Item(insert,"Añadir bloque","Ctrl+Enter",AddBlock);Item(insert,"Añadir escena","",()=>AddScene_Click(this,new()));
        foreach(var kind in Kinds.Where(k=>k.Key is BlockKind.Action or BlockKind.Dialogue))
        {var value=kind.Key;Item(insert,kind.Value,"",()=>InsertKind(value));}
        AddScreenplayMenus(insert,Item);
        var script=Group("_Guion");Item(script,"Fusionar escenas…","",()=>MergeScenes_Click(this,new()));Item(script,"Eliminar escena…","",()=>RemoveScene_Click(this,new()));Item(script,"Subir escena","",()=>MoveScene(-1));Item(script,"Bajar escena","",()=>MoveScene(1));script.Items.Add(new Separator());Item(script,"Fichas de personajes","",()=>Characters_Click(this,new()));Item(script,"Conteo de diálogos","",()=>{_contextOpen=true;InspectorTabs.SelectedIndex=1;ApplyPanelLayout();});
        var tools=Group("_Herramientas");Item(tools,"Panel de herramientas…","",ShowToolbox);Item(tools,"Buscar comando…","Ctrl+Mayús+P",ShowPalette);Item(tools,"Revisar estructura del guion…","",ShowValidation);Item(tools,"Estadísticas y duración…","",ShowStatistics);Item(tools,"Resolver texto importado o ambiguo…","",ReviewPendingText);Item(tools,"Carpeta de Drive…","",()=>Drive_Click(this,new()));Item(tools,"Resolver cambios externos…","",()=>ResolveConflict_Click(this,new()));Item(tools,"Comandos y atajos","",ShowCommands);
        var settings=Group("_Configuración");Item(settings,"Cuenta y administración del estudio…","",ShowStudioAccount);
        var help=Group("A_yuda");Item(help,"Comandos y formatos","",ShowCommands);
    }
    private void InsertKind(BlockKind kind)
    {
        var block=new ScriptBlock {Kind=kind,CharacterId=kind is BlockKind.Dialogue or BlockKind.Subjective?(CharacterPicker.SelectedItem as Character)?.Id:null};
        Mutate(()=>{var index=ActiveScene.Blocks.FindIndex(b=>b.Id==_selected);ActiveScene.Blocks.Insert(index<0?ActiveScene.Blocks.Count:index+1,block);_selected=block.Id;});
        SetWorkspace("script");if(kind==BlockKind.Dialogue)FocusSpeaker(block.Id);else FocusContinuous(block.Id);
    }
    private void ShowCommands()=>StudioDialog.Show(this,"Ctrl+N: nuevo guion\nCtrl+O: abrir documento o proyecto\nCtrl+S: guardar el proyecto\nCtrl+W: cerrar pestaña\nCtrl+Tab: cambiar pestaña\nAlt+Inicio: inicio\nCtrl+Z: deshacer\nCtrl+Y / Ctrl+Mayús+Z: rehacer\nCtrl+X/C/V: cortar, copiar y pegar\nCtrl+A: seleccionar texto\nCtrl+F / Ctrl+H: buscar y reemplazar\nCtrl+Enter: añadir bloque\nCtrl++ / Ctrl+−: zoom\nCtrl+0: zoom 100 %\n\nArchivo: Word DOC/DOCX/DOCM/DOT/DOTX/DOTM, RTF, ODT, MD, TXT y PDF. Final Draft (FDX) y Fountain se importan a una copia revisable. La lectura de formatos Word usa LibreOffice y WebView2 instalados. Los formatos protegidos o no compatibles pueden no abrirse.\n\nAbrir un guion fuente pide un destino para exportar el proyecto. El archivo fuente nunca se edita. Los documentos comunes se abren en un visor de solo lectura.","Comandos de CheatGuys Script");
    private void ShowFind()=>new FindReplaceWindow(_project,(query,replacement,matchCase)=>
    {
        var count=TextSearch.Find(_project,query,matchCase).Count;if(count==0)return 0;
        var replaced=0;Mutate(()=>replaced=TextSearch.ReplaceAll(_project,query,replacement,matchCase));return replaced;
    },(hit,length)=>
    {
        _sceneIndex=hit.Scene;_selected=hit.Block;_preferences.View=0;_viewRendering=true;ViewPicker.SelectedIndex=0;_viewRendering=false;RenderAll();
        SetWorkspace("script");FocusContinuous(hit.Block,"text",hit.Position,length);
    }){Owner=this}.ShowDialog();
}
internal sealed class FindReplaceWindow:Window
{
    public FindReplaceWindow(ScriptProject project,Func<string,string,bool,int> replace,Action<SearchHit,int> navigate)
    {
        Title="Buscar y reemplazar · Texto de los bloques";Width=750;Height=600;MinWidth=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);
        var root=new DockPanel {Margin=new Thickness(24)};Content=root;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock {Text="Buscar en todos los bloques del guion",FontSize=21,FontWeight=FontWeights.SemiBold});
        var query=new TextBox {Margin=new Thickness(0,14,0,8)};System.Windows.Automation.AutomationProperties.SetName(query,"Texto a buscar");top.Children.Add(query);
        var replacement=new TextBox {Margin=new Thickness(0,0,0,8),ToolTip="Reemplazar por"};top.Children.Add(replacement);
        var match=new CheckBox {Content="Distinguir mayúsculas",Margin=new Thickness(0,4,0,10)};top.Children.Add(match);
        var row=new WrapPanel();top.Children.Add(row);var find=new Button {Content="Buscar"};var all=new Button {Content="Reemplazar todas (se puede deshacer)"};var go=new Button {Content="Ir al texto",IsEnabled=false};row.Children.Add(find);row.Children.Add(all);row.Children.Add(go);
        var status=new TextBlock {Margin=new Thickness(0,10,0,12)};top.Children.Add(status);var results=new ListBox();root.Children.Add(results);
        var searched=0;void Search(){var hits=TextSearch.Find(project,query.Text,match.IsChecked==true);searched=query.Text.Length;results.ItemsSource=hits.Select(h=>new ListBoxItem {Content=$"Escena {h.Scene+1} · "+h.Text.Replace('\n',' ')[..Math.Min(160,h.Text.Length)],Tag=h}).ToList();status.Text=$"{hits.Count} coincidencias (máximo mostrado: 5000). Doble clic, Enter o «Ir al texto» para ir a la coincidencia.";}
        find.Click+=(_,_)=>Search();all.Click+=(_,_)=>{var count=replace(query.Text,replacement.Text,match.IsChecked==true);status.Text=$"{count} coincidencias reemplazadas. Puedes deshacer desde el editor.";results.ItemsSource=null;};
        void GoToMatch(){if(results.SelectedItem is ListBoxItem {Tag:SearchHit hit}){try{navigate(hit,searched);}catch(Exception){status.Text="No se pudo ir al texto. Busca de nuevo.";return;}Close();}}
        results.MouseDoubleClick+=(_,_)=>GoToMatch();results.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;GoToMatch();}};go.Click+=(_,_)=>GoToMatch();results.SelectionChanged+=(_,_)=>go.IsEnabled=results.SelectedItem is ListBoxItem;
    }
}
