using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using Microsoft.Win32;

namespace CheatGuys.Script;

public partial class MainWindow : Window
{
    private readonly List<Character> _baseCharacters;
    private List<Character> _characters => _project.Identity?.ProjectId != null
        ? CharacterReferences.ForProduction(_project, ProductionCast?.Characters ?? [], ProductionCast?.ArchivedCharacters.Values.AsEnumerable() ?? [])
        : _project.Identity==null?CharacterReferences.Merge(_project.Characters, _library.Concat(_baseCharacters)):_project.Characters;
    private IReadOnlyList<Character> DossierCast => (_project.Identity?.ProjectId == null
        ? _characters : ProductionCast?.Characters ?? []).Where(CharacterHierarchy.HasDossier).ToList();
    private readonly bool _verificationMode;
    private ScriptProject _project {get=>_session.Project;set=>_session.Project=value;}
    private int _sceneIndex {get=>_session.SceneIndex;set=>_session.SceneIndex=value;}
    private Guid? _selected {get=>_session.Selected;set=>_session.Selected=value;}
    private bool _rendering, _focus, _isClosing;
    private bool _dirty {get=>_session.Dirty;set=>_session.Dirty=value;}
    private string _path {get=>_session.Path;set=>_session.Path=value;}
    private FileStream? _projectLock {get=>_session.Lock;set=>_session.Lock=value;}
    private Stack<string> _undo=>_session.Undo;
    private Stack<string> _redo=>_session.Redo;
    private readonly DispatcherTimer _autosave = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private string? _lastEditKey {get=>_session.LastEditKey;set=>_session.LastEditKey=value;}
    private DateTime _lastEdit {get=>_session.LastEdit;set=>_session.LastEdit=value;}
    private readonly string _local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CheatGuysScript", "Prototype");
    private static readonly KeyValuePair<BlockKind, string>[] Kinds =
    [new(BlockKind.Action,"Acción"),new(BlockKind.Dialogue,"Diálogo"),new(BlockKind.Hud,"HUD de Akane"),new(BlockKind.Subjective,"Momento subjetivo"),new(BlockKind.Screen,"Pantalla / chat"),new(BlockKind.ObjectText,"Objeto escrito"),new(BlockKind.Sound,"Sonido"),new(BlockKind.Note,"Nota editorial"),new(BlockKind.Transition,"Transición"),new(BlockKind.SequenceStart,"Inicio de secuencia"),new(BlockKind.SequenceEnd,"Fin de secuencia"),new(BlockKind.Camera,"Plano / cámara"),new(BlockKind.SecondaryHeading,"Encabezado secundario"),new(BlockKind.Intercut,"Intercut"),new(BlockKind.Montage,"Montaje"),new(BlockKind.Flashback,"Flashback"),new(BlockKind.ReturnToPresent,"Regreso al presente"),new(BlockKind.InsertShot,"Inserto / plano detalle"),new(BlockKind.Imported,"Recurso importado")];
    private static readonly KeyValuePair<VoiceMode, string>[] Modes =
    [new(VoiceMode.Spoken,"Presencial"),new(VoiceMode.VoiceOver,"V.O."),new(VoiceMode.OffScreen,"O.S."),new(VoiceMode.Phone,"Teléfono"),new(VoiceMode.AudibleThought,"Pensamiento audible"),new(VoiceMode.Singing,"Canto"),new(VoiceMode.Written,"Mensaje escrito")];
    private Scene ActiveScene => _project.Scenes[_sceneIndex];
    private ScriptBlock? Selected => ActiveScene.Blocks.FirstOrDefault(b => b.Id == _selected);

