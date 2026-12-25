using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CheatGuys.Script.Core;
using EditingCommands=System.Windows.Documents.EditingCommands;

namespace CheatGuys.Script;
public partial class MainWindow
{
    private string _workspace="script";
    private bool _contextOpen,_navOpen=true,_workspaceRendering;
    private readonly List<(string Name,Action Run)> _paletteCommands=[];
    private void InitializeStudio()
    {
        _workspace=_preferences.View==2?"structure":"script";SyncWorkspaceTabs();
        SizeChanged+=(_,_)=>{ApplyPanelLayout();SizePaper();};
        // Pegar, arrastrar o componer con IME obliga a releer el documento completo.
        TextCompositionManager.AddPreviewTextInputStartHandler(ScriptEditor,(_,e)=>{if(e.TextComposition is System.Windows.Documents.FrameworkTextComposition)_composing=true;if(!KeepFieldsApart())e.Handled=true;});
        TextCompositionManager.AddPreviewTextInputUpdateHandler(ScriptEditor,(_,e)=>{if(e.TextComposition is System.Windows.Documents.FrameworkTextComposition)_composing=true;});
        System.Windows.DataObject.AddPastingHandler(ScriptEditor,(_,e)=>
        {
            _readFull=true;
            if(e.DataObject.GetDataPresent(DataFormats.UnicodeText))e.DataObject=new DataObject(DataFormats.UnicodeText,e.DataObject.GetData(DataFormats.UnicodeText));
            else e.CancelCommand();
        });
        // Listas, sangrías y formato crean estructuras o estilos que el guion no guarda.
        var blocked=new HashSet<ICommand>{EditingCommands.ToggleBullets,EditingCommands.ToggleNumbering,EditingCommands.IncreaseIndentation,EditingCommands.DecreaseIndentation,EditingCommands.ToggleBold,EditingCommands.ToggleItalic,EditingCommands.ToggleUnderline,EditingCommands.ToggleSubscript,EditingCommands.ToggleSuperscript,EditingCommands.IncreaseFontSize,EditingCommands.DecreaseFontSize,EditingCommands.AlignLeft,EditingCommands.AlignCenter,EditingCommands.AlignRight,EditingCommands.AlignJustify};
        // Escribir, borrar, cortar o pegar sobre una selección entre campos la recorta antes.
        var edits=new HashSet<string>{"Delete","Backspace","DeleteNextWord","DeletePreviousWord","EnterParagraphBreak","EnterLineBreak","Cut","Paste","Space","ShiftSpace"};
        CommandManager.AddPreviewExecutedHandler(ScriptEditor,(_,e)=>e.Handled|=blocked.Contains(e.Command)||e.Command is RoutedCommand command&&edits.Contains(command.Name)&&!KeepFieldsApart(command.Name));
        TextCompositionManager.AddPreviewTextInputHandler(ScriptEditor,(_,e)=>{if(!KeepFieldsApart())e.Handled=true;});
        // Arrastrar mueve el texto sin pasar por esas órdenes: entre campos no se permite.
        System.Windows.DataObject.AddCopyingHandler(ScriptEditor,(_,e)=>
        {
            if(e.IsDragDrop&&ScriptEditor.Selection is var s&&s.Start.Paragraph!=s.End.Paragraph&&(s.Start.Paragraph?.Tag is not EditorPart {Field:"text"}||s.End.Paragraph?.Tag is not EditorPart {Field:"text"}))e.CancelCommand();
        });
        foreach(var k in Kinds.Where(k=>k.Key!=BlockKind.Imported)){var kind=k.Key;_paletteCommands.Add(("Insertar "+k.Value,()=>InsertKind(kind)));}
        foreach(var t in Transitions){var transition=t;_paletteCommands.Add(("Transición · "+t,()=>InsertTransition(transition)));}
        foreach(var name in new[]{"MONTAJE","SERIE DE PLANOS","INTERCALADO","FLASHBACK","FLASHFORWARD"}){var kind=name;_paletteCommands.Add(("Secuencia · "+name,()=>InsertSequence(kind)));}
        _paletteCommands.AddRange([("Buscar y reemplazar",ShowFind),("Datos del guion",ShowMetadata),("Revisar estructura del guion",ShowValidation),("Resolver texto importado o ambiguo",ReviewPendingText),("Fusionar escenas",()=>MergeScenes_Click(this,new())),("Dividir escena en el elemento activo",SplitScene),("Duplicar escena",DuplicateScene),("Personajes",()=>SetWorkspace("people")),("Referencias",()=>SetWorkspace("references")),("Carpeta de Drive",()=>Drive_Click(this,new())),("Exportar",()=>Export_Click(this,new())),("Exportar líneas de personajes",()=>OpenExport(this,true)),("Estadísticas y duración",ShowStatistics)]);
    }
    private void ScriptWorkspace_Click(object sender,RoutedEventArgs e){if(ScriptEditor!=null&&!_workspaceRendering){_preferences.View=_preferences.EditorView;_viewRendering=true;ViewPicker.SelectedIndex=_preferences.View;_viewRendering=false;SetWorkspace("script");}}
    private void StructureWorkspace_Click(object sender,RoutedEventArgs e){if(ScriptEditor!=null&&!_workspaceRendering)SetWorkspace("structure");}
    private void PeopleWorkspace_Click(object sender,RoutedEventArgs e){if(ScriptEditor!=null&&!_workspaceRendering)SetWorkspace("people");}
    private void ReferenceWorkspace_Click(object sender,RoutedEventArgs e){if(ScriptEditor!=null&&!_workspaceRendering)SetWorkspace("references");}
    private void SetWorkspace(string name)
    {
        if(_baseCharacters==null)return;
        if(PeopleHost.Content is CharacterPanel old&&!old.CanLeave())
        {SyncWorkspaceTabs();return;}
        RememberDossier();
        _workspace=name;SyncWorkspaceTabs();
        DocumentArea.RowDefinitions[0].Height=new GridLength(name is "people" or "references"?0:38);
        ContextToggle.Visibility=FocusButton.Visibility=name=="script"?Visibility.Visible:Visibility.Collapsed;
        if(name=="people")PeopleHost.Content=CreateCharacterPanel();
        else PeopleHost.Content=null;
        if(name=="references")RenderReferences();
        ApplyView();
    }
    private void SyncWorkspaceTabs()
    {
        _workspaceRendering=true;ScriptWorkspace.IsChecked=_workspace=="script";StructureWorkspace.IsChecked=_workspace=="structure";PeopleWorkspace.IsChecked=_workspace=="people";ReferenceWorkspace.IsChecked=_workspace=="references";_workspaceRendering=false;
        if(WorkspaceCaption!=null)WorkspaceCaption.Text=_workspace switch {"people"=>"Personajes  /  Fichas de escritura","structure"=>"Estructura  /  Escenas","references"=>"Referencias  /  Proyecto",_=>"Guion  /  Escritura"};
    }
    private void RememberDossier(){if(PeopleHost.Content is CharacterPanel panel){_session.CharacterId=panel.ActiveId;_session.CharacterPage=panel.ActiveTab;_session.CharacterScroll=panel.ScrollPosition;}}
    private CharacterPanel CreateCharacterPanel()
    {
        var panel=new CharacterPanel(DossierCast,_project.Season,ScriptStatistics.Calculate(_project,_characters),c=>
        {if(Selected?.Kind is not (BlockKind.Dialogue or BlockKind.Subjective))return;RenderAll();CharacterPicker.SelectedValue=c.Id;SetWorkspace("script");},()=>Selected?.Kind is BlockKind.Dialogue or BlockKind.Subjective,_session.CharacterId??(CharacterPicker.SelectedItem as Character)?.Id,DossierEditor(),_project,(scene,block)=>{_sceneIndex=scene;_selected=block;SetWorkspace("script");RenderAll();FocusContinuous(block);});
        panel.RestoreView(_session.CharacterPage,_session.CharacterScroll);return panel;
    }
    private void ApplyPanelLayout()
    {
        if(Navigation==null)return;
        bool scene=_navOpen&&!_focus&&_workspace is "script" or "structure";
        bool context=_contextOpen&&!_focus&&_workspace=="script";
        // A narrow window dedicates its extra width to one panel at a time.
        if(ActualWidth<1280&&context)scene=false;
        Navigation.Visibility=scene?Visibility.Visible:Visibility.Collapsed;NavColumn.Width=new GridLength(scene?224:0);
        Inspector.Visibility=context?Visibility.Visible:Visibility.Collapsed;InspectorColumn.Width=new GridLength(context?290:0);
        ContextToggle.Foreground=(Brush)FindResource(context?"Accent":"Muted");
    }
    private void Context_Click(object sender,RoutedEventArgs e){_contextOpen=!_contextOpen;if(_contextOpen&&_focus)_focus=false;ApplyPanelLayout();}
    private void Palette_Click(object sender,RoutedEventArgs e)=>ShowPalette();
    private void IncidentalSpeaker_Click(object sender,RoutedEventArgs e)
    {
        if(Selected is not {Kind:BlockKind.Dialogue} block||!CanWriteDocument())return;
        var dialog=new Window{Title="Hablante incidental",Owner=this,Width=380,SizeToContent=SizeToContent.Height,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(dialog);
        var body=new StackPanel{Margin=new Thickness(22)};
        dialog.Content=body;
        body.Children.Add(new TextBlock{Text="Nombre que aparecerá en el diálogo",Margin=new Thickness(0,0,0,8)});
        var input=new TextBox{Text=DialoguePresentation.IncidentalName(block)??"",MaxLength=100,MinHeight=36};
        System.Windows.Automation.AutomationProperties.SetName(input,"Nombre del hablante incidental");
        body.Children.Add(input);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};
        body.Children.Add(buttons);
        buttons.Children.Add(new Button{Content="Cancelar",IsCancel=true});
        var apply=new Button{Content="Asignar al diálogo",IsDefault=true,Style=(Style)FindResource("PrimaryButton")};
        buttons.Children.Add(apply);
        apply.Click+=(_,_)=>{
            if(string.IsNullOrWhiteSpace(input.Text))return;
            dialog.DialogResult=true;
        };
        dialog.Loaded+=(_,_)=>{input.Focus();input.SelectAll();};
        // Con el diálogo abierto el guion puede releerse: se busca el bloque por identidad.
        if(dialog.ShowDialog()==true&&Selected is {Kind:BlockKind.Dialogue} current&&current.Id==block.Id&&CanWriteDocument())
            Mutate(()=>DialoguePresentation.SetIncidental(_project,current,input.Text));
    }
    private void OpenDossier_Click(object sender,RoutedEventArgs e){_session.CharacterId=(CharacterPicker.SelectedItem as Character)?.Id;_session.CharacterPage="scene";_session.CharacterScroll=0;SetWorkspace("people");}
    private void Navigation_Click(object sender,RoutedEventArgs e){_navOpen=!_navOpen;if(_navOpen){_focus=false;if(ActualWidth<1280)_contextOpen=false;}ApplyPanelLayout();}
    private void PopupMenu(object sender,IEnumerable<(string Title,Action Run)> options)
    {
        var menu=new ContextMenu();foreach(var option in options){var item=new MenuItem {Header=option.Title};item.Click+=(_,_)=>option.Run();menu.Items.Add(item);}menu.PlacementTarget=sender as UIElement;menu.Placement=PlacementMode.Bottom;menu.IsOpen=true;
    }
    private void SceneMenu_Click(object sender,RoutedEventArgs e)=>PopupMenu(sender,[("Nueva escena",()=>AddScene_Click(this,new())),("Dividir aquí",SplitScene),("Duplicar",DuplicateScene),("Subir",()=>MoveScene(-1)),("Bajar",()=>MoveScene(1)),("Fusionar…",()=>MergeScenes_Click(this,new())),("Eliminar…",()=>RemoveScene_Click(this,new()))]);
    private void ViewMenu_Click(object sender,RoutedEventArgs e)=>PopupMenu(sender,[("Bloques editables",()=>ViewPicker.SelectedIndex=3),("Escritura continua",()=>ViewPicker.SelectedIndex=0),("Lectura",()=>ViewPicker.SelectedIndex=1),("Courier New",()=>FontPicker.SelectedItem="Courier New"),("Consolas",()=>FontPicker.SelectedItem="Consolas"),("Segoe UI",()=>FontPicker.SelectedItem="Segoe UI"),("Georgia",()=>FontPicker.SelectedItem="Georgia"),("Datos del guion…",ShowMetadata)]);
    private void ShowMetadata()
    {
        if(_project.Identity!=null){var metadata=new LibraryMetadataWindow("Datos del guion",_project){Owner=this};if(metadata.ShowDialog()==true)Mutate(()=>{_project.Title=metadata.DocumentTitle;_project.Identity.Category=metadata.Category;_project.Identity.Season=metadata.Season;_project.Identity.Episode=metadata.Episode;_project.Season=metadata.Season??1;_project.Episode=metadata.Episode;});return;}
        var dialog=new Window {Title="Datos del guion",Width=500,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,ResizeMode=ResizeMode.NoResize};WindowTheme.Apply(dialog);
        var panel=new StackPanel {Margin=new Thickness(28)};dialog.Content=panel;
        TextBox Field(string label,string value){panel.Children.Add(new TextBlock {Text=label,Margin=new Thickness(0,12,0,6),Foreground=(Brush)FindResource("Muted")});var box=new TextBox {Text=value};panel.Children.Add(box);return box;}
        panel.Children.Add(new TextBlock {Text="Datos del guion",FontSize=24,FontWeight=FontWeights.SemiBold});var title=Field("Título",_project.Title);var authors=Field("Autores",_project.Authors);var season=Field("Temporada",_project.Season.ToString());var episode=Field("Episodio",_project.Episode);var status=Field("Estado",_project.Status);
        var row=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,24,0,0)};panel.Children.Add(row);var cancel=new Button {Content="Cancelar",IsCancel=true};row.Children.Add(cancel);var save=new Button {Content="Guardar",Style=(Style)FindResource("PrimaryButton")};row.Children.Add(save);
        save.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(title.Text)||!int.TryParse(season.Text,out var n)||n<1||n>99){StudioDialog.Show(dialog,"Escribe un título y una temporada entre 1 y 99.");return;}Mutate(()=>{_project.Title=title.Text;_project.Authors=authors.Text;_project.Season=n;_project.Episode=episode.Text;_project.Status=status.Text;});dialog.DialogResult=true;};dialog.ShowDialog();
    }
    private void RenderReferences()
    {
        ReferencesHost.Children.Clear();
        void Text(string text,int size=14,Brush? color=null)=>ReferencesHost.Children.Add(new TextBlock {Text=text,FontSize=size,Foreground=color??(Brush)FindResource("Ink"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16),LineHeight=size*1.5});
        void Button(string label,Action run){var b=new Button {Content=label,Style=(Style)FindResource("QuietButton"),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,16)};b.Click+=(_,_)=>run();ReferencesHost.Children.Add(b);}
        Text("Referencias del proyecto",28);Text("Consulta la procedencia y las reglas sin interrumpir la escritura.",14,(Brush)FindResource("Muted"));
        Text("Documento de origen",18);Text(_project.SourceFileName??"Este proyecto se creó en el editor.");
        if(_project.SourceSha256!=null)Text("SHA-256 · "+_project.SourceSha256,11,(Brush)FindResource("Muted"));
        Text("Biblia de producción",18);Text("Las fichas incorporadas conservan el texto de referencia. Las ediciones de trabajo se guardan por separado. Comprueba la etapa del personaje antes de usar datos de temporadas posteriores.");Button("Consultar fichas de personajes",()=>SetWorkspace("people"));
        Text("Archivos y Drive",18);Text(_path,12,(Brush)FindResource("Muted"));Text("El guardado local no confirma la subida a la nube. Drive para escritorio sincroniza la carpeta cuando está conectado.",14,(Brush)FindResource("Muted"));Button("Configurar carpeta de Drive…",()=>Drive_Click(this,new()));
        Text("Herramientas de guion",18);Text("Enter continúa en un elemento nuevo. Mayús+Enter añade un salto dentro del mismo elemento. Tab cambia el tipo; en un nombre de diálogo aparecen sugerencias del elenco. Ctrl+Mayús+P busca comandos, cortes y transiciones.");
        if(_project.ImportWarnings.Count>0){Text("Revisión de importación",18);foreach(var warning in _project.ImportWarnings)Text(warning,13,(Brush)FindResource("Muted"));}
    }
    private static readonly string[] Transitions=["CORTE A:","CORTE BRUSCO A:","CORTE POR CORRESPONDENCIA A:","JUMP CUT:","DISOLVENCIA A:","FADE IN:","FADE OUT.","FUNDIDO A NEGRO.","CORTE A NEGRO.","BARRIDO A:","IRIS IN:","IRIS OUT."];
    private void AddScreenplayMenus(MenuItem insert,Action<MenuItem,string,string,Action> item)
    {
        item(insert,"Acotación de diálogo","",()=>Parenthetical_Click(this,new()));insert.Items.Add(new Separator());
        var transitions=new MenuItem {Header="Cortes y transiciones"};insert.Items.Add(transitions);
        foreach(var t in Transitions){var text=t;item(transitions,text,"",()=>InsertTransition(text));}item(transitions,"Personalizada…","",()=>{InsertKind(BlockKind.Transition);});
        var seq=new MenuItem {Header="Montaje y secuencias"};insert.Items.Add(seq);foreach(var s in new[]{"MONTAJE","SERIE DE PLANOS","INTERCALADO","FLASHBACK","FLASHFORWARD"}){var name=s;item(seq,name,"",()=>InsertSequence(name));}
        var structure=new MenuItem {Header="Estructura dentro de la escena"};insert.Items.Add(structure);
        foreach(var k in Kinds.Where(k=>ScriptStructure.IsStructuralBlock(k.Key)))
        {var kind=k.Key;item(structure,k.Value,"",()=>InsertKind(kind));}
        var resources=new MenuItem {Header="Recursos CheatGuys"};insert.Items.Add(resources);foreach(var k in Kinds.Where(k=>k.Key is BlockKind.Hud or BlockKind.Subjective or BlockKind.Screen or BlockKind.ObjectText)){var value=k.Key;item(resources,k.Value,"",()=>InsertKind(value));}
        var sound=new MenuItem {Header="Sonido y música"};insert.Items.Add(sound);item(sound,"Indicación de sonido","",()=>InsertKind(BlockKind.Sound));item(sound,"J-cut · anticipar audio","",()=>InsertSoundBridge("J-CUT · AUDIO ANTICIPADO: "));item(sound,"L-cut · prolongar audio","",()=>InsertSoundBridge("L-CUT · AUDIO QUE CONTINÚA: "));
        insert.Items.Add(new Separator());item(insert,"Plano / cámara","",()=>InsertKind(BlockKind.Camera));item(insert,"Nota editorial","",()=>InsertKind(BlockKind.Note));
    }
    private void InsertTransition(string text)
    {InsertKind(BlockKind.Transition);var b=Selected!;Mutate(()=>b.Text=text);FocusContinuous(b.Id);}
    private void InsertSoundBridge(string text){InsertKind(BlockKind.Sound);var b=Selected!;Mutate(()=>b.Text=text);FocusContinuous(b.Id);}
    private void InsertSequence(string name)
    {
        var start=new ScriptBlock {Kind=BlockKind.SequenceStart,Text=name};var body=new ScriptBlock {Kind=BlockKind.Action};var end=new ScriptBlock {Kind=BlockKind.SequenceEnd,Text="FIN DE "+name};
        Mutate(()=>{var index=ActiveScene.Blocks.FindIndex(b=>b.Id==_selected);ActiveScene.Blocks.InsertRange(index<0?ActiveScene.Blocks.Count:index+1,[start,body,end]);_selected=body.Id;});SetWorkspace("script");FocusContinuous(body.Id);
    }
    private void DuplicateScene()
    {Mutate(()=>{var scene=ProjectCodec.Clone(_project).Scenes[_sceneIndex];scene.Id=Guid.NewGuid();foreach(var b in scene.Blocks)b.Id=Guid.NewGuid();_project.Scenes.Insert(_sceneIndex+1,scene);_sceneIndex++;_selected=null;});}
    private void SplitScene()
    {
        var index=ActiveScene.Blocks.FindIndex(b=>b.Id==_selected);if(index<0)return;
        Mutate(()=>{var scene=new Scene {Blocks=ActiveScene.Blocks.Skip(index).ToList()};ActiveScene.Blocks.RemoveRange(index,ActiveScene.Blocks.Count-index);_project.Scenes.Insert(_sceneIndex+1,scene);_sceneIndex++;_selected=scene.Blocks.FirstOrDefault()?.Id;});
    }
    private void ShowPalette()
    {
        var dialog=new Window {Title="Buscar comando",Width=620,Height=480,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(dialog);var root=new DockPanel {Margin=new Thickness(20)};dialog.Content=root;var query=new TextBox {Margin=new Thickness(0,0,0,12),ToolTip="Busca un elemento, transición o herramienta"};DockPanel.SetDock(query,Dock.Top);root.Children.Add(query);var list=new ListBox {DisplayMemberPath="Content"};root.Children.Add(list);
        void Filter(){list.ItemsSource=_paletteCommands.Where(c=>c.Name.Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)).Select(c=>new ListBoxItem {Content=c.Name,Tag=c.Run}).ToList();list.SelectedIndex=0;}
        void Run(){if(list.SelectedItem is ListBoxItem {Tag:Action run}){dialog.Close();run();}}
        query.TextChanged+=(_,_)=>Filter();query.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Run();}else if(e.Key==Key.Down){e.Handled=true;list.Focus();}};list.MouseDoubleClick+=(_,_)=>Run();list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Run();};dialog.KeyDown+=(_,e)=>{if(e.Key==Key.Escape)dialog.Close();};Filter();dialog.Loaded+=(_,_)=>query.Focus();dialog.ShowDialog();
    }
    private void ShowValidation()
    {
        var answer=StudioDialog.Show(this,"¿Quieres revisar solo la escena actual? Elige No para revisar todo el guion.",
            "Revisar estructura",MessageBoxButton.YesNoCancel);
        if(answer==MessageBoxResult.Cancel)return;
        var range=answer==MessageBoxResult.Yes?(int?)_sceneIndex:null;
        var structure=ScriptStructure.Check(_project,range);
        var issues=ScriptValidation.Check(_project).Where(issue=>range==null||issue.Scene==range)
            .Concat(structure.Select(f=>new ScriptIssue(f.Scene,f.BlockId,f.Reason+" "+f.Excerpt))).ToList();
        var technical=ScriptValidation.Technical(_project,_characters).Where(issue=>range==null||issue.Scene==range).ToList();
        var losses=ScreenplayExport.Losses(range is int only?new ScriptProject{Title=_project.Title,Characters=_project.Characters,Scenes=[_project.Scenes[only]]}:_project);
        if(issues.Count==0&&technical.Count==0&&losses.Count==0){StudioDialog.Show(this,"La revisión de estructura no encontró puntos pendientes en este recorrido.","Revisión de estructura");return;}
        var dialog=new Window {Title="Revisión de estructura",Width=660,Height=500,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(dialog);var root=new DockPanel {Margin=new Thickness(24)};dialog.Content=root;var heading=new TextBlock {Text=$"{issues.Count} puntos para revisar · clic doble o Enter para ir al texto",FontSize=18,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)};DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
        var rows=new List<ListBoxItem>();
        void Section(string title)=>rows.Add(new ListBoxItem {Content=new TextBlock {Text=title,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap},Focusable=false,IsHitTestVisible=false});
        void Point(string text,ScriptIssue? issue)=>rows.Add(new ListBoxItem {Content=new TextBlock {Text=text,TextWrapping=TextWrapping.Wrap},Tag=issue});
        foreach(var issue in issues)Point($"Escena {issue.Scene+1} · {issue.Message}",issue);
        if(technical.Count>0){Section($"Avisos técnicos · {technical.Count} · no bloquean");foreach(var issue in technical)Point($"Escena {issue.Scene+1} · {issue.Message}",issue);}
        if(losses.Count>0){Section("Al exportar a Final Draft o Fountain · informativo");foreach(var loss in losses)Point(loss,null);}
        var list=new ListBox {ItemsSource=rows};root.Children.Add(list);
        void Go(){if(list.SelectedItem is ListBoxItem {Tag:ScriptIssue issue}){dialog.Close();_sceneIndex=issue.Scene;_selected=issue.Block==Guid.Empty?null:issue.Block;
            var block=_project.Scenes[issue.Scene].Blocks.Find(b=>b.Id==issue.Block);
            if(block!=null && CanWriteDocument() && structure.Any(f=>f.BlockId==block.Id && f.Conversion==BlockKind.Transition) &&
               StudioDialog.Show(this,"¿Convertir el bloque seleccionado en una transición?","Revisar estructura",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
                Mutate(()=>ScriptStructure.ConvertCut(block));
            SetWorkspace("script");RenderAll();if(block!=null)FocusContinuous(block.Id);}}
        list.MouseDoubleClick+=(_,_)=>Go();list.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;Go();}};dialog.ShowDialog();
    }
}
