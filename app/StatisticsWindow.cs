using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CheatGuys.Script.Core;
using Microsoft.Win32;
using Character = CheatGuys.Script.Core.Character;
namespace CheatGuys.Script;

internal sealed record StatisticsActions(Action<Guid> OpenScene,Action<TimingProfile?> SetProfile,Func<TimeSpan,TimingProfile> Calibrate,Action Refresh,Action<Window> ExportCsv);

internal sealed class StatisticsWindow:Window
{
    readonly StatisticsActions _actions;
    readonly TextBlock _title=Line("",13,"Muted"),_duration=Line("",30,"Ink",true),_figures=Line("",14,"Muted"),_ratio=Line("",14,"Ink",true),_message=Line("",13,"Ink");
    readonly ListBox _people=new(),_scenes=new(),_rhythm=new();
    readonly TextBox _dialogue=new(){Width=90},_action=new(){Width=90},_actual=new(){Width=90};
    internal readonly TabControl Tabs=new();
    ScriptProject? _project;TimingReport? _report;TimingProfile? _profile;

    internal StatisticsWindow(StatisticsActions actions)
    {
        _actions=actions;
        Title="Estadísticas y duración";Width=1000;Height=700;MinWidth=880;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var root=new DockPanel {Margin=new Thickness(22)};Content=root;
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        var buttons=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right};
        buttons.Children.Add(Command("Actualizar",()=>_actions.Refresh()));
        buttons.Children.Add(Command("Exportar conteo CSV…",()=>_actions.ExportCsv(this)));
        var head=new DockPanel();DockPanel.SetDock(buttons,Dock.Right);head.Children.Add(buttons);head.Children.Add(_title);top.Children.Add(head);
        AutomationProperties.SetName(_duration,"Duración estimada del guion");top.Children.Add(_duration);top.Children.Add(_figures);

        var settings=new StackPanel {Margin=new Thickness(0,8,0,4)};
        var fields=new WrapPanel();
        fields.Children.Add(Field("Diálogo · palabras por minuto",_dialogue));
        fields.Children.Add(Field("Acción · palabras por minuto",_action));
        var apply=Command("Aplicar ritmo",ApplyRhythm);apply.VerticalAlignment=VerticalAlignment.Bottom;fields.Children.Add(apply);
        settings.Children.Add(fields);
        var calibration=new WrapPanel {Margin=new Thickness(0,8,0,0)};
        calibration.Children.Add(Field("Duración real conocida (mm:ss)",_actual));
        var calibrate=Command("Calibrar con esta duración",Calibrate);calibrate.VerticalAlignment=VerticalAlignment.Bottom;calibration.Children.Add(calibrate);
        var reset=Command("Restablecer",()=>{_message.Text="Ritmo predeterminado restablecido.";_actions.SetProfile(null);});reset.VerticalAlignment=VerticalAlignment.Bottom;calibration.Children.Add(reset);
        settings.Children.Add(calibration);
        settings.Children.Add(Line("Es una estimación: depende de la dirección, las pausas y el montaje. El ajuste se guarda en este equipo, nunca en el guion.",12,"Muted"));
        settings.Children.Add(_message);
        var expander=new Expander {Header="Ajustar ritmo",Content=settings,Margin=new Thickness(0,4,0,8)};expander.SetResourceReference(ForegroundProperty,"Ink");top.Children.Add(expander);

