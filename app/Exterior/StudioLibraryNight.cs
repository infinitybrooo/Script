using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Symbol = Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

internal sealed partial class StudioLibraryView
{
    readonly Grid _nightLayout = new();
    readonly DockPanel _nightProject = new();
    readonly TextBlock _nightLocation = Text("Biblioteca",15, true);
    readonly Dictionary<Guid, string> _nightStages = [];
    AssignmentPage? _nightAssigned;
    Action? _nightFilter,_nightSearch,_nightWarnings;
    Guid? _nightProjectId;
    int _nightGeneration;
    Image? _nightCover;

    internal void RefreshAfterBackgroundSync(bool catalogChanged=false)
    {
        _notice.Text=(_owner as MainWindow)?.ProductionStatus.Replace("Drive API","Drive")??"Biblioteca local";
        if(!catalogChanged){_nightWarnings?.Invoke();return;}
        if(_state.Project is Guid id){
            if(_owner is MainWindow main&&!main.CanShowStudioProject(id))Projects(false);
            else NightLibrary(id,false,background:true);
        }
        else if(_search.Visibility==Visibility.Visible)Projects(false);
    }

    TextBox BuildNightShell()
    {
        var root = new DockPanel(); Content = root;
        var footer = new Border { BorderBrush = Brush("Line"), BorderThickness = new Thickness(0,1,0,0), Padding = new Thickness(18,8,18,8), Child = _notice };
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        _nightLayout.ColumnDefinitions.Add(new() { Width = new GridLength(100) });
        _nightLayout.ColumnDefinitions.Add(new() { Width = new GridLength(280) });
        _nightLayout.ColumnDefinitions.Add(new());
        root.Children.Add(_nightLayout);
        var rail = new DockPanel { Background = Brush("AppBackground"), Margin = new Thickness(0,0,1,0) };
        _nightLayout.Children.Add(rail);
        var logo = Brand(46); logo.Margin = new Thickness(8,18,8,20); DockPanel.SetDock(logo,Dock.Top); rail.Children.Add(logo);
        var bottom = new StackPanel { Margin = new Thickness(5,6,5,8) }; DockPanel.SetDock(bottom,Dock.Bottom); rail.Children.Add(bottom);
        var accountButton=Rail(bottom,"Mi cuenta",Symbol.Person24,()=>{if(_owner is MainWindow m)m.ShowExteriorAccount();else _account();});
        if(_owner is MainWindow accountOwner&&accountOwner.ExteriorIdentity!=null&&accountButton.Content is StackPanel accountContent){accountContent.Children.RemoveAt(0);accountContent.Children.Insert(0,accountOwner.ExteriorAvatar(30));}
        Rail(bottom,"Más",Symbol.MoreHorizontal24,MoreNavigation);
        Rail(bottom,"Editor",Symbol.ArrowLeft24,_dismiss);
        var nav = new StackPanel { Margin = new Thickness(5,0,5,0) }; rail.Children.Add(nav);
        Rail(nav,"Biblioteca",Symbol.Board24,Projects);
        Rail(nav,"Recientes",Symbol.History24,_recent);
        Rail(nav,"En este equipo",Symbol.Folder24,LocalDocuments);
        if(_owner is MainWindow production)Rail(nav,"Producción",Symbol.MoviesAndTv24,production.ShowProduction);
        _nightProject.Background=Brush("Panel"); Grid.SetColumn(_nightProject,1); _nightLayout.Children.Add(_nightProject);
        var workspace = new DockPanel(); Grid.SetColumn(workspace,2); _nightLayout.Children.Add(workspace);
        var toolbar = new DockPanel { Margin = new Thickness(30,16,30,0), MinHeight = 40 };
        DockPanel.SetDock(toolbar,Dock.Top); workspace.Children.Add(toolbar);
        var search=Search("Buscar producciones y recientes"); search.Text=_state.ProjectSearch;search.MaxWidth=420;search.Width=330;search.VerticalAlignment=VerticalAlignment.Center;
        DockPanel.SetDock(search,Dock.Right);toolbar.Children.Add(search);
        _nightLocation.VerticalAlignment=VerticalAlignment.Center; _nightLocation.Margin=new Thickness(0,0,18,0);toolbar.Children.Add(_nightLocation);
        _body.Margin=new Thickness(30,24,30,18); workspace.Children.Add(_body);
        _nightLayout.SizeChanged+=(_,e)=>{
            var compact=e.NewSize.Width<1120;
            _nightLayout.ColumnDefinitions[1].Width=new GridLength(_nightProjectId==null?0:compact?190:280);
            _nightLayout.ColumnDefinitions[0].Width=new GridLength(compact?78:100);
            if(_nightCover!=null)_nightCover.MaxHeight=e.NewSize.Height<900?260:340;
            foreach(var entry in _navigation){entry.Button.Padding=new Thickness(3,compact?6:9,3,compact?6:9);if(entry.Button.Content is StackPanel row)foreach(var label in row.Children.OfType<TextBlock>())label.FontSize=12;}
            search.Width=compact?250:330;
            toolbar.Margin=new Thickness(compact?22:30,14,compact?22:30,0);
        };
        return search;
    }

