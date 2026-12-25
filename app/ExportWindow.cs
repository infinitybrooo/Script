using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using CheatGuys.Script.Core;
using Microsoft.Win32;
using Character = CheatGuys.Script.Core.Character;
namespace CheatGuys.Script;
internal enum ExportFormat { Word, Pdf, Markdown, FinalDraft, Fountain, CountCsv, LinesCsv }
internal sealed class ExportWindow:Window
{
    internal static readonly (ExportFormat Format,string Name,string Extension)[] Formats=[
        (ExportFormat.Word,"Word editable · DOCX","docx"),(ExportFormat.Pdf,"PDF de trabajo","pdf"),(ExportFormat.Markdown,"Markdown para IA · MD","md"),
        (ExportFormat.FinalDraft,"Final Draft · FDX","fdx"),(ExportFormat.Fountain,"Fountain · FOUNTAIN","fountain"),
        (ExportFormat.CountCsv,"Conteo de diálogos · CSV","csv"),(ExportFormat.LinesCsv,"Líneas de diálogo · CSV","csv")];

    readonly ScriptProject _project;readonly List<Character> _cast;readonly int _sceneIndex;
    readonly ComboBox _format=new(),_scope=new();
    readonly RadioButton _all=new(){Content="Todo",GroupName="Contenido",IsChecked=true},_lines=new(){Content="Solo líneas de personajes",GroupName="Contenido"};
    readonly List<CheckBox> _scenes=[],_people=[];
    readonly CheckBox _headings=Option("Encabezados de escena",true),_parentheticals=Option("Acotaciones",true),_actions=Option("Acciones de esas escenas",false),_cue=Option("Línea anterior como pie",false);
    readonly StackPanel _scenePanel=new(),_peoplePanel=new();
    readonly TextBlock _total=new(){FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,6),TextWrapping=TextWrapping.Wrap};
    readonly TextBlock _losses=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0),FontSize=13};
    readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)};
    readonly Button _preview=new(){Content="Vista previa"},_save=new(){Content="Elegir destino y exportar…"};
    bool _batch=true;

    static CheckBox Option(string label,bool value)=>new(){Content=label,IsChecked=value,Margin=new Thickness(0,3,18,3)};
    TextBlock Caption(string text)=>new(){Text=text,Margin=new Thickness(0,10,0,5),FontWeight=FontWeights.SemiBold};

    internal ExportWindow(ScriptProject project,IEnumerable<Character> cast,int sceneIndex,Action<string,ExportFormat,ExtractOptions> export,bool linesOnly=false)
    {
        _project=project;_cast=cast.ToList();_sceneIndex=Math.Clamp(sceneIndex,0,project.Scenes.Count-1);var title=project.Title;
        Title="Exportar · "+title;Width=640;Height=720;MinWidth=520;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var root=new DockPanel {Margin=new Thickness(24)};Content=root;
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
        var panel=new StackPanel {Margin=new Thickness(0,0,10,0)};root.Children.Add(new ScrollViewer {Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        panel.Children.Add(new TextBlock {Text="Exportar guion",FontSize=26,FontWeight=FontWeights.SemiBold});
        var subtitle=new TextBlock {Text=title,Margin=new Thickness(0,6,0,6),TextWrapping=TextWrapping.Wrap};subtitle.SetResourceReference(TextBlock.ForegroundProperty,"Muted");panel.Children.Add(subtitle);

        panel.Children.Add(Caption("Formato"));_format.ItemsSource=Formats.Select(f=>f.Name).ToList();_format.SelectedIndex=0;AutomationProperties.SetName(_format,"Formato de exportación");panel.Children.Add(_format);
        panel.Children.Add(Caption("Alcance"));_scope.ItemsSource=new[]{"Guion completo","Escena activa","Elegir escenas"};_scope.SelectedIndex=0;AutomationProperties.SetName(_scope,"Alcance de la exportación");panel.Children.Add(_scope);
        for(var i=0;i<project.Scenes.Count;i++)_scenes.Add(Item(ScriptText.Heading(project,i),i,true));
        _scenePanel.Children.Add(Selection("Todas las escenas","Ninguna escena",_scenes,"Todas","Ninguna"));
        _scenePanel.Children.Add(List(_scenes,"Escenas a exportar"));panel.Children.Add(_scenePanel);

        panel.Children.Add(Caption("Contenido"));
        var contents=new WrapPanel();foreach(var radio in new[]{_all,_lines}){radio.Style=StudioUi.RadioStyle();radio.Margin=new Thickness(0,0,24,0);contents.Children.Add(radio);}panel.Children.Add(contents);
        foreach(var row in ScriptStatistics.Calculate(project,_cast))
        {
            var count=row.Spoken+row.Thoughts+row.Songs+row.Written;
            _people.Add(Item($"{row.Name} · {Count(count,"parlamento","parlamentos")}",row.Id,true));
        }
        var search=new TextBox {Margin=new Thickness(0,8,0,6),ToolTip="Buscar personaje"};AutomationProperties.SetName(search,"Buscar personaje");
        search.TextChanged+=(_,_)=>{foreach(var box in _people)box.Visibility=((TextBlock)box.Content).Text.Contains(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)?Visibility.Visible:Visibility.Collapsed;};
        var searchLabel=new TextBlock {Text="Buscar personaje",FontSize=12,Margin=new Thickness(0,8,0,0)};searchLabel.SetResourceReference(TextBlock.ForegroundProperty,"Muted");search.Margin=new Thickness(0,4,0,6);
        _peoplePanel.Children.Add(searchLabel);_peoplePanel.Children.Add(search);
        _peoplePanel.Children.Add(Selection("Todos los personajes","Ningún personaje",_people,"Todos","Ninguno"));
        _peoplePanel.Children.Add(List(_people,"Personajes a exportar"));panel.Children.Add(_peoplePanel);
        var options=new WrapPanel {Margin=new Thickness(0,8,0,0)};foreach(var box in new[]{_headings,_parentheticals,_actions,_cue}){options.Children.Add(box);box.Checked+=(_,_)=>Refresh();box.Unchecked+=(_,_)=>Refresh();}panel.Children.Add(options);
        _losses.SetResourceReference(TextBlock.ForegroundProperty,"Pending");AutomationProperties.SetName(_losses,"Cambios al exportar a este formato");panel.Children.Add(_losses);
        var hint=new TextBlock {Text="El archivo de origen se conserva. Las notas editoriales quedan fuera de la entrega. La fuente de visualización no cambia la tipografía de exportación.",TextWrapping=TextWrapping.Wrap,LineHeight=18,FontSize=12,Margin=new Thickness(0,10,0,0)};hint.SetResourceReference(TextBlock.ForegroundProperty,"Muted");panel.Children.Add(hint);

        bottom.Children.Add(_total);bottom.Children.Add(_status);var links=new WrapPanel {Visibility=Visibility.Collapsed};bottom.Children.Add(links);var output="";
        void Link(string label,Func<string> target){var b=new Button {Content=label,Style=(Style)FindResource("QuietButton")};b.Click+=(_,_)=>Process.Start(new ProcessStartInfo(target()){UseShellExecute=true});links.Children.Add(b);}
        Link("Abrir archivo ↗",()=>output);Link("Abrir carpeta ↗",()=>Path.GetDirectoryName(output)!);
        var buttons=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right};bottom.Children.Add(buttons);
        buttons.Children.Add(new Button {Content="Cerrar",IsCancel=true});buttons.Children.Add(_preview);_save.Style=(Style)FindResource("PrimaryButton");buttons.Children.Add(_save);
        _preview.Click+=(_,_)=>
        {
            try{CreatePreview().Show();}
            catch(Exception ex){_status.Text="No se pudo preparar la vista previa: "+ex.Message;}
        };
        _save.Click+=(_,_)=>
        {
            var selected=Formats[_format.SelectedIndex];var chosen=Options();
            var suffix=chosen.CharacterIds!=null?" - líneas":IsComplete(chosen)?"":" - extracto";
            var dialog=new SaveFileDialog {Filter=$"{selected.Name}|*.{selected.Extension}",DefaultExt="."+selected.Extension,AddExtension=true,FileName=string.Concat((title+suffix).Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c))};if(dialog.ShowDialog(this)!=true)return;
            try{export(dialog.FileName,selected.Format,chosen);output=dialog.FileName;_status.Text="Exportado · "+Path.GetFileName(output);_status.SetResourceReference(TextBlock.ForegroundProperty,"Accent");links.Visibility=Visibility.Visible;}
            catch(Exception ex){_status.Text="No se completó la exportación: "+ex.Message;_status.SetResourceReference(TextBlock.ForegroundProperty,"Ink");links.Visibility=Visibility.Collapsed;}
        };
        _format.SelectionChanged+=(_,_)=>Refresh();_scope.SelectionChanged+=(_,_)=>Refresh();_all.Checked+=(_,_)=>Refresh();_lines.Checked+=(_,_)=>Refresh();
        if(linesOnly)_lines.IsChecked=true;
        _batch=false;Refresh();
    }

    CheckBox Item(string label,object tag,bool value)
    {
        var box=new CheckBox {Content=new TextBlock {Text=label,TextTrimming=TextTrimming.CharacterEllipsis},Tag=tag,IsChecked=value,Margin=new Thickness(0,2,0,2),ToolTip=label};
        AutomationProperties.SetName(box,label);box.Checked+=(_,_)=>Refresh();box.Unchecked+=(_,_)=>Refresh();return box;
    }
    // «Todos» y «Ninguno» actúan sobre lo que la búsqueda deja a la vista.
    UIElement Selection(string allName,string noneName,List<CheckBox> boxes,string all,string none)
    {
        var row=new WrapPanel();
        void Add(string label,string name,bool value)
        {
            var button=new Button {Content=label,Style=(Style)FindResource("QuietButton")};AutomationProperties.SetName(button,name);
            button.Click+=(_,_)=>{_batch=true;foreach(var box in boxes.Where(b=>b.Visibility==Visibility.Visible))box.IsChecked=value;_batch=false;Refresh();};row.Children.Add(button);
        }
        Add(all,allName,true);Add(none,noneName,false);return row;
    }
    static UIElement List(List<CheckBox> boxes,string name)
    {
        var stack=new StackPanel {Margin=new Thickness(10,6,10,6)};foreach(var box in boxes)stack.Children.Add(box);
        if(boxes.Count==0)stack.Children.Add(new TextBlock {Text="No hay elementos para elegir.",TextWrapping=TextWrapping.Wrap});
        var scroll=new ScrollViewer {Content=stack,MaxHeight=170,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};AutomationProperties.SetName(scroll,name);
        var frame=new Border {Child=scroll,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8)};frame.SetResourceReference(Border.BorderBrushProperty,"Line");return frame;
    }

    internal ExtractOptions Options()
    {
        var lines=_lines.IsChecked==true;
        return new()
        {
            Scenes=_scope.SelectedIndex switch{1=>new HashSet<int>{_sceneIndex},2=>_scenes.Where(b=>b.IsChecked==true).Select(b=>(int)b.Tag).ToHashSet(),_=>null},
            CharacterIds=lines?_people.Where(b=>b.IsChecked==true).Select(b=>(string)b.Tag).ToHashSet():null,
            Headings=_headings.IsChecked==true||Formats[_format.SelectedIndex].Format==ExportFormat.LinesCsv,Parentheticals=_parentheticals.IsChecked==true,
            Actions=lines&&_actions.IsChecked==true,PreviousCue=lines&&_cue.IsChecked==true
        };
    }
    static bool IsComplete(ExtractOptions options)=>options.Scenes==null&&options.CharacterIds==null&&options.Headings&&options.Parentheticals;
    static bool IsEmpty(ExtractOptions options)=>options.Scenes is {Count:0}||options.CharacterIds is {Count:0};

    /// <summary>Copia que se escribe: el guion completo tal cual o un extracto.</summary>
    internal static ScriptProject Prepare(ScriptProject project,IEnumerable<Character> cast,ExtractOptions options)=>
        IsComplete(options)?ProjectCodec.Clone(project):ScriptExtract.Apply(project,cast,options);
    internal static void Write(ScriptProject snapshot,IEnumerable<Character> cast,ExportFormat format,string path)
    {
        switch(format)
        {
            case ExportFormat.Word:ScriptExport.Docx(snapshot,cast,path);break;
            case ExportFormat.Pdf:ScriptExport.Pdf(snapshot,cast,path);break;
            case ExportFormat.Markdown:ScriptExport.Markdown(snapshot,cast,path);break;
            case ExportFormat.FinalDraft:ScriptExport.Fdx(snapshot,cast,path);break;
            case ExportFormat.Fountain:ScriptExport.Fountain(snapshot,cast,path);break;
            case ExportFormat.CountCsv:ScriptExport.Csv(snapshot,cast,path);break;
            case ExportFormat.LinesCsv:ScriptExport.LinesCsv(snapshot,cast,path);break;
            default:throw new ArgumentOutOfRangeException(nameof(format));
        }
    }

    static string Count(int value,string one,string many)=>value==1?"1 "+one:$"{value} {many}";

    void Refresh()
    {
        if(_batch)return;
        var lines=_lines.IsChecked==true;
        _scenePanel.Visibility=_scope.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;
        _peoplePanel.Visibility=lines?Visibility.Visible:Visibility.Collapsed;
        _actions.IsEnabled=_cue.IsEnabled=lines;
        _losses.Text="";_status.Text="";
        var options=Options();
        try
        {
            var empty=IsEmpty(options);var speeches=empty?0:ScriptExtract.CountSpeeches(_project,options);
            var scenes=(options.Scenes?.AsEnumerable()??Enumerable.Range(0,_project.Scenes.Count))
                .Count(i=>!empty&&(!lines||ScriptExtract.CountSpeeches(_project,options with{Scenes=new HashSet<int>{i}})>0));
            _total.Text=$"{Count(speeches,"parlamento","parlamentos")} · {Count(scenes,"escena","escenas")}";
            var ready=!empty&&(!lines||speeches>0);
            _save.IsEnabled=_preview.IsEnabled=ready;
            if(!ready)_total.Text+=" · no hay nada que exportar con esta selección";
            else if(Formats[_format.SelectedIndex].Format is ExportFormat.FinalDraft or ExportFormat.Fountain)
            {
                var losses=ScreenplayExport.Losses(Prepare(_project,_cast,options));
                if(losses.Count>0)_losses.Text="Al exportar a este formato cambia lo siguiente:\n• "+string.Join("\n• ",losses);
            }
        }
        catch(Exception ex){_save.IsEnabled=false;_preview.IsEnabled=false;_total.Text="No se pudo preparar la selección: "+ex.Message;}
        _losses.Visibility=_losses.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
    }

    internal Window CreatePreview()
    {
        var reader=new FlowDocumentReader {Document=ScriptExport.Flow(Prepare(_project,_cast,Options()),_cast),ViewingMode=FlowDocumentReaderViewingMode.Page,IsFindEnabled=true};
        var preview=new Window {Title="Vista previa · "+_project.Title,Width=900,Height=800,Owner=this,Content=reader,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Quiet(preview);ExteriorUi.Fit(preview);return preview;
    }

    // Solo para la verificación aislada.
    internal void Choose(ExportFormat format,IReadOnlyCollection<string>? characters)
    {
        _batch=true;_format.SelectedIndex=Array.FindIndex(Formats,f=>f.Format==format);
        if(characters!=null){_lines.IsChecked=true;foreach(var box in _people)box.IsChecked=characters.Contains((string)box.Tag);}
        _batch=false;Refresh();
    }
    internal string TotalText=>_total.Text;
    internal bool CanExport=>_save.IsEnabled;
}
