using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using System.Windows.Markup;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

internal sealed partial class StudioLibraryView
{
    readonly Grid _nightLayout = new();
    readonly DockPanel _toolbar=new();
    readonly Grid _searchHost=new();
    readonly Dictionary<Guid,string> _nightStages=[];
    readonly Dictionary<Guid,AssignmentPage> _assignments=[];
    Action? _nightFilter,_nightSearch,_nightWarnings;
    ListBox? _chapters;
    int _nightGeneration;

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
        Content=_nightLayout;
        _nightLayout.ColumnDefinitions.Add(new(){Width=new GridLength(132)});
        _nightLayout.ColumnDefinitions.Add(new());
        var rail=new DockPanel{LastChildFill=false};
        var frame=new Border{Child=rail,Padding=new Thickness(10,14,10,14),BorderThickness=new Thickness(0,0,1,0),BorderBrush=Brush("Line")};
        _nightLayout.Children.Add(frame);
        var logo=Brand(40);logo.Margin=new Thickness(0,0,0,18);
        DockPanel.SetDock(logo,Dock.Top);rail.Children.Add(logo);
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);rail.Children.Add(top);
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);rail.Children.Add(bottom);
        Rail(top,"Inicio",Projects);
        Rail(top,"Biblioteca",Chapters);
        if(_owner is MainWindow main){
            Rail(top,"Gestión de etapas",main.ShowProduction);
            Rail(top,"Sincronización",main.ShowApiSync);
        }
        Rail(bottom,"Más",MoreNavigation);
        Rail(bottom,"Mi cuenta",()=>{if(_owner is MainWindow m)m.ShowExteriorAccount();else _account();});
        Rail(bottom,"Editor",_dismiss);

        var workspace=new DockPanel();Grid.SetColumn(workspace,1);_nightLayout.Children.Add(workspace);
        DockPanel.SetDock(_toolbar,Dock.Top);workspace.Children.Add(_toolbar);
        var search=Search("Buscar producciones y recientes");search.Text=_state.ProjectSearch;
        search.Background=Brush("Raised");search.Height=44;search.Padding=new Thickness(38,0,12,0);
        search.Template=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="TextBox">
          <Border x:Name="Frame" Background="{TemplateBinding Background}" BorderBrush="{DynamicResource Control}" BorderThickness="1" CornerRadius="8">
            <Grid><ScrollViewer x:Name="PART_ContentHost" VerticalAlignment="Center"/>
            <TextBlock x:Name="Hint" Text="{TemplateBinding ToolTip}" Foreground="{DynamicResource Muted}" Margin="41,0,12,0" TextTrimming="CharacterEllipsis" VerticalAlignment="Center" IsHitTestVisible="False" Visibility="Collapsed"/></Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="Text" Value=""><Setter TargetName="Hint" Property="Visibility" Value="Visible"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Frame" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
        _searchHost.Children.Add(search);
        var glass=LibraryIcons.Draw("Buscar",18,"Muted");glass.IsHitTestVisible=false;
        glass.HorizontalAlignment=HorizontalAlignment.Left;glass.Margin=new Thickness(14,0,0,0);_searchHost.Children.Add(glass);
        _notice.TextWrapping=TextWrapping.NoWrap;_notice.TextTrimming=TextTrimming.CharacterEllipsis;
        _notice.Height=20;_notice.Margin=new Thickness(32,2,32,-2);
        DockPanel.SetDock(_notice,Dock.Bottom);workspace.Children.Add(_notice);
        workspace.Children.Add(_body);
        _nightLayout.SizeChanged+=(_,e)=>{
            bool compact=e.NewSize.Width<1120;
            _nightLayout.ColumnDefinitions[0].Width=new GridLength(compact?108:132);
            frame.Padding=new Thickness(compact?4:10,14,compact?4:10,14);
            foreach(var entry in _navigation)entry.Button.Height=Math.Clamp(Math.Floor((e.NewSize.Height-86)/7)-4,58,68);
            if(_state.Project!=null&&_state.Tab=="Guiones")LibraryMargin();
        };
        return search;
    }

    void LibraryMargin(){
        int side=_nightLayout.ActualWidth is >0 and <1120?16:32;
        _body.Margin=new Thickness(side,22,side,0);
        _notice.Margin=new Thickness(side,2,side,-2);
    }

    void Chapters()
    {
        var projects=_catalog.Read().Where(p=>_owner is not MainWindow m||m.CanShowStudioProject(p.ProjectId)).ToList();
        var project=projects.FirstOrDefault(p=>p.ProjectId==_state.LastProject)??projects.FirstOrDefault();
        _state.Tab="Guiones";
        if(project==null)Projects();else Library(project.ProjectId);
    }

    void Rail(Panel panel,string title,Action run)
    {
        var button=Command(title,run,true);
        button.Height=68;button.Margin=new Thickness(0,0,0,4);
        button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        panel.Children.Add(button);_navigation.Add((button,title));
    }

    void Selected(string route)
    {
        _route=route;
        _owner.Title="Infinity Script · "+(route=="Inicio"?"Inicio":"Biblioteca");
        foreach(var (button,title) in _navigation){
            bool active=route==title;
            AutomationProperties.SetItemStatus(button,active?"Sección actual":"");
            button.Background=active?Brush("Selected"):Brushes.Transparent;
            var grid=new Grid{Height=button.Height};
            grid.SetBinding(HeightProperty,new System.Windows.Data.Binding("ActualHeight"){Source=button});
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            stack.Children.Add(LibraryIcons.Draw(title,22,active?"Accent":"Muted"));
            var label=Caption(title,13,active?"Ink":"Muted");
            label.FontWeight=active?FontWeights.SemiBold:FontWeights.Medium;
            label.TextWrapping=TextWrapping.Wrap;label.TextAlignment=TextAlignment.Center;
            label.LineHeight=16;label.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
            label.Margin=new Thickness(2,5,2,0);stack.Children.Add(label);
            grid.Children.Add(stack);
            if(active)grid.Children.Add(new Border{HorizontalAlignment=HorizontalAlignment.Left,Width=3,
                Margin=new Thickness(0,14,0,14),Background=Brush("Accent"),CornerRadius=new CornerRadius(0,3,3,0)});
            button.Content=grid;
        }
        _notice.Text=_owner is MainWindow main?main.ProductionStatus.Replace("Drive API","Drive"):"Trabajo local · no se necesita cuenta para escribir";
    }

    void MoreNavigation()
    {
        var menu=new ContextMenu();
        void Add(string label,Action action){var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();menu.Items.Add(item);}
        Add("Recientes",_recent);
        Add("En este equipo",LocalDocuments);
        Add("Incorporar guion",()=>{_mode(true);_incorporate();Projects();});
        Add("Formatos y ayuda",Formats);
        if(_state.Project is Guid projectId){
            var project=_catalog.Project(projectId);
            Add("Importar guion en "+project.Name,()=>{if(_document(project,true))_dismiss();});
            var chosen=_state.Season;
            if(chosen==null&&!_state.WithoutSeason&&!_state.AllProjects&&project.Documents.Select(d=>d.Season).Distinct().Count()==1)
                chosen=project.Documents[0].Season;
            if(chosen is int season&&!_state.AllProjects&&_owner is MainWindow admin&&admin.CanReorganizeEpisodes(project))
                Add("Reorganizar y renumerar episodios",()=>admin.ReorganizeEpisodes(project,season,()=>Library(projectId)));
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
        ++_nightGeneration;
        _searchHost.Visibility=Visibility.Visible;
        if(project==null&&_searchHost.Parent==_toolbar)return;
        if(_searchHost.Parent is Panel old)old.Children.Remove(_searchHost);
        _toolbar.Children.Clear();
        _toolbar.Visibility=project==null?Visibility.Visible:Visibility.Collapsed;
        _toolbar.Margin=new Thickness(30,16,30,0);
        _searchHost.MaxWidth=project==null?420:double.PositiveInfinity;
        _searchHost.HorizontalAlignment=project==null?HorizontalAlignment.Right:HorizontalAlignment.Stretch;
        if(project==null){_toolbar.Children.Add(_searchHost);_searchHost.Width=360;}
        else _searchHost.Width=double.NaN;
        _body.Margin=new Thickness(30,20,30,0);
    }

    string CachedStage(CatalogDocument document)
    {
        if(_nightStages.TryGetValue(document.DocumentId,out var label))return label;
        var owner=(_owner as MainWindow)?.ExteriorIdentity?.Sub;
        var cached=owner==null?null:WorkflowCache.Read(document.Location+".workflow.json",owner,document.ProjectId,document.DocumentId);
        return cached?.Workflow?.Label??(document.SourceFormat=="local"?"Local":"Etapa por consultar");
    }

    static string Subtitle(StudioProject project)
    {
        var cast=project.Characters.Where(CharacterHierarchy.HasDossier).ToList();
        int count=project.Documents.Count;
        var names=cast.Select(c=>string.IsNullOrWhiteSpace(c.Name)?c.FullName:c.Name)
            .Select(name=>name.Trim().Split(' ')[0]).Where(name=>name.Length>0).Take(4)
            .Select(name=>name==name.ToUpperInvariant()?System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name.ToLowerInvariant()):name).ToList();
        string extra=cast.Count>names.Count?$" y {cast.Count-names.Count} más":"";
        string download=project.DriveFolderId!=null&&project.RemoteDocumentCount==null?" · catálogo por descargar":
            project.RemoteDownloadsPending?" · descarga pendiente":"";
        int drafts=project.CharacterDrafts.Count;
        string kept=drafts==0?"":drafts==1?" · 1 borrador conservado":$" · {drafts} borradores conservados";
        return $"{count} capítulo{(count==1?"":"s")}{download} · {cast.Count} personaje{(cast.Count==1?"":"s")}{kept}"+
            (names.Count==0?"":" · "+string.Join(", ",names)+extra);
    }

    static void Above(DockPanel page,FrameworkElement child,int gap)
    {
        child.Margin=new Thickness(0,0,0,gap);DockPanel.SetDock(child,Dock.Top);page.Children.Add(child);
    }

    void Header(DockPanel page,StudioProject project,Button resume)
    {
        var header=new DockPanel{Height=81};Above(page,header,16);
        var actions=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(16,0,0,0)};
        DockPanel.SetDock(actions,Dock.Right);header.Children.Add(actions);
        var links=Horizontal();links.HorizontalAlignment=HorizontalAlignment.Right;
        links.Margin=new Thickness(0,0,0,5);actions.Children.Add(links);
        void Link(string label,Action run){
            var b=Command(label,run,true);b.Height=32;b.FontSize=14;b.FontWeight=FontWeights.Medium;
            b.Foreground=Brush("Muted");b.Margin=new Thickness(14,0,0,0);links.Children.Add(b);
        }
        foreach(var tab in new[]{"Personajes","Material de apoyo"})
            Link(tab,()=>{_state.Tab=tab;Library(project.ProjectId);});
        if(project.StudioRegistered&&_owner is MainWindow main)
            Link("Buscar en la temporada",()=>main.ShowSeasonSearch(project,Open));
        var buttons=Horizontal();buttons.HorizontalAlignment=HorizontalAlignment.Right;actions.Children.Add(buttons);
        resume.Foreground=Brush("Accent");buttons.Children.Add(resume);
        var create=Command("Nuevo guion",()=>{if(_document(project,false))_dismiss();},icon:true);
        var browse=Command("Abrir archivo",()=>{if(_browse()){_mode(false);_dismiss();}},icon:true);
        foreach(var b in new[]{create,browse}){b.Margin=new Thickness(10,0,0,0);buttons.Children.Add(b);}
        var titles=new StackPanel();header.Children.Add(titles);
        var kicker=Caption("BIBLIOTECA · PRODUCCIÓN",13,"Muted");kicker.Height=16;titles.Children.Add(kicker);
        var title=Caption(project.Name,32);title.MaxWidth=980;title.FontWeight=FontWeights.SemiBold;title.ToolTip=project.Name;
        title.Height=38;title.Margin=new Thickness(0,4,0,4);titles.Children.Add(new Viewbox{Child=title,StretchDirection=StretchDirection.DownOnly,
            Height=46,HorizontalAlignment=HorizontalAlignment.Left});
        var subtitle=Caption(Subtitle(project),15,"Muted");subtitle.ToolTip=subtitle.Text;titles.Children.Add(subtitle);
        page.SizeChanged+=(_,e)=>{
            bool small=e.NewSize.Width<960;
            foreach(var b in new[]{create,browse})b.Padding=small?new Thickness(8,0,8,0):new Thickness(16,0,16,0);
            foreach(Button b in buttons.Children)b.FontSize=small?13:15;
            title.FontSize=small?26:32;subtitle.FontSize=small?13:15;
        };
    }

    static void Mark(Button button,bool active,bool chip)
    {
        var content=(StackPanel)button.Content;
        bool marked=content.Children[0] is Viewbox;
        if(marked&&!active)content.Children.RemoveAt(0);
        if(active&&!marked){
            var check=LibraryIcons.Draw("Marca",14,"Ink");check.Margin=new Thickness(0,0,chip?8:6,0);
            content.Children.Insert(0,check);
        }
        button.Foreground=Brush(active||chip?"Ink":"Muted");
        button.Background=active?Brush("Selected"):Brushes.Transparent;
        button.BorderBrush=Brush(active?"Accent":"Control");
        button.FontWeight=active?FontWeights.SemiBold:FontWeights.Medium;
        AutomationProperties.SetItemStatus(button,active?"Seleccionado":"");
    }

    // Al rehacer la lista se conservan la fila elegida, la primera visible y el foco.
    static (Guid? Selected,Guid? Top,bool Focused) Keep(ListBox list)
    {
        var scroll=list.Template.FindName("Scroll",list) as ScrollViewer;
        var first=(int)(scroll?.VerticalOffset??0);
        var top=first>0&&first<list.Items.Count?(list.Items[first] as Row)?.Id:null;
        return ((list.SelectedItem as Row)?.Id,top,list.IsKeyboardFocusWithin);
    }

    static void Restore(ListBox list,(Guid? Selected,Guid? Top,bool Focused) place)
    {
        var rows=list.Items.OfType<Row>().ToList();
        if(place.Selected is Guid selected)list.SelectedItem=rows.FirstOrDefault(r=>r.Id==selected);
        list.UpdateLayout();
        var index=rows.FindIndex(r=>r.Id==place.Top);
        if(index>=0&&list.Template.FindName("Scroll",list) is ScrollViewer scroll){scroll.ScrollToVerticalOffset(index);list.UpdateLayout();}
        if(!place.Focused)return;
        if(list.SelectedItem!=null&&list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) is ListBoxItem item)item.Focus();
        else list.Focus();
    }

    // 4: si un permiso se perdió, la lista se rehace solo con lo que sigue autorizado.
    bool Revoked(IEnumerable<StudioProject> shown)=>_owner is MainWindow main&&shown.Any(p=>!main.KnowsStudioProject(p.ProjectId));

    void Reauthorize(Guid id)
    {
        if(_owner is MainWindow main&&!main.CanShowStudioProject(id))Projects(false);
        else NightLibrary(id,false,background:true);
    }

    void NightLibrary(Guid id,bool updateSearch,bool background=false)
    {
        if(_owner is MainWindow access&&(background?!access.CanShowStudioProject(id):!access.RequireStudioProject(id)))return;
        (Guid? Selected,Guid? Top,bool Focused)? kept=background&&_state.Project==id&&_state.Tab=="Guiones"&&_chapters!=null?Keep(_chapters):null;
        if(_state.Project!=id){
            _state.Search="";_state.Season=null;_state.WithoutSeason=false;_state.Stage="Todas";_state.AllProjects=false;
        }
        _state.Project=_state.LastProject=id;
        // El buscador cambia de contenedor al reconstruir la vista: una sincronización no debe interrumpir la escritura.
        var typing=_search.IsKeyboardFocusWithin;
        var project=_catalog.Project(id);
        if(updateSearch){_navigating=true;_search.Text=_state.Search;_navigating=false;}
        _nightFilter=_nightSearch=_nightWarnings=null;Selected("Biblioteca");ShowProjectContext(project);
        _search.Visibility=_state.Tab=="Guiones"?Visibility.Visible:Visibility.Collapsed;
        AutomationProperties.SetName(_search,"Buscar título o capítulo");
        if(_state.Tab!="Guiones"){
            var other=Page(_state.Tab,project.Name,Command("Volver a capítulos",Chapters));
            if(_state.Tab=="Personajes")People(other,project);else Material(other,project);
            return;
        }
        LibraryMargin();_body.Children.Clear();
        var page=new DockPanel();_body.Children.Add(page);
        Row? resume=null;
        var go=Command("Continuar escribiendo",()=>resume?.Open(),true);
        Header(page,project,go);
        var projects=_state.AllProjects?_catalog.Read().Where(p=>_owner is not MainWindow m||m.CanShowStudioProject(p.ProjectId)).ToList():[project];
        var notice=Text("",13,true);AutomationProperties.SetLiveSetting(notice,AutomationLiveSetting.Polite);
        var noticeRow=new DockPanel{Visibility=Visibility.Collapsed};Above(page,noticeRow,10);
        var retry=Command("Reintentar",Fetch);
        DockPanel.SetDock(retry,Dock.Right);noticeRow.Children.Add(retry);noticeRow.Children.Add(notice);
        void Report(string? message){notice.Text=message??"";noticeRow.Visibility=message==null?Visibility.Collapsed:Visibility.Visible;}

        var searchRow=new DockPanel();Above(page,searchRow,12);
        var scope=Horizontal();DockPanel.SetDock(scope,Dock.Right);searchRow.Children.Add(scope);
        var prompt=Caption("Buscar en:",14,"Muted");prompt.Margin=new Thickness(16,0,10,0);scope.Children.Add(prompt);
        var segments=Horizontal();
        scope.Children.Add(new Border{Child=segments,Background=Brush("Surface"),BorderBrush=Brush("Control"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8)});
        foreach(bool all in new[]{false,true}){
            var b=Command(all?"Toda la biblioteca":"Esta producción",()=>{
                if(_state.AllProjects==all)return;
                _state.AllProjects=all;_state.Season=null;_state.WithoutSeason=false;
                Library(id);
            },true,radius:0);
            b.Height=42;b.Width=190;
            b.Loaded+=(_,_)=>{
                if(b.Template.FindName("Surface",b) is Border surface)
                    surface.CornerRadius=all?new CornerRadius(0,7,7,0):new CornerRadius(7,0,0,7);
            };
            Mark(b,_state.AllProjects==all,false);segments.Children.Add(b);
        }
        _search.ToolTip=_state.AllProjects?"Buscar capítulos en toda la biblioteca":"Buscar capítulos de "+project.Name;
        searchRow.Children.Add(_searchHost);

        var seasons=projects.SelectMany(p=>p.Documents).Select(d=>d.Season).Distinct().OrderBy(s=>s??int.MaxValue).ToList();
        if(!seasons.Contains(_state.Season)||seasons.Count<=1){_state.Season=null;_state.WithoutSeason=false;}
        var filters=new DockPanel();Above(page,filters,14);
        var chips=Horizontal();DockPanel.SetDock(chips,Dock.Left);filters.Children.Add(chips);
        var counts=new Dictionary<string,TextBlock>();
        foreach(var stage in new[]{"Todas","Borrador","Preliminar","Revisión","Final"}){
            var b=Command(stage,()=>{_state.Stage=stage;_nightSearch?.Invoke();},radius:22);
            b.Margin=new Thickness(0,0,8,0);chips.Children.Add(b);
            var count=Caption("",15,"Muted");count.FontWeight=FontWeights.Medium;
            count.Margin=new Thickness(8,0,0,0);counts.Add(stage,count);((StackPanel)b.Content).Children.Add(count);
        }
        var details=new DockPanel{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};filters.Children.Add(details);
        var picker=new ComboBox{MinHeight=36,MinWidth=140,FontSize=14,Margin=new Thickness(0,0,12,0),
            ItemsSource=new[]{"Todas las temporadas"}.Concat(seasons.Select(n=>n==null?"Sin temporada":$"Temporada {n}")).ToList(),
            SelectedIndex=_state.Season==null&&!_state.WithoutSeason?0:seasons.IndexOf(_state.Season)+1};
        AutomationProperties.SetName(picker,"Temporada");
        if(seasons.Count>1)details.Children.Add(picker);
        picker.SelectionChanged+=(_,_)=>{
            int index=picker.SelectedIndex;
            _state.Season=index>0?seasons[index-1]:null;_state.WithoutSeason=index>0&&_state.Season==null;
            _nightSearch?.Invoke();
        };
        var summary=Caption("",14,"Muted");summary.TextWrapping=TextWrapping.Wrap;summary.TextAlignment=TextAlignment.Right;
        details.Children.Add(summary);
        page.SizeChanged+=(_,e)=>{
            bool small=e.NewSize.Width<960;
            _search.ToolTip=_state.AllProjects?"Buscar capítulos en toda la biblioteca":
                small&&project.Name.Length>26?"Buscar capítulos de esta producción":"Buscar capítulos de "+project.Name;
            foreach(Button b in segments.Children)b.Width=small?164:190;
            foreach(Button b in chips.Children){
                b.Padding=small?new Thickness(7,0,7,0):new Thickness(16,0,16,0);b.FontSize=small?13:15;
            }
            DockPanel.SetDock(picker,e.NewSize.Width<1030?Dock.Top:Dock.Left);
            picker.HorizontalAlignment=HorizontalAlignment.Right;
        };
        var list=_chapters=ChapterList();
        page.Children.Add(new Border{Child=list,Background=Brush("Surface"),BorderBrush=Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10)});
        var entries=new List<(CatalogDocument Document,Row Row)>();
        var recents=(_owner as MainWindow)?.ExteriorRecent.ToList()??[];
        // El disco solo se lee al abrir la vista y con los avisos locales; las etapas y asignaciones reutilizan esta lectura.
        var disk=new Dictionary<Guid,(string State,string Warning,string Stage)>();
        void ReadDisk(){
            disk.Clear();
            foreach(var d in projects.SelectMany(p=>p.Documents)){
                string state=Sync(d);
                var warning=state is "Versiones por revisar" or "Guardado local · pendiente"?state:"";
                if(state=="Versiones por revisar"&&File.Exists(d.Location+".pending"))warning+=" · Guardado local · pendiente";
                disk[d.DocumentId]=(state,warning,CachedStage(d));
            }
        }
        void Build(){
            var previous=new Dictionary<Guid,Row>();
            foreach(var entry in entries)previous[entry.Document.DocumentId]=entry.Row;
            entries.Clear();
            foreach(var p in projects){
                foreach(var d in p.Documents.Where(d=>_state.Category==null||d.Category==_state.Category)){
                    var local=disk[d.DocumentId];
                    int assigned=_assignments.GetValueOrDefault(p.ProjectId)?.Count(d.DocumentId)??0;
                    string assignment=assigned==0?"":assigned==1?"1 asignada a ti":$"{assigned} asignadas a ti";
                    string episode=d.Episode.Trim();
                    if(episode.Length==1&&char.IsDigit(episode[0]))episode="0"+episode;
                    string code=(d.Season==null?"":$"T{d.Season} · ")+(episode.Length==0?"—":"E"+episode);
                    var row=new Row(d.Title,LibraryMetadataWindow.Label(d.Category),code,local.State,
                        ()=>{_state.SelectedDocument=d.DocumentId;if(!Open(d.Location)&&Revoked(projects))Reauthorize(id);},d.Location,d.DocumentId,
                        Stage:_nightStages.GetValueOrDefault(d.DocumentId)??local.Stage,WarningText:local.Warning,Assignment:assignment,Production:_state.AllProjects?p.Name:"");
                    if(previous.TryGetValue(d.DocumentId,out var old)&&old==row with{Open=old.Open})row=old;
                    entries.Add((d,row));
                }
            }
            // La producción abierta va primero; el resto conserva el orden del catálogo.
            var order=projects.Select(p=>p.ProjectId).OrderBy(p=>p==id?0:1).ToList();
            entries=entries.OrderBy(e=>order.IndexOf(e.Document.ProjectId)).ThenBy(e=>e.Document.Season??int.MaxValue)
                .ThenBy(e=>EpisodeOrder.Key(e.Document.Episode),StringComparer.OrdinalIgnoreCase).ThenBy(e=>e.Document.Title).ToList();
        }

        // El filtro trabaja exclusivamente con la instantánea en memoria.
        void Filter(bool keep){
            if(Revoked(projects)){Reauthorize(id);return;}
            var source=entries.Where(e=>(_state.Season==null&&!_state.WithoutSeason)||e.Document.Season==_state.Season).ToList();
            foreach(Button b in chips.Children){
                string stage=AutomationProperties.GetName(b);
                counts[stage].Text=(stage=="Todas"?source.Count:source.Count(e=>e.Row.Stage==stage)).ToString();
                Mark(b,stage==_state.Stage,true);
            }
            var rows=source.Where(e=>(_state.Stage=="Todas"||e.Row.Stage==_state.Stage)&&
                (e.Row.Title+" "+e.Document.Episode+" "+e.Row.Number+" "+e.Row.Production).Contains(_state.Search,StringComparison.CurrentCultureIgnoreCase))
                .Select(e=>e.Row).ToList();
            summary.Text=$"{rows.Count} de {source.Count} capítulo{(source.Count==1?"":"s")} · "+
                (_state.AllProjects?"toda la biblioteca":"esta producción")+(_state.Category is {} kind?" · "+LibraryMetadataWindow.Label(kind):"");
            if(rows.Count>0&&list.ItemsSource is IEnumerable<Row> shown&&shown.SequenceEqual(rows,ReferenceEqualityComparer.Instance))return;
            var focused=list.IsKeyboardFocusWithin;
            (Guid? Selected,Guid? Top,bool Focused)? place=keep&&list.IsLoaded?Keep(list):null;
            var selectedId=(list.SelectedItem as Row)?.Id??_state.SelectedDocument;
            var paths=rows.Select(r=>r.Location).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var recent=recents.FirstOrDefault(r=>paths.Contains(r.Path));
            resume=rows.FirstOrDefault(r=>r.Id==_state.SelectedDocument)??rows.FirstOrDefault(r=>r.Location.Equals(recent?.Path,StringComparison.OrdinalIgnoreCase))??rows.FirstOrDefault();
            go.Visibility=resume==null?Visibility.Collapsed:Visibility.Visible;go.ToolTip=resume?.Title;
            SetRows(list,rows,project.DriveFolderId!=null&&project.RemoteDocumentCount==null?"Catálogo por descargar.":project.RemoteDownloadsPending?"Hay guiones pendientes de descargar.":project.Documents.Count==0?"Esta producción está vacía.":"No hay guiones que coincidan.");
            if(selectedId!=null)list.SelectedItem=rows.FirstOrDefault(r=>r.Id==selectedId);
            if(place is {} held)Restore(list,held);
            else if(focused)list.Focus();
        }
        _nightSearch=()=>Filter(false);
        _nightFilter=()=>{Build();Filter(true);};
        _nightWarnings=()=>{ReadDisk();_nightFilter?.Invoke();};
        list.Loaded+=(_,_)=>{
            if(kept is {} held){kept=null;Restore(list,held);}
            else if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);
        };
        void Fetch(){
            Report(null);
            _=RefreshNightStages(projects.Select(p=>p.ProjectId).ToHashSet(),++_nightGeneration,Report);
        }
        ReadDisk();_nightFilter();Fetch();
        if(typing)_search.Focus();
    }

    async Task RefreshNightStages(HashSet<Guid> projects,int generation,Action<string?> report)
    {
        if(_owner is not MainWindow main||main.ExteriorIdentity?.Sub is not string owner)return;
        bool Current()=>generation==_nightGeneration&&main.ExteriorIdentity?.Sub==owner;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));
        try{
            var chapters=await main.NightLibraryStages(timeout.Token);
            if(!Current())return;
            foreach(var chapter in chapters)
                if(Guid.TryParse(chapter.ProjectId,out var project)&&projects.Contains(project)&&Guid.TryParse(chapter.DocumentId,out var id))
                    _nightStages[id]=WorkflowState.LabelFor(chapter.Stage);
            _nightFilter?.Invoke();
        }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException){
            if(Current())report("Etapas sin actualizar. Se muestran las últimas conocidas.");return;
        }
        bool failed=false;
        // Cuatro consultas a la vez y un plazo propio para cada producción.
        using var gate=new SemaphoreSlim(4);
        async Task Ask(Guid project){
            await gate.WaitAsync();
            try{
                if(!Current())return;
                using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(12));
                var assigned=await main.NightAssignments(project,limit.Token);
                if(Current())_assignments[project]=assigned;
            }
            catch(WorkflowApiException ex)when(ex.Status is 403 or 404){if(Current())_assignments.Remove(project);}
            catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException){
                if(Current()){_assignments.Remove(project);failed=true;}
            }
            finally{gate.Release();}
        }
        await Task.WhenAll(projects.Select(Ask).ToList());
        if(!Current())return;
        _nightFilter?.Invoke();
        if(failed)report("Asignaciones no disponibles. Se omiten los contadores afectados.");
    }
}

public partial class MainWindow
{
    internal Task<List<WorkflowChapter>> NightLibraryStages(CancellationToken token)=>NativeAccount.Production(token);
    internal Task<AssignmentPage> NightAssignments(Guid project,CancellationToken token)=>NativeAccount.Assignments(project,token);
}
