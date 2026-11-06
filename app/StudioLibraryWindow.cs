using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;

internal sealed class StudioLibraryView:UserControl
{
    readonly Window _owner;
    readonly Action _dismiss;
    readonly Action<bool> _mode;
    readonly Action _createIndependent;
    readonly Action _browseIndependent;
    readonly Action _recent;
    readonly Action _account;
    readonly StudioCatalog _catalog;
    readonly StackPanel _body=new();
    readonly Func<string,bool> _open;
    readonly Func<StudioProject,bool,bool> _document;
    readonly Action<StudioProject> _characters;
    bool _development;
    internal StudioLibraryView(Window editor,StudioCatalog catalog,bool development,Action<bool> mode,Func<string,bool> open,Action create,Action browse,Func<StudioProject,bool,bool> document,Action<StudioProject> characters,Action recent,Action incorporate,Action dismiss,Action? account=null)
    {
        _owner=editor;_dismiss=dismiss;_account=account??(()=>MessageBox.Show(editor,"La cuenta del estudio no está disponible en esta vista de prueba."));_mode=mode;_createIndependent=create;_browseIndependent=browse;_recent=recent;_catalog=catalog;_development=development;_open=open;_document=document;_characters=characters;
        Background=(Brush)new BrushConverter().ConvertFromString("#141518")!;
        var grid=new Grid();grid.ColumnDefinitions.Add(new(){Width=new GridLength(216)});grid.ColumnDefinitions.Add(new());Content=grid;
        var nav=new StackPanel {Margin=new Thickness(18,24,18,20)};grid.Children.Add(new Border {Background=(Brush)FindResource("Panel"),Child=new ScrollViewer{Content=nav,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}});
        Text(nav,"INFINITY BROTHERS",10,true);Text(nav,"Script Editor",24);
        Nav(nav,"Biblioteca",Wpf.Ui.Controls.SymbolRegular.Board24,()=>{_development=true;mode(true);Projects();});Nav(nav,"Recientes",Wpf.Ui.Controls.SymbolRegular.Document24,recent);
        Text(nav,"CUENTA",10,true);Nav(nav,"Archivos locales",Wpf.Ui.Controls.SymbolRegular.People24,()=>{_development=false;mode(false);Welcome();});
        var collaborator=Nav(nav,"Cuenta del estudio",Wpf.Ui.Controls.SymbolRegular.Cloud24,_account);
        collaborator.ToolTip="Perfil y permisos del estudio";
        if(editor is MainWindow syncOwner)Nav(nav,"Sincronización",Wpf.Ui.Controls.SymbolRegular.ArrowClockwise24,syncOwner.ShowApiSync);
        Text(nav,"BIBLIOTECA",10,true);Nav(nav,"Incorporar guion",Wpf.Ui.Controls.SymbolRegular.Add24,()=>{_development=true;mode(true);incorporate();Projects();});
        Nav(nav,"Formatos y ayuda",Wpf.Ui.Controls.SymbolRegular.BookOpen24,Formats);Nav(nav,"Volver al editor",Wpf.Ui.Controls.SymbolRegular.Document24,_dismiss);
        Text(nav,editor is MainWindow mainOwner?mainOwner.ProductionStatus:"Trabajo local disponible",11,true);
        var scroll=new ScrollViewer {Content=_body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(40,38,32,30)};Grid.SetColumn(scroll,1);grid.Children.Add(scroll);
        if(_development)Projects();else Welcome();
    }
    static void Text(Panel panel,string text,int size=14,bool muted=false){panel.Children.Add(new TextBlock {Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=(Brush)Application.Current.FindResource(muted?"Muted":"Ink"),Margin=new Thickness(0,0,0,16)});}
    static Button Button(Panel panel,string label,Action run,bool primary=false){var b=new Button {Content=label,Style=(Style)Application.Current.FindResource(primary?"PrimaryButton":"QuietButton"),HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,6)};b.Click+=(_,_)=>{try{run();}catch(Exception ex){MessageBox.Show(ex.Message,"No se completó la operación");}};panel.Children.Add(b);return b;}
    static UIElement Icon(Wpf.Ui.Controls.SymbolRegular symbol,int size=22)=>new Wpf.Ui.Controls.SymbolIcon {Symbol=symbol,FontSize=size,Foreground=(Brush)Application.Current.FindResource("Accent"),VerticalAlignment=VerticalAlignment.Center};
    static Button Nav(Panel panel,string label,Wpf.Ui.Controls.SymbolRegular icon,Action action)
    {var row=new StackPanel {Orientation=Orientation.Horizontal};row.Children.Add(Icon(icon,18));row.Children.Add(new TextBlock {Text=label,Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center});var b=Button(panel,label,action);b.Content=row;System.Windows.Automation.AutomationProperties.SetName(b,label);b.Padding=new Thickness(12,10,12,10);return b;}
    void Welcome()=>Projects();
    internal void Projects()
    {
        if(_owner is MainWindow main)main.RefreshProductionCatalog();
        _body.Children.Clear();Text(_body,"INFINITY BROTHERS STUDIOS",10,true);Text(_body,"Tu biblioteca",30);Text(_body,"Producciones, guiones y equipo. Continúa donde lo dejaste.",14,true);
        var quick=new WrapPanel{Margin=new Thickness(0,0,0,24)};_body.Children.Add(quick);
        void Quick(string title,Wpf.Ui.Controls.SymbolRegular symbol,Action action,bool primary=false){var b=Nav(quick,title,symbol,action);if(primary)b.Style=(Style)FindResource("PrimaryButton");b.Margin=new Thickness(0,0,10,8);}
        Quick("Nuevo proyecto",Wpf.Ui.Controls.SymbolRegular.Add24,()=>{_development=true;_mode(true);Create(false);},true);
        Quick("Nuevo guion",Wpf.Ui.Controls.SymbolRegular.Document24,()=>{_mode(false);_createIndependent();_dismiss();});
        Quick("Abrir archivo",Wpf.Ui.Controls.SymbolRegular.Folder24,()=>{_mode(false);_browseIndependent();_dismiss();});
        var header=new DockPanel();_body.Children.Add(header);var seed=Button(header,"+ Plantilla CheatGuys!",()=>{_development=true;_mode(true);Create(true);});DockPanel.SetDock(seed,Dock.Right);header.Children.Add(new TextBlock {Text="Tus proyectos",FontSize=23,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});
        Text(_body,"Las carátulas y los personajes pertenecen a cada proyecto.",12,true);Text(_body,"BUSCAR PROYECTOS",10,true);var query=new TextBox {ToolTip="Buscar un proyecto",Margin=new Thickness(0,0,12,20),MaxWidth=420,HorizontalAlignment=HorizontalAlignment.Left,MinWidth=260};_body.Children.Add(query);var gallery=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};_body.Children.Add(gallery);
        void Gallery()
        {
            gallery.Children.Clear();var projects=_catalog.Read().Where(p=>p.Name.Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)).ToList();
            foreach(var project in projects)
            {
                var p=project;var card=new StackPanel();var cover=new Grid {Height=150,Background=new LinearGradientBrush(Color.FromRgb(50,43,71),Color.FromRgb(27,31,43),35)};
                var image=DecodeCover(p.CoverImageBase64);if(image!=null)cover.Children.Add(new Image {Source=image,Stretch=Stretch.UniformToFill});else{var placeholder=new StackPanel {VerticalAlignment=VerticalAlignment.Center};placeholder.Children.Add(Icon(Wpf.Ui.Controls.SymbolRegular.Board24,42));placeholder.Children.Add(new TextBlock {Text=p.Name,FontSize=16,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(18,14,18,0)});cover.Children.Add(placeholder);}
                card.Children.Add(cover);var info=new StackPanel {Margin=new Thickness(16)};card.Children.Add(info);Text(info,p.Name,19);Text(info,$"{p.Documents.Count} guiones · {p.Characters.Count} personajes",12,true);Text(info,p.DriveFolderId!=null?"Drive del estudio":"En este equipo",11,true);
                var open=Button(info,"Abrir proyecto →",()=>{_development=true;_mode(true);Library(p.ProjectId);},true);open.HorizontalAlignment=HorizontalAlignment.Stretch;
                var edit=Button(info,"Cambiar carátula",()=>ChangeCover(p.ProjectId));edit.FontSize=12;if(p.CoverImageBase64!=null){var remove=Button(info,"Quitar carátula",()=>{_catalog.SetCover(p.ProjectId,null);Projects();});remove.FontSize=11;}var frame=new Border {Width=280,Child=card,CornerRadius=new CornerRadius(10),ClipToBounds=true,Background=(Brush)FindResource("Panel"),BorderBrush=(Brush)FindResource("Line"),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,14,18)};gallery.Children.Add(frame);
            }
            if(projects.Count==0)Text(gallery,query.Text.Length>0?"No hay proyectos con ese nombre.":"Tu biblioteca está lista. Crea tu primer proyecto o usa la plantilla de CheatGuys!.",14,true);
        }
        query.TextChanged+=(_,_)=>Gallery();Gallery();
    }
    static System.Windows.Media.Imaging.BitmapImage? DecodeCover(string? encoded)
    {
        if(string.IsNullOrEmpty(encoded)||encoded.Length>3000000)return null;
        try{using var stream=new MemoryStream(Convert.FromBase64String(encoded));var image=new System.Windows.Media.Imaging.BitmapImage();image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;image.DecodePixelWidth=900;image.StreamSource=stream;image.EndInit();image.Freeze();return image;}catch(Exception ex)when(ex is FormatException or NotSupportedException or IOException or ArgumentException){return null;}
    }
    void ChangeCover(Guid id)
    {
        var pick=new OpenFileDialog {Title="Carátula del proyecto",Filter="Imágenes|*.png;*.jpg;*.jpeg;*.bmp"};if(pick.ShowDialog(_owner)!=true)return;
        if(new FileInfo(pick.FileName).Length>20*1024*1024)throw new InvalidDataException("Usa una imagen de hasta 20 MB.");
        var source=new System.Windows.Media.Imaging.BitmapImage();source.BeginInit();source.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;source.DecodePixelWidth=900;source.UriSource=new Uri(pick.FileName);source.EndInit();
        var encoder=new System.Windows.Media.Imaging.JpegBitmapEncoder {QualityLevel=85};encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(source));using var output=new MemoryStream();encoder.Save(output);_catalog.SetCover(id,Convert.ToBase64String(output.ToArray()));Projects();
    }
    void Create(bool cheatguys)
    {
        var dialog=new Window {Title="Crear proyecto local",Width=510,Height=300,Owner=_owner,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(dialog);var panel=new StackPanel {Margin=new Thickness(28)};dialog.Content=panel;Text(panel,cheatguys?"Plantilla CheatGuys! · elenco independiente":"Nuevo proyecto · elenco vacío",20);var name=new TextBox {Text=cheatguys?"CheatGuys!":"",Margin=new Thickness(0,0,0,18)};panel.Children.Add(name);Text(panel,"El nombre no determina la pertenencia de los guiones.",12,true);Button(panel,"Crear proyecto",()=>{IEnumerable<Character>? cast=null;if(cheatguys){using var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("CheatGuys.Script.Characters.json")!;cast=System.Text.Json.JsonSerializer.Deserialize<List<Character>>(stream,ProjectCodec.Options);}var p=_catalog.Create(name.Text,cast);dialog.Close();Library(p.ProjectId);},true);dialog.ShowDialog();
    }
    internal void Library(Guid id)
    {
        var p=_catalog.Project(id);_body.Children.Clear();Button(_body,"← Todos los proyectos",Projects);Text(_body,p.Name,32);var tools=new WrapPanel();_body.Children.Add(tools);Button(tools,"+ Nuevo guion",()=>{if(_document(p,false))_dismiss();},true);Button(tools,"Importar guion…",()=>{if(_document(p,true))_dismiss();});
        var tabs=new TabControl {Background=Brushes.Transparent,BorderThickness=new Thickness(0),Margin=new Thickness(0,20,0,0)};_body.Children.Add(tabs);
        var scripts=new StackPanel();tabs.Items.Add(new TabItem{Header="Guiones",Content=scripts});
        Text(scripts,$"{p.Documents.Count} guiones · "+(p.DriveFolderId!=null?"Drive del estudio":"En este equipo"),13,true);
        Text(scripts,"BUSCAR EN ESTE PROYECTO",10,true);var query=new TextBox{ToolTip="Buscar por título o capítulo",Margin=new Thickness(0,0,0,16),MaxWidth=520,HorizontalAlignment=HorizontalAlignment.Left,MinWidth=260};scripts.Children.Add(query);
        var seasons=new TabControl{Background=Brushes.Transparent,BorderThickness=new Thickness(0)};scripts.Children.Add(seasons);
        var groups=p.Documents.Select(d=>d.Season).Distinct().OrderBy(s=>s??int.MaxValue).ToList();var targets=new List<(int? Season,StackPanel Rows)>();
        foreach(var season in groups){var rows=new StackPanel{Margin=new Thickness(0,16,0,0)};targets.Add((season,rows));seasons.Items.Add(new TabItem{Header=season is int n?$"Temporada {n}":"Sin temporada",Content=rows});}
        void Filter(){foreach(var target in targets){target.Rows.Children.Clear();var documents=p.Documents.Where(d=>d.Season==target.Season&&(d.Title+" "+d.Episode).Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)).OrderBy(d=>EpisodeOrder.Key(d.Episode),StringComparer.OrdinalIgnoreCase).ThenBy(d=>d.Title).ToList();foreach(var d in documents){var row=new Grid{Margin=new Thickness(6,5,6,5)};row.ColumnDefinitions.Add(new(){Width=new GridLength(68)});row.ColumnDefinitions.Add(new());row.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(d.Episode)?"—":d.Episode,FontSize=22,FontWeight=FontWeights.SemiBold,Foreground=(Brush)FindResource("Accent"),VerticalAlignment=VerticalAlignment.Center});var details=new StackPanel{Margin=new Thickness(8,0,0,0)};Grid.SetColumn(details,1);row.Children.Add(details);details.Children.Add(new TextBlock{Text=d.Title,FontSize=17,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});details.Children.Add(new TextBlock{Text=LibraryMetadataWindow.Label(d.Category)+" · "+d.SyncState,FontSize=12,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,6,0,0),TextWrapping=TextWrapping.Wrap});var entry=Button(target.Rows,d.Title,()=>{if(_open(d.Location))_dismiss();});entry.Content=row;entry.Background=(Brush)FindResource("Panel");entry.HorizontalContentAlignment=HorizontalAlignment.Stretch;entry.MinHeight=78;System.Windows.Automation.AutomationProperties.SetName(entry,$"Temporada {d.Season} · Capítulo {d.Episode} · {d.Title}");}if(documents.Count==0)Text(target.Rows,"No hay guiones que coincidan con la búsqueda.",14,true);}}
        query.TextChanged+=(_,_)=>Filter();Filter();if(groups.Count==0)Text(scripts,"Esta producción aún no tiene guiones. Crea uno o importa una copia.",15,true);
        var people=new StackPanel();tabs.Items.Add(new TabItem {Header="Personajes",Content=people});Text(people,"Elenco de "+p.Name,22);Text(people,"Las fichas compartidas pertenecen únicamente a esta producción. Las variantes de un guion se conservan en ese documento.",14,true);Button(people,"Abrir fichas del proyecto",()=>_characters(p),true);
        var material=new StackPanel();tabs.Items.Add(new TabItem {Header="Material de apoyo",Content=material});Text(material,"Referencias y documentación",22);Text(material,"Se registran vínculos locales. No se convierten automáticamente en guiones.",13,true);Button(material,"Añadir archivo de consulta…",()=>{var pick=new OpenFileDialog {Title="Vincular material sin modificarlo"};if(pick.ShowDialog(_owner)==true){_catalog.AddMaterial(id,pick.FileName);Library(id);}});
        foreach(var m in p.Materials){var file=m;Button(material,file.Title,()=>OpenMaterial(file.Location));}

    }
    void Formats(){_body.Children.Clear();Text(_body,"Formatos y compatibilidad",28);foreach(var item in ScreenplayAdapters.Capabilities){Text(_body,item.Extension,18);Text(_body,item.Support,13,true);}}
    void OpenMaterial(string path)
    {
        if(Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif")
        {var image=new System.Windows.Media.Imaging.BitmapImage();image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;image.UriSource=new Uri(Path.GetFullPath(path));image.EndInit();var window=new Window {Title=Path.GetFileName(path)+" · Referencia",Width=900,Height=700,Owner=_owner,Content=new Image {Source=image,Stretch=Stretch.Uniform}};WindowTheme.Apply(window);window.Show();return;}
        new DocumentViewerWindow(path){Owner=_owner}.Show();
    }
}
// Compatibility host for isolated UI checks; normal navigation embeds StudioLibraryView.
internal sealed class StudioLibraryWindow:Window
{
    readonly StudioLibraryView _view;
    internal StudioLibraryWindow(Window editor,StudioCatalog catalog,bool development,Action<bool> mode,Func<string,bool> open,Action create,Action browse,Func<StudioProject,bool,bool> document,Action<StudioProject> characters,Action recent,Action incorporate)
    {Title="Infinity Brothers Script Editor · Inicio";Width=1160;Height=800;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);_view=new(editor,catalog,development,mode,open,create,browse,document,characters,recent,incorporate,Close);Content=_view;}
    internal void Library(Guid id)=>_view.Library(id);
}
internal sealed class LibraryMetadataWindow:Window
{
    readonly TextBox _title=new(),_season=new(),_episode=new();readonly ComboBox _kind=new();
    public string DocumentTitle=>_title.Text.Trim();public ScriptCategory Category=>(ScriptCategory)_kind.SelectedValue;public int? Season=>int.TryParse(_season.Text,out var n)?n:null;public string Episode=>_episode.Text.Trim();
    public static string Label(ScriptCategory c)=>c switch {ScriptCategory.Episode=>"Episodio",ScriptCategory.Minisode=>"Minisodio",ScriptCategory.Special=>"Especial",ScriptCategory.Film=>"Cinematográfico",_=>"Sin numeración"};
    public LibraryMetadataWindow(string project,ScriptProject? suggestion=null,string? source=null)
    {
        Title="Clasificar guion · "+project;Width=560;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;WindowTheme.Apply(this);
        var panel=new StackPanel {Margin=new Thickness(28)};Content=panel;
        panel.Children.Add(new TextBlock {Text=project,FontSize=25,TextWrapping=TextWrapping.Wrap});panel.Children.Add(new TextBlock {Text="Confirma la clasificación. El nombre y la carpeta no asignan un proyecto automáticamente.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,14)});
        void Field(string name,Control control){panel.Children.Add(new TextBlock {Text=name,Margin=new Thickness(0,10,0,5)});panel.Children.Add(control);}
        _title.Text=suggestion?.Title??"";_kind.ItemsSource=Enum.GetValues<ScriptCategory>().Select(c=>new KeyValuePair<ScriptCategory,string>(c,Label(c)));_kind.DisplayMemberPath="Value";_kind.SelectedValuePath="Key";_kind.SelectedValue=suggestion?.Identity?.Category??ScriptCategory.Unnumbered;_season.Text=(suggestion?.Identity==null?suggestion?.Season:suggestion.Identity.Season)?.ToString()??"";_episode.Text=suggestion?.Identity?.Episode??suggestion?.Episode??"";
        if(source!=null&&suggestion!=null){var hint=ClassificationHints.Analyze(source,suggestion);_season.Text=hint.Season?.ToString()??"";_episode.Text=hint.Episode;_kind.SelectedValue=hint.Category??ScriptCategory.Unnumbered;panel.Children.Add(new TextBlock {Text=hint.Evidence,TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,0,0,12)});}
        Field("Título",_title);Field("Tipo",_kind);Field("Temporada · opcional",_season);Field("Episodio / número · opcional",_episode);
        var row=new WrapPanel {Margin=new Thickness(0,20,0,0)};panel.Children.Add(row);var save=new Button {Content="Confirmar y guardar copia",Style=(Style)FindResource("PrimaryButton")};row.Children.Add(save);var cancel=new Button {Content="Cancelar",IsCancel=true};row.Children.Add(cancel);
        save.Click+=(_,_)=>{try{if(_season.Text.Length>0&&!int.TryParse(_season.Text,out _))throw new InvalidDataException("La temporada debe ser un número o quedar vacía.");StudioCatalog.Validate(DocumentTitle,Category,Season,Episode);DialogResult=true;}catch(Exception ex){MessageBox.Show(this,ex.Message);}};
    }
}
internal sealed class AssistedImportWindow:Window
{
    readonly TextBox _text=new(){AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};public string Text=>_text.Text;
    public AssistedImportWindow(){Title="Importación asistida · PDF";Width=720;Height=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);var root=new DockPanel {Margin=new Thickness(24)};Content=root;var label=new TextBlock {Text="Copia el texto del visor y pégalo aquí. Revisa los encabezados y parlamentos. No se realiza OCR ni se modifica el PDF.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)};DockPanel.SetDock(label,Dock.Top);root.Children.Add(label);var button=new Button {Content="Usar este texto para crear una copia"};DockPanel.SetDock(button,Dock.Bottom);root.Children.Add(button);button.Click+=(_,_)=>{if(!string.IsNullOrWhiteSpace(Text))DialogResult=true;};root.Children.Add(_text);}
}
