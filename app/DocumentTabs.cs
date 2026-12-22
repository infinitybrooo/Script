using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

internal sealed class DocumentSession
{
    public WorkflowSnapshot? Workflow {get;set;}
    public string? WorkflowOwner {get;set;}
    public ScriptProject Project {get;set;}=new();
    public string Path {get;set;}="";
    public FileStream? Lock {get;set;}
    public int SceneIndex {get;set;}
    public Guid? Selected {get;set;}
    public bool Dirty {get;set;}
    public bool ExplicitDraft {get;set;}
    public string? DiskHash {get;set;}
    public bool ExternalConflict {get;set;}
    public Stack<string> Undo {get;}=new();
    public Stack<string> Redo {get;}=new();
    public string? LastEditKey {get;set;}
    public DateTime LastEdit {get;set;}
    public DriveSaveState? DriveSave {get;set;}
    public string? QueueOwner {get;set;}
    public string SaveStatus {get;set;}="Proyecto local";
    public double ScrollOffset {get;set;}
    public int SelectionStart {get;set;}
    public int SelectionEnd {get;set;}
    public string? CharacterId {get;set;}
    public string CharacterPage {get;set;}="scene";
    public double CharacterScroll {get;set;}
}

public partial class MainWindow
{
    private DocumentSession _session=new();
    private readonly List<DocumentSession> _sessions=[];
    private bool _tabRendering;
    private void RefreshTabs()
    {
        if(DocumentTabs==null||TabsAreCurrent())return;
        _tabRendering=true;
        DocumentTabs.Items.Clear();
        foreach(var session in _sessions)
        {
            var header=new StackPanel {Orientation=Orientation.Horizontal};
            header.Children.Add(new TextBlock {Text=(session.Dirty?"● ":"")+session.Project.Title,MaxWidth=240,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});
            var close=new Button {Content="×",Padding=new Thickness(8,4,8,5),Margin=new Thickness(8,0,0,0),MinWidth=32,MinHeight=32,ToolTip="Cerrar pestaña · Ctrl+W"};
            System.Windows.Automation.AutomationProperties.SetName(close,"Cerrar "+session.Project.Title);
            close.Click+=(_,e)=>{e.Handled=true;CloseSession(session);};header.Children.Add(close);
            var tab=new TabItem {Header=header,Tag=session,ToolTip=session.Path};
            DocumentTabs.Items.Add(tab);if(session==_session)DocumentTabs.SelectedItem=tab;
        }
        _tabRendering=false;
    }
    // Compara con lo que ya está en pantalla para no rehacer las pestañas en cada tecla.
    private bool TabsAreCurrent()
    {
        if(DocumentTabs.Items.Count!=_sessions.Count||!ReferenceEquals((DocumentTabs.SelectedItem as TabItem)?.Tag,_sessions.Contains(_session)?_session:null))return false;
        for(var i=0;i<_sessions.Count;i++)
        {
            var session=_sessions[i];
            if(DocumentTabs.Items[i] is not TabItem {Header:StackPanel {Children:[TextBlock label,Button close]}} tab||!ReferenceEquals(tab.Tag,session)||tab.ToolTip as string!=session.Path
                ||label.Text!=(session.Dirty?"● ":"")+session.Project.Title||System.Windows.Automation.AutomationProperties.GetName(close)!="Cerrar "+session.Project.Title)return false;
        }
        return true;
    }
    private void DocumentTab_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(_tabRendering||e.Source!=DocumentTabs||DocumentTabs.SelectedItem is not TabItem {Tag:DocumentSession session})return;
        SwitchSession(session);
    }
    private void SwitchSession(DocumentSession session)
    {
        if(session.Project.Identity?.ProjectId is Guid id&&!RequireStudioProject(id)){RefreshTabs();return;}
        if(_session==session){RefreshTabs();return;}
        if(PeopleHost.Content is CharacterPanel panel&&!panel.CanLeave()){RefreshTabs();return;}
        RememberDossier();
        _session.SelectionStart=ScriptEditor.Document.ContentStart.GetOffsetToPosition(ScriptEditor.Selection.Start);
        _session.SelectionEnd=ScriptEditor.Document.ContentStart.GetOffsetToPosition(ScriptEditor.Selection.End);
        _session.ScrollOffset=EditorScroll.VerticalOffset;SaveSession(_session);FlushStats();
        _session=session;if(!_verificationMode&&session.Project.Identity?.ProjectId!=null)_=RefreshWorkflow(session);RenderAll();RefreshLivePanel();EditorScroll.ScrollToVerticalOffset(session.ScrollOffset);
        var limit=ScriptEditor.Document.ContentStart.GetOffsetToPosition(ScriptEditor.Document.ContentEnd);
        var start=ScriptEditor.Document.ContentStart.GetPositionAtOffset(Math.Clamp(session.SelectionStart,0,limit));
        var end=ScriptEditor.Document.ContentStart.GetPositionAtOffset(Math.Clamp(session.SelectionEnd,0,limit));
        if(start!=null&&end!=null)ScriptEditor.Selection.Select(start,end);
        if(_workspace=="people")PeopleHost.Content=CreateCharacterPanel();
        SaveStatus.Text=session.Dirty?"Cambios pendientes en esta pestaña":session.SaveStatus;SaveStatus.ToolTip=session.Path;RefreshDriveIndicator(session);
        SaveWorkspace();
    }
    private void AttachSession(DocumentSession next)
    {
        if(_session.Path.Length==0&&!_session.Dirty)_sessions.Remove(_session);
        _sessions.Add(next);SwitchSession(next);SaveWorkspace();
    }
    private void CloseSession(DocumentSession session)
    {
        if(!_sessions.Contains(session))return;
        if(PeopleHost.Content is CharacterPanel panel&&!panel.CanLeave())return;
        if(!SaveSession(session)||!SaveProductionCopy(session,deferApi:true)){SwitchSession(session);Error("No se cerró la pestaña porque hay cambios que no se pudieron guardar.");return;}
        if(_live.Remove(session.Project.Id,out var live)){PersistLive(live);live.Socket?.Dispose();}
        var index=_sessions.IndexOf(session);session.Lock?.Dispose();_sessions.Remove(session);
        nextClosedDriveScan=default;
        if(_sessions.Count==0){_session=new DocumentSession();PeopleHost.Content=null;ShowStudioHome();}
        else if(_session==session){_session=_sessions[Math.Clamp(index,0,_sessions.Count-1)];RenderAll();RefreshDriveIndicator(_session);RefreshLivePanel();}
        RefreshTabs();SaveWorkspace();
    }
    private bool ImportWord(string path)
    {
        try
        {
            path=Path.GetFullPath(path);using var cache=new SourceConversion();var input=path;
            if(Path.GetExtension(path).ToLowerInvariant() is not (".docx" or ".docm" or ".dotx" or ".dotm"))
                input=SourceProgressWindow.Run(this,token=>cache.ConvertAsync(path,"docx",token));
            var analysis=ImportReview.Analyze(input,_characters);
            if(analysis.Project==null){OpenViewer(path);return true;}
            var used=analysis.Project.Scenes.SelectMany(s=>s.Blocks).Select(b=>b.CharacterId).ToHashSet();analysis.Project.Characters=analysis.Project.Characters.Concat(_characters.Where(c=>used.Contains(c.Id))).GroupBy(c=>c.Id).Select(g=>g.First()).ToList();
            analysis.Project.Identity=DocxImporter.SourceIdentity(analysis.Project);analysis.Project.SourceFileName=Path.GetFileName(path);analysis.Project.SourceSha256=LinkedProject.Fingerprint(path);
            var existing=ChooseWordChapter(out var chapter);if(existing==null)return false;
            if(existing==true){
                if(analysis.Questions.Count>0&&!(_reviewImport?.Invoke(analysis)??(new ImportReviewWindow(analysis,_characters){Owner=this}.ShowDialog()==true)))return false;
                return ImportIntoExistingChapter(analysis.Project,path,chapter!);
            }
            var destination=ChooseImportTarget(analysis);if(destination==null)return false;
            if(analysis.Questions.Count>0&&!(_reviewImport?.Invoke(analysis)??(new ImportReviewWindow(analysis,_characters){Owner=this}.ShowDialog()==true)))return false;
            return CommitImport(analysis,path,destination);
        }
        catch(ComplexWordDocumentException){OpenViewer(path);return true;}
        catch(OperationCanceledException){return false;}
        catch(Exception ex){Error("No se pudo convertir el documento. La fuente no se modificó.",ex);return false;}
    }
    private void OpenRestoredProject(ScriptProject project)
    {
        var next=new DocumentSession {Project=project,Path=Path.Combine(_local,project.Id+"-restaurado-"+Guid.NewGuid().ToString("N")[..8]+".cgs.json"),Dirty=true};
        next.Lock=LockFor(next.Path);AttachSession(next);SaveNow();RefreshTabs();
    }
    private void SaveWorkspace()
    {
        if(_verificationMode)return;
        try{File.WriteAllText(Path.Combine(_local,"workspace.json"),JsonSerializer.Serialize(new {Paths=_sessions.Where(s=>s.Path.Length>0).Select(s=>s.Path).ToArray(),Active=_session.Path,ExplicitDrafts=_sessions.Where(s=>s.ExplicitDraft).Select(s=>s.Path).ToArray()}));}
        catch(IOException){/* Project files remain authoritative if workspace preferences cannot be written. */}
        catch(UnauthorizedAccessException){ }
    }
    private void ShowEmptyStartup()
    {
        _sessions.Remove(_session);
        ShowHome();
        RefreshTabs();
    }

    private static bool IsEmptyStartupDraft(string path)
    {
        try { return ProjectCodec.IsPristineDraft(ProjectStore.Read(path)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return false; }
    }

    private bool RestoreWorkspace()
    {
        if(_verificationMode)return false;
        var file=Path.Combine(_local,"workspace.json");if(!File.Exists(file))return false;
        try
        {
            using var data=JsonDocument.Parse(File.ReadAllText(file));
            var paths=data.RootElement.GetProperty("Paths").EnumerateArray().Select(x=>x.GetString()).Where(x=>x!=null&&File.Exists(x)).Take(20).ToList();
            var explicitDrafts=data.RootElement.TryGetProperty("ExplicitDrafts",out var saved)
                ? saved.EnumerateArray().Select(x=>x.GetString()).ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string?>(StringComparer.OrdinalIgnoreCase);
            foreach(var path in paths)
            {
                bool keep=explicitDrafts.Contains(path);
                if(!keep && IsEmptyStartupDraft(path!))continue;
                if(OpenProject(path!,true))_session.ExplicitDraft=keep;
            }
            if(_sessions.All(s=>s.Path.Length==0))ShowEmptyStartup();
            var active=data.RootElement.GetProperty("Active").GetString();var session=_sessions.FirstOrDefault(s=>s.Path==active);if(session!=null)SwitchSession(session);
            SaveWorkspace();
            return true;
        }
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException){return false;}
    }
}