        var people=new DockPanel {Margin=new Thickness(0,10,0,0)};
        var columns=Columns(PeopleColumns,"Personaje","Parlamentos","%","Voz","Palabras","Primera–última","Más largo","Pens.","Cantos","Mensajes");
        DockPanel.SetDock(columns,Dock.Top);people.Children.Add(columns);AutomationProperties.SetName(_people,"Personajes; Enter abre su primera escena");people.Children.Add(_people);
        var scenes=new DockPanel {Margin=new Thickness(0,10,0,0)};
        var sceneColumns=Columns(SceneColumns,"Escena","Duración","Reparto","Palabras","Proporción");
        DockPanel.SetDock(sceneColumns,Dock.Top);scenes.Children.Add(sceneColumns);AutomationProperties.SetName(_scenes,"Escenas; Enter abre la escena");scenes.Children.Add(_scenes);
        var rhythm=new DockPanel {Margin=new Thickness(0,10,0,0)};
        var legend=new StackPanel();DockPanel.SetDock(legend,Dock.Top);rhythm.Children.Add(legend);
        var keys=new WrapPanel();foreach(var (name,color) in Segments){var mark=new Border {Width=14,Height=14,CornerRadius=new CornerRadius(3),Margin=new Thickness(0,0,6,0)};mark.SetResourceReference(Border.BackgroundProperty,color);var key=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,18,4)};key.Children.Add(mark);key.Children.Add(Line(name,13,"Ink"));keys.Children.Add(key);}
        legend.Children.Add(keys);legend.Children.Add(Line("Cada barra se lee de izquierda a derecha: voz, acción y texto visible. Las cifras aparecen a su derecha.",12,"Muted"));legend.Children.Add(_ratio);
        AutomationProperties.SetName(_rhythm,"Ritmo por escena; Enter abre la escena");rhythm.Children.Add(_rhythm);

        foreach(var (header,content) in new (string,UIElement)[]{("Personajes",people),("Escenas",scenes),("Ritmo",rhythm)})Tabs.Items.Add(new TabItem {Header=header,Content=content});
        root.Children.Add(Tabs);
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
    }

    static readonly (string Name,string Color)[] Segments=[("Voz","Accent"),("Acción","Info"),("Texto visible","Pending")];
    static readonly GridLength[] PeopleColumns=[new(1,GridUnitType.Star),new(96),new(52),new(60),new(72),new(122),new(78),new(50),new(54),new(74)];
    static readonly GridLength[] SceneColumns=[new(2,GridUnitType.Star),new(78),new(2,GridUnitType.Star),new(72),new(170)];

    static TextBlock Line(string text,double size,string color,bool bold=false)
    {
        var block=new TextBlock {Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,0,0,4)};
        block.SetResourceReference(TextBlock.ForegroundProperty,color);return block;
    }
    static TextBlock Cell(string text,bool muted=false)
    {
        var block=Line(text,13,muted?"Muted":"Ink");block.TextWrapping=TextWrapping.NoWrap;block.TextTrimming=TextTrimming.CharacterEllipsis;
        block.Margin=new Thickness(0,0,8,0);block.VerticalAlignment=VerticalAlignment.Center;if(text.Length>0)block.ToolTip=text;return block;
    }
    static Grid Row(GridLength[] widths,params UIElement[] cells)
    {
        var grid=new Grid();
        for(var i=0;i<widths.Length;i++){grid.ColumnDefinitions.Add(new ColumnDefinition {Width=widths[i]});Grid.SetColumn(cells[i],i);grid.Children.Add(cells[i]);}
        return grid;
    }
    static Grid Columns(GridLength[] widths,params string[] names)
    {
        var grid=Row(widths,names.Select(n=>(UIElement)Cell(n,true)).ToArray());grid.Margin=new Thickness(13,0,11,4);return grid;
    }
    Button Command(string label,Action run)
    {
        var button=new Button {Content=label};AutomationProperties.SetName(button,label);
        button.Click+=(_,_)=>{try{run();}catch(Exception ex){_message.Text=ex.Message;StudioDialog.Show(this,ex.Message,"No se completó la operación");}};return button;
    }
    static StackPanel Field(string label,TextBox box)
    {
        var stack=new StackPanel {Margin=new Thickness(0,0,14,0)};stack.Children.Add(Line(label,12,"Muted"));box.HorizontalAlignment=HorizontalAlignment.Left;AutomationProperties.SetName(box,label);stack.Children.Add(box);return stack;
    }
    static ListBoxItem Item(UIElement content,string name,Action open)
    {
        var item=new ListBoxItem {Content=content,HorizontalContentAlignment=HorizontalAlignment.Stretch};AutomationProperties.SetName(item,name);
        item.PreviewMouseLeftButtonUp+=(_,_)=>open();item.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;open();}};return item;
    }

    void ApplyRhythm()
    {
        if(!double.TryParse(_dialogue.Text,out var dialogue)||!double.TryParse(_action.Text,out var action)||dialogue is not (>=40 and <=500)||action is not (>=40 and <=500))
        {_message.Text="Escribe palabras por minuto entre 40 y 500.";return;}
        _message.Text="Ritmo aplicado.";
        _actions.SetProfile((_profile??new()) with{DialogueWordsPerMinute=dialogue,ActionWordsPerMinute=action});
    }
    internal static TimeSpan? ParseDuration(string text)
    {
        var match=System.Text.RegularExpressions.Regex.Match(text.Trim(),@"^(?:(\d{1,2}):)?(\d{1,3}):([0-5]\d)$");
        if(!match.Success)return null;
        var value=new TimeSpan(match.Groups[1].Success?int.Parse(match.Groups[1].Value):0,int.Parse(match.Groups[2].Value),int.Parse(match.Groups[3].Value));
        return value>TimeSpan.Zero?value:null;
    }
    void Calibrate()
    {
        if(ParseDuration(_actual.Text) is not {} actual){_message.Text="Escribe la duración real como mm:ss, por ejemplo 22:30.";return;}
        var profile=_actions.Calibrate(actual);_message.Text="Estimación calibrada con "+ScriptTiming.Format(actual)+".";_actions.SetProfile(profile);
    }

    internal static string Minutes(TimeSpan value)=>(value>TimeSpan.Zero?Math.Max(1,(int)Math.Round(value.TotalMinutes)):0).ToString();
    internal static string SceneNumber(ScriptProject project,int index)=>project.Scenes[index].DisplayNumber
        ??(project.Identity is {Episode:""}?$"{index+1+project.SceneNumberOffset:00}":$"{project.Episode}.{index+1+project.SceneNumberOffset:00}");

    internal void Update(ScriptProject project,TimingReport report,TimingProfile profile)
    {
        if(ReferenceEquals(_project,project)&&ReferenceEquals(_report,report))return;
        if(!ReferenceEquals(_project,project)){_message.Text="";_actual.Text="";}
        var profileChanged=_profile!=profile;
        _project=project;_report=report;_profile=profile;
        _title.Text=project.Title;
        _duration.Text=$"≈ {Minutes(report.Estimate)} min ({Minutes(report.Low)}–{Minutes(report.High)})";
        _figures.Text=$"≈ {report.Pages} páginas · {report.Scenes.Count} escenas · {report.Words} palabras · estimación {ScriptTiming.Format(report.Estimate)}";
        if(profileChanged){_dialogue.Text=Math.Round(profile.DialogueWordsPerMinute).ToString();_action.Text=Math.Round(profile.ActionWordsPerMinute).ToString();}
        _ratio.Text=$"Proporción de diálogo: {report.DialogueRatio:P0}";

        var names=new Dictionary<string,string>(StringComparer.Ordinal);foreach(var c in report.Characters)names[c.Id]=c.Name;
        string Number(int i)=>i>=0&&i<project.Scenes.Count?SceneNumber(project,i):"—";
        void Open(int i){if(i>=0&&i<project.Scenes.Count)_actions.OpenScene(project.Scenes[i].Id);}
        void Fill(ListBox list,IEnumerable<ListBoxItem> items,string empty)
        {
            var selected=list.SelectedIndex;var rows=items.ToList();
            if(rows.Count==0)rows.Add(new ListBoxItem {Content=Line(empty,14,"Muted"),Focusable=false});
            list.ItemsSource=rows;if(selected<rows.Count)list.SelectedIndex=selected;
        }

        Fill(_people,report.Characters.Select(c=>Item(Row(PeopleColumns,
            Cell(c.Name),Cell(c.Speeches.ToString()),Cell(c.Share.ToString("P0")),Cell(ScriptTiming.Format(c.Voice)),Cell(c.Words.ToString()),
            Cell(Number(c.FirstScene)+"–"+Number(c.LastScene)),Cell(c.LongestWords+" pal."),Cell(c.Thoughts.ToString()),Cell(c.Songs.ToString()),Cell(c.Written.ToString())),
            $"{c.Name}: {c.Speeches} parlamentos, {c.Share:P0}, voz {ScriptTiming.Format(c.Voice)}, {c.Words} palabras, escenas {Number(c.FirstScene)} a {Number(c.LastScene)}",
            ()=>Open(c.FirstScene))),"El guion todavía no tiene diálogos.");

        var longest=report.Scenes.Count==0?1:Math.Max(1,report.Scenes.Max(s=>s.Duration.TotalSeconds));
        Fill(_scenes,report.Scenes.Select(s=>
        {
            var cast=string.Join(", ",s.CharacterIds.Select(id=>names.GetValueOrDefault(id,"Sin asignar")));
            var bar=new ProgressBar {Maximum=longest,Value=s.Duration.TotalSeconds,Height=10,BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center};
            bar.SetResourceReference(ForegroundProperty,"Accent");bar.SetResourceReference(BackgroundProperty,"Raised");AutomationProperties.SetName(bar,"Duración relativa "+ScriptTiming.Format(s.Duration));
            return Item(Row(SceneColumns,Cell(s.Heading),Cell(ScriptTiming.Format(s.Duration)),Cell(cast.Length>0?cast:"Sin diálogo",cast.Length==0),Cell(s.Words.ToString()),bar),
                $"{s.Heading}, {ScriptTiming.Format(s.Duration)}, {s.Words} palabras, {(cast.Length>0?cast:"sin diálogo")}",()=>Open(s.Index));
        }),"No hay escenas.");

        ListBoxItem Bar(SceneTiming s)
        {
            var values=new[]{s.Voice.TotalSeconds,s.Action.TotalSeconds,s.Visible.TotalSeconds};
            var bar=new Grid {Height=14,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,12,0)};
            void Part(double weight,string? color)
            {
                bar.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(Math.Max(0,weight),GridUnitType.Star)});
                if(color==null)return;
                var part=new Border {Margin=new Thickness(0,0,1,0)};part.SetResourceReference(Border.BackgroundProperty,color);Grid.SetColumn(part,bar.ColumnDefinitions.Count-1);bar.Children.Add(part);
            }
            for(var i=0;i<values.Length;i++)Part(values[i],Segments[i].Color);
            Part(longest-values.Sum(),null);
            var detail=$"Voz {ScriptTiming.Format(s.Voice)} · Acción {ScriptTiming.Format(s.Action)} · Texto {ScriptTiming.Format(s.Visible)}";
            return Item(Row([new(90),new(1,GridUnitType.Star),new(290)],Cell(Number(s.Index)),bar,Cell(detail)),$"{s.Heading}: {detail}",()=>Open(s.Index));
        }
        var rows=new List<ListBoxItem>();
        ListBoxItem Section(string title)=>new() {Content=Line(title,15,"Ink",true),Focusable=false,IsHitTestVisible=false};
        rows.Add(Section("Cinco escenas más largas"));
        rows.AddRange(report.Scenes.OrderByDescending(s=>s.Duration).Take(5).Select(s=>Item(Row([new(1,GridUnitType.Star),new(80)],Cell(s.Heading),Cell(ScriptTiming.Format(s.Duration))),$"{s.Heading}, {ScriptTiming.Format(s.Duration)}",()=>Open(s.Index))));
        rows.Add(Section("Todas las escenas"));
        rows.AddRange(report.Scenes.Select(Bar));
        Fill(_rhythm,rows,"No hay escenas.");
    }
}