    public MainWindow(string[] args)
    {
        _verificationMode=args.Contains("--ui-self-test")||args.Contains("--export-fixture")||args.Contains("--export-project")||args.Any(a=>a.StartsWith("--verify-"))||args.Contains("--design-preview")||args.Contains("--preview-studio")||args.Contains("--configure-identity-client")||args.Contains("--export-production-pairs")||args.Contains("--migrate-production-api");
        if(UsesIsolatedAccount(args))_identityAccount=new StudioAccount(Path.Combine(Path.GetTempPath(),"InfinityScript-verify-"+Guid.NewGuid().ToString("N")));
#if INFINITY_MAINTENANCE_QA
        if (ConfigureLocalMaintenance(args) is { } maintenance)
        {
            (_local, _productionConfigOverride, _studioCatalog, _identityAccount) = maintenance;
            _developmentLibrary = true;
            _localMaintenance = true;
        }
#endif
        _sessions.Add(_session);
        InitializeComponent();
        if(!_verificationMode)BeginStartupScreen();
        WindowTheme.Apply(this);
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CheatGuys.Script.Characters.json")!;
        _baseCharacters = JsonSerializer.Deserialize<List<Character>>(stream, ProjectCodec.Options)!;
        _rendering = true;
        var labelFactory=new FrameworkElementFactory(typeof(TextBlock));labelFactory.SetBinding(TextBlock.TextProperty,new Binding("Value"));
        var labelTemplate=new DataTemplate {VisualTree=labelFactory};
        TypePicker.ItemsSource = Kinds; TypePicker.ItemTemplate=labelTemplate; TypePicker.SelectedValuePath = "Key";
        ModePicker.ItemsSource = Modes; ModePicker.ItemTemplate=labelTemplate; ModePicker.SelectedValuePath = "Key";
        CharacterPicker.SelectedValuePath="Id"; CharacterPicker.ItemsSource = _characters; CharacterPicker.SelectedIndex = 0;
        SeasonPicker.ItemsSource = new[] {1,2,3,4}; SeasonPicker.SelectedItem = 1;
        _rendering = false;
        InitializeDesktopFeatures();LoadCharacterLibrary();BuildCommandMenu();InitializeStudio();InitializeStudioAccessWatch();InitializeNativeCollaboration();InitializeDriveAutosave();
        Directory.CreateDirectory(_local);
        _autosave.Tick += (_, _) => SavePendingSessions();
        _statsTimer.Tick += (_, _) => RenderStats(onlyIfChanged:true);
        PreviewKeyDown += GlobalKeys;
        Closing += OnClosing;
        Loaded += async (_, _) =>
        {
#if INFINITY_MAINTENANCE_QA
            if (!_verificationMode && !_localMaintenance) _ = CheckWindowsUpdates();
#else
            if(!_verificationMode)_ = CheckWindowsUpdates();
#endif
#if INFINITY_MAINTENANCE_QA
            if (args.Length == 2 && args[0] == "--verify-maintenance-qa")
            {
                await VerifyMaintenanceAccount(args[1]);
                Close();
                return;
            }
#endif
            if(args.Length==2&&args[0]=="--verify-project-cast"){await VerifyProjectCast(args[1]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-character-references"){await VerifyCharacterReferences(args[1],args[2]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-brand-startup"){await VerifyBrandStartup(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-workflow"){await VerifyWorkflow(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-ui-refresh"){await VerifyUiRefresh(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-w234"){await VerifyChapterMockups(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-library-mockup"){await VerifyLibraryMockup(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-document-tabs"){VerifyDocumentTabs(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-text-safety"){await VerifyTextSafety(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-typing-performance"){await VerifyTypingPerformance(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-studio-access"){await VerifyStudioAccess(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-word-chapter"){VerifyWordChapter(args[1]);Close();return;}
            if(args.Length==3&&args[0]=="--export-production-pairs"){_productionConfigOverride=args[2];_studioCatalog=new StudioCatalog(Path.Combine(Path.GetDirectoryName(args[2])!,"Library"));ExportProductionPairs(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-insights"){await VerifyInsights(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-presentation"){await VerifyPresentation(args[1]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-windows-updater"){await VerifyWindowsUpdates(args[1],args[2]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-windows-ota-live"){await VerifyLiveWindowsOta(args[1]);return;}
            if(args.Length==2&&args[0]=="--verify-sync-review"){await VerifySyncReview(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-session-recovery"){await VerifySessionRecovery(args[1]);Close();return;}
            if(args.Length==2&&args[0]=="--verify-production"){VerifyProductionCopies(args[1]);Close();return;}
            if(args.Length==3&&args[0]=="--migrate-production-api"){MigrateProductionApi(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-api-production"){await AuditProductionApi(args[1],args[2]);Close();return;}
            if(args.Length==4&&args[0]=="--verify-studio-cast"&&args[1] is "inventory" or "preview" or "apply" or "sync"){
                await RunStudioCastRecovery(args[1],args[2],args[3]);Close();return;
            }
            if(args.Length==2&&args[0]=="--verify-api-sync"){await RunApiSyncChecks(args[1]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-collaboration"){await VerifyCollaboration(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-collaboration-official"){await VerifyOfficialCollaboration(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-drive-autosave"){await VerifyAutomaticDrive(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-native-editor"){await VerifyNativeEditor(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-native-profile"){await VerifyNativeProfile(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-real-pair"){await VerifyRealPair(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-real-pair-close"){await ResumeRealPairClose(args[1],args[2]);Close();return;}
            if(args.Contains("--verify-real-peer"))return;
            if(args.Length==2&&args[0]=="--verify-identity"){await RunIdentityChecks(args[1]);Close();return;}
            if(args.Length==3&&args[0]=="--configure-identity-client"){try{await _identityAccount.ImportClient(args[1]);File.WriteAllText(args[2],"Configuración de identidad importada y protegida para el usuario de Windows. Sin sesión ni acceso a Drive concedidos.");}catch(Exception){File.WriteAllText(args[2],"FAILED: no se pudo importar la configuración de identidad.");}Close();return;}
            if(args.Length==2&&args[0]=="--preview-studio"){_studioCatalog=new StudioCatalog(args[1]);var sample=Catalog.Create("Proyecto de prueba · sin producción");var path=Catalog.CreateDocument(sample.ProjectId,"CheatSad!",ScriptCategory.Minisode,4,"14");OpenProject(path);ShowStudioHome();return;}
            if(args.Length==3&&args[0]=="--verify-studio"){RunStudioChecks(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-blocks"){RunBlockChecks(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-inputs"){RunInputChecks(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-dossier"){RunDossierChecks(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-redesign"){RunRedesignChecks(args[1],args[2]);Close();return;}
            if(args.Length==2&&args[0]=="--design-preview")
            {_preferences.View=3;ViewPicker.SelectedIndex=3;_project=ProjectStore.Read(args[1]);_path=Path.Combine(Path.GetTempPath(),"CheatGuysPreview-"+Guid.NewGuid().ToString("N")+".cgs.json");AcquireInitialLock();_selected=_project.Scenes[0].Blocks.FirstOrDefault(b=>b.Kind==BlockKind.Dialogue)?.Id;RenderAll();return;}
            if(args.Length==3&&args[0]=="--verify-opening"){await RunOpeningChecks(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-features"){RunFeatureChecks(args[1],args[2]);Close();return;}
            if(args.Length==3&&args[0]=="--verify-chapter"){RunChapterChecks(args[1],args[2]);Close();return;}
            if (args.Length==2 && args[0]=="--ui-self-test")
            {
                RunUiChecks(args[1]); Close(); return;
            }
            if (args.Contains("--smoke"))
            {
                _project = Fixtures.Demo();
                _path = Path.Combine(_local, "Prueba-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".cgs.json");
                AcquireInitialLock(); _dirty = true; _selected = _project.Scenes[0].Blocks[1].Id; RenderAll(); SaveNow(); return;
            }
            if ((args.Length == 2 && args[0] == "--export-fixture") || (args.Length==3 && args[0]=="--export-project"))
            {
                var exportFolder=args[^1];
                try
                {
                    Directory.CreateDirectory(exportFolder); _project = args[0]=="--export-project"?ProjectStore.Read(args[1]):Fixtures.Demo();
                    ProjectStore.Save(Path.Combine(exportFolder, "fixture.cgs.json"), _project);
                    ScriptExport.Docx(_project, _characters, Path.Combine(exportFolder, "fixture.docx"));
                    ScriptExport.Pdf(_project, _characters, Path.Combine(exportFolder, "fixture.pdf"));
                    ScriptExport.Csv(_project,_characters,Path.Combine(exportFolder,"fixture.csv"));
                    File.WriteAllText(Path.Combine(exportFolder, "export-result.txt"), "OK");
                }
                catch(Exception ex) { File.WriteAllText(Path.Combine(exportFolder, "export-result.txt"), ex.ToString()); }
                Close(); return;
            }
            try{
            await System.Windows.Threading.Dispatcher.Yield(DispatcherPriority.Render);
            StartupStatus("Recuperando tu cuenta…");
            if(!_verificationMode)await RefreshProfile();
            StartupStatus("Abriendo tu biblioteca y borradores…");
            var supplied=args.FirstOrDefault(a=>a.EndsWith(".cgs.json",StringComparison.OrdinalIgnoreCase)||(Path.GetExtension(a).ToLowerInvariant() is ".fdx" or ".fountain")||WordFormats.Contains(Path.GetExtension(a).ToLowerInvariant())||ViewFormats.Contains(Path.GetExtension(a).ToLowerInvariant()));
            if (supplied != null && OpenProject(supplied)) return;
            if(supplied==null&&RestoreWorkspace()){ShowHome();return;}
            var lastFile = Path.Combine(_local, "last-project.txt");
            if (supplied == null && File.Exists(lastFile))
            {
                var last = File.ReadAllText(lastFile);
                if (File.Exists(last) && !IsEmptyStartupDraft(last) && OpenProject(last,true)){ShowHome();return;}
            }
            ShowEmptyStartup();
            }finally{await EndStartupScreen();if(!_verificationMode)_=RefreshProductionAfterStartup();}
        };
    }

    private string DraftPath(ScriptProject project)=>Path.Combine(!_verificationMode&&Directory.Exists(_preferences.WorkFolder)?_preferences.WorkFolder:_local,project.Id.ToString("N")+".cgs.json");
    private string NewDraftPath() => DraftPath(_project);
    private FileStream LockFor(string path) => new(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    private void AcquireInitialLock() { _projectLock = LockFor(_path); }
    private void Error(string message, Exception? ex = null) => StudioDialog.Show(this, message + (ex == null ? "" : "\n\n" + ex.Message), "CheatGuys Script", MessageBoxButton.OK, MessageBoxImage.Warning);
    private void Capture(string? editKey = null)
    {
        if (editKey == null || _lastEditKey != editKey || (DateTime.UtcNow - _lastEdit).TotalSeconds > 1.4)
        {
            _undo.Push(ProjectCodec.Encode(_project));
            if (_undo.Count > 120) { var latest = _undo.Take(100).Reverse().ToArray(); _undo.Clear(); foreach(var s in latest) _undo.Push(s); }
        }
        _redo.Clear(); _lastEditKey = editKey; _lastEdit = DateTime.UtcNow;
    }
    private void Changed(bool render = false)
    {
        _project.Revision++; _project.UpdatedAt = DateTimeOffset.UtcNow; _dirty = true;MarkDriveChanged(_session);
        SaveStatus.Text = "Cambios locales · guardado pendiente…";
        RevisionStatus.Text = $"Escena {_sceneIndex+1} / {_project.Scenes.Count} · {Kinds.FirstOrDefault(k=>k.Key==(Selected?.Kind??BlockKind.Action)).Value}";
        _autosave.Stop(); _autosave.Start();
        CaptureLiveChanges(_session);RefreshTabs();
        // Las cifras se recalculan al dejar de escribir; guardar, exportar o cambiar de pestaña las adelantan.
        if (render) RenderAll(); else { _statsTimer.Stop(); _statsTimer.Start(); }
    }
    private void Mutate(Action action) { if(!CanWriteDocument()){SaveStatus.Text=WorkflowMessages.Describe("workflow_edit_forbidden");return;}Capture(); action(); Changed(true); }
    private readonly IDocumentRepository _documentRepository=new LocalDocumentRepository();
    private bool SaveNow(){var saved=SaveSession(_session);FlushStats();return saved;}
    private readonly DispatcherTimer _statsTimer=new(){Interval=TimeSpan.FromMilliseconds(300)};
    private (string Key,object Muted)? _statsShown;
    private void FlushStats(){if(_statsTimer.IsEnabled)RenderStats(onlyIfChanged:true);}
    private void SavePendingSessions(){_autosave.Stop();foreach(var session in _sessions)SaveSession(session);FlushStats();RefreshTabs();}
    private bool SaveSession(DocumentSession session)
    {
        if (!session.Dirty) return !session.ExternalConflict;
        try
        {
            session.DiskHash=_documentRepository.Save(session.Path,session.Project,session.DiskHash); session.Dirty=false;session.ExternalConflict=false;Remember(session);
            if(!_verificationMode&&session==_session)File.WriteAllText(Path.Combine(_local, "last-project.txt"), session.Path);
            if(_developmentLibrary)Catalog.Update(session.Project,session.Path);
            session.SaveStatus="Guardado en este equipo · "+DateTime.Now.ToString("HH:mm");
            if(!_verificationMode&&session.Project.Identity?.ProjectId is Guid projectId&&Production(projectId)?.Mode=="api"&&Catalog.Project(projectId).Documents.Any(d=>d.DocumentId==session.Project.Id)){File.WriteAllText(session.Path+".pending","Pendiente de confirmación por Drive API");PendingDriveQueue.Track(session.Path,session.Project,_profile?.Sub);Catalog.SetSyncState(projectId,session.Project.Id,"Guardado local · subida pendiente");session.SaveStatus+=" · Drive pendiente";}
            if(session==_session){SaveStatus.Text=session.SaveStatus;SaveStatus.ToolTip=session.Path;RefreshDriveIndicator(session);}
            return true;
        }
        catch(Exception ex)
        {
            if(ex is ExternalProjectChangeException)session.ExternalConflict=true;
            session.SaveStatus="Error de guardado · conserva la pestaña y usa Guardar copia";
            if(session==_session){SaveStatus.Text=session.ExternalConflict?"Cambio externo detectado · pulsa Cambios externos":session.SaveStatus;SaveStatus.ToolTip=ex.Message;UpdateConflict();}return false;
        }
    }
    private void RenderAll()
    {
        _rendering = true;
        try
        {
        _sceneIndex = Math.Clamp(_sceneIndex,0,_project.Scenes.Count-1);
        var caret=MarkCaret();
        _drawn=null;_drawFailed=false;
        TitleInput.Text = _project.Title; EpisodeInput.Text = _project.Episode; SeasonPicker.SelectedItem = _project.Season;
        ApplyWorkflowEditorState();
        DocumentTitle.Text = _project.Title; Title = _project.Title + " — Infinity Brothers Script Editor · "+(Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)??"");
        Breadcrumb.Text = "GUION / "+ScriptText.DocumentLabel(_project);
        SceneList.ItemsSource = _project.Scenes.Select((s,i) => $"{_project.Episode}.{i+1:00}   {s.Heading}").ToList(); SceneList.SelectedIndex = _sceneIndex;
        HeadingInput.Text = ActiveScene.Heading;
        if (Selected == null) _selected = ActiveScene.Blocks.FirstOrDefault()?.Id;
        RenderContinuous();RenderBlocks();RefreshSceneLabels();
        _drawn=(_session,_project.Id,ActiveScene.Id);
        if(caret!=null)RestoreCaret(caret);
        SyncSelection();
        }
        finally{_rendering=false;if(_drawn==null)DrawFailed();}
        RenderStats();
        RevisionStatus.Text = $"Escena {_sceneIndex+1} / {_project.Scenes.Count} · {Kinds.FirstOrDefault(k=>k.Key==(Selected?.Kind??BlockKind.Action)).Value}";
        RefreshTabs();ApplyView();UpdateConflict();
    }
    private Character? CharacterFor(string? id)
    {
        if(id==null)return null;
        if(_project.Identity?.ProjectId==null)return _characters.FirstOrDefault(character=>character.Id==id);
        var production=ProductionCast;
        return production?.Characters.FirstOrDefault(character=>character.Id==id)
            ??production?.ArchivedCharacters.GetValueOrDefault(id)
            ??_project.Characters.FirstOrDefault(character=>character.Id==id);
    }
    private string CharacterNameFor(string? id) => CharacterFor(id)?.Name??"[PERSONAJE SIN ASIGNAR]";
    // Mismo criterio que CharacterFor, con el elenco leído una sola vez. Vale para una pasada; no se conserva.
    private Func<string?,string> CharacterNames()
    {
        var studio=_project.Identity?.ProjectId!=null;var production=studio?ProductionCast:null;
        var names=new Dictionary<string,string>(StringComparer.Ordinal);
        void Add(string? id,string name){if(id!=null)names.TryAdd(id,name);}
        if(!studio)foreach(var c in _characters)Add(c.Id,c.Name);
        else
        {
            foreach(var c in production?.Characters??[])Add(c.Id,c.Name);
            if(production!=null)foreach(var entry in production.ArchivedCharacters)Add(entry.Key,entry.Value.Name);
            foreach(var c in _project.Characters)Add(c.Id,c.Name);
        }
        return id=>id!=null&&names.TryGetValue(id,out var name)?name:"[PERSONAJE SIN ASIGNAR]";
    }
    private void SelectBlock(Guid id)
    {
        if (_selected==id) return;
        _selected=id; var before=_rendering;_rendering=true;
        try{SyncSelection();}finally{_rendering=before;}
    }
    private void SyncSelection()
    {
        SyncBlockBorders();
        var b=Selected;
        var choices=DossierCast;
        if(b?.CharacterId is string id&&choices.All(c=>c.Id!=id)&&_characters.FirstOrDefault(c=>c.Id==id) is {} historical)
            choices=choices.Append(historical).ToList();
        CharacterPicker.ItemsSource=choices;
        CharacterPicker.SelectedValue=b?.CharacterId??choices.FirstOrDefault()?.Id;
        if(b!=null)
        {
            TypePicker.SelectedValue=b.Kind;ModePicker.SelectedValue=b.Mode;
            if(b.CharacterId!=null)CharacterPicker.SelectedValue=b.CharacterId;
            else if(b.Kind is BlockKind.Dialogue or BlockKind.Subjective)CharacterPicker.SelectedItem=null;
        }
        DialogueOptions.Visibility=b?.Kind is BlockKind.Dialogue or BlockKind.Subjective?Visibility.Visible:Visibility.Collapsed;
        CharacterPicker.IsEnabled = b?.Kind is BlockKind.Dialogue or BlockKind.Subjective;
        ModePicker.IsEnabled = b?.Kind==BlockKind.Dialogue;
        var character = CharacterPicker.SelectedItem as Character;
        var incidental=b==null?null:DialoguePresentation.IncidentalName(b);
        IncidentalSpeakerButton.Visibility=b?.Kind==BlockKind.Dialogue?Visibility.Visible:Visibility.Collapsed;
        IncidentalSpeakerButton.IsEnabled=CanWriteDocument();
        OpenDossierButton.IsEnabled=character!=null&&CharacterHierarchy.HasDossier(character);
        if(!OpenDossierButton.IsEnabled)character=null;
        CharacterName.Text = incidental??character?.FullName??"Selecciona un personaje";
        VoiceText.Text=character==null?"Selecciona un personaje para consultar su voz.":CharacterDossier.Field(character,"voice",_project.Season).Text;
        ContextTraits.Text=character==null?"":CharacterDossier.Field(character,"personality",_project.Season).Text+"\n\n"+CharacterDossier.Field(character,"acting",_project.Season).Text;
        SourceButton.IsEnabled=Uri.TryCreate(character?.SourceUrl,UriKind.Absolute,out var sourceUri)&&sourceUri.Scheme==Uri.UriSchemeHttps;
        BlockHelp.Text=b?.Kind switch {
            BlockKind.Hud=>"Interfaz privada de Akane. El texto visible no cuenta como voz. El cierre delimita la escritura, no una desaparición gráfica.",
            BlockKind.Subjective=>"Identifica al propietario. Una imagen subjetiva no se convierte en un hecho externo.",
            BlockKind.Dialogue=>"Elige personaje y modalidad. Una intervención es un bloque, incluso si contiene saltos de línea. Acotaciones y texto se guardan por separado.",
            BlockKind.Screen or BlockKind.ObjectText=>"El texto pertenece al dispositivo u objeto indicado. No se considera hablado sin una intervención audible explícita.",
            BlockKind.Transition=>"Corte o transición escrita. No añade una escena ni un parlamento. El texto se conserva al exportar.",
            BlockKind.SequenceStart or BlockKind.SequenceEnd=>"Delimita una secuencia. Sus acciones y diálogos siguen siendo elementos independientes.",
            BlockKind.Note=>"Nota de trabajo. Se conserva en el proyecto y queda fuera de Word/PDF y del conteo.",_=>"Acción o indicación observable. Cada bloque se conserva con una identidad propia al guardar." };
    }
    // The status bar names the chapter, never the internal .cgs.json file.
    internal static string ChapterLabel(ScriptProject project)=>project.Title+(string.IsNullOrWhiteSpace(project.Episode)?"":$" · T{project.Identity?.Season??project.Season} · E{project.Episode}");
    private void RenderStats(bool onlyIfChanged=false)
    {
        _statsTimer.Stop();
        if(_characters==null)return;
        var stats=ScriptStatistics.Calculate(_project,_characters);
        var timing=Timing();
        var duration=DurationLine(timing);
        RefreshStatistics();
        var shown=(string.Join("\n",stats.Select(s=>$"{s.Name}\t{s.Spoken}\t{s.Words}\t{s.Scenes}\t{s.Thoughts}\t{s.Songs}\t{s.Written}"))+"\n"+duration,FindResource("Muted"));
        if(onlyIfChanged&&_statsShown==shown)return;
        _statsShown=shown;
        StatsSummary.Text=$"{stats.Sum(s=>s.Spoken)} parlamentos hablados · {stats.Sum(s=>s.Words)} palabras\n{stats.Sum(s=>s.Thoughts)} pensamientos audibles · {stats.Sum(s=>s.Songs)} cantos · {stats.Sum(s=>s.Written)} mensajes\n{duration}";
        StatsSummary.FontSize=13;
        StatsHost.Children.Clear();
        foreach(var row in stats)
        {
            var panel=new StackPanel { Margin=new Thickness(0,0,0,12) };
            // Name on the left and its count labelled on the right, so the figure is never a bare number.
            var head=new DockPanel();
            var count=new TextBlock { Text=row.Spoken==1?"1 parlamento":$"{row.Spoken} parlamentos",Margin=new Thickness(12,0,0,0),Foreground=(Brush)FindResource("Muted") };
            DockPanel.SetDock(count,Dock.Right);head.Children.Add(count);
            head.Children.Add(new TextBlock { Text=row.Name,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis });
            panel.Children.Add(head);
            panel.Children.Add(new TextBlock {Text=$"{row.Words} palabras · {row.Scenes} escenas con voz",FontSize=12,Foreground=(Brush)FindResource("Muted")});
            StatsHost.Children.Add(panel);
        }
        if(stats.Count==0)StatsHost.Children.Add(new TextBlock {Text="El guion todavía no tiene diálogos.",TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Muted")});
    }
    private void Metadata_Changed(object sender,TextChangedEventArgs e)
    {
        if(_rendering || TitleInput==null || EpisodeInput==null||!CanWriteDocument())return;
        Capture("metadata");_project.Title=TitleInput.Text;_project.Episode=EpisodeInput.Text;
        var rendering=_rendering;_rendering=true;
        try{SceneList.ItemsSource=_project.Scenes.Select((s,i)=>$"{_project.Episode}.{i+1:00}   {s.Heading}").ToList();SceneList.SelectedIndex=_sceneIndex;}
        finally{_rendering=rendering;}
        DocumentTitle.Text=_project.Title;Title=_project.Title+" — Infinity Brothers Script Editor · "+(Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)??"");Changed();
    }
    private void Heading_Changed(object sender,TextChangedEventArgs e)
    {
        if(_rendering||!CanWriteDocument()||!DrawnCurrent)return;Capture("heading"+ActiveScene.Id);ActiveScene.Heading=HeadingInput.Text;ActiveScene.SourceHeading=null;
        _rendering=true;
        try{SceneList.ItemsSource=_project.Scenes.Select((s,i)=>$"{_project.Episode}.{i+1:00}   {s.Heading}").ToList();SceneList.SelectedIndex=_sceneIndex;}
        finally{_rendering=false;}
        _continuousStale=true;Changed();
    }
    private void Season_Changed(object sender,SelectionChangedEventArgs e) { if(_rendering||SeasonPicker.SelectedItem is not int season)return;Mutate(()=>_project.Season=season); }
    private void Scene_Changed(object sender,SelectionChangedEventArgs e) {if(_rendering||SceneList.SelectedIndex<0)return;_sceneIndex=SceneList.SelectedIndex;_selected=null;RenderAll();}
    private void Type_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(_rendering||Selected==null||TypePicker.SelectedValue is not BlockKind kind)return;
        var b=Selected;Mutate(()=>{DialoguePresentation.SetKind(b,kind);if(kind is BlockKind.Dialogue or BlockKind.Subjective)b.CharacterId??=DossierCast.FirstOrDefault()?.Id;});
    }
    private void Character_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(_rendering||Selected==null||CharacterPicker.SelectedItem is not Character c)return;
        var b=Selected;Mutate(()=>{DialoguePresentation.SetSpeaker(b,c.Id);});
    }
    private void Mode_Changed(object sender,SelectionChangedEventArgs e)
    {if(_rendering||Selected==null||ModePicker.SelectedValue is not VoiceMode mode)return;var b=Selected;Mutate(()=>DialoguePresentation.SetMode(b,mode));}
    private void AddBlock_Click(object sender,RoutedEventArgs e)=>AddBlock();
    private void AddBlock()
    {
        var kind=TypePicker.SelectedValue is BlockKind k && k!=BlockKind.Imported?k:BlockKind.Action;
        var block=new ScriptBlock {Kind=kind,CharacterId=(CharacterPicker.SelectedItem as Character)?.Id,Mode=ModePicker.SelectedValue is VoiceMode v?v:VoiceMode.Spoken};
        Mutate(()=>{var index=ActiveScene.Blocks.FindIndex(b=>b.Id==_selected);ActiveScene.Blocks.Insert(index<0?ActiveScene.Blocks.Count:index+1,block);_selected=block.Id;});
        FocusContinuous(block.Id);
    }
    private void AddScene_Click(object sender,RoutedEventArgs e)=>Mutate(()=>{_project.Scenes.Add(new Scene {Blocks=[new ScriptBlock {Kind=BlockKind.Action}]});_sceneIndex=_project.Scenes.Count-1;_selected=null;});
    private void RemoveBlock(Guid id)
    {
        if(!ActiveScene.Blocks.Any(b=>b.Id==id))return;
        Mutate(()=>{ActiveScene.Blocks.RemoveAll(b=>b.Id==id);if(ActiveScene.Blocks.Count==0)ActiveScene.Blocks.Add(new ScriptBlock());_selected=ActiveScene.Blocks.First().Id;});
    }
    private void MoveBlock(Guid id,int direction)
    {
        var index=ActiveScene.Blocks.FindIndex(b=>b.Id==id);var next=index+direction;
        if(index<0||next<0||next>=ActiveScene.Blocks.Count)return;
        Mutate(()=>{var block=ActiveScene.Blocks[index];ActiveScene.Blocks.RemoveAt(index);ActiveScene.Blocks.Insert(next,block);_selected=id;});
    }
    private void Undo_Click(object sender,RoutedEventArgs e)=>Undo(false);
    private void Redo_Click(object sender,RoutedEventArgs e)=>Undo(true);
    private void Undo(bool redo)
    {
        if(!CanWriteDocument())return;
        var from=redo?_redo:_undo;var to=redo?_undo:_redo;if(from.Count==0)return;
        var writing=Writing;var before=_project;
        var revision=_project.Revision;to.Push(ProjectCodec.Encode(_project));_project=ProjectCodec.Decode(from.Pop());_project.Revision=revision;
        var (scene,gone)=SameScene(before,_sceneIndex,_project);_sceneIndex=scene;
        _lastEditKey=null;Changed(true);if(gone&&writing)LeaveEditor();
    }
    private bool OpenProject(string path,bool quiet=false)
    {
        if(PeopleHost.Content is CharacterPanel panel&&!panel.CanLeave())return false;
        if(Path.GetExtension(path).ToLowerInvariant() is ".fdx" or ".fountain")return ImportIndependentScreenplay(path);
        if(WordFormats.Contains(Path.GetExtension(path).ToLowerInvariant()))return ImportWord(path);
        if(ViewFormats.Contains(Path.GetExtension(path).ToLowerInvariant())){OpenViewer(path);return true;}
        var existing=_sessions.FirstOrDefault(s=>s.Path.Length>0&&Path.GetFullPath(s.Path).Equals(Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase));
        if(existing!=null){SwitchSession(existing);return true;}
        if(backgroundDriveSession is {} queued&&string.Equals(Path.GetFullPath(queued.Path),Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase)){
            if(queued.Project.Identity?.ProjectId is Guid queuedProject&&!RequireStudioProject(queuedProject,!quiet))return false;
            // La subida pudo terminar durante la espera y soltar el archivo: se abre de nuevo desde el disco.
            if(!ReferenceEquals(backgroundDriveSession,queued))return OpenProject(path,quiet);
            AttachSession(queued);return true;
        }
        FileStream? nextLock=null;
        try
        {
            nextLock=LockFor(path);var loaded=_documentRepository.Read(path);var candidate=loaded.Project;if(candidate.Identity?.ProjectId is Guid studioId&&!RequireStudioProject(studioId,!quiet)){nextLock.Dispose();return false;}
            // Una sincronización pudo actualizar el archivo durante la espera.
            if(LinkedProject.Fingerprint(path)!=loaded.Revision){
                loaded=_documentRepository.Read(path);candidate=loaded.Project;
                if(candidate.Identity?.ProjectId is Guid current&&!RequireStudioProject(current,!quiet)){nextLock.Dispose();return false;}
            }
            var next=new DocumentSession {Project=candidate,Path=Path.GetFullPath(path),Lock=nextLock,DiskHash=loaded.Revision,SaveStatus="Proyecto abierto · "+ChapterLabel(candidate)};
            AttachSession(next);Remember(next);if(!_verificationMode)ReviewOpenedDocument(next);SaveStatus.ToolTip=_path;if(!_verificationMode)File.WriteAllText(Path.Combine(_local,"last-project.txt"),_path);return true;
        }
        catch(Exception ex){nextLock?.Dispose();if(!quiet)Error("No se pudo abrir el proyecto. Puede estar abierto en otra ventana, dañado o ser incompatible. La copia .bak conserva el guardado anterior.",ex);return false;}
    }
    private void Open_Click(object sender,RoutedEventArgs e)=>OpenFiles();
    private bool OpenFiles()
    {var dialog=new OpenFileDialog {Filter=SourceFilter,Title="Abrir en una pestaña nueva",Multiselect=true};if(dialog.ShowDialog(this)!=true)return false;var opened=false;foreach(var file in dialog.FileNames)opened|=OpenProject(file);return opened;}
    private void New_Click(object sender,RoutedEventArgs e)
    {
        if(PeopleHost.Content is CharacterPanel panel&&!panel.CanLeave())return;
        var next=new DocumentSession {Project=new ScriptProject {Identity=new()},ExplicitDraft=true};next.Path=DraftPath(next.Project);next.Lock=LockFor(next.Path);next.Dirty=true;AttachSession(next);SaveNow();RefreshTabs();
    }
    private void SaveAs_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new SaveFileDialog {Filter="Proyecto CheatGuys (*.cgs.json)|*.cgs.json",DefaultExt=".cgs.json",FileName=SafeFileName(_project.Title)+".cgs.json"};
        if(dialog.ShowDialog(this)!=true)return;
        if(string.Equals(Path.GetFullPath(dialog.FileName),Path.GetFullPath(_path),StringComparison.OrdinalIgnoreCase)){_dirty=true;SaveNow();return;}
        FileStream? next=null;
        try{next=LockFor(dialog.FileName);ProjectStore.Save(dialog.FileName,_project);_session.DiskHash=LinkedProject.Fingerprint(dialog.FileName);_session.ExternalConflict=false;_projectLock?.Dispose();_projectLock=next;_path=dialog.FileName;_dirty=true;SaveNow();RefreshTabs();SaveWorkspace();}
        catch(Exception ex){next?.Dispose();Error("No se pudo guardar la copia. El proyecto actual permanece abierto.",ex);}
    }
    private void OnClosing(object? sender,CancelEventArgs e)
    { if(_verificationMode){foreach(var session in _sessions)session.Lock?.Dispose();_isClosing=true;return;}if(PeopleHost.Content is CharacterPanel panel&&!panel.CanLeave()){e.Cancel=true;return;}try{WaitForClosedDrive();}catch(OperationCanceledException){e.Cancel=true;return;} _externalPoll.Stop();_autosave.Stop();foreach(var session in _sessions)if(!SaveSession(session)||!SaveProductionCopy(session)){e.Cancel=true;SwitchSession(session);if(!_verificationMode)_externalPoll.Start();Error("Hay cambios sin guardar en esta pestaña. Usa Guardar copia antes de cerrar.");return;}SaveWorkspace();foreach(var session in _sessions)session.Lock?.Dispose();_isClosing=true; }
    private void Focus_Click(object sender,RoutedEventArgs e)
    {
        _focus=!_focus;ApplyPanelLayout();
        FocusButton.ToolTip=_focus?"Salir de concentración · F11":"Concentración · F11";
        if(_workspace=="script"&&Selected!=null)FocusContinuous(Selected.Id);
    }
    private void Source_Click(object sender,RoutedEventArgs e)
    {if(CharacterPicker.SelectedItem is Character c&&Uri.TryCreate(c.SourceUrl,UriKind.Absolute,out var uri)&&uri.Scheme==Uri.UriSchemeHttps)Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
    private void Drive_Click(object sender,RoutedEventArgs e)=>CreateDriveFolderWindow().ShowDialog();
    private void AdvancedDrive()=>new DriveWindow(()=>{if(!SaveNow())throw new IOException("Guarda una copia local antes de respaldar.");return ProjectCodec.Clone(_project);},project=>OpenRestoredProject(project)){Owner=this}.ShowDialog();
    private static string SafeFileName(string value)=>string.Concat(value.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c));
    private void Export_Click(object sender,RoutedEventArgs e){FlushStats();if(_session.Workflow?.Workflow?.Stage=="final"){OpenProductionDownload();return;}OpenExport(this);}
    // Copia de trabajo sobre el guion abierto; la entrega oficial de la etapa Final no pasa por aquí.
    private void OpenExport(Window owner,bool linesOnly=false)
    {
        FlushStats();
        // La ventana elige escenas por posición: si un cambio compartido las mueve, se avisa en lugar de exportar otras.
        var scenes=_project.Scenes.Select(s=>s.Id).ToList();
        void Check(){if(!_project.Scenes.Select(s=>s.Id).SequenceEqual(scenes))throw new InvalidOperationException("Las escenas cambiaron mientras elegías. Cierra esta ventana y vuelve a abrirla.");}
        new ExportWindow(_project,_characters,_sceneIndex,(path,format,options)=>{Check();RunExport(path,format,options,Check);},linesOnly){Owner=owner}.ShowDialog();
    }
    private void RunExport(string path,ExportFormat format,ExtractOptions options,Action check)
    {
        if(!SaveNow())throw new IOException("Guarda una copia local antes de exportar.");
        check();
        ExportWindow.Write(ExportWindow.Prepare(_project,_characters,options),_characters,format,path);
        SaveStatus.Text="Exportado · revisión "+_project.Revision+" · "+Path.GetFileName(path);
    }
    private void Print_Click(object sender,RoutedEventArgs e)
    {
        if(_session.Workflow?.Workflow?.Stage=="final"){OpenProductionDownload();return;}
        var reader=new FlowDocumentReader {Document=ScriptExport.Flow(_project,_characters),ViewingMode=FlowDocumentReaderViewingMode.Page,IsFindEnabled=true};
        var preview=new Window {Title="Vista previa · "+_project.Title,Width=900,Height=800,Owner=this,Content=reader};WindowTheme.Quiet(preview);preview.Show();
    }
    private void GlobalKeys(object sender,KeyEventArgs e)
    {
        if(HomeSurface.Visibility==Visibility.Visible)
        {
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.N){e.Handled=true;New_Click(this,new());HideHome();}
            else if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.O){e.Handled=true;Open_Click(this,new());}
            return;
        }

        if (ReadingView.IsVisible)
        {
            if (e.Key == Key.Escape && !ReaderScenes.IsDropDownOpen && !ReaderMode.IsDropDownOpen && !ReaderCharacter.IsDropDownOpen && !ReaderFocus.IsDropDownOpen)
            {
                Reading_Click(this, new());
                e.Handled = true;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control || e.Key is not
                (Key.OemPlus or Key.Add or Key.OemMinus or Key.Subtract or Key.D0 or Key.NumPad0)) return;
        }
        if(e.Key==Key.F11){e.Handled=true;Focus_Click(FocusButton,new());return;}
        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.P){e.Handled=true;ShowPalette();return;}
        if(Keyboard.Modifiers==ModifierKeys.Alt&&e.Key==Key.Home){e.Handled=true;ShowHome();return;}
        if((Keyboard.Modifiers&ModifierKeys.Control)!=0&&(Keyboard.Modifiers&ModifierKeys.Alt)==0)
        {
            if(e.Key is Key.OemPlus or Key.Add){e.Handled=true;SetZoom(_preferences.Zoom+10);return;}
            if(e.Key is Key.OemMinus or Key.Subtract){e.Handled=true;SetZoom(_preferences.Zoom-10);return;}
            if(e.Key is Key.D0 or Key.NumPad0){e.Handled=true;SetZoom(100);return;}
        }
        if(Keyboard.FocusedElement is TextBox box && (e.Key is Key.A or Key.C or Key.X or Key.V || box.Tag is not BlockField && e.Key is Key.Z or Key.Y))return;
        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.Z){e.Handled=true;Undo(true);return;}
        if(Keyboard.Modifiers!=ModifierKeys.Control)return;
        if(e.Key==Key.Z){e.Handled=true;Undo(false);return;}
        if(e.Key==Key.Y){e.Handled=true;Undo(true);return;}
        if(e.Key==Key.F||e.Key==Key.H){e.Handled=true;ShowFind();return;}
        if(e.Key==Key.S){e.Handled=true;if(!SaveNow())Error("No se pudo guardar. Usa Guardar copia.");}
        else if(e.Key==Key.O){e.Handled=true;Open_Click(this,new RoutedEventArgs());}
        else if(e.Key==Key.Enter){e.Handled=true;AddBlock();}
        else if(e.Key==Key.N){e.Handled=true;New_Click(this,new RoutedEventArgs());}
        else if(e.Key==Key.W){e.Handled=true;CloseSession(_session);}
        else if(e.Key==Key.Tab){e.Handled=true;var i=(_sessions.IndexOf(_session)+1)%_sessions.Count;SwitchSession(_sessions[i]);}
    }
    private void RunUiChecks(string folder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();
        void Check(bool value,string name){if(!value)throw new InvalidOperationException(name);results.Add("PASS: "+name);}
        try
        {
            _project=Fixtures.Demo();_path=Path.Combine(folder,"ui-project.cgs.json");AcquireInitialLock();_selected=_project.Scenes[0].Blocks[1].Id;RenderAll();
            var paragraph=_textParagraphs[_selected!.Value];
            paragraph.Inlines.Add(new System.Windows.Documents.Run(" Ensayo ñ 日本語 💜."));
            Check(Selected!.Text.Contains("日本語 💜"),"edición TextBox actualiza el modelo Unicode");
            Check(SaveNow()&&ProjectStore.Read(_path).Scenes[0].Blocks[1].Text==Selected.Text,"guardado desde la ventana y relectura coinciden");
            TypePicker.SelectedValue=BlockKind.Hud;
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==1,"cambio de tipo mediante selector actualiza estadísticas");
            Undo(false);
            Check(Selected!.Kind==BlockKind.Dialogue&&ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==2,"deshacer estructural restaura voz y conteo");
            CharacterPicker.SelectedValue="momo";
            Check(Selected!.CharacterId=="momo","selector de elenco cambia atribución");
            ModePicker.SelectedValue=VoiceMode.Singing;
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Songs)==1&&ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==1,"modalidad de canto se separa de voz en la ventana");
            Undo(false);Undo(false);
            HeadingInput.Text="INT. SALA DE PRUEBAS — TARDE";
            Check(SceneList.Items[0].ToString()!.Contains("TARDE"),"encabezado actualizado en navegador de escenas");
            var originalCount=ActiveScene.Blocks.Count;AddBlock();
            Check(ActiveScene.Blocks.Count==originalCount+1&&string.IsNullOrEmpty(Selected!.Text),"nuevo bloque con identidad propia");
            Undo(false);
            Check(ActiveScene.Blocks.Count==originalCount,"deshacer inserción conserva los otros bloques");
            var moving=ActiveScene.Blocks[1].Id;MoveBlock(moving,1);
            Check(ActiveScene.Blocks[2].Id==moving,"mover bloque conserva identidad");
            Undo(false);RemoveBlock(moving);
            Check(!ActiveScene.Blocks.Any(b=>b.Id==moving),"quitar bloque actualiza estructura");
            Undo(false);
            Check(ActiveScene.Blocks.Any(b=>b.Id==moving),"deshacer restaura bloque retirado");
            AddScene_Click(this,new RoutedEventArgs());
            Check(_project.Scenes.Count==2&&_sceneIndex==1,"nueva escena navegable");
            Undo(false);_sceneIndex=0;_selected=_project.Scenes[0].Blocks[1].Id;RenderAll();
            Check(_project.Scenes.Count==1,"deshacer escena recupera estructura previa");
            var focusButton=new Button();Focus_Click(focusButton,new RoutedEventArgs());
            Check(Navigation.Visibility==Visibility.Collapsed&&Inspector.Visibility==Visibility.Collapsed,"concentración recoge paneles");
            Focus_Click(focusButton,new RoutedEventArgs());
            Check(Navigation.Visibility==Visibility.Visible&&Inspector.Visibility==Visibility.Collapsed,"salir de concentración recupera paneles previos");
            SaveNow();UpdateLayout();
            var surface=(FrameworkElement)Content;
            var composite=new DrawingVisual();
            using(var drawing=composite.RenderOpen())
            {
                var bounds=new Rect(0,0,surface.ActualWidth,surface.ActualHeight);
                drawing.DrawRectangle(Background,null,bounds);
                drawing.DrawRectangle(new VisualBrush(surface),null,bounds);
            }
            var image=new RenderTargetBitmap((int)surface.ActualWidth,(int)surface.ActualHeight,96,96,PixelFormats.Pbgra32);image.Render(composite);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
            using(var output=File.Create(Path.Combine(folder,"native-window.png")))encoder.Save(output);
            results.Add($"RESULT: {results.Count} integration checks passed");
        }
        catch(Exception ex){results.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"ui-checks.txt"),results);
    }
}

public static class Fixtures
{
    public static ScriptProject Demo()=>new() {Title="Prueba del editor · Sin canon",Scenes=[new Scene {Heading="INT. SALA DE PRUEBAS — DÍA",Blocks=[
        new() {Kind=BlockKind.Action,Text="Material de ensayo técnico. Estas líneas no pertenecen a la historia de CheatGuys."},
        new() {Kind=BlockKind.Dialogue,CharacterId="akane",Text="Texto de prueba: ¿se conservan las tildes y la puntuación?",Parenthetical="prueba de acotación"},
        new() {Kind=BlockKind.Dialogue,CharacterId="rika",Text="Segunda intervención para comprobar el conteo."},
        new() {Kind=BlockKind.Hud,Text="PRUEBA DE INTERFAZ",Cue="Sobreimpresión de ensayo."},
        new() {Kind=BlockKind.Note,Text="Esta nota no debe aparecer en las exportaciones."}
    ]}]};
}
