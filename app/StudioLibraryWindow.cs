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
    readonly StudioCatalog _catalog;
    readonly StackPanel _body=new();
    readonly Func<string,bool> _open;
    readonly Func<StudioProject,bool,bool> _document;
    readonly Action<StudioProject> _characters;
    bool _development;
    internal StudioLibraryView(Window editor,StudioCatalog catalog,bool development,Action<bool> mode,Func<string,bool> open,Action create,Action browse,Func<StudioProject,bool,bool> document,Action<StudioProject> characters,Action recent,Action incorporate,Action dismiss)
    {
        _owner=editor;_dismiss=dismiss;_catalog=catalog;_development=development;_open=open;_document=document;_characters=characters;
        Background=(Brush)Application.Current.FindResource("Page");
        var grid=new Grid();grid.ColumnDefinitions.Add(new(){Width=new GridLength(240)});grid.ColumnDefinitions.Add(new());Content=grid;
        var nav=new StackPanel {Margin=new Thickness(24,32,24,24)};grid.Children.Add(new Border {Background=(Brush)FindResource("Panel"),Child=nav});
        Text(nav,"INFINITY BROTHERS",12);Text(nav,"Script Editor",27);Text(nav,"Tu estudio de escritura",12,true);
        Button(nav,"Trabajar sin proyecto",()=>{mode(false);create();_dismiss();},true);Button(nav,"Abrir documento local…",()=>{mode(false);browse();_dismiss();});Button(nav,"Guiones abiertos y recientes",recent);Button(nav,"Volver al editor",_dismiss);
        Text(nav,"ACCESO",11,true);Button(nav,"Iniciar como invitado",()=>{_development=false;mode(false);Welcome();});
        var collaborator=Button(nav,"Iniciar como colaborador",()=>{});collaborator.IsEnabled=false;collaborator.ToolTip="Google y proyectos autorizados: etapa 2";
        Button(nav,"Desarrollo local · proyectos",()=>{_development=true;mode(true);Projects();});Text(nav,"Prueba local sin autenticación. No representa una sesión Google ni activa sincronización.",11,true);
        Button(nav,"Incorporar guion activo…",()=>{if(!_development){MessageBox.Show(_owner,"Activa Desarrollo local para administrar bibliotecas.");return;}incorporate();Projects();});
        Button(nav,"Formatos y compatibilidad",Formats);
        var scroll=new ScrollViewer {Content=_body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(36,30,36,30)};Grid.SetColumn(scroll,1);grid.Children.Add(scroll);
        if(_development)Projects();else Welcome();
    }
    static void Text(Panel panel,string text,int size=14,bool muted=false){panel.Children.Add(new TextBlock {Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=(Brush)Application.Current.FindResource(muted?"Muted":"Ink"),Margin=new Thickness(0,0,0,16)});}
    static Button Button(Panel panel,string label,Action run,bool primary=false){var b=new Button {Content=label,Style=(Style)Application.Current.FindResource(primary?"PrimaryButton":"QuietButton"),HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,6)};b.Click+=(_,_)=>{try{run();}catch(Exception ex){MessageBox.Show(ex.Message,"No se completó la operación");}};panel.Children.Add(b);return b;}
    void Welcome()
    {
        _body.Children.Clear();Text(_body,"Historias distintas. Un mismo estudio.",32);Text(_body,"Escribe documentos independientes o entra a la biblioteca de una producción. El editor por bloques y la escritura continua siguen disponibles.",16,true);
        Text(_body,"Invitado",22);Text(_body,"Crea, abre, edita y exporta archivos locales sin cuenta ni conexión. La gestión de bibliotecas queda en el modo de desarrollo durante esta etapa.",14,true);
        Text(_body,"Colaboradores",22);Text(_body,"El acceso Google y los proyectos autorizados se habilitarán en la etapa 2, después de su aprobación.",14,true);
    }
    internal void Projects()
    {
        _body.Children.Clear();Text(_body,"Proyectos del estudio",30);Text(_body,"Desarrollo local · sin autenticación ni sincronización centralizada",12,true);
        var actions=new WrapPanel();_body.Children.Add(actions);Button(actions,"+ Proyecto local",()=>Create(false),true);Button(actions,"+ CheatGuys! · elenco incorporado",()=>Create(true));
        var cloud=Button(actions,"Proyecto sincronizado · etapa 2",()=>{});cloud.IsEnabled=false;
        foreach(var project in _catalog.Read())
        {
            var p=project;var card=new StackPanel {Margin=new Thickness(16)};Text(card,p.Name,23);Text(card,$"{p.Documents.Count} guiones · {p.Characters.Count} personajes · {p.Materials.Count} referencias",12,true);Button(card,"Abrir biblioteca →",()=>Library(p.ProjectId));
            _body.Children.Add(new Border {Child=card,Background=(Brush)FindResource("Panel"),CornerRadius=new CornerRadius(10),Margin=new Thickness(0,14,0,0)});
        }
    }
    void Create(bool cheatguys)
    {
        var dialog=new Window {Title="Crear proyecto local",Width=510,Height=300,Owner=_owner,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(dialog);var panel=new StackPanel {Margin=new Thickness(28)};dialog.Content=panel;Text(panel,cheatguys?"Plantilla CheatGuys! · elenco independiente":"Nuevo proyecto · elenco vacío",20);var name=new TextBox {Text=cheatguys?"CheatGuys!":"",Margin=new Thickness(0,0,0,18)};panel.Children.Add(name);Text(panel,"El nombre no determina la pertenencia de los guiones.",12,true);Button(panel,"Crear proyecto",()=>{IEnumerable<Character>? cast=null;if(cheatguys){using var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("CheatGuys.Script.Characters.json")!;cast=System.Text.Json.JsonSerializer.Deserialize<List<Character>>(stream,ProjectCodec.Options);}var p=_catalog.Create(name.Text,cast);dialog.Close();Library(p.ProjectId);},true);dialog.ShowDialog();
    }
    internal void Library(Guid id)
    {
        var p=_catalog.Project(id);_body.Children.Clear();Button(_body,"← Todos los proyectos",Projects);Text(_body,p.Name,32);var tools=new WrapPanel();_body.Children.Add(tools);Button(tools,"+ Nuevo guion",()=>{if(_document(p,false))_dismiss();},true);Button(tools,"Importar guion…",()=>{if(_document(p,true))_dismiss();});
        var tabs=new TabControl {Background=Brushes.Transparent,BorderThickness=new Thickness(0),Margin=new Thickness(0,20,0,0)};_body.Children.Add(tabs);
        var scripts=new StackPanel();tabs.Items.Add(new TabItem {Header="Guiones",Content=scripts});Text(scripts,"Temporadas y documentos",20);var query=new TextBox {ToolTip="Buscar guiones",Margin=new Thickness(0,4,0,16)};scripts.Children.Add(query);var rows=new StackPanel();scripts.Children.Add(rows);
        void Filter(){rows.Children.Clear();foreach(var group in p.Documents.Where(d=>d.Title.Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)).OrderBy(d=>d.Season).ThenBy(d=>d.Episode).GroupBy(d=>d.Season is int s?$"Temporada {s}":"Sin temporada")){Text(rows,group.Key,17);foreach(var doc in group){var d=doc;Button(rows,$"{LibraryMetadataWindow.Label(d.Category)}  {d.Episode} · {d.Title}",()=>{if(_open(d.Location))_dismiss();});Text(rows,$"{d.SyncState} · revisión {d.Revision} · {d.Opened.LocalDateTime:g}",11,true);}}}
        query.TextChanged+=(_,_)=>Filter();Filter();
        var people=new StackPanel();tabs.Items.Add(new TabItem {Header="Personajes",Content=people});Text(people,"Elenco de "+p.Name,22);Text(people,"Las fichas compartidas pertenecen únicamente a esta producción. Las variantes de un guion se conservan en ese documento.",14,true);Button(people,"Abrir fichas del proyecto",()=>_characters(p),true);
        var material=new StackPanel();tabs.Items.Add(new TabItem {Header="Material de apoyo",Content=material});Text(material,"Referencias y documentación",22);Text(material,"Se registran vínculos locales. No se convierten automáticamente en guiones.",13,true);Button(material,"Añadir archivo de consulta…",()=>{var pick=new OpenFileDialog {Title="Vincular material sin modificarlo"};if(pick.ShowDialog(_owner)==true){_catalog.AddMaterial(id,pick.FileName);Library(id);}});
        foreach(var m in p.Materials){var file=m;Button(material,file.Title,()=>OpenMaterial(file.Location));}
        Text(scripts,"Recientes de este proyecto",17);foreach(var d in p.Documents.OrderByDescending(d=>d.Opened).Take(5)){var doc=d;Button(scripts,doc.Title,()=>{if(_open(doc.Location))_dismiss();});}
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