    // Current section: a bar on the edge and an automation status, so selection is never conveyed by color alone.
    void Current(Button button,bool active){button.BorderThickness=new Thickness(active?3:0,0,0,0);button.BorderBrush=Brush(active?"Accent":"#00000000");AutomationProperties.SetItemStatus(button,active?"Sección actual":"");}

    Button Rail(Panel parent,string title,Symbol symbol,Action run)
    {
        var button=Button(title,symbol,run);
        var content=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center };
        content.Children.Add(Icon(symbol,22));
        content.Children.Add(new TextBlock { Text=title,FontSize=12,Margin=new Thickness(0,6,0,0),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap });
        button.Content=content; button.Padding=new Thickness(3,9,3,9);button.Margin=new Thickness(0,0,0,4);
        button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Background=Brush("#00000000");button.BorderThickness=new Thickness(0);button.ToolTip=title;
        parent.Children.Add(button);_navigation.Add((button,title));
        return button;
    }

    void MoreNavigation()
    {
        var menu=new ContextMenu();
        void Add(string label,Action action){var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();menu.Items.Add(item);}
        Add("Incorporar guion",()=>{_mode(true);_incorporate();Projects();});
        Add("Formatos y ayuda",Formats);
        if(_state.Project is Guid projectId){
            var project=_catalog.Project(projectId);
            Add("Importar guion en "+project.Name,()=>{if(_document(project,true))_dismiss();});
            var types=new MenuItem{Header="Tipo de guion"};menu.Items.Add(types);
            void Type(string label,ScriptCategory? category){var item=new MenuItem{Header=label,IsCheckable=true,IsChecked=_state.Category==category};item.Click+=(_,_)=>{_state.Category=category;_state.Tab="Guiones";Library(projectId);};types.Items.Add(item);}
            Type("Todos los guiones",null);foreach(var category in Enum.GetValues<ScriptCategory>())Type(LibraryMetadataWindow.Label(category),category);
        }
        if(_owner is MainWindow m){
            Add("Apariencia",m.ShowAppearance);
            Add("Sincronización",m.ShowApiSync);
            if(m.ExteriorIdentity?.Role=="administrator")Add("Administración",_account);
        }
        menu.IsOpen=true;
    }

    void ShowProjectContext(StudioProject? project)
    {
        _nightProjectId=project?.ProjectId;_nightProject.Children.Clear();_nightCover=null;
        _nightLayout.ColumnDefinitions[1].Width=new GridLength(project==null?0:_nightLayout.ActualWidth<1120?190:280);
        _nightLocation.Text=project==null?"Biblioteca":project.Name+" / "+_state.Tab;
        if(project==null)return;
        var body=new StackPanel { Margin=new Thickness(20,22,20,20) };
        _nightProject.Children.Add(new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var back=Button("Proyectos",Symbol.ArrowLeft24,()=>Projects());back.Background=Brush("#00000000");back.BorderThickness=new Thickness(0);back.Margin=new Thickness(-8,0,0,20);body.Children.Add(back);
        Label(body,project.Name,24);
        if(DecodeCover(project.CoverImageBase64) is {} image){
            _nightCover=new Image{Source=image,Stretch=Stretch.Uniform,MaxHeight=_nightLayout.ActualHeight<900?260:340,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,15,0,16)};body.Children.Add(_nightCover);
        }
        else body.Children.Add(new Border{Child=ProductionIcon(48),Height=100,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,10,0,14)});
        Label(body,$"{project.DocumentCountLabel} · {project.Characters.Count(CharacterHierarchy.HasDossier)} personajes",14,true);
        if(project.CharacterDrafts.Count>0)Label(body,$"{project.CharacterDrafts.Count} borradores de fichas conservados",12,true);
        var seasons=project.Documents.Select(d=>d.Season).Distinct().OrderBy(n=>n??int.MaxValue).ToList();
        foreach(var season in seasons){
            var n=season;
            var b=Button(n is int number?$"Temporada {number}":"Sin temporada",Symbol.Document24,()=>{_state.Season=n;_state.Tab="Guiones";Library(project.ProjectId);});
            b.Content=n is int value?$"Temporada {value}":"Sin temporada";
            b.HorizontalAlignment=HorizontalAlignment.Stretch;b.FontSize=15;b.FontWeight=_state.Season==n?FontWeights.SemiBold:FontWeights.Normal;
            b.Background=Brush(_state.Tab=="Guiones"&&_state.Season==n?"Selected":"#00000000");
            b.Foreground=Brush(_state.Tab=="Guiones"&&_state.Season==n?"Accent":"Muted");Current(b,_state.Tab=="Guiones"&&_state.Season==n);
            body.Children.Add(b);
        }
        body.Children.Add(new Border{Height=1,Background=Brush("Line"),Margin=new Thickness(0,18,0,14)});
        foreach(var name in new[]{"Personajes","Material de apoyo"}){
            var tab=name;var b=Button(tab,tab=="Personajes"?Symbol.People24:Symbol.BookOpen24,()=>{_state.Tab=tab;Library(project.ProjectId);});
            Current(b,_state.Tab==tab);b.Background=Brush(_state.Tab==tab?"Selected":"#00000000");b.HorizontalAlignment=HorizontalAlignment.Stretch;body.Children.Add(b);
        }
        if(project.StudioRegistered&&_owner is MainWindow searchOwner){
            var find=Button("Buscar en la temporada",Symbol.Search24,()=>searchOwner.ShowSeasonSearch(project,Open));
            find.BorderThickness=new Thickness(0);find.Background=Brush("#00000000");find.HorizontalAlignment=HorizontalAlignment.Stretch;body.Children.Add(find);
        }
    }

    string ChapterStage(CatalogDocument document)
    {
        var stage=StageOnly(document);
        return _nightAssigned?.Label(stage,document.DocumentId)??stage;
    }

    string StageOnly(CatalogDocument document)
    {
        if(_nightStages.TryGetValue(document.DocumentId,out var label))return label;
        var owner=(_owner as MainWindow)?.ExteriorIdentity?.Sub;
        var cached=owner==null?null:WorkflowCache.Read(document.Location+".workflow.json",owner,document.ProjectId,document.DocumentId);
        return cached?.Workflow?.Label??(document.SourceFormat=="local"?"Local":"Etapa por consultar");
    }

    void NightLibrary(Guid id,bool updateSearch,bool background=false)
    {
        if(_owner is MainWindow access&&(background?!access.CanShowStudioProject(id):!access.RequireStudioProject(id)))return;
        var same=_state.Project==id;if(!same){_state.Search="";_state.Season=null;}
        _state.Project=id;
        var project=_catalog.Project(id);
        var seasons=project.Documents.Select(d=>d.Season).Distinct().OrderBy(n=>n??int.MaxValue).ToList();
        if(!seasons.Contains(_state.Season))_state.Season=seasons.FirstOrDefault();
        if(updateSearch){_navigating=true;_search.Text=_state.Search;_navigating=false;}
        _nightFilter=_nightSearch=_nightWarnings=null;Selected("Biblioteca");ShowProjectContext(project);
        _search.Visibility=_state.Tab=="Guiones"?Visibility.Visible:Visibility.Collapsed;
        _search.ToolTip="Buscar título o capítulo";AutomationProperties.SetName(_search,"Buscar título o capítulo");
        if(_state.Tab!="Guiones"){
            var other=Page(_state.Tab,project.Name);
            if(_state.Tab=="Personajes")People(other,project);else Material(other,project);
            return;
        }
        var title=_state.Season is int n?$"Temporada {n}":"Sin temporada";
        var tools=new List<Button> {Button("Nuevo guion",Symbol.DocumentAdd24,()=>{if(_document(project,false))_dismiss();})};
        if(_state.Season is int season&&_owner is MainWindow admin&&admin.CanReorganizeEpisodes(project))
            tools.Add(Button("Reorganizar y renumerar episodios",Symbol.History24,()=>admin.ReorganizeEpisodes(project,season,()=>Library(id))));
        var page=Page(title,(_state.Category is ScriptCategory chosen?LibraryMetadataWindow.Label(chosen)+" · ":"Guiones de ")+project.Name,tools.ToArray());
        var resumeHost=new Border{BorderBrush=Brush("Accent"),BorderThickness=new Thickness(3,0,0,0),Background=Brush("Panel"),CornerRadius=new CornerRadius(3,8,8,3),Padding=new Thickness(24,22,24,22),MinHeight=155,Margin=new Thickness(0,0,0,16)};
        DockPanel.SetDock(resumeHost,Dock.Top);page.Children.Add(resumeHost);
        // W-22: a failed stage or assignment query says so and offers a retry instead of leaving old figures unexplained.
        var notice=Text("",13,true);notice.Margin=new Thickness(0);AutomationProperties.SetLiveSetting(notice,AutomationLiveSetting.Polite);
        var retry=Button("Reintentar",Symbol.ArrowClockwise24,()=>{});
        var noticeRow=new DockPanel{Margin=new Thickness(0,0,0,10),Visibility=Visibility.Collapsed};DockPanel.SetDock(retry,Dock.Right);noticeRow.Children.Add(retry);noticeRow.Children.Add(notice);
        DockPanel.SetDock(noticeRow,Dock.Top);page.Children.Add(noticeRow);
        var list=Rows();page.Children.Add(list);
        void Report(string? message){notice.Text=message??"";noticeRow.Visibility=message==null?Visibility.Collapsed:Visibility.Visible;}
        void Fetch(){Report(null);_=RefreshNightStages(id,++_nightGeneration,()=>_nightFilter?.Invoke(),Report);}
        retry.Click+=(_,_)=>Fetch();
        // Las filas y lo que consulta el disco se preparan al cargar o refrescar; al teclear solo se filtra.
        var entries=new List<(CatalogDocument Document,Row Row)>();var recents=new List<RecentScript>();
        void Build(){
            entries=project.Documents.Where(d=>d.Season==_state.Season&&(_state.Category==null||d.Category==_state.Category)).OrderBy(d=>EpisodeOrder.Key(d.Episode),StringComparer.OrdinalIgnoreCase).ThenBy(d=>d.Title)
                .Select(d=>(d,new Row(d.Title,$"T{d.Season} · {LibraryMetadataWindow.Label(d.Category)} · {d.Episode}",$"T{d.Season} · E{d.Episode}",Sync(d),()=>{_state.SelectedDocument=d.DocumentId;Open(d.Location);},d.Location,d.DocumentId,Stage:ChapterStage(d)))).ToList();
            recents=(_owner as MainWindow)?.ExteriorRecent.ToList()??[];
        }
        void Filter(){
            var focused=list.IsKeyboardFocusWithin;var selectedId=(list.SelectedItem as Row)?.Id??_state.SelectedDocument;
            var matching=entries.Where(e=>(e.Document.Title+" "+e.Document.Episode).Contains(_state.Search,StringComparison.CurrentCultureIgnoreCase)).ToList();
            var docs=matching.Select(e=>e.Document).ToList();var rows=matching.Select(e=>e.Row).ToList();
            // Si la tecla no cambia el resultado, la lista y la tarjeta ya están al día.
            if(rows.Count>0&&list.ItemsSource is IEnumerable<Row> shown&&shown.SequenceEqual(rows,ReferenceEqualityComparer.Instance))return;
            var paths=docs.Select(d=>d.Location).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var recent=recents.FirstOrDefault(r=>paths.Contains(r.Path));
            var resume=docs.FirstOrDefault(d=>d.DocumentId==_state.SelectedDocument)??docs.FirstOrDefault(d=>d.Location.Equals(recent?.Path,StringComparison.OrdinalIgnoreCase))??docs.FirstOrDefault();
            SetRows(list,rows,project.DriveFolderId!=null&&project.RemoteDocumentCount==null?"Catálogo por descargar.":project.RemoteDownloadsPending?"Hay guiones pendientes de descargar.":project.Documents.Count==0?"Esta producción está vacía.":"No hay guiones que coincidan.");
            if(selectedId is Guid selected)list.SelectedItem=rows.FirstOrDefault(d=>d.Id==selected);
            if(focused)list.Focus();
            if(resume!=null){
                var panel=new DockPanel();
                var go=Button("Continuar escribiendo",Symbol.ArrowRight24,()=>{_state.SelectedDocument=resume.DocumentId;Open(resume.Location);},true);go.Margin=new Thickness(20,0,0,0);go.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(go,Dock.Right);panel.Children.Add(go);
                var text=new StackPanel();Label(text,recent!=null&&recent.Path.Equals(resume.Location,StringComparison.OrdinalIgnoreCase)?"Último guion abierto":"Continúa esta temporada",14,true);
                Label(text,resume.Title,30);Label(text,$"T{resume.Season} · E{resume.Episode}   ·   {rows[docs.IndexOf(resume)].Stage}",14,true);panel.Children.Add(text);resumeHost.Child=panel;
            }else resumeHost.Child=null;
        }
        _nightSearch=Filter;
        _nightFilter=()=>{Build();Filter();};
        // Una sincronización sin cambios de catálogo renueva los avisos sin mover la lista si siguen iguales.
        _nightWarnings=()=>{var before=entries.Select(e=>(e.Row.State,e.Row.Stage)).ToList();Build();if(!before.SequenceEqual(entries.Select(e=>(e.Row.State,e.Row.Stage))))Filter();};
        page.SizeChanged+=(_,e)=>resumeHost.Visibility=e.NewSize.Height<580?Visibility.Collapsed:Visibility.Visible;
        list.Loaded+=(_,_)=>{if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);};
        _nightFilter();
        Fetch();
    }

    async Task RefreshNightStages(Guid project,int generation,Action refresh,Action<string?> report)
    {
        if(_owner is not MainWindow main||main.ExteriorIdentity?.Sub is not string owner)return;
        try{
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var chapters=await main.NightLibraryStages(timeout.Token);
            if(generation!=_nightGeneration||_state.Project!=project||main.ExteriorIdentity?.Sub!=owner)return;
            foreach(var chapter in chapters.Where(c=>c.ProjectId==project.ToString()))if(Guid.TryParse(chapter.DocumentId,out var id))_nightStages[id]=WorkflowState.LabelFor(chapter.Stage);
            refresh();
            // Stages are shown first; studios without the assignment list (403/404) simply show no counter; only real failures warn.
            try{var assigned=await main.NightAssignments(project,timeout.Token);if(generation!=_nightGeneration||_state.Project!=project)return;_nightAssigned=assigned;}
            catch(WorkflowApiException ex)when(ex.Status is 403 or 404){_nightAssigned=null;}
            catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException){_nightAssigned=null;refresh();report("Asignaciones no disponibles. Los contadores no se muestran.");return;}
            refresh();
        }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or System.Text.Json.JsonException){System.Diagnostics.Debug.WriteLine(ex.GetType().Name);if(generation==_nightGeneration&&_state.Project==project)report("Etapas sin actualizar. Se muestran las últimas conocidas.");}
    }
}

public partial class MainWindow
{
    internal Task<List<WorkflowChapter>> NightLibraryStages(CancellationToken token)=>NativeAccount.Production(token);
    internal Task<AssignmentPage> NightAssignments(Guid project,CancellationToken token)=>NativeAccount.Assignments(project,token);
}
