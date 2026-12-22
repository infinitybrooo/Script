using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
using Microsoft.Win32;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;
namespace CheatGuys.Script;

internal sealed partial class StudioLibraryView:UserControl
{
    readonly Window _owner;readonly StudioCatalog _catalog;readonly Action _dismiss,_create,_recent,_account,_incorporate;readonly Func<bool> _browse;
    readonly Action<bool> _mode;readonly Func<string,bool> _open;readonly Func<StudioProject,bool,bool> _document;readonly Action<StudioProject> _characters;
    readonly Grid _body=new();readonly List<(Button Button,string Route)> _navigation=[];readonly ExteriorLibraryState _state;
    readonly TextBox _search;readonly TextBlock _notice=Text("",12,true);
    string _route="Biblioteca";bool _navigating;
    internal StudioLibraryView(Window owner,StudioCatalog catalog,bool development,Action<bool> mode,Func<string,bool> open,Action create,Action browse,Func<StudioProject,bool,bool> document,Action<StudioProject> characters,Action recent,Action incorporate,Action dismiss,Action? account=null):this(owner,catalog,development,mode,open,create,()=>{browse();return true;},document,characters,recent,incorporate,dismiss,account){}
    internal StudioLibraryView(Window owner,StudioCatalog catalog,bool development,Action<bool> mode,Func<string,bool> open,Action create,Func<bool> browse,Func<StudioProject,bool,bool> document,Action<StudioProject> characters,Action recent,Action incorporate,Action dismiss,Action? account=null)
    {
        _owner=owner;_catalog=catalog;_mode=mode;_open=open;_create=create;_browse=browse;_document=document;_characters=characters;_recent=recent;_incorporate=incorporate;_dismiss=dismiss;_account=account??(()=>{});_state=owner is MainWindow main?main.ExteriorNavigation:new();Apply(this);
        _search=BuildNightShell();
        _search.TextChanged+=(_,_)=>{if(_navigating)return;if(_state.Project!=null){_state.Search=_search.Text;_nightSearch?.Invoke();}else{_state.ProjectSearch=_search.Text;Projects(false);}};
        if(_state.Project is Guid id&&_catalog.Read().Any(p=>p.ProjectId==id))Library(id);else Projects();
    }
    void Selected(string route){_route=route;foreach(var entry in _navigation){var active=entry.Route==route;entry.Button.Style=StudioAppearance.ButtonStyle();entry.Button.Background=Brush(active?"Selected":"#00000000");entry.Button.Foreground=Brush(active?"Accent":"Muted");Current(entry.Button,active);if(entry.Button.Content is StackPanel row)foreach(var glyph in row.Children.OfType<Wpf.Ui.Controls.SymbolIcon>())glyph.Foreground=Brush(active?"Accent":"Muted");}_notice.Text=_owner is MainWindow main?main.ProductionStatus.Replace("Drive API","Drive"):"Trabajo local · no se necesita cuenta para escribir";}
    DockPanel Page(string title,string subtitle,params Button[] actions)
    {
        _body.Children.Clear();var page=new DockPanel();_body.Children.Add(page);
        var top=new DockPanel{Margin=new Thickness(0,0,0,20)};DockPanel.SetDock(top,Dock.Top);page.Children.Add(top);
        var buttons=new WrapPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(20,8,0,0)};foreach(var b in actions)buttons.Children.Add(b);DockPanel.SetDock(buttons,Dock.Right);top.Children.Add(buttons);
        var titles=new StackPanel();top.Children.Add(titles);Label(titles,_state.Project==null?"TU ESPACIO CREATIVO":"BIBLIOTECA DE PRODUCCIÓN",10,true);
        var heading=Text(title,35);heading.MaxHeight=76;heading.TextTrimming=TextTrimming.CharacterEllipsis;heading.ToolTip=title;titles.Children.Add(heading);if(subtitle.Length>0)Label(titles,subtitle,13,true);
        page.SizeChanged+=(_,e)=>{var small=e.NewSize.Height<580;heading.FontSize=small?28:35;heading.MaxHeight=small?32:76;top.Margin=new Thickness(0,0,0,small?10:20);_body.Margin=new Thickness(small?22:30,small?14:28,small?22:30,small?12:18);};return page;
    }
    void NewProject()
    {
        void Local(bool template){if(_owner is not MainWindow access||access.RequireStudioProject())Create(template);}
        var menu=new ContextMenu();void Choice(string title,Action action){var item=new MenuItem{Header=title};item.Click+=(_,_)=>action();menu.Items.Add(item);}Choice("Proyecto del estudio…",()=>{if(_owner is MainWindow m)m.ShowExteriorAdministration("Proyectos",true);else _account();});Choice("Proyecto local…",()=>Local(false));Choice("Plantilla local CheatGuys!…",()=>Local(true));menu.IsOpen=true;
    }
    internal void Projects()=>Projects(true);
    internal void RefreshCovers(){if(_state.Project==null)Projects(false);else Library(_state.Project.Value,false);}
    void Projects(bool refresh)
    {
        ShowProjectContext(null);_nightFilter=_nightSearch=_nightWarnings=null;AutomationProperties.SetName(_search,"Buscar producciones y recientes");_search.ToolTip="Buscar producciones y recientes";_search.Visibility=Visibility.Visible;if(refresh&&_owner is MainWindow main)main.RefreshProductionCatalog();_state.Project=null;_navigating=true;_search.Text=_state.ProjectSearch;_navigating=false;Selected("Biblioteca");var page=Page("Tu estudio de historias","Producciones, personajes y guiones. Todo listo para continuar.",Button("Nuevo proyecto",Symbol.Add24,NewProject,true));
        var body=new StackPanel();page.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var recent=_owner is MainWindow m?m.ExteriorRecent.Where(r=>File.Exists(r.Path)&&m.CanShowRecent(r.Path)).OrderByDescending(r=>r.Opened).ToList():[];
        if(recent.FirstOrDefault() is {} last){var match=_catalog.Read().Where(p=>_owner is not MainWindow access||access.CanShowStudioProject(p.ProjectId)).SelectMany(p=>p.Documents).FirstOrDefault(d=>d.Location.Equals(last.Path,StringComparison.OrdinalIgnoreCase));var line=new DockPanel();var go=Button("Continuar",Symbol.ArrowRight24,()=>Open(last.Path),true);DockPanel.SetDock(go,Dock.Right);line.Children.Add(go);var icon=new Border{Child=Icon(Symbol.DocumentEdit24,22),Width=42,Height=46,BorderBrush=Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Margin=new Thickness(0,0,16,0),VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(icon,Dock.Left);line.Children.Add(icon);var info=new StackPanel();Label(info,"CONTINUAR ESCRIBIENDO",12,true);Label(info,last.Title,19);Label(info,match==null?$"{last.Scenes} escenas · {last.Opened.LocalDateTime:dd MMM yyyy}":$"Temporada {match.Season} · Capítulo {match.Episode}",12,true);line.Children.Add(info);body.Children.Add(Card(line));}
        var heading=new DockPanel{Margin=new Thickness(0,10,0,12)};var tools=new WrapPanel();DockPanel.SetDock(tools,Dock.Right);heading.Children.Add(tools);tools.Children.Add(Button("Nuevo guion",Symbol.DocumentAdd24,()=>{_mode(false);_create();_dismiss();}));tools.Children.Add(Button("Abrir archivo",Symbol.Folder24,()=>{if(_browse()){_mode(false);_dismiss();}}));heading.Children.Add(Text("Producciones",19));body.Children.Add(heading);
        var projects=_catalog.Read().Where(p=>_owner is not MainWindow access||access.CanShowStudioProject(p.ProjectId)).Where(p=>p.Name.Contains(_state.ProjectSearch,StringComparison.CurrentCultureIgnoreCase)).ToList();
        // Production counts belong to project context, not a dashboard metric strip.
        if(projects.Count==0&&_owner is MainWindow signedOut&&signedOut.ExteriorIdentity==null){Label(body,"Inicia sesión para ver las producciones del estudio.",15,true);body.Children.Add(Button("Iniciar sesión",Symbol.Person24,()=>signedOut.ShowExteriorAccount(),true));}
        if(projects.Count<=3){foreach(var p in projects)body.Children.Add(ProjectCard(p,true));}else{var gallery=new WrapPanel();body.Children.Add(gallery);foreach(var p in projects){var card=ProjectCard(p,false);card.Width=380;card.Margin=new Thickness(0,0,12,14);gallery.Children.Add(card);}gallery.SizeChanged+=(_,_)=>{var columns=Math.Max(1,(int)(gallery.ActualWidth/380));foreach(FrameworkElement c in gallery.Children)c.Width=Math.Max(280,(gallery.ActualWidth-12*columns)/columns);};}
        if(projects.Count==0)Label(body,_state.ProjectSearch.Length>0?"No hay proyectos con ese nombre.":"Crea tu primera producción o abre un guion local.",14,true);
        if(recent.Count>0){var row=new DockPanel{Margin=new Thickness(0,16,0,8)};var all=Button("Ver todos",Symbol.History24,_recent);DockPanel.SetDock(all,Dock.Right);row.Children.Add(all);row.Children.Add(Text("Recientes",19));body.Children.Add(row);foreach(var item in recent.Where(r=>(r.Title+" "+r.Path).Contains(_state.ProjectSearch,StringComparison.CurrentCultureIgnoreCase)).Take(4)){var match=_catalog.Read().Where(p=>_owner is not MainWindow access||access.CanShowStudioProject(p.ProjectId)).SelectMany(p=>p.Documents).FirstOrDefault(d=>d.Location.Equals(item.Path,StringComparison.OrdinalIgnoreCase));var metadata=match==null?$"{item.Scenes} "+(item.Scenes==1?"escena":"escenas")+" · documento reciente":$"Temporada {match.Season} · Capítulo {match.Episode} · {LibraryMetadataWindow.Label(match.Category)}";var b=new RecentDocumentRow(item.Title,metadata,match==null?"En este equipo":Sync(match),()=>Open(item.Path)){ToolTip=item.Path};body.Children.Add(new Border{Child=b,BorderBrush=Brush("Line"),BorderThickness=new Thickness(0,0,0,1)});}}
    }
    Border ProjectCard(StudioProject p,bool featured)=>ProductionCard(p,featured);

    void ProjectMenu(StudioProject p){if(_owner is MainWindow access&&!access.RequireStudioProject(p.ProjectId))return;var menu=new ContextMenu();var change=new MenuItem{Header="Cambiar carátula…"};change.Click+=(_,_)=>ChangeCover(p.ProjectId);menu.Items.Add(change);if(p.CoverImageBase64!=null){var remove=new MenuItem{Header="Quitar carátula"};remove.Click+=async(_,_)=>{_catalog.SetCover(p.ProjectId,null);Projects();if(_owner is MainWindow main)await main.SyncProjectCovers(p.ProjectId);};menu.Items.Add(remove);}menu.IsOpen=true;}
    bool Open(string path){if(!_open(path))return false;_dismiss();return true;}
    internal void Library(Guid id)=>Library(id,true);
    void Library(Guid id,bool updateSearch)
    {
        NightLibrary(id,updateSearch);
    }

    void People(DockPanel page,StudioProject p)
    {
        var tools=new DockPanel{Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(tools,Dock.Top);page.Children.Add(tools);var open=Button("Abrir fichas",Symbol.People24,()=>_characters(p));DockPanel.SetDock(open,Dock.Right);tools.Children.Add(open);var type=new ComboBox{ItemsSource=new[]{"Todos los tipos"}.Concat(CharacterHierarchy.Sort(p.Characters.Where(CharacterHierarchy.HasDossier)).Select(c=>CharacterHierarchy.Type(c).Name).Distinct()).ToList(),SelectedIndex=0,Width=175,Margin=new Thickness(8,0,8,0)};AutomationProperties.SetName(type,"Tipo de personaje");DockPanel.SetDock(type,Dock.Right);tools.Children.Add(type);var search=Search("Buscar personaje");tools.Children.Add(search);var list=Rows();page.Children.Add(list);
        void Filter()
        {
            var matching=p.Characters.Where(CharacterHierarchy.HasDossier).Where(c=>(c.FullName+" "+c.Name).Contains(search.Text,StringComparison.CurrentCultureIgnoreCase)&&(type.SelectedIndex<=0||CharacterHierarchy.Type(c).Name==type.SelectedItem?.ToString()));
            var rows=CharacterHierarchy.Sort(matching).Select(c=>new Row(c.FullName,CharacterHierarchy.Label(c),Initials(c.FullName),CharacterHierarchy.Type(c).Name,()=>{if(_owner is MainWindow m)m.ShowExteriorCharacter(p,c.Id);else _characters(p);},c.FullName,Guid.Empty,CharacterHierarchy.Type(c).Name,c.ReferenceImageBase64)).ToList();
            SetRows(list,rows,"No hay personajes con ese nombre.");var view=CollectionViewSource.GetDefaultView(list.ItemsSource);if(rows.Count>0)view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        }
        list.GroupStyle.Add(new GroupStyle{HeaderTemplate=(DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBlock Text='{Binding Name}' Foreground='{DynamicResource Muted}' FontSize='12' Margin='8,18,0,6'/></DataTemplate>")});search.TextChanged+=(_,_)=>Filter();type.SelectionChanged+=(_,_)=>Filter();Filter();
    }
    static string Initials(string name){var words=name.Split(' ',StringSplitOptions.RemoveEmptyEntries).Where(w=>char.IsLetter(w[0])).ToList();return words.Count==0?"?":words[0][0]+(words.Count>1?words[^1][0].ToString():"");}
    void Material(DockPanel page,StudioProject p){var tools=new StackPanel();DockPanel.SetDock(tools,Dock.Top);page.Children.Add(tools);Label(tools,"Referencias y documentación. Conservan su formato original.",13,true);tools.Children.Add(Button("Vincular archivo",Symbol.Folder24,()=>{var pick=new OpenFileDialog{Title="Vincular material sin modificarlo"};if(pick.ShowDialog(_owner)==true){_catalog.AddMaterial(p.ProjectId,pick.FileName);Library(p.ProjectId);}}));var list=Rows();page.Children.Add(list);SetRows(list,p.Materials.Select(m=>new Row(m.Title,"Archivo de consulta","", "Referencia",()=>OpenMaterial(m.Location),m.Location,m.Id)),"Todavía no hay referencias vinculadas.");}
    void LocalDocuments(){ShowProjectContext(null);_search.Visibility=Visibility.Collapsed;_nightFilter=_nightSearch=_nightWarnings=null;_state.Project=null;Selected("En este equipo");var page=Page("En este equipo","Archivos de la biblioteca y documentos recientes guardados localmente.",Button("Abrir archivo",Symbol.Folder24,()=>{if(_browse())_dismiss();}));var list=Rows();page.Children.Add(list);var entries=_catalog.Read().Where(p=>_owner is not MainWindow access||access.CanShowStudioProject(p.ProjectId)).SelectMany(p=>p.Documents).Where(d=>File.Exists(d.Location)).Select(d=>new Row(d.Title,$"Temporada {d.Season} · Capítulo {d.Episode}",d.Episode,Sync(d),()=>Open(d.Location),d.Location,d.DocumentId)).ToList();if(_owner is MainWindow main){var paths=entries.Select(d=>d.Location).ToHashSet(StringComparer.OrdinalIgnoreCase);entries.AddRange(main.ExteriorRecent.Where(r=>File.Exists(r.Path)&&!paths.Contains(r.Path)).Select(r=>new Row(r.Title,$"{r.Scenes} escenas · documento reciente","","En este equipo",()=>Open(r.Path),r.Path,Guid.Empty)));}SetRows(list,entries,"Abre un archivo o crea un guion para comenzar.");}
    internal sealed record Row(string Title,string Meta,string Number,string State,Action Open,string Location,Guid Id,string Group="",string? ImageData=null,string Stage=""){public string StageText=>Stage.Length>0?Stage:State;public string WarningText=>Stage.Length>0&&State is "Versiones por revisar" or "Guardado local · pendiente"?State:"";public Visibility WarningVisibility=>WarningText.Length>0?Visibility.Visible:Visibility.Collapsed;public double NumberWidth=>Stage.Length>0?82:45;public double TitleSize=>Stage.Length>0?18:16;public Visibility MetaVisibility=>Stage.Length>0?Visibility.Collapsed:Visibility.Visible;public string AccessibleLabel=>Title+" · "+Meta+" · "+StageText+" · "+State;public BitmapImage? Portrait {get;}=DecodeCover(ImageData);public Visibility InitialsVisibility=>Portrait==null?Visibility.Visible:Visibility.Collapsed;}
    static ListBox Rows()
    {
        var list=new ListBox{Background=Brush("AppBackground"),Foreground=Brush("Ink"),BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};ScrollViewer.SetCanContentScroll(list,true);ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetIsVirtualizingWhenGrouping(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
        var style=new Style(typeof(ListBoxItem),(Style)Application.Current.FindResource(typeof(ListBoxItem)));style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(0)));style.Setters.Add(new Setter(AutomationProperties.NameProperty,new Binding("AccessibleLabel")));list.ItemContainerStyle=style;
        list.ItemTemplate=(DataTemplate)XamlReader.Parse("""
        <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
          <Border BorderBrush="{DynamicResource Line}" BorderThickness="0,0,0,1" Padding="12,16">
            <DockPanel MinHeight="44" LastChildFill="True">
              <Border DockPanel.Dock="Right" Width="145" Background="Transparent" CornerRadius="5" Padding="10,6" Margin="14,0,0,0" VerticalAlignment="Center">
                <StackPanel><TextBlock Text="{Binding StageText}" TextWrapping="Wrap" Foreground="{DynamicResource Muted}" FontSize="13"/><TextBlock Text="{Binding WarningText}" Visibility="{Binding WarningVisibility}" TextWrapping="Wrap" Foreground="{DynamicResource Pending}" FontSize="12" Margin="0,4,0,0"/></StackPanel>
              </Border>
              <Border DockPanel.Dock="Left" Background="Transparent" CornerRadius="6" Width="{Binding NumberWidth}" Height="44" Margin="0,0,16,0" VerticalAlignment="Center">
                <Grid><TextBlock Text="{Binding Number}" Visibility="{Binding InitialsVisibility}" Foreground="{DynamicResource Accent}" FontSize="13" FontWeight="SemiBold" HorizontalAlignment="Center" VerticalAlignment="Center"/><Image Source="{Binding Portrait}" Stretch="Uniform" RenderOptions.BitmapScalingMode="HighQuality"/></Grid>
              </Border>
              <StackPanel VerticalAlignment="Center"><TextBlock Text="{Binding Title}" FontSize="{Binding TitleSize}" FontWeight="SemiBold" Foreground="{DynamicResource Ink}" TextWrapping="Wrap"/><TextBlock Text="{Binding Meta}" Visibility="{Binding MetaVisibility}" FontSize="13" Foreground="{DynamicResource Muted}" TextWrapping="Wrap" Margin="0,5,8,0"/></StackPanel>
            </DockPanel>
          </Border>
        </DataTemplate>
        """);
        list.MouseLeftButtonUp+=(_,e)=>{if(e.OriginalSource is DependencyObject source&&ItemsControl.ContainerFromElement(list,source) is ListBoxItem&&list.SelectedItem is Row row)row.Open();};list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter&&list.SelectedItem is Row row){row.Open();e.Handled=true;}};return list;
    }
    static void SetRows(ListBox list,IEnumerable<Row> source,string empty){var rows=source.ToList();list.ItemsSource=rows;AutomationProperties.SetName(list,rows.Count==0?empty:$"{rows.Count} elementos");list.ToolTip=rows.Count==0?empty:null;if(rows.Count==0)list.ItemsSource=new[]{new Row(empty,"","","",()=>{},"",Guid.Empty)};Empty(list,rows.Count==0);}
    // An empty list shows its message as plain text: it cannot be focused or selected and runs no action.
    static void Empty(ListBox list,bool empty){list.Resources["Original"]??=list.ItemContainerStyle??(Style)Application.Current.FindResource(typeof(ListBoxItem));var original=(Style)list.Resources["Original"];if(!empty){list.ItemContainerStyle=original;return;}var style=new Style(typeof(ListBoxItem),original);style.Setters.Add(new Setter(UIElement.FocusableProperty,false));style.Setters.Add(new Setter(UIElement.IsHitTestVisibleProperty,false));style.Setters.Add(new Setter(System.Windows.Input.KeyboardNavigation.IsTabStopProperty,false));list.ItemContainerStyle=style;list.SelectedIndex=-1;}
    static BitmapImage? DecodeCover(string? data){if(string.IsNullOrEmpty(data)||data.Length>3000000)return null;try{using var bytes=new MemoryStream(Convert.FromBase64String(data));var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=600;image.StreamSource=bytes;image.EndInit();image.Freeze();return image;}catch(Exception e)when(e is FormatException or IOException or NotSupportedException or ArgumentException){return null;}}
    async void ChangeCover(Guid id){var pick=new OpenFileDialog{Title="Carátula del proyecto",Filter="Imágenes|*.png;*.jpg;*.jpeg;*.bmp"};if(pick.ShowDialog(_owner)!=true)return;if(new FileInfo(pick.FileName).Length>20*1024*1024)throw new IOException("Usa una imagen de hasta 20 MB.");var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=640;image.UriSource=new Uri(pick.FileName);image.EndInit();var encoder=new JpegBitmapEncoder{QualityLevel=85};encoder.Frames.Add(BitmapFrame.Create(image));using var stream=new MemoryStream();encoder.Save(stream);_catalog.SetCover(id,Convert.ToBase64String(stream.ToArray()));Projects();if(_owner is MainWindow main)await main.SyncProjectCovers(id);}
    void Create(bool cheatguys){var window=new Window{Title="Nuevo proyecto local",Width=510,SizeToContent=SizeToContent.Height,Owner=_owner,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(window);Apply(window);var body=new StackPanel{Margin=new Thickness(26)};window.Content=body;Label(body,cheatguys?"Plantilla CheatGuys!":"Nuevo proyecto local",25);Label(body,"Se guardará en este equipo. Para el Drive oficial elige Proyecto del estudio.",13,true);var name=Search("Nombre del proyecto");if(cheatguys)name.Text="CheatGuys!";body.Children.Add(name);var actions=new WrapPanel{Margin=new Thickness(0,20,0,0)};body.Children.Add(actions);actions.Children.Add(Button("Crear proyecto",Symbol.Add24,()=>{IEnumerable<Character>? cast=null;if(cheatguys){using var source=typeof(MainWindow).Assembly.GetManifestResourceStream("CheatGuys.Script.Characters.json")!;cast=System.Text.Json.JsonSerializer.Deserialize<List<Character>>(source,ProjectCodec.Options);}var p=_catalog.Create(name.Text,cast);window.Close();_mode(true);Library(p.ProjectId);},true));actions.Children.Add(Button("Cancelar",Symbol.Dismiss24,window.Close));window.ShowDialog();}
    void Formats(){ShowProjectContext(null);_search.Visibility=Visibility.Collapsed;_nightFilter=_nightSearch=_nightWarnings=null;_state.Project=null;Selected("Formatos y ayuda");var page=Page("Formatos y ayuda","Compatibilidad e importación de documentos.");var body=new StackPanel();page.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});foreach(var item in ScreenplayAdapters.Capabilities){Label(body,item.Extension,18);Label(body,item.Support,13,true);}}
    void OpenMaterial(string path){if(_state.Project is Guid id&&_owner is MainWindow access&&!access.RequireStudioProject(id))return;if(Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif"){var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.UriSource=new Uri(Path.GetFullPath(path));image.EndInit();var window=new Window{Title=Path.GetFileName(path)+" · Referencia",Width=900,Height=700,Owner=_owner,Content=new Image{Source=image,Stretch=Stretch.Uniform}};WindowTheme.Apply(window);window.Show();}else new DocumentViewerWindow(path){Owner=_owner}.Show();}
}
