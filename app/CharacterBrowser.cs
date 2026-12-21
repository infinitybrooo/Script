using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;

internal sealed class CharacterBrowser:Window
{
    internal static string EncodeImage(string path)=>CharacterPanel.EncodeImage(path);
    public CharacterBrowser(IReadOnlyList<Character> catalog,int season,IReadOnlyList<CharacterStats> stats,Action<Character> assign,Func<bool> canAssign,string? selectedId=null,Action<Character>? save=null,ScriptProject? project=null,Action<int,Guid>? navigate=null)
    {Title="Personajes · CheatGuys Script";Width=1240;Height=880;MinWidth=900;MinHeight=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);var panel=new CharacterPanel(catalog,season,stats,assign,canAssign,selectedId,save==null?null:(c,_)=>save(c),project,navigate);Content=panel;Closing+=(_,e)=>e.Cancel=!panel.CanLeave();}
}
internal enum PendingChoice {Save,Discard,Cancel}
internal sealed class CharacterPanel:UserControl
{
    private readonly List<Character> _people;
    private readonly int _season;
    private readonly IReadOnlyList<CharacterStats> _stats;
    private readonly Action<Character> _assign;
    private readonly Func<bool> _canAssign;
    private readonly Action<Character,bool>? _save;
    private readonly ScriptProject? _project;
    private readonly Action<int,Guid>? _navigate;
    private readonly ListBox _list=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};
    private readonly TextBox _search=new(){Height=38,ToolTip="Buscar personajes por nombre",Margin=new Thickness(0,0,0,12)};
    private readonly Grid _detail=new();
    private readonly StackPanel _page=new();
    private readonly TextBlock _listCount=new();
    private readonly ComboBox _filter=new(){ItemsSource=new[]{"Todos los personajes","En este guion","Favoritos"},SelectedIndex=0,Margin=new Thickness(0,0,0,12)};
    private readonly ScrollViewer _scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    private readonly List<UniformGrid> _columns=[];
    private readonly Stack<string> _history=[];
    private readonly HashSet<string> _unsaved=[];
    private Character? _active;
    private string _tab="scene";
    private bool _selecting,_pending;
    private string? _editKey;
    private Func<bool>? _commit;
    private string _message="";
    private string? _draftImage;
    internal RgbColorPicker? ColorPicker {get;private set;}
    internal TextBox SearchInput=>_search;
    internal ListBox CastList=>_list;
    internal ComboBox CastFilter=>_filter;
    internal ComboBox? HierarchyPicker {get;private set;}
    private sealed record CastEntry(string Group);
    internal bool IsEditing=>_editKey!=null;
    internal string? ActiveId=>_active?.Id;
    internal string ActiveTab=>_tab;
    internal double ScrollPosition=>_scroll.VerticalOffset;
    internal void RestoreView(string tab,double scroll)
    {if(new[]{"scene","relationships","appearance","continuity","scenes","source"}.Contains(tab))_tab=tab;RenderDetail();Dispatcher.BeginInvoke(()=>_scroll.ScrollToVerticalOffset(scroll));}
    internal Func<PendingChoice>? PendingDecision {get;set;}
    internal TextBox? DraftInput {get;private set;}
    internal bool SaveDraft()=>_commit?.Invoke()==true;
    internal void BeginEdit()=>BeginSection("identity");
    internal void BeginSection(string key){var target=_active?.Id;if(_save==null||target==null||!CanLeave()||_active?.Id!=target)return;_editKey=key;_pending=false;_tab=key is "visual" or "physical" or "appearance" or "variants"?"appearance":key is "continuity" or "objects" or "animation"?"continuity":key=="relationships"?"relationships":"scene";RenderDetail();Dispatcher.BeginInvoke(()=>{DraftInput?.BringIntoView();DraftInput?.Focus();});}
    private Brush R(string key)=>(Brush)FindResource(key);
    private static Character Copy(Character c)=>JsonSerializer.Deserialize<Character>(JsonSerializer.Serialize(c))!;
    private TextBlock Text(string text,int size=14,bool muted=false)=>new(){Text=text,FontSize=size,Foreground=R(muted?"Muted":"Ink"),TextWrapping=TextWrapping.Wrap,LineHeight=size*1.5};
    private Button Button(string label,Action action,bool primary=false)
    {
        Wpf.Ui.Controls.SymbolRegular? glyph=label switch
        {
            "Editar" or "Editar datos"=>Wpf.Ui.Controls.SymbolRegular.Edit24,
            "Copiar"=>Wpf.Ui.Controls.SymbolRegular.Copy24,
            "★" or "☆"=>Wpf.Ui.Controls.SymbolRegular.Star24,
            "←"=>Wpf.Ui.Controls.SymbolRegular.ArrowLeft24,
            "+ Crear personaje" or "+ Añadir imagen"=>Wpf.Ui.Controls.SymbolRegular.Add24,
            _=>null
        };
        object content=label;
        if(glyph is {} symbol){var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(new Wpf.Ui.Controls.SymbolIcon{Symbol=symbol,FontSize=15,Foreground=primary?ExteriorUi.Brush("#21182D"):ExteriorUi.Brush("Accent"),VerticalAlignment=VerticalAlignment.Center});if(label is not ("★" or "☆" or "←"))row.Children.Add(new TextBlock{Text=label.TrimStart('+',' '),Margin=new Thickness(7,0,0,0),VerticalAlignment=VerticalAlignment.Center});content=row;}
        var b=new Button {Content=content,Style=StudioAppearance.ButtonStyle(primary),Padding=new Thickness(12,8,12,8),FontSize=12,Margin=new Thickness(0,0,6,0)};
        if(label=="★"){b.Background=ExteriorUi.Brush("Selected");b.BorderBrush=ExteriorUi.Brush("Accent");}
        SetAccessibleName(b,label switch{"★"=>"Quitar de favoritos","☆"=>"Añadir a favoritos","←"=>"Volver al personaje anterior",_=>label.TrimStart('+',' ')});
        b.Click+=(_,_)=>action();return b;
    }
    private static void SetAccessibleName(DependencyObject element,string name)=>System.Windows.Automation.AutomationProperties.SetName(element,name);
    internal static string EncodeImage(string path)
    {
        if(new FileInfo(path).Length>10*1024*1024)throw new IOException("La imagen supera 10 MB.");var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=512;bitmap.UriSource=new Uri(Path.GetFullPath(path));bitmap.EndInit();bitmap.Freeze();if(bitmap.PixelHeight>2048)throw new IOException("La imagen es demasiado alta.");var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=new MemoryStream();encoder.Save(stream);if(stream.Length>1400000)throw new IOException("La referencia convertida supera el tamaño permitido.");return Convert.ToBase64String(stream.ToArray());
    }
    private static ImageSource? Decode(string? data)
    {if(string.IsNullOrEmpty(data))return null;try{using var stream=new MemoryStream(Convert.FromBase64String(data));var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();image.Freeze();return image;}catch{return null;}}
    private Border Avatar(Character c,double width,double height,bool large=false)
    {
        var grid=new Grid();var source=Decode(c.ReferenceImageBase64);var accent=Readability.CharacterAccent(c.AccentColor);
        if(source!=null)grid.Children.Add(new Image {Source=source,Stretch=large?Stretch.Uniform:Stretch.UniformToFill});
        else {var initials=string.Join("",c.FullName.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(2).Select(x=>x[0]));grid.Children.Add(new TextBlock {Text=initials,FontSize=large?36:13,FontWeight=FontWeights.SemiBold,Foreground=accent,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});}
        return new Border {Child=grid,Width=width,Height=height,Background=new SolidColorBrush(Color.FromRgb(43,39,53)),CornerRadius=new CornerRadius(large?12:9),ClipToBounds=true};
    }
    public CharacterPanel(IReadOnlyList<Character> catalog,int season,IReadOnlyList<CharacterStats> stats,Action<Character> assign,Func<bool> canAssign,string? selectedId,Action<Character,bool>? save,ScriptProject? project=null,Action<int,Guid>? navigate=null)
    {
        foreach(var key in new[]{"AppBackground","Panel","Input","Ink","Muted","Accent","Line"})Resources[key]=ExteriorUi.Brush(key).CloneCurrentValue();FontFamily=StudioAppearance.Font;
        _people=catalog.Where(CharacterHierarchy.HasDossier).ToList();_season=season;_stats=stats;_assign=assign;_canAssign=canAssign;_save=save;_project=project;_navigate=navigate;
        var root=new Grid {Background=R("AppBackground")};root.ColumnDefinitions.Add(new(){Width=new GridLength(286)});root.ColumnDefinitions.Add(new());Content=root;
        var library=new DockPanel {Margin=new Thickness(18,22,18,14)};root.Children.Add(new Border {Child=library,Background=R("Panel"),BorderBrush=R("Line"),BorderThickness=new Thickness(0,0,1,0)});
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);library.Children.Add(top);top.Children.Add(Text(project?.Identity?.ProjectId!=null?"CATÁLOGO DE PRODUCCIÓN":"BIBLIOTECA DE PERSONAJES",10,true));var title=Text("Personajes",28);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(0,6,0,16);top.Children.Add(title);
        var searchLabel=Text("Buscar por nombre",11,true);searchLabel.Margin=new Thickness(0,0,0,6);top.Children.Add(searchLabel);top.Children.Add(_search);SetAccessibleName(_search,"Buscar personaje");top.Children.Add(_filter);SetAccessibleName(_filter,"Filtrar personajes");_listCount.FontSize=11;_listCount.Foreground=R("Muted");_listCount.Margin=new Thickness(3,0,0,12);top.Children.Add(_listCount);
        if(save!=null){var add=Button("+ Crear personaje",CreatePerson);add.HorizontalContentAlignment=HorizontalAlignment.Left;DockPanel.SetDock(add,Dock.Bottom);library.Children.Add(add);}
        library.Children.Add(_list);
        var header=new FrameworkElementFactory(typeof(StackPanel));header.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);header.SetValue(MarginProperty,new Thickness(8,18,0,7));
        var groupName=new FrameworkElementFactory(typeof(TextBlock));groupName.SetBinding(TextBlock.TextProperty,new Binding("Name"));groupName.SetValue(TextBlock.ForegroundProperty,R("Muted"));groupName.SetValue(TextBlock.FontSizeProperty,11d);groupName.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);header.AppendChild(groupName);
        var groupCount=new FrameworkElementFactory(typeof(TextBlock));groupCount.SetBinding(TextBlock.TextProperty,new Binding("ItemCount"){StringFormat="  ·  {0}"});groupCount.SetValue(TextBlock.ForegroundProperty,R("Muted"));groupCount.SetValue(TextBlock.FontSizeProperty,11d);header.AppendChild(groupCount);_list.GroupStyle.Add(new GroupStyle {HeaderTemplate=new DataTemplate {VisualTree=header}});
        Grid.SetColumn(_detail,1);root.Children.Add(_detail);_detail.RowDefinitions.Add(new(){Height=GridLength.Auto});_detail.RowDefinitions.Add(new(){Height=GridLength.Auto});_detail.RowDefinitions.Add(new());
        _scroll.Content=_page;_page.Margin=new Thickness(28,24,28,40);_page.MaxWidth=1100;_page.HorizontalAlignment=HorizontalAlignment.Stretch;
        _search.TextChanged+=(_,_)=>RenderList(_active?.Id);_filter.SelectionChanged+=(_,_)=>{if(_active!=null)RenderList(_active.Id);};
        _list.SelectionChanged+=(_,_)=>{if(!_selecting&&_list.SelectedItem is ListBoxItem {Tag:Character c}&&c.Id!=_active?.Id)SelectPerson(c.Id);};
        SizeChanged+=(_,_)=>{foreach(var grid in _columns)grid.Columns=_detail.ActualWidth>=800?2:1;};
        _active=_people.FirstOrDefault(c=>c.Id==selectedId)??_people.FirstOrDefault();RenderList(_active?.Id);RenderDetail();
    }
    private void RenderList(string? id)
    {
        _selecting=true;var query=_people.Where(c=>(c.FullName+" "+c.Name).Contains(_search.Text,StringComparison.CurrentCultureIgnoreCase));
        if(_filter.SelectedIndex==1)query=query.Where(c=>_project!=null?CharacterDossier.Scenes(_project,c.Id).Count>0:_stats.Any(s=>s.Id==c.Id));
        if(_filter.SelectedIndex==2)query=query.Where(c=>c.Favorite);
        var visible=CharacterHierarchy.Sort(query);var items=new List<ListBoxItem>();ListBoxItem? selected=null;
        foreach(var c in visible)
        {
            var row=new Grid();row.ColumnDefinitions.Add(new(){Width=new GridLength(44)});row.ColumnDefinitions.Add(new());var avatar=Avatar(c,34,40);avatar.VerticalAlignment=VerticalAlignment.Top;row.Children.Add(avatar);
            var info=new StackPanel();Grid.SetColumn(info,1);row.Children.Add(info);info.Children.Add(new TextBlock {Text=c.FullName,FontSize=13,FontWeight=c.Id==id?FontWeights.SemiBold:FontWeights.Normal,Foreground=R("Ink"),TextTrimming=TextTrimming.CharacterEllipsis});
            var role=CharacterHierarchy.Label(c);info.Children.Add(new TextBlock {Text=(c.Favorite?"★  ":"")+(string.IsNullOrWhiteSpace(role)?"Sin clasificar":role),FontSize=11,Foreground=R("Muted"),Margin=new Thickness(0,4,0,0),TextTrimming=TextTrimming.CharacterEllipsis});
            var item=new ListBoxItem {Content=row,Tag=c,DataContext=new CastEntry(CharacterHierarchy.Type(c).Name),Padding=new Thickness(8,9,8,9)};SetAccessibleName(item,c.FullName);items.Add(item);if(c.Id==id)selected=item;
        }
        var view=new ListCollectionView(items);view.GroupDescriptions.Add(new PropertyGroupDescription("DataContext.Group"));_list.ItemsSource=view;_list.SelectedItem=selected;
        _listCount.Text=visible.Count==1?"1 personaje":$"{visible.Count} personajes";_selecting=false;if(_list.SelectedItem!=null)_list.ScrollIntoView(_list.SelectedItem);
    }
    internal void SelectPerson(string id,bool remember=true)
    {
        if(!CanLeave()){RenderList(_active?.Id);return;}var next=_people.FirstOrDefault(c=>c.Id==id);if(next==null)return;if(remember&&_active!=null&&_active.Id!=id)_history.Push(_active.Id);_active=next;_editKey=null;_tab="scene";_message="";RenderList(id);RenderDetail();_scroll.ScrollToTop();
    }
    private void CreatePerson()
    {
        if(!CanLeave())return;var c=new Character {Id="local:"+Guid.NewGuid().ToString("N"),Name="NUEVO",FullName="Nuevo personaje"};_people.Add(c);_unsaved.Add(c.Id);_active=c;_filter.SelectedIndex=0;_search.Text="";_editKey="identity";_pending=true;_tab="scene";RenderList(c.Id);RenderDetail();
    }
    private void RenderDetail()
    {
        _detail.Children.Clear();_page.Children.Clear();_columns.Clear();DraftInput=null;ColorPicker=null;HierarchyPicker=null;_commit=null;
        if(_active is not Character c){_detail.Children.Add(Text("Crea un personaje para empezar.",24));return;}
        var head=new Grid {Margin=new Thickness(28,18,28,12)};head.ColumnDefinitions.Add(new(){Width=new GridLength(144)});head.ColumnDefinitions.Add(new());_detail.Children.Add(head);
        var photo=new StackPanel();head.Children.Add(photo);var portrait=Avatar(c,116,144,true);portrait.Cursor=Cursors.Hand;portrait.ToolTip="Cambiar imagen de referencia";portrait.MouseLeftButtonUp+=(_,_)=>BeginSection("visual");portrait.AllowDrop=true;portrait.Drop+=(_,e)=>{if(e.Data.GetData(DataFormats.FileDrop) is string[] {Length:>0} files)BeginImage(files[0]);};photo.Children.Add(portrait);
        if(string.IsNullOrEmpty(c.ReferenceImageBase64)){var label=Button("+ Añadir imagen",()=>BeginSection("visual"));label.MinHeight=22;label.FontSize=10;label.Padding=new Thickness(0,2,0,0);label.HorizontalAlignment=HorizontalAlignment.Center;photo.Children.Add(label);}
        var identity=new StackPanel();Grid.SetColumn(identity,1);head.Children.Add(identity);
        var line=new DockPanel();identity.Children.Add(line);var actions=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(actions,Dock.Right);line.Children.Add(actions);
        if(_save!=null){actions.Children.Add(Button(c.Favorite?"★":"☆",ToggleFavorite));actions.Children.Add(Button("Editar datos",()=>BeginSection("identity")));}
        if(_history.Count>0){var back=Button("←",()=>{if(CanLeave()){var previous=_history.Pop();SelectPerson(previous,false);}});back.ToolTip="Volver al personaje anterior";DockPanel.SetDock(back,Dock.Left);line.Children.Add(back);}
        var name=Text(c.FullName,32);name.FontWeight=FontWeights.SemiBold;line.Children.Add(name);
        var role=CharacterDossier.Section(c,"Función");var function=Text(string.IsNullOrWhiteSpace(role)?"Define su papel en la historia desde la ficha.":role,14,true);function.MaxHeight=42;function.ToolTip=role;function.Margin=new Thickness(0,6,0,10);identity.Children.Add(function);
        var tags=new WrapPanel();identity.Children.Add(tags);void Chip(string text,bool accent=false){if(string.IsNullOrWhiteSpace(text))return;tags.Children.Add(new Border {Background=accent?new SolidColorBrush(Color.FromRgb(53,43,72)):R("Input"),CornerRadius=new CornerRadius(5),Padding=new Thickness(9,4,9,4),Margin=new Thickness(0,0,7,6),Child=new TextBlock {Text=text,FontSize=11,Foreground=accent?Readability.CharacterAccent(c.AccentColor):R("Muted")}});}
        Chip(c.Name,true);Chip(CharacterDossier.Attribute(c,"Afiliación"));var age=CharacterDossier.Attribute(c,"Edad de referencia");if(age.Length>0)Chip("Edad de referencia: "+age);Chip($"Guion T{_season}" );
        var stat=_stats.FirstOrDefault(s=>s.Id==c.Id);var meta=new DockPanel {Margin=new Thickness(0,9,0,0)};identity.Children.Add(meta);if(_canAssign()){var use=Button("Usar en diálogo ↗",()=>{if(CanLeave())_assign(_active!);},true);DockPanel.SetDock(use,Dock.Right);meta.Children.Add(use);}meta.Children.Add(Text($"{stat?.Spoken??0} parlamentos   ·   {stat?.Scenes??0} escenas con voz",12,true));
        var nav=new WrapPanel {Margin=new Thickness(28,0,28,0)};Grid.SetRow(nav,1);_detail.Children.Add(nav);
        foreach(var (id,title) in new[]{("scene","En escena"),("relationships","Relaciones"),("appearance","Apariencia"),("continuity","Continuidad"),("scenes","Escenas del guion"),("source","Referencia")})
        {var key=id;var tab=new RadioButton {Content=title,Style=(Style)FindResource("WorkspaceTab"),GroupName="Dossier"+GetHashCode(),IsChecked=_tab==key,Padding=new Thickness(12,11,12,11),FontSize=12};tab.Click+=(_,_)=>{if(!CanLeave()){RenderDetail();return;}_tab=key;RenderDetail();_scroll.ScrollToTop();};nav.Children.Add(tab);}
        Grid.SetRow(_scroll,2);_detail.Children.Add(_scroll);
        if(_message.Length>0){var message=Text(_message,12,true);message.Margin=new Thickness(0,0,0,16);_page.Children.Add(message);}
        if(_editKey=="identity"){RenderIdentity(c);return;}
        switch(_tab)
        {
            case "scene":RenderScene(c);break;
            case "relationships":RenderRelations(c);break;
            case "appearance":RenderAppearance(c);break;
            case "continuity":Info("La Biblia reúne distintas etapas. Este apartado muestra la referencia completa; comprueba el momento del guion.");AddGrid(Card(c,"continuity"),Card(c,"objects"));_page.Children.Add(Card(c,"animation"));break;
            case "scenes":RenderScenes(c);break;
            default:RenderSource(c);break;
        }
    }
    private void Info(string text){var label=Text(text,12,true);label.Margin=new Thickness(0,0,0,18);_page.Children.Add(label);}
    private void AddGrid(params UIElement[] elements)
    {var grid=new UniformGrid {Columns=_detail.ActualWidth>=800?2:1,Margin=new Thickness(-6,0,-6,0)};_columns.Add(grid);foreach(var e in elements)grid.Children.Add(e);_page.Children.Add(grid);}
    private Border Shell(UIElement content,bool emphasis=false)=>new(){Child=content,Padding=new Thickness(20),Margin=new Thickness(6,0,6,14),Background=emphasis?StudioAppearance.Surface("#322A44","#222B3C"):StudioAppearance.Surface(),CornerRadius=new CornerRadius(16),BorderBrush=emphasis?ExteriorUi.Brush("#73608F"):ExteriorUi.Brush("Line"),BorderThickness=new Thickness(1)};
    private void RenderScene(Character c)
    {
        var first=new Grid {Margin=new Thickness(-6,0,-6,0)};first.ColumnDefinitions.Add(new());first.ColumnDefinitions.Add(new());for(int i=0;i<3;i++)first.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var voice=Card(c,"voice",true);voice.VerticalAlignment=VerticalAlignment.Top;first.Children.Add(voice);var right=new StackPanel();right.Children.Add(Card(c,"personality"));right.Children.Add(Card(c,"acting"));first.Children.Add(right);var motivation=Card(c,"motivation");motivation.VerticalAlignment=VerticalAlignment.Top;first.Children.Add(motivation);
        void Layout(){var wide=_detail.ActualWidth>=800;first.ColumnDefinitions[1].Width=wide?new GridLength(1,GridUnitType.Star):new GridLength(0);Grid.SetRow(right,wide?0:1);Grid.SetColumn(right,wide?1:0);Grid.SetRowSpan(right,wide?2:1);Grid.SetRow(motivation,wide?1:2);first.RowDefinitions[2].Height=wide?new GridLength(0):GridLength.Auto;}
        first.SizeChanged+=(_,_)=>Layout();Layout();_page.Children.Add(first);
        AddGrid(Card(c,"vulnerability"),Card(c,"humor"));_page.Children.Add(Card(c,"limits",true));_page.Children.Add(Card(c,"notes"));if(c.WorkingProfile.Length>0)_page.Children.Add(Card(c,"legacy"));
    }
    private Border Card(Character c,string key,bool emphasis=false)
    {
        var field=CharacterDossier.Field(c,key,_season,_project?.Identity?.ProjectId!=null);var stack=new StackPanel();var top=new DockPanel {Margin=new Thickness(0,0,0,12)};stack.Children.Add(top);
        if(_save!=null&&_editKey!=key){var edit=Button("Editar",()=>BeginSection(key));DockPanel.SetDock(edit,Dock.Right);top.Children.Add(edit);}
        var caption=new StackPanel();top.Children.Add(caption);var title=Text(field.Title,18);title.FontWeight=FontWeights.SemiBold;caption.Children.Add(title);var origin=Text(field.Origin,10,true);origin.Margin=new Thickness(0,5,0,0);caption.Children.Add(origin);
        if(_editKey==key){RenderTextEdit(stack,c,key,field.Text);return Shell(stack,true);}
        var text=Text(field.Text.Length==0?"Añade aquí lo que necesitan recordar al escribir este personaje.":field.Text,14,field.Text.Length==0);text.MaxHeight=key is "voice" or "personality"?154:125;stack.Children.Add(text);
        var controls=new WrapPanel {Margin=new Thickness(0,10,0,0)};stack.Children.Add(controls);if(field.Text.Length>150){var expanded=false;var more=Button("Leer completo ↓",()=>{});more.Click+=(_,_)=>{expanded=!expanded;text.MaxHeight=expanded?double.PositiveInfinity:key is "voice" or "personality"?154:125;more.Content=expanded?"Contraer ↑":"Leer completo ↓";};controls.Children.Add(more);}
        if(field.Text.Length>0){var copy=Button("Copiar",()=>Clipboard.SetText(field.Text));copy.Foreground=R("Muted");controls.Children.Add(copy);}
        return Shell(stack,emphasis);
    }
    private void RenderTextEdit(StackPanel stack,Character c,string key,string value)
    {
        var input=new TextBox {Text=value,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=150,MaxHeight=350,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,0,0,14)};DraftInput=input;SetAccessibleName(input,"Editar "+CharacterDossier.Field(c,key,_season).Title);stack.Children.Add(input);input.TextChanged+=(_,_)=>_pending=true;
        var share=Scope(stack);var row=new WrapPanel();stack.Children.Add(row);row.Children.Add(Button("Guardar apartado",()=>SaveDraft(),true));row.Children.Add(Button("Cancelar",DiscardEdit));
        if(c.ProfileFields.ContainsKey(key))row.Children.Add(Button("Usar texto de la Biblia",()=>{var restored=Copy(c);restored.ProfileFields.Remove(key);Persist(restored,share.IsChecked==true);}));
        _commit=()=>{var updated=Copy(c);if(key=="notes")updated.Notes=input.Text;else if(key=="legacy")updated.WorkingProfile=input.Text;else updated.ProfileFields[key]=input.Text;return Persist(updated,share.IsChecked==true);};
    }
    private CheckBox Scope(StackPanel stack)
    {
        if(_project?.Identity?.ProjectId!=null)return new CheckBox {IsChecked=true};
        var share=new CheckBox {Content="Compartir también con mi biblioteca",IsChecked=false,Foreground=R("Muted"),FontSize=12,Margin=new Thickness(0,0,0,14)};share.Checked+=(_,_)=>_pending=true;share.Unchecked+=(_,_)=>_pending=true;stack.Children.Add(share);return share;}
    private void RenderIdentity(Character c)
    {
        var stack=new StackPanel();stack.Children.Add(Text("Datos del personaje",22));
        TextBox Field(string label,string value){var caption=Text(label,12,true);caption.Margin=new Thickness(0,16,0,6);stack.Children.Add(caption);var box=new TextBox {Text=value,Height=40};SetAccessibleName(box,label);box.TextChanged+=(_,_)=>_pending=true;stack.Children.Add(box);return box;}
        var full=Field("Nombre completo",c.FullName);DraftInput=full;var name=Field("Nombre en los diálogos",c.Name);
        var typeLabel=Text("Tipo de personaje",12,true);typeLabel.Margin=new Thickness(0,16,0,6);stack.Children.Add(typeLabel);
        var originalType=CharacterHierarchy.Label(c);var choices=new List<string>{"Protagonista","Principal","Secundario","Antagonista","Recurrente","Terciario","Sin clasificar"};if(originalType.Length>0&&!choices.Contains(originalType))choices.Add(originalType);
        var type=new ComboBox {ItemsSource=choices,SelectedItem=originalType.Length==0?"Sin clasificar":originalType,Margin=new Thickness(0,0,0,16)};HierarchyPicker=type;SetAccessibleName(type,"Tipo de personaje");type.SelectionChanged+=(_,_)=>_pending=true;stack.Children.Add(type);var scope=Scope(stack);var row=new WrapPanel {Margin=new Thickness(0,18,0,0)};stack.Children.Add(row);row.Children.Add(Button("Guardar datos",()=>SaveDraft(),true));row.Children.Add(Button("Cancelar",DiscardEdit));_page.Children.Add(Shell(stack));
        _commit=()=>{if(string.IsNullOrWhiteSpace(full.Text)||string.IsNullOrWhiteSpace(name.Text)){ShowError("Completa ambos nombres.");return false;}var updated=Copy(c);updated.FullName=full.Text.Trim();updated.Name=name.Text.Trim();var selectedType=type.SelectedItem as string??originalType;if(selectedType!="Sin clasificar"&&selectedType!=originalType)updated.ProfileFields["hierarchy"]=selectedType;else if(selectedType=="Sin clasificar"&&originalType.Length>0)updated.ProfileFields["hierarchy"]="";return Persist(updated,scope.IsChecked==true);};
    }
    private void RenderRelations(Character c)
    {
        Info("Vínculos documentados. Abre otra ficha desde su nombre; la relación puede incluir cambios de etapas posteriores.");
        if(_editKey=="relationships"||c.ProfileFields.ContainsKey("relationships")){_page.Children.Add(Card(c,"relationships"));return;}
        var relations=CharacterDossier.Relations(c,_people);if(relations.Count==0){_page.Children.Add(Card(c,"relationships"));return;}
        foreach(var relation in relations)
        {
            var stack=new StackPanel();var heading=new DockPanel();stack.Children.Add(heading);if(relation.CharacterId!=null){var link=Button("Abrir ficha ↗",()=>SelectPerson(relation.CharacterId));DockPanel.SetDock(link,Dock.Right);heading.Children.Add(link);}heading.Children.Add(Text(relation.Name,18));var text=Text(relation.Description,14);text.Margin=new Thickness(0,12,0,0);stack.Children.Add(text);_page.Children.Add(Shell(stack));
        }
        var edit=Button("Editar relaciones de trabajo",()=>BeginSection("relationships"));edit.HorizontalAlignment=HorizontalAlignment.Left;_page.Children.Add(edit);
    }
    private void RenderAppearance(Character c)
    {
        if(_editKey=="visual"){RenderVisualEdit(c);return;}
        var visual=new StackPanel();var header=new DockPanel();visual.Children.Add(header);var edit=Button("Imagen y color",()=>BeginSection("visual"));DockPanel.SetDock(edit,Dock.Right);header.Children.Add(edit);header.Children.Add(Text("Referencia visual",20));
        var image=Avatar(c,200,240,true);image.Margin=new Thickness(0,18,0,10);image.HorizontalAlignment=HorizontalAlignment.Left;visual.Children.Add(image);var color=Text("Color de diálogo  ●  "+c.AccentColor,12,true);color.Foreground=Readability.CharacterAccent(c.AccentColor);visual.Children.Add(color);_page.Children.Add(Shell(visual));AddGrid(Card(c,"physical"),Card(c,"appearance"));_page.Children.Add(Card(c,"variants"));
    }
    private void BeginImage(string path)
    {if(!CanLeave()||_active==null)return;try{_draftImage=EncodeImage(path);_editKey="visual";_tab="appearance";_pending=true;RenderDetail();}catch(Exception ex){ShowError(ex.Message);}}
    private void RenderVisualEdit(Character c)
    {
        if(!_pending)_draftImage=c.ReferenceImageBase64;var stack=new StackPanel();stack.Children.Add(Text("Imagen y color de diálogo",22));
        var layout=new Grid {Margin=new Thickness(0,20,0,20)};layout.ColumnDefinitions.Add(new(){Width=new GridLength(232)});layout.ColumnDefinitions.Add(new());layout.RowDefinitions.Add(new(){Height=GridLength.Auto});layout.RowDefinitions.Add(new(){Height=GridLength.Auto});stack.Children.Add(layout);
        var reference=new StackPanel {Margin=new Thickness(0,0,20,0)};layout.Children.Add(reference);reference.Children.Add(Text("Imagen de referencia",12,true));
        var image=new Image {Source=Decode(_draftImage),Stretch=Stretch.Uniform};var empty=Text("Sin imagen de referencia",12,true);empty.HorizontalAlignment=HorizontalAlignment.Center;empty.VerticalAlignment=VerticalAlignment.Center;var frame=new Grid();frame.Children.Add(image);frame.Children.Add(empty);reference.Children.Add(new Border {Child=frame,Height=150,Background=R("Input"),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,10,0,12)});
        void RefreshImage(){image.Source=Decode(_draftImage);empty.Visibility=image.Source==null?Visibility.Visible:Visibility.Collapsed;}RefreshImage();
        reference.Children.Add(Button("Subir imagen…",()=>{var dialog=new OpenFileDialog {Filter="Imágenes|*.png;*.jpg;*.jpeg;*.bmp"};if(dialog.ShowDialog(Window.GetWindow(this))==true)try{_draftImage=EncodeImage(dialog.FileName);RefreshImage();_pending=true;}catch(Exception ex){ShowError(ex.Message);}}));reference.Children.Add(Button("Quitar referencia",()=>{_draftImage=null;RefreshImage();_pending=true;}));
        var color=new RgbColorPicker(c.AccentColor);ColorPicker=color;Grid.SetColumn(color,1);layout.Children.Add(color);color.Edited+=(_,_)=>_pending=true;
        void SizeLayout(){var narrow=layout.ActualWidth<600;layout.ColumnDefinitions[0].Width=narrow?new GridLength(1,GridUnitType.Star):new GridLength(232);layout.ColumnDefinitions[1].Width=narrow?new GridLength(0):new GridLength(1,GridUnitType.Star);Grid.SetColumn(color,narrow?0:1);Grid.SetRow(color,narrow?1:0);}layout.SizeChanged+=(_,_)=>SizeLayout();
        var scope=Scope(stack);var row=new WrapPanel();stack.Children.Add(row);row.Children.Add(Button("Guardar imagen y color",()=>SaveDraft(),true));row.Children.Add(Button("Cancelar",DiscardEdit));_page.Children.Add(Shell(stack,true));
        _commit=()=>{if(!color.IsValid){ShowError("Revisa los valores RGB o el código HEX antes de guardar.");return false;}var updated=Copy(c);updated.ReferenceImageBase64=_draftImage;updated.AccentColor=color.Hex;return Persist(updated,scope.IsChecked==true);};
    }
    private void RenderScenes(Character c)
    {
        var scenes=_project==null?new List<CharacterScene>():CharacterDossier.Scenes(_project,c.Id);Info("Escenas del guion activo donde tiene diálogo. Abre una para volver directamente a su parlamento.");
        if(scenes.Count==0){Info("Todavía no tiene parlamentos en este guion.");return;}
        foreach(var scene in scenes)
        {var stack=new StackPanel();stack.Children.Add(Text(scene.Heading,16));var sample=Text("“"+scene.Excerpt+"”",13,true);sample.MaxHeight=60;sample.Margin=new Thickness(0,10,0,10);stack.Children.Add(sample);var footer=new DockPanel();stack.Children.Add(footer);var open=Button("Ir al guion ↗",()=>{if(CanLeave())_navigate?.Invoke(scene.Index,scene.BlockId);});open.IsEnabled=_navigate!=null;DockPanel.SetDock(open,Dock.Right);footer.Children.Add(open);footer.Children.Add(Text(scene.Speeches==1?"1 parlamento en esta escena":scene.Speeches+" parlamentos en esta escena",11,true));_page.Children.Add(Shell(stack));}
    }
    private void RenderSource(Character c)
    {
        Info("Texto completo de la Biblia de producción. Tus cambios de trabajo se guardan por separado.");var open=Button("Abrir fuente en Drive ↗",()=>{if(Uri.TryCreate(c.SourceUrl,UriKind.Absolute,out var uri)&&uri.Scheme=="https")Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});});open.HorizontalAlignment=HorizontalAlignment.Left;_page.Children.Add(open);
        if(string.IsNullOrWhiteSpace(c.BibleProfile))Info("No hay una ficha de producción incorporada para este personaje.");
        else foreach(var part in CharacterDossier.Parse(c.BibleProfile)){var h=Text(part.Key,18);h.FontWeight=FontWeights.SemiBold;h.Margin=new Thickness(0,24,0,10);_page.Children.Add(h);_page.Children.Add(Text(part.Value));}
    }
    private bool Persist(Character updated,bool shared)
    {
        try{_save!(updated,shared);_people[_people.FindIndex(c=>c.Id==updated.Id)]=updated;_active=updated;_unsaved.Remove(updated.Id);_pending=false;_editKey=null;_message=_project?.Identity?.ProjectId!=null?"Ficha guardada en el catálogo de producción.":shared?"Ficha guardada en este guion y en tu biblioteca.":"Ficha guardada en este guion.";RenderList(updated.Id);RenderDetail();return true;}catch(Exception ex){ShowError("No se pudo guardar: "+ex.Message);return false;}
    }
    private void ToggleFavorite(){var target=_active?.Id;if(target==null||_save==null||!CanLeave()||_active?.Id!=target)return;var c=Copy(_active);c.Favorite=!c.Favorite;Persist(c,false);}
    private void ShowError(string message)=>MessageBox.Show(Window.GetWindow(this),message,"Ficha de personaje",MessageBoxButton.OK,MessageBoxImage.Information);
    private void DiscardEdit()
    {
        if(_pending){var decision=Decision();if(decision==PendingChoice.Cancel)return;if(decision==PendingChoice.Save){SaveDraft();return;}}DiscardCore();RenderList(_active?.Id);RenderDetail();
    }
    private void DiscardCore(){if(_active!=null&&_unsaved.Remove(_active.Id)){_people.RemoveAll(c=>c.Id==_active.Id);_active=_people.FirstOrDefault();}_editKey=null;_pending=false;_draftImage=null;}
    internal bool CanLeave()
    {if(_editKey==null)return true;if(!_pending){_editKey=null;return true;}return Decision() switch {PendingChoice.Save=>SaveDraft(),PendingChoice.Discard=>DiscardAndLeave(),_=>false};}
    private bool DiscardAndLeave(){DiscardCore();return true;}
    private PendingChoice Decision()
    {
        if(PendingDecision!=null)return PendingDecision();var choice=PendingChoice.Cancel;var dialog=new Window {Title="Cambios en la ficha",Width=500,SizeToContent=SizeToContent.Height,Owner=Window.GetWindow(this),WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};WindowTheme.Apply(dialog);var stack=new StackPanel {Margin=new Thickness(26)};dialog.Content=stack;stack.Children.Add(Text("Hay cambios sin guardar",22));var description=Text("¿Qué hacemos con los cambios de "+_active?.FullName+"?",14,true);description.Margin=new Thickness(0,12,0,22);stack.Children.Add(description);var row=new WrapPanel();stack.Children.Add(row);row.Children.Add(Button("Seguir editando",()=>dialog.Close()));row.Children.Add(Button("Descartar",()=>{choice=PendingChoice.Discard;dialog.Close();}));row.Children.Add(Button("Guardar",()=>{choice=PendingChoice.Save;dialog.Close();},true));dialog.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape)dialog.Close();};dialog.ShowDialog();return choice;
    }
}