public partial class MainWindow
{
    StatisticsWindow? _statistics;
    (ScriptProject Project,long Revision,TimingProfile Profile,int Cast)? _timingKey;
    TimingReport? _timing;
    TimingProfile Rhythm=>_preferences.Timing??new();
    // Se reutiliza mientras no cambien el guion, el ritmo ni los nombres del reparto.
    TimingReport Timing()
    {
        var names=new HashCode();foreach(var c in _characters){names.Add(c.Id);names.Add(c.Name);}
        var key=(_project,_project.Revision,Rhythm,names.ToHashCode());
        if(_timing==null||_timingKey!=key){_timing=ScriptTiming.Calculate(_project,_characters,Rhythm);_timingKey=key;}
        return _timing;
    }
    static string DurationLine(TimingReport report)=>$"≈ {StatisticsWindow.Minutes(report.Estimate)} min ({StatisticsWindow.Minutes(report.Low)}–{StatisticsWindow.Minutes(report.High)}) · ≈ {report.Pages} páginas";
    void RefreshStatistics()=>_statistics?.Update(_project,Timing(),Rhythm);
    void RecalculateStatistics(){_timing=null;RenderStats();if(ReadingView.IsVisible)RenderReading(_preferences.Zoom/100d);}
    void Statistics_Click(object sender,RoutedEventArgs e)=>ShowStatistics();
    void ShowStatistics()
    {
        if(_statistics==null)
        {
            var window=new StatisticsWindow(new(OpenStatisticsScene,
                profile=>{_preferences.Timing=profile;SavePreferences();RecalculateStatistics();},
                actual=>ScriptTiming.Calibrate(_project,_characters,Rhythm,actual),
                RecalculateStatistics,ExportStatisticsCsv)){Owner=this};
            window.Closed+=(_,_)=>{if(_statistics==window)_statistics=null;};
            _statistics=window;
        }
        RefreshStatistics();
        _statistics.Show();
        if(!_verificationMode)_statistics.Activate();
    }
    void OpenStatisticsScene(Guid id)
    {
        var index=_project.Scenes.FindIndex(s=>s.Id==id);
        if(index<0){RefreshStatistics();return;}
        _sceneIndex=index;_selected=null;
        if(_preferences.View==2){_preferences.View=_preferences.EditorView;_viewRendering=true;ViewPicker.SelectedIndex=_preferences.View;_viewRendering=false;}
        readerScene=null;
        SetWorkspace("script");RenderAll();
    }
    void ExportStatisticsCsv(Window owner)
    {
        var dialog=new SaveFileDialog {Filter="Conteo de diálogos · CSV|*.csv",DefaultExt=".csv",AddExtension=true,FileName=SafeFileName(_project.Title)+".csv"};
        if(dialog.ShowDialog(owner)!=true)return;
        ScriptExport.Csv(ProjectCodec.Clone(_project),_characters,dialog.FileName);
        SaveStatus.Text="Exportado · "+Path.GetFileName(dialog.FileName);
    }
}
