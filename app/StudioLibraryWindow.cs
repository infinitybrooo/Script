using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;

// Compatibility host for isolated UI checks; normal navigation embeds StudioLibraryView.
internal sealed class StudioLibraryWindow:Window
{
    readonly StudioLibraryView _view;
    internal StudioLibraryWindow(Window editor,StudioCatalog catalog,bool development,Action<bool> mode,Func<string,bool> open,Action create,Action browse,Func<StudioProject,bool,bool> document,Action<StudioProject> characters,Action recent,Action incorporate)
    {Title="Infinity Brothers Script Editor · Inicio";Width=1160;Height=800;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);_view=new(editor,catalog,development,mode,open,create,browse,document,characters,recent,incorporate,Close);Content=_view;}
    internal void Library(Guid id)=>_view.Library(id);
}
internal sealed class LibraryMetadataWindow:Window
{
    readonly TextBox _title=new(),_season=new(),_episode=new();readonly ComboBox _kind=new();
    public string DocumentTitle=>_title.Text.Trim();public ScriptCategory Category=>(ScriptCategory)_kind.SelectedValue;public int? Season=>int.TryParse(_season.Text,out var n)?n:null;public string Episode=>_episode.Text.Trim();
    public static string Label(ScriptCategory c)=>c switch {ScriptCategory.Episode=>"Episodio",ScriptCategory.Minisode=>"Minisodio",ScriptCategory.Special=>"Especial",ScriptCategory.Film=>"Cinematográfico",_=>"Sin numeración"};
    public LibraryMetadataWindow(string project,ScriptProject? suggestion=null,string? source=null)
    {
        Title="Clasificar guion · "+project;Width=560;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var panel=new StackPanel {Margin=new Thickness(28)};Content=panel;
        panel.Children.Add(new TextBlock {Text=project,FontSize=25,TextWrapping=TextWrapping.Wrap});panel.Children.Add(new TextBlock {Text="Confirma la clasificación. El nombre y la carpeta no asignan un proyecto automáticamente.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,14)});
        void Field(string name,Control control){panel.Children.Add(new TextBlock {Text=name,Margin=new Thickness(0,10,0,5)});panel.Children.Add(control);}
        _title.Text=suggestion?.Title??"";_kind.ItemsSource=Enum.GetValues<ScriptCategory>().Select(c=>new KeyValuePair<ScriptCategory,string>(c,Label(c)));_kind.DisplayMemberPath="Value";_kind.SelectedValuePath="Key";_kind.SelectedValue=suggestion?.Identity?.Category??ScriptCategory.Unnumbered;_season.Text=(suggestion?.Identity==null?suggestion?.Season:suggestion.Identity.Season)?.ToString()??"";_episode.Text=suggestion?.Identity?.Episode??suggestion?.Episode??"";
        if(source!=null&&suggestion!=null){var hint=ClassificationHints.Analyze(source,suggestion);_season.Text=hint.Season?.ToString()??"";_episode.Text=hint.Episode;_kind.SelectedValue=hint.Category??ScriptCategory.Unnumbered;panel.Children.Add(new TextBlock {Text=hint.Evidence,TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,0,0,12)});}
        Field("Título",_title);Field("Tipo",_kind);Field("Temporada · opcional",_season);Field("Episodio / número · opcional",_episode);
        var row=new WrapPanel {Margin=new Thickness(0,20,0,0)};panel.Children.Add(row);var save=new Button {Content="Confirmar y guardar copia",Style=(Style)FindResource("PrimaryButton")};row.Children.Add(save);var cancel=new Button {Content="Cancelar",IsCancel=true};row.Children.Add(cancel);
        save.Click+=(_,_)=>{try{if(_season.Text.Length>0&&!int.TryParse(_season.Text,out _))throw new InvalidDataException("La temporada debe ser un número o quedar vacía.");StudioCatalog.Validate(DocumentTitle,Category,Season,Episode);DialogResult=true;}catch(Exception ex){StudioDialog.Show(this,ex.Message);}};
    }
}
internal sealed class AssistedImportWindow:Window
{
    readonly TextBox _text=new(){AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};public string Text=>_text.Text;
    public AssistedImportWindow(){Title="Importación asistida · PDF";Width=720;Height=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);var root=new DockPanel {Margin=new Thickness(24)};Content=root;var label=new TextBlock {Text="Copia el texto del visor y pégalo aquí. Revisa los encabezados y parlamentos. No se realiza OCR ni se modifica el PDF.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)};DockPanel.SetDock(label,Dock.Top);root.Children.Add(label);var button=new Button {Content="Usar este texto para crear una copia"};DockPanel.SetDock(button,Dock.Bottom);root.Children.Add(button);button.Click+=(_,_)=>{if(!string.IsNullOrWhiteSpace(Text))DialogResult=true;};root.Children.Add(_text);}
}
