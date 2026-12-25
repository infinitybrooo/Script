using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using Microsoft.Win32;

namespace CheatGuys.Script;
internal sealed record RecentScript(string Path,string Title,int Scenes,DateTimeOffset Opened);
internal sealed class DesktopPreferences
{
    public string WorkFolder {get;set;}="";
    public string Font {get;set;}="Courier New";
    public int Zoom {get;set;}=100;
    public int EditorView {get;set;}=3;
    public bool BlocksRestored {get;set;}
    public int View {get;set;}
    public List<RecentScript> Recent {get;set;}=[];
    [System.Text.Json.Serialization.JsonConverter(typeof(TolerantTextConverter))]
    public string? Theme {get;set;}="system";
    [System.Text.Json.Serialization.JsonConverter(typeof(TolerantTextConverter))]
    public string? Accent {get;set;}="lavender";
    [System.Text.Json.Serialization.JsonConverter(typeof(TolerantTimingConverter))]
    public TimingProfile? Timing {get;set;}
}
// Un valor dañado en desktop.json vuelve al ritmo predeterminado sin descartar las demás preferencias.
internal sealed class TolerantTimingConverter:System.Text.Json.Serialization.JsonConverter<TimingProfile>
{
    public override TimingProfile? Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)
    {
        using var document=JsonDocument.ParseValue(ref reader);var root=document.RootElement;
        if(root.ValueKind!=JsonValueKind.Object)return null;
        var standard=new TimingProfile();
        double Number(string name,double fallback,double min,double max)=>root.TryGetProperty(name,out var value)&&value.ValueKind==JsonValueKind.Number&&value.TryGetDouble(out var number)&&number>=min&&number<=max?number:fallback;
        return new(Number(nameof(TimingProfile.DialogueWordsPerMinute),standard.DialogueWordsPerMinute,40,500),
            Number(nameof(TimingProfile.ActionWordsPerMinute),standard.ActionWordsPerMinute,40,500),Number(nameof(TimingProfile.Calibration),standard.Calibration,.05,20));
    }
    public override void Write(Utf8JsonWriter writer,TimingProfile value,JsonSerializerOptions options)=>JsonSerializer.Serialize(writer,value);
}
public partial class MainWindow
{
    private DesktopPreferences _preferences=new();
    private bool _viewRendering;
    private readonly DispatcherTimer _externalPoll=new(){Interval=TimeSpan.FromSeconds(3)};
    private string PreferencesPath=>Path.Combine(_local,"desktop.json");
    private void InitializeDesktopFeatures()
    {
        if(!_verificationMode)
            try{if(File.Exists(PreferencesPath))_preferences=JsonSerializer.Deserialize<DesktopPreferences>(File.ReadAllText(PreferencesPath))??new();}
            catch(Exception ex)when(ex is IOException or JsonException or UnauthorizedAccessException){ }
        // Verification runs never read the person's preferences: they start in the default dark theme.
        StudioThemeService.Set(_verificationMode?StudioThemeMode.Dark:StudioThemeService.ParseMode(_preferences.Theme),_verificationMode?StudioTheme.DefaultAccent:StudioThemeService.ParseAccent(_preferences.Accent));
        _preferences.Zoom=Math.Clamp(_preferences.Zoom,60,180);_preferences.View=Math.Clamp(_preferences.View,0,3);
        if(!_verificationMode&&!_preferences.BlocksRestored){_preferences.View=3;_preferences.BlocksRestored=true;}_preferences.Recent??=[];
        _viewRendering=true;
        FontPicker.ItemsSource=new[]{"Courier New","Consolas","Segoe UI","Georgia","Arial"};
        FontPicker.SelectedItem=FontPicker.Items.Cast<string>().Contains(_preferences.Font)?_preferences.Font:"Courier New";
        ViewPicker.SelectedIndex=_preferences.View;_viewRendering=false;
        _externalPoll.Tick+=(_,_)=>PollExternalChanges();if(!_verificationMode)_externalPoll.Start();
        ToolsPopup.Opened+=(_,_)=>UiMotion.Enter(ToolsPopup.Child as FrameworkElement);
        EditorScroll.SizeChanged+=(_,_)=>SizePaper();
    }
    private void SavePreferences()
    {
        if(_verificationMode)return;
        try{Directory.CreateDirectory(_local);var temp=PreferencesPath+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(_preferences));File.Move(temp,PreferencesPath,true);}
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){ }
    }
    private void Remember(DocumentSession session)
    {
        if(_verificationMode||session.Path.Length==0)return;
        _preferences.Recent.RemoveAll(r=>string.Equals(r.Path,session.Path,StringComparison.OrdinalIgnoreCase));
        _preferences.Recent.Insert(0,new(session.Path,session.Project.Title,session.Project.Scenes.Count,DateTimeOffset.Now));
        _preferences.Recent=_preferences.Recent.Take(30).ToList();SavePreferences();
    }
    private void Home_Click(object sender,RoutedEventArgs e)=>ShowHome();
    private void ShowHome()
    {
        if(_verificationMode)return;
        ShowStudioHome();
    }
    private HomeWindow CreateHome()=>new(
        _sessions.Where(s=>s.Path.Length>0).Select(s=>new RecentScript(s.Path,s.Project.Title,s.Project.Scenes.Count,DateTimeOffset.Now)).ToList(),
        _preferences.Recent,_preferences.WorkFolder,
        path=>OpenProject(path),()=>New_Click(this,new RoutedEventArgs()),
        ()=>{var dialog=new OpenFileDialog {Filter=SourceFilter,Multiselect=true,InitialDirectory=Directory.Exists(_preferences.WorkFolder)?_preferences.WorkFolder:""};if(dialog.ShowDialog(this)!=true)return false;var any=false;foreach(var path in dialog.FileNames)any|=OpenProject(path);return any;},
        ()=>{var dialog=new OpenFolderDialog {Title="Carpeta de trabajo · puede ser tu carpeta de Google Drive"};if(dialog.ShowDialog(this)==true){_preferences.WorkFolder=dialog.FolderName;SavePreferences();}return _preferences.WorkFolder;}){Owner=this};
    private void Characters_Click(object sender,RoutedEventArgs e)=>SetWorkspace("people");
    private CharacterBrowser CreateCharacters()
    {
        var edit=DossierEditor();
        return new(DossierCast,_project.Season,
        ScriptStatistics.Calculate(_project,_characters),character=>
        {
            if(Selected?.Kind is not (BlockKind.Dialogue or BlockKind.Subjective))return;
            RenderAll();
            CharacterPicker.SelectedValue=character.Id;
        },()=>Selected?.Kind is BlockKind.Dialogue or BlockKind.Subjective,(CharacterPicker.SelectedItem as Character)?.Id,edit==null?null:c=>edit(c,false),_project,(scene,block)=>{_sceneIndex=scene;_selected=block;RenderAll();FocusContinuous(block);}){Owner=this};
    }
    private void SizePaper()
    {
        if(EditorScroll.ActualWidth<=0)return;
        Paper.Width=Math.Max(240,Math.Min(840,(EditorScroll.ActualWidth-48)/(_preferences.Zoom/100d)));
        if(ScriptEditor.Document!=null)ScriptEditor.Document.PagePadding=new Thickness(Paper.Width<500?22:48,32,Paper.Width<500?22:48,60);
    }
    private void View_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(_viewRendering||_baseCharacters==null||ViewPicker==null)return;
        if (ViewPicker.SelectedIndex == 1 && _preferences.View is 0 or 3)
            _preferences.EditorView = _preferences.View;
        if (_preferences.View != 1 && ViewPicker.SelectedIndex != 1)
        {
            var before=_rendering;_rendering=true;
            try{RenderContinuous();RenderBlocks();}finally{_rendering=before;}
        }
        _preferences.View=Math.Clamp(ViewPicker.SelectedIndex,0,3);if(_preferences.View is 0 or 3)_preferences.EditorView=_preferences.View;SetWorkspace(_preferences.View==2?"structure":"script");SavePreferences();
    }
    private void Font_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(_viewRendering||_baseCharacters==null||FontPicker.SelectedItem is not string font)return;
        _preferences.Font=font;ApplyView();SavePreferences();
    }
    private void ZoomOut_Click(object sender,RoutedEventArgs e)=>SetZoom(_preferences.Zoom-10);
    private void ZoomIn_Click(object sender,RoutedEventArgs e)=>SetZoom(_preferences.Zoom+10);
    private void ZoomReset_Click(object sender,RoutedEventArgs e)=>SetZoom(100);
    private void SetZoom(int value){_preferences.Zoom=Math.Clamp(value,60,180);ApplyView();SavePreferences();}
    private void ApplyView()
    {
        if(Paper==null||_baseCharacters==null)return;
        if(_workspace=="script"&&(_preferences.View==0&&_continuousStale||_preferences.View==3&&_blocksStale)){RenderAll();return;}
        var font=new FontFamily(_preferences.Font);var zoom=_preferences.Zoom/100d;
        SizePaper();
        Paper.LayoutTransform=new ScaleTransform(zoom,zoom);ZoomLabel.Content=$"{_preferences.Zoom} %";
        ScriptEditor.Document.FontFamily=font;ApplyBlockFont(font);
        ScriptEditor.Visibility=_preferences.View==3?Visibility.Collapsed:Visibility.Visible;
        BlockPaper.Visibility=_preferences.View==3?Visibility.Visible:Visibility.Collapsed;
        WritingTools.Visibility=_workspace=="script"?Visibility.Visible:Visibility.Collapsed;
        BlockControls.Visibility=_preferences.View is 0 or 3?Visibility.Visible:Visibility.Collapsed;
        EditorScroll.Visibility=_workspace=="script"&&_preferences.View is 0 or 3?Visibility.Visible:Visibility.Collapsed;
        var reading = _workspace == "script" && _preferences.View == 1;
        ReadingView.Visibility = reading ? Visibility.Visible : Visibility.Collapsed;
        EditorChrome.Visibility = reading ? Visibility.Collapsed : Visibility.Visible;
        ReadingButton.Visibility = _workspace == "script" ? Visibility.Visible : Visibility.Collapsed;
        OutlineScroll.Visibility=_workspace=="structure"?Visibility.Visible:Visibility.Collapsed;
        PeopleHost.Visibility=_workspace=="people"?Visibility.Visible:Visibility.Collapsed;
        ReferencesScroll.Visibility=_workspace=="references"?Visibility.Visible:Visibility.Collapsed;
        ApplyPanelLayout();
        if (reading) RenderReading(zoom);
        else ReaderArticle.Children.Clear();
        if(_workspace=="structure")
        {
            OutlineHost.Children.Clear();
            for(var i=0;i<_project.Scenes.Count;i++)
            {
                var index=i;var scene=_project.Scenes[i];
                var stack=new StackPanel {Margin=new Thickness(8)};
                stack.Children.Add(new TextBlock {Text=ScriptText.Heading(_project,i),FontSize=15*zoom,TextWrapping=TextWrapping.Wrap,FontFamily=font,FontWeight=FontWeights.SemiBold});
                stack.Children.Add(new TextBlock {Text=$"{scene.Blocks.Count} bloques · {scene.Blocks.Count(b=>b.Kind==BlockKind.Dialogue&&!string.IsNullOrWhiteSpace(b.Text))} intervenciones",Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,6,0,0)});
                var button=new Button {Content=stack,HorizontalContentAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(0,0,0,10)};
                button.Click+=(_,_)=>{_sceneIndex=index;_selected=null;_preferences.View=_preferences.EditorView;_viewRendering=true;ViewPicker.SelectedIndex=_preferences.View;_viewRendering=false;SetWorkspace("script");RenderAll();SavePreferences();};
                OutlineHost.Children.Add(button);
            }
        }
    }
    private void RemoveScene_Click(object sender,RoutedEventArgs e)
    {
        if(_project.Scenes.Count<=1){Error("El guion debe conservar al menos una escena.");return;}
        if(StudioDialog.Show(this,$"¿Eliminar {ScriptText.Heading(_project,_sceneIndex)} y sus bloques? Puedes deshacerlo.","Eliminar escena",MessageBoxButton.YesNo,MessageBoxImage.Question,destructive:true)!=MessageBoxResult.Yes)return;
        DeleteScene();
    }
    private void DeleteScene()=>Mutate(()=>{SceneEditing.Remove(_project,_sceneIndex);_sceneIndex=Math.Min(_sceneIndex,_project.Scenes.Count-1);_selected=null;});
    private void SceneUp_Click(object sender,RoutedEventArgs e)=>MoveScene(-1);
    private void SceneDown_Click(object sender,RoutedEventArgs e)=>MoveScene(1);
    private void MoveScene(int direction)
    {var next=_sceneIndex+direction;if(next<0||next>=_project.Scenes.Count)return;Mutate(()=>{SceneEditing.Move(_project,_sceneIndex,next);_sceneIndex=next;});}
    private void MergeScenes_Click(object sender,RoutedEventArgs e)
    {
        if(_project.Scenes.Count<2){Error("Necesitas al menos dos escenas para fusionar.");return;}
        var dialog=new MergeScenesWindow(_project,_sceneIndex){Owner=this};
        if(dialog.ShowDialog()==true)MergeScenes(dialog.First,dialog.Last,dialog.KeepHeadings);
    }
    private void MergeScenes(int first,int last,bool keepHeadings)=>Mutate(()=>{SceneEditing.Merge(_project,first,last,keepHeadings);_sceneIndex=first;_selected=null;});
    private void UpdateConflict(){if(ConflictButton!=null)ConflictButton.Visibility=_session.ExternalConflict?Visibility.Visible:Visibility.Collapsed;}
    private void PollExternalChanges()
    {
        foreach(var session in _sessions.ToArray())
        {
            if(session.Path.Length==0)continue;
            try
            {
                var hash=LinkedProject.Fingerprint(session.Path);if(hash==session.DiskHash)continue;
                if(session.Dirty||hash==null){session.ExternalConflict=true;session.SaveStatus="Cambio externo · resolver antes de guardar";}
                else ReloadExternal(session);
            }
            catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {session.ExternalConflict=true;session.SaveStatus="Archivo externo no disponible o no válido · conserva tu pestaña";}
        }
        UpdateConflict();if(_session.ExternalConflict)SaveStatus.Text=_session.SaveStatus;
    }
    private void ReloadExternal(DocumentSession session)
    {
        var loaded=LinkedProject.Read(session.Path);var sceneId=session.Project.Scenes.ElementAtOrDefault(session.SceneIndex)?.Id;
        session.Project=loaded.Project;session.DiskHash=loaded.Hash;session.Dirty=false;session.ExternalConflict=false;
        session.SceneIndex=Math.Max(0,session.Project.Scenes.FindIndex(s=>s.Id==sceneId));session.Undo.Clear();session.Redo.Clear();session.LastEditKey=null;
        session.SaveStatus="Cambios de la carpeta cargados · "+DateTime.Now.ToString("HH:mm:ss");
        if(session==_session){RenderAll();SaveStatus.Text=session.SaveStatus;}Remember(session);
    }
    private void ResolveConflict_Click(object sender,RoutedEventArgs e)
    {
        if(!_session.ExternalConflict)return;
        var dialog=new ConflictWindow {Owner=this};if(dialog.ShowDialog()!=true)return;
        if(dialog.KeepMine){SaveAs_Click(this,new RoutedEventArgs());return;}
        try
        {
            // Preserve unsaved work before choosing the other version.
            if(_dirty){var recovery=Path.Combine(_local,"Recuperado-"+Guid.NewGuid().ToString("N")+".cgs.json");ProjectStore.Save(recovery,_project);Remember(new DocumentSession {Path=recovery,Project=_project});}
            ReloadExternal(_session);UpdateConflict();
        }
        catch(Exception ex){Error("No se pudo cargar el archivo externo. Tu trabajo se conserva.",ex);}
    }
}
