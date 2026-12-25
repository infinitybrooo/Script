using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;

public partial class MainWindow
{
    internal ExteriorLibraryState ExteriorNavigation {get;}=new();
    internal IReadOnlyList<RecentScript> ExteriorRecent=>_preferences.Recent.Where(r=>CanShowRecent(r.Path)).ToList();
    internal StudioIdentity? ExteriorIdentity=>_profile;
    internal FrameworkElement ExteriorAvatar(int size){var view=(Border)Avatar(_profile,size);_ = LoadPhoto(_profile,view);return view;}
    internal void ShowExteriorAdministration(string section,bool createProject=false)
    {
        var window=new StudioAccountWindow(NativeAccount,Catalog.Read(),Catalog,_baseCharacters){Owner=this,InitialSection=section,CreateProjectOnLoad=createProject};window.ShowDialog();
        if(!_isClosing&&HomeSurface.Visibility==Visibility.Visible)ShowStudioHome();
        _ = ReconcileApiProduction();
    }
    internal async void ShowExteriorAccount(){new ExteriorAccountWindow(_identityAccount,()=>ShowExteriorAdministration("Proyectos")){Owner=this}.ShowDialog();await RefreshProfile();_ = ReconcileApiProduction();if(!_isClosing&&HomeSurface.Visibility==Visibility.Visible)ShowStudioHome();}
    internal void ShowExteriorCharacter(StudioProject project,string id)
    {
        if(!RequireStudioProject(project.ProjectId))return;
        var browser=new CharacterBrowser(CharacterBrowserCast(project,id),1,[],_=>{},()=>false,id,CharacterEditor(project),new ScriptProject{Identity=new(){ProjectId=project.ProjectId}}){Owner=this};browser.ShowDialog();
    }
    private StudioCatalog? _studioCatalog;
    private StudioCatalog Catalog=>_studioCatalog??=new StudioCatalog(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","Library"));
    private bool _developmentLibrary;
    private Guid? _castProject;
    private DateTime _castStamp;
    private StudioProject? _cachedProjectCast;
    private StudioProject? ProductionCast
    {
        get
        {
            if(_project.Identity?.ProjectId is not Guid id)return null;
            try{
                var stamp=File.GetLastWriteTimeUtc(Path.Combine(Catalog.Root,"studio-catalog.json"));
                if(_castProject!=id||_castStamp!=stamp){
                    _cachedProjectCast=Catalog.Read().SingleOrDefault(project=>project.ProjectId==id);
                    _castProject=id;_castStamp=stamp;
                }
                return _cachedProjectCast;
            }catch(InvalidDataException){return null;}
        }
    }
    private Action<Character,bool>? DossierEditor()
    {
        if(_project.Identity?.ProjectId==null)return SaveCharacter;
        if(ProductionCast is not {} project || CharacterEditor(project) is not {} edit)return null;
        return (character,_)=>edit(character);
    }
    private List<Character> PublicationCast(ScriptProject document)
    {
        var production=document.Identity?.ProjectId is Guid id?Catalog.Read().SingleOrDefault(p=>p.ProjectId==id):null;
        return CharacterReferences.ForProduction(document,production?.Characters??[],production?.ArchivedCharacters.Values.AsEnumerable()??[]);
    }
    private void ShowStudioHome()
    {
        RequireStudioProject(notify:false);
        ProfileButton.Visibility=Visibility.Collapsed;
        CollaborationBadge.Visibility=Visibility.Collapsed;
        if(PeopleHost.Content is CharacterPanel panel&&!panel.CanLeave())return;
        if(!_verificationMode){Catalog.EnsureCheatGuys(_baseCharacters);DiscoverProductionCopies();}
        _statistics?.Close();
        HomeSurface.Content=new StudioLibraryView(this,Catalog,_developmentLibrary,enabled=>_developmentLibrary=enabled,
            path=>OpenProject(path),()=>New_Click(this,new()),OpenFiles,
            (project,import)=>CreateLibraryDocument(project,import),ShowProjectCharacters,
            ShowRecentDocuments,()=>IncorporateActive(),HideHome,ShowStudioAccount);
        EditorSurface.Visibility=Visibility.Collapsed;HomeSurface.Visibility=Visibility.Visible;
    }
    private readonly StudioAccount _identityAccount=new();
    private void ShowStudioAccount()
    {
        new StudioAccountWindow(_identityAccount,Catalog.Read(),Catalog,_baseCharacters){Owner=this}.ShowDialog();
        _ = ReconcileApiProduction();
        if(_project.Identity?.ProjectId is Guid locked&&!RequireStudioProject(locked,false)){ShowStudioHome();return;}
        if(!_isClosing&&IsLoaded&&!Dispatcher.HasShutdownStarted&&HomeSurface.Visibility==Visibility.Visible)ShowStudioHome();
    }
    private void HideHome()
    {
        if(_sessions.Count==0){ShowStudioHome();return;}
        if(_project.Identity?.ProjectId is Guid id&&!RequireStudioProject(id))return;
        ProfileButton.Visibility=Visibility.Visible;
        HomeSurface.Visibility=Visibility.Collapsed;HomeSurface.Content=null;EditorSurface.Visibility=Visibility.Visible;RenderAll();
        if(Selected!=null)FocusContinuous(Selected.Id);
    }
    private void ShowRecentDocuments()
    {
        ProfileButton.Visibility=Visibility.Collapsed;
        CollaborationBadge.Visibility=Visibility.Collapsed;
        HomeSurface.Content=new RecentDocumentsView(
            _sessions.Where(s=>s.Path.Length>0&&CanShowRecent(s.Path)).Select(s=>new RecentScript(s.Path,s.Project.Title,s.Project.Scenes.Count,DateTimeOffset.Now)).ToList(),
            _preferences.Recent.Where(r=>CanShowRecent(r.Path)).ToList(),_preferences.WorkFolder,path=>OpenProject(path),()=>New_Click(this,new()),
            ()=>{var pick=new OpenFileDialog {Filter=SourceFilter,Multiselect=true};if(pick.ShowDialog(this)!=true)return false;var opened=false;foreach(var path in pick.FileNames)opened|=OpenProject(path);return opened;},
            ()=>{var pick=new OpenFolderDialog {Title="Carpeta de trabajo"};if(pick.ShowDialog(this)==true){_preferences.WorkFolder=pick.FolderName;SavePreferences();}return _preferences.WorkFolder;},HideHome,ShowStudioHome);
    }

    private void ShowProjectCharacters(StudioProject project)
    {
        if(!RequireStudioProject(project.ProjectId))return;
        var draft=project.CharacterDrafts.FirstOrDefault(entry=>CharacterHierarchy.HasDossier(entry.Value.Profile)&&
            project.Characters.All(c=>c.Id!=entry.Key)&&!project.ArchivedCharacters.ContainsKey(entry.Key)).Key;
        var profiles=draft==null?project.Characters:CharacterBrowserCast(project,draft);
        var browser=new CharacterBrowser(profiles,1,[],_=>{},()=>false,draft,CharacterEditor(project),new ScriptProject {Identity=new(){ProjectId=project.ProjectId}}){Owner=this};
        browser.ShowDialog();RenderAll();
    }
    IReadOnlyList<Character> CharacterBrowserCast(StudioProject project,string id)
    {
        if(!project.CharacterDrafts.TryGetValue(id,out var draft))return project.Characters;
        var current=project.CharacterRevisions.GetValueOrDefault(id);
        var text=current==draft.ExpectedRevision?"Hay un borrador local pendiente. ¿Abrirlo para continuar?"
            :$"El borrador local corresponde a la revisión {draft.ExpectedRevision}. La ficha del estudio está en la revisión {current}. ¿Abrir el borrador para revisarlo y, si es necesario, guardarlo sobre la revisión actual?";
        return StudioDialog.Show(this,text,"Borrador de ficha",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes
            ?project.Characters.Where(c=>c.Id!=id).Append(draft.Profile).ToList():project.Characters;
    }
    Action<Character>? CharacterEditor(StudioProject project)
    {
        if(!project.StudioRegistered&&project.DriveFolderId==null)return c=>{Catalog.SaveCharacter(project.ProjectId,c);_castProject=null;};
        if(_profile?.Role!="administrator"&&_studioRoles.GetValueOrDefault(project.ProjectId)!="editor")return null;
        var revisions=new Dictionary<string,long>(project.CharacterRevisions);
        return c=>{
            if(project.ArchivedCharacters.ContainsKey(c.Id))throw new IOException("La ficha está archivada. Restaúrala en el catálogo antes de publicar el borrador.");
            var basis=revisions.GetValueOrDefault(c.Id);
            var saved=SaveStudioCharacter(project.ProjectId,c,basis);
            project.CharacterRevisions[c.Id]=saved.Revision;revisions[c.Id]=saved.Revision;_castProject=null;
        };
    }
    private bool CreateLibraryDocument(StudioProject project,bool import)
    {
        if(!RequireStudioProject(project.ProjectId))return false;
        try
        {
            ScriptProject? parsed=null;string? source=null;
            if(import)
            {
                var pick=new OpenFileDialog {Filter=SourceFilter,Title="Importar una copia a "+project.Name};if(pick.ShowDialog(this)!=true)return false;source=pick.FileName;
                parsed=ReadForLibrary(source,project.Characters);if(parsed==null)return false;
                if(UpdatesChapter(source)){
                    var existing=ChooseWordChapter(out var chapter,project.ProjectId);if(existing==null)return false;
                    if(existing==true)return ImportIntoExistingChapter(parsed,source,chapter!);
                }
            }
            var metadata=new LibraryMetadataWindow(project.Name,parsed,source){Owner=this};if(metadata.ShowDialog()!=true)return false;
            var path=parsed==null?Catalog.CreateDocument(project.ProjectId,metadata.DocumentTitle,metadata.Category,metadata.Season,metadata.Episode):Catalog.Import(project.ProjectId,parsed,source!,metadata.DocumentTitle,metadata.Category,metadata.Season,metadata.Episode);
            return OpenProject(path);
        }
        catch(Exception ex){Error("No se pudo registrar el guion. Los originales se conservan.",ex);return false;}
    }
    private ScriptProject? ReadForLibrary(string source,IEnumerable<Character> cast)
    {
        var extension=Path.GetExtension(source).ToLowerInvariant();ScriptProject? doc;
        if(source.EndsWith(".cgs.json",StringComparison.OrdinalIgnoreCase))doc=ProjectStore.Read(source);
        else if(extension is ".fdx" or ".fountain" or ".txt")
        {
            var review=AnalyzeScreenplay(source,cast);doc=review.Project;
            if(doc==null){OpenViewer(source);return null;}
            if(!ReviewScreenplay(review,cast))return null;
        }
        else if(extension==".pdf")
        {
            OpenViewer(source);var dialog=new AssistedImportWindow {Owner=this};if(dialog.ShowDialog()!=true)return null;doc=ScreenplayAdapters.Fountain(dialog.Text,Path.GetFileNameWithoutExtension(source));
        }
        else if(WordFormats.Contains(extension))
        {
            using var cache=new SourceConversion();var input=extension is ".docx" or ".docm" or ".dotx" or ".dotm"?source:SourceProgressWindow.Run(this,t=>cache.ConvertAsync(source,"docx",t));
            var review=ImportReview.Analyze(input,cast);doc=review.Project;
            if(doc==null){OpenViewer(source);return null;}
            if(review.Questions.Count>0&&new ImportReviewWindow(review,cast.ToList()){Owner=this}.ShowDialog()!=true)return null;
        }
        else{OpenViewer(source);return null;}
        if(doc.ImportWarnings.Count>0&&StudioDialog.Show(this,string.Join("\n",doc.ImportWarnings.Take(8))+"\n\n¿Continuar creando una copia para revisar?","Revisar importación",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return null;
        if(doc.Identity==null){var used=doc.Scenes.SelectMany(s=>s.Blocks).Select(b=>b.CharacterId).ToHashSet();doc.Characters=doc.Characters.Concat(_baseCharacters.Where(c=>used.Contains(c.Id))).GroupBy(c=>c.Id).Select(g=>g.First()).ToList();}
        doc.SourceFileName=Path.GetFileName(source);doc.SourceSha256=LinkedProject.Fingerprint(source);return doc;
    }
    private void IncorporateActive()
    {
        if(!RequireStudioProject())return;
        if(!_developmentLibrary){Error("Abre el modo de desarrollo local desde Inicio para administrar proyectos.");return;}
        var projects=Catalog.Read();if(projects.Count==0){Error("Crea primero un proyecto.");return;}
        var picker=new Window {Title="Incorporar copia del guion activo",Width=470,Height=260,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(picker);
        var panel=new StackPanel {Margin=new Thickness(24)};picker.Content=panel;panel.Children.Add(new TextBlock {Text="Proyecto de destino · se conserva el archivo actual",TextWrapping=TextWrapping.Wrap});var list=new ComboBox {ItemsSource=projects,DisplayMemberPath="Name",SelectedIndex=0,Margin=new Thickness(0,15,0,15)};panel.Children.Add(list);var button=new Button {Content="Clasificar y crear copia"};panel.Children.Add(button);button.Click+=(_,_)=>picker.DialogResult=true;if(picker.ShowDialog()!=true)return;
        var target=(StudioProject)list.SelectedItem;var metadata=new LibraryMetadataWindow(target.Name,_project){Owner=this};if(metadata.ShowDialog()!=true)return;
        try{var path=Catalog.Import(target.ProjectId,_project,_path,metadata.DocumentTitle,metadata.Category,metadata.Season,metadata.Episode);OpenProject(path);}catch(Exception ex){Error("No se pudo incorporar el documento.",ex);}
    }
    private static bool UpdatesChapter(string source)
    {
        var extension=Path.GetExtension(source).ToLowerInvariant();
        return extension is ".fdx" or ".fountain"||WordFormats.Contains(extension);
    }
    // Vincula con el reparto conocido y conserva en la copia las fichas que el texto usa.
    private static ImportAnalysis AnalyzeScreenplay(string path,IEnumerable<Character> cast)
    {
        var known=cast.ToList();var review=ScreenplayAdapters.Analyze(path,known);
        if(review.Project is {} doc)
        {
            var used=doc.Scenes.SelectMany(s=>s.Blocks).Select(b=>b.CharacterId).ToHashSet();
            doc.Characters=doc.Characters.Concat(known.Where(c=>used.Contains(c.Id))).DistinctBy(c=>c.Id).ToList();
        }
        return review;
    }
    private bool ReviewScreenplay(ImportAnalysis review,IEnumerable<Character> cast)=>
        review.Questions.Count==0||(_reviewImport?.Invoke(review)??(new ImportReviewWindow(review,cast.ToList()){Owner=this}.ShowDialog()==true));
    private bool ImportIndependentScreenplay(string path)
    {
        try
        {
            var review=AnalyzeScreenplay(path,_characters);var doc=review.Project;
            if(doc==null){OpenViewer(path);return true;}
            if(doc.ImportWarnings.Count>0&&!_verificationMode&&StudioDialog.Show(this,string.Join("\n",doc.ImportWarnings.Take(8))+"\n\nEl archivo original se conserva. ¿Continuar?","Revisar importación",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return false;
            doc.SourceFileName=Path.GetFileName(path);doc.SourceSha256=LinkedProject.Fingerprint(path);
            var existing=ChooseWordChapter(out var chapter);if(existing==null)return false;
            if(!ReviewScreenplay(review,_characters))return false;
            if(existing==true)return ImportIntoExistingChapter(doc,path,chapter!);
            var target=ChooseImportTarget(review);return target!=null&&CommitImport(review,path,target);
        }
        catch(Exception ex){Error("No se pudo importar. El original se conserva.",ex);return false;}
    }
    private void ImportIndependent()
    {
        var pick=new OpenFileDialog {Filter=SourceFilter,Title="Importar guion independiente · original intacto"};if(pick.ShowDialog(this)!=true)return;
        // Los formatos de guion vinculan sus nombres con el reparto abierto, igual que al abrirlos.
        var screenplay=Path.GetExtension(pick.FileName).ToLowerInvariant() is ".fdx" or ".fountain" or ".txt";
        try{var doc=ReadForLibrary(pick.FileName,screenplay?_characters:[]);if(doc==null)return;
            if(UpdatesChapter(pick.FileName)){var existing=ChooseWordChapter(out var chapter);if(existing==null)return;if(existing==true){ImportIntoExistingChapter(doc,pick.FileName,chapter!);return;}}
            var metadata=new LibraryMetadataWindow("Documento independiente",doc,pick.FileName){Owner=this};if(metadata.ShowDialog()!=true)return;doc.Title=metadata.DocumentTitle;doc.Identity=new(){Category=metadata.Category,Season=metadata.Season,Episode=metadata.Episode};doc.Season=metadata.Season??1;doc.Episode=metadata.Episode;var analysis=new ImportAnalysis(doc,[]);var target=ChooseImportTarget(analysis);if(target!=null)CommitImport(analysis,pick.FileName,target);}
        catch(Exception ex){Error("No se pudo importar una copia.",ex);}
    }
}
