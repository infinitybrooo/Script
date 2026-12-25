using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;
using Character = CheatGuys.Script.Core.Character;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;

internal sealed record StatisticsActions(Action<Guid> OpenScene,Action<TimingProfile?> SetProfile,Func<TimeSpan,TimingProfile> Calibrate,Action<Window> ExportCsv);

internal sealed class StatisticsWindow:Window
{
    const int LaneLimit=6;
    const string SegmentTemplate="""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="RadioButton">
          <Border x:Name="Shell" Background="Transparent" BorderBrush="Transparent" BorderThickness="2" CornerRadius="6" Padding="14,0">
            <StackPanel Orientation="Horizontal" VerticalAlignment="Center" HorizontalAlignment="Center">
              <Path x:Name="Mark" Data="M 0,5 L 4,9 L 12,1" Stroke="{DynamicResource Ink}" StrokeThickness="1.6" Margin="0,0,8,0" VerticalAlignment="Center" Visibility="Collapsed"/>
              <ContentPresenter VerticalAlignment="Center"/>
            </StackPanel>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Shell" Property="Background" Value="{DynamicResource Hover}"/></Trigger>
            <Trigger Property="IsChecked" Value="True"><Setter TargetName="Shell" Property="Background" Value="{DynamicResource Selected}"/><Setter TargetName="Mark" Property="Visibility" Value="Visible"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Shell" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """;
    static readonly GridLength[] SceneColumns=[new(52),new(1.5,GridUnitType.Star),new(52),new(1,GridUnitType.Star),new(.85,GridUnitType.Star)];
    static readonly GridLength[] PeopleColumns=[new(1.2,GridUnitType.Star),new(86),new(40),new(50),new(62),new(52)];
    static readonly NumberFormatInfo Thousands=new(){NumberGroupSeparator="\u00A0"};

    sealed record SceneRow(ListBoxItem Item,TextBlock Name);
    sealed record PersonRow(ListBoxItem Item,TextBlock Name);

    readonly StatisticsActions _actions;
    ScriptProject? _project;TimingReport? _report;TimingProfile? _profile;
    IReadOnlyList<Character> _cast=[];
    IReadOnlyDictionary<string,CharacterColor> _colors=new Dictionary<string,CharacterColor>();
    List<CharacterTiming> _people=[];
    Guid _document;Guid? _scene;string? _person;bool _showPerson,_peopleList,_syncing;int _longest=-1;

    readonly ScrollViewer _scroller=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
    readonly StackPanel _main=new(){Margin=new Thickness(24,16,24,20)};
    readonly StackPanel _heading=new();
    readonly StackPanel _summary=new(){Margin=new Thickness(0,14,0,0)};
    readonly StackPanel _map=new();
    readonly Grid _bottom=new(){Margin=new Thickness(0,14,0,0)};
    readonly ColumnDefinition _detailColumn=new(){Width=new GridLength(360)};
    readonly ListBox _sceneList=new(),_peopleBox=new();
    readonly DockPanel _scenePage=new(),_peoplePage=new();
    readonly RadioButton _scenesTab,_peopleTab;
    readonly DockPanel _detail=new();
    readonly Button _rhythmButton;
    StatisticsNumbers? _numbers;
    bool _compact;

    readonly Grid _veil=new(){Visibility=Visibility.Collapsed};
    internal readonly TextBox DialogueBox=new(),ActionBox=new(),ActualBox=new();
    internal readonly TextBlock Message;
    internal Button ApplyButton{get;private set;}=null!;
    internal Button CalibrateButton{get;private set;}=null!;
    internal Button ResetButton{get;private set;}=null!;

    // Lo que se ve, para la verificación automática.
    internal readonly List<StatisticsColumn> Columns=[];
    internal readonly Dictionary<string,(Button Name,StatisticsLane Strip)> Lanes=new(StringComparer.Ordinal);
    internal Button? AllPeopleButton{get;private set;}
    internal Button GoButton{get;private set;}=null!;
    internal ListBox SceneList=>_sceneList;
    internal ListBox PeopleList=>_peopleBox;
    internal Guid? SelectedScene=>_scene;
    internal string? SelectedPerson=>_showPerson?_person:null;
    internal bool RhythmOpen=>_veil.Visibility==Visibility.Visible;
    internal IReadOnlyDictionary<string,CharacterColor> Colors=>_colors;
    internal IEnumerable<string> Texts=>Tree((DependencyObject)Content).OfType<TextBlock>().Where(t=>t.IsVisible).Select(t=>t.Text.Length>0?t.Text:string.Concat(t.Inlines.OfType<System.Windows.Documents.Run>().Select(r=>r.Text)));

    internal StatisticsWindow(StatisticsActions actions)
    {
        _actions=actions;
        Title="Estadísticas";Width=1100;Height=860;MinWidth=880;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        Message=Line("",13,"Ink");Message.TextWrapping=TextWrapping.Wrap;AutomationProperties.SetLiveSetting(Message,AutomationLiveSetting.Polite);

        _rhythmButton=Command("Ajustar ritmo",Symbol.Options24,OpenRhythm);
        var export=Command("Exportar CSV",Symbol.ArrowDownload24,()=>_actions.ExportCsv(this));export.Margin=new Thickness(10,0,0,0);
        var buttons=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Top};buttons.Children.Add(_rhythmButton);buttons.Children.Add(export);
        var head=new DockPanel();DockPanel.SetDock(buttons,Dock.Right);head.Children.Add(buttons);head.Children.Add(_heading);
        _main.Children.Add(head);_main.Children.Add(_summary);
        var mapCard=Panel(_map,new Thickness(18,14,18,10));mapCard.Margin=new Thickness(0,14,0,0);_main.Children.Add(mapCard);

        _scenesTab=Segment("Escenas",false);_peopleTab=Segment("Personajes",true);
        var segments=new StackPanel {Orientation=Orientation.Horizontal};segments.Children.Add(_scenesTab);segments.Children.Add(_peopleTab);
        var switcher=new Border {Child=segments,BorderThickness=new Thickness(1),BorderBrush=Brush("Control"),CornerRadius=new CornerRadius(8),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(8,0,8,8)};
        AutomationProperties.SetName(switcher,"Detalle");
        var list=new DockPanel();DockPanel.SetDock(switcher,Dock.Top);list.Children.Add(switcher);
        var pages=new Grid();pages.Children.Add(_scenePage);pages.Children.Add(_peoplePage);list.Children.Add(pages);
        Page(_scenePage,_sceneList,SceneColumns,"Escenas; Enter o doble clic abre la escena","Núm.","Escena","Dura","Hablan","Reparto del tiempo");
        Page(_peoplePage,_peopleBox,PeopleColumns,"Personajes; Enter o doble clic abre su primera escena","Personaje","Parlamentos","%","Voz","Palabras","Escenas");
        _sceneList.SelectionChanged+=(_,_)=>{if(!_syncing&&_sceneList.SelectedItem is ListBoxItem {Tag:Guid id})SelectScene(id,false);};
        _peopleBox.SelectionChanged+=(_,_)=>{if(!_syncing&&_peopleBox.SelectedItem is ListBoxItem {Tag:string id})SelectPerson(id,false);};
        var listCard=Panel(list,new Thickness(10,12,10,6));
        var detailCard=Panel(_detail,new Thickness(18,16,18,16));AutomationProperties.SetName(_detail,"Selección");
        _bottom.ColumnDefinitions.Add(new ColumnDefinition());_bottom.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(14)});_bottom.ColumnDefinitions.Add(_detailColumn);
        Grid.SetColumn(detailCard,2);_bottom.Children.Add(listCard);_bottom.Children.Add(detailCard);
        _main.Children.Add(_bottom);
        _scroller.Content=_main;

        var root=new Grid();root.Children.Add(_scroller);BuildRhythm();root.Children.Add(_veil);Content=root;
        SizeChanged+=(_,_)=>Arrange();
        _main.SizeChanged+=(_,_)=>Arrange();
        _scroller.SizeChanged+=(_,_)=>Arrange();
        PreviewKeyDown+=(_,e)=>{if(e.Key!=Key.Escape)return;e.Handled=true;if(RhythmOpen)CloseRhythm();else Close();};
        StudioThemeService.Changed+=Render;Closed+=(_,_)=>StudioThemeService.Changed-=Render;
    }

    // Con poca altura el contenido se desplaza; si hay espacio, el detalle ocupa lo que sobra.
    void Arrange()
    {
        var compact=ActualHeight>0&&ActualHeight<800;
        if(compact!=_compact){_compact=compact;_detailColumn.Width=new GridLength(compact?320:360);RenderSummary();}
        var used=_main.ActualHeight-_bottom.ActualHeight;
        var height=compact||_scroller.ActualHeight<=0?300:Math.Max(260,_scroller.ActualHeight-used-_main.Margin.Top-_main.Margin.Bottom);
        if(double.IsNaN(_bottom.Height)||Math.Abs(_bottom.Height-height)>.5)_bottom.Height=height;
    }

    static Brush Brush(string key)=>ExteriorUi.Brush(key);
    static TextBlock Line(string text,double size,string color,bool bold=false)
    {
        var block=new TextBlock {Text=text,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis};
        block.SetResourceReference(TextBlock.ForegroundProperty,color);return block;
    }
    static Border Panel(UIElement child,Thickness padding)=>new(){Child=child,Padding=padding,Background=Brush("Panel"),BorderBrush=Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10)};
    static Border Dot(string hex)=>new(){Width=10,Height=10,CornerRadius=new CornerRadius(5),Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
    static FrameworkElement Glyph(Symbol symbol,string color,double size=18)=>new Wpf.Ui.Controls.SymbolIcon {Symbol=symbol,FontSize=size,Foreground=Brush(color),VerticalAlignment=VerticalAlignment.Center};

    Button Command(string label,Symbol? symbol,Action run,bool primary=false,bool iconAfter=false)
    {
        var row=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        if(label.Length>0)row.Children.Add(new TextBlock {Text=label,VerticalAlignment=VerticalAlignment.Center,FontWeight=primary?FontWeights.Bold:FontWeights.SemiBold});
        if(symbol is {} value)
        {
            var icon=Glyph(value,primary?"OnAccent":"Ink");if(label.Length>0)icon.Margin=iconAfter?new Thickness(8,0,0,0):new Thickness(0,0,8,0);
            row.Children.Insert(iconAfter?row.Children.Count:0,icon);
        }
        var button=new Button {Content=row,Style=StudioAppearance.ButtonStyle(primary),MinHeight=44,Padding=new Thickness(label.Length>0?15:0,0,label.Length>0?15:0,0),HorizontalContentAlignment=HorizontalAlignment.Center};
        if(!primary)button.Background=Brush("Panel");
        AutomationProperties.SetName(button,label);
        button.Click+=(_,_)=>{try{run();}catch(Exception ex){Message.Text=ex.Message;StudioDialog.Show(this,ex.Message,"No se completó la operación");}};return button;
    }

    RadioButton Segment(string label,bool people)
    {
        var option=new RadioButton {Content=label,Template=(ControlTemplate)XamlReader.Parse(SegmentTemplate),Height=42,FontSize=14,Cursor=Cursors.Hand,FocusVisualStyle=null};
        AutomationProperties.SetName(option,label);
        option.Checked+=(_,_)=>{_peopleList=people;ShowPage();};return option;
    }

    static Grid Cells(GridLength[] widths,params UIElement[] cells)
    {
        var grid=new Grid();
        for(var i=0;i<widths.Length;i++)
        {
            if(i>0)grid.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(12)});
            grid.ColumnDefinitions.Add(new ColumnDefinition {Width=widths[i]});Grid.SetColumn(cells[i],i*2);grid.Children.Add(cells[i]);
        }
        return grid;
    }
    static void Page(DockPanel page,ListBox list,GridLength[] widths,string name,params string[] titles)
    {
        var header=Cells(widths,titles.Select(t=>{var block=Line(t,13,"Muted");block.TextWrapping=TextWrapping.Wrap;block.VerticalAlignment=VerticalAlignment.Bottom;return (UIElement)block;}).ToArray());
        header.Margin=new Thickness(11,0,10,4);DockPanel.SetDock(header,Dock.Top);page.Children.Add(header);
        AutomationProperties.SetName(list,name);list.Padding=new Thickness(0);
        ScrollViewer.SetVerticalScrollBarVisibility(list,ScrollBarVisibility.Auto);page.Children.Add(list);
    }
    static ListBoxItem Row(object key,UIElement content,string name,Action open)
    {
        var item=new ListBoxItem {Content=content,Tag=key,Height=36,Margin=new Thickness(0),Padding=new Thickness(9,0,10,0),VerticalContentAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(item,name);
        item.MouseDoubleClick+=(_,e)=>{e.Handled=true;open();};item.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;open();}};return item;
    }
    static TextBlock Cell(string text,string color="Ink")
    {
        var block=Line(text,14,color);block.VerticalAlignment=VerticalAlignment.Center;if(text.Length>0)block.ToolTip=text;return block;
    }

    internal static TimeSpan? ParseDuration(string text)
    {
        var match=Regex.Match(text.Trim(),@"^(?:(\d{1,2}):)?(\d{1,3}):([0-5]\d)$");
        if(!match.Success)return null;
        var value=new TimeSpan(match.Groups[1].Success?int.Parse(match.Groups[1].Value):0,int.Parse(match.Groups[2].Value),int.Parse(match.Groups[3].Value));
        return value>TimeSpan.Zero?value:null;
    }

    internal static string Minutes(TimeSpan value)=>(value>TimeSpan.Zero?Math.Max(1,(int)Math.Round(value.TotalMinutes)):0).ToString();
    internal static string SceneNumber(ScriptProject project,int index)=>project.Scenes[index].DisplayNumber
        ??(project.Identity is {Episode:""}?$"{index+1+project.SceneNumberOffset:00}":$"{project.Episode}.{index+1+project.SceneNumberOffset:00}");
    // El número va en su propia columna: del encabezado se muestra solo el lugar.
    static string Place(ScriptProject project,int index)=>Regex.Replace(project.Scenes[index].Heading,@"^[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\.\d+[A-Za-z]*(?:[.-][A-Za-z0-9]+)*(?=\s|$)","").TrimStart(' ','·');
    static string Code(ScriptProject project)
    {
        var season=project.Identity is {} identity?identity.Season:project.Season;var episode=project.Identity?.Episode??project.Episode;
        return season is null||string.IsNullOrWhiteSpace(episode)?"":$"T{season} · E{episode}";
    }

    internal void Update(ScriptProject project,TimingReport report,TimingProfile profile,IReadOnlyList<Character> cast)
    {
        if(ReferenceEquals(_project,project)&&ReferenceEquals(_report,report))return;
        if(_document!=project.Id){_document=project.Id;Message.Text="";ActualBox.Text="";_scene=null;_person=null;_showPerson=false;_peopleList=false;}
        var profileChanged=_profile!=profile;
        _project=project;_report=report;_profile=profile;_cast=cast;
        if(profileChanged){DialogueBox.Text=Math.Round(profile.DialogueWordsPerMinute).ToString();ActionBox.Text=Math.Round(profile.ActionWordsPerMinute).ToString();}
        Render();
    }

    void Render()
    {
        if(_project is not {} project||_report is not {} report)return;
        _colors=CharacterPalette.Assign(report.Characters,_cast,StudioThemeService.Palette);
        _people=report.Characters.OrderByDescending(c=>c.Speeches).ThenByDescending(c=>c.Voice).ToList();
        _longest=report.Scenes.Count==0?-1:report.Scenes.Aggregate((a,b)=>b.Duration>a.Duration?b:a).Index;
        if(report.Scenes.All(s=>s.SceneId!=_scene))_scene=_longest<0?null:report.Scenes[_longest].SceneId;
        if(_people.All(c=>c.Id!=_person)){_person=_people.FirstOrDefault()?.Id;if(_person==null)_showPerson=false;}

        var code=Code(project);
        Title="Estadísticas · "+(code.Length>0?code+" ":"")+project.Title;
        _heading.Children.Clear();
        var crumb=Line(code.Length>0?code+" · "+project.Title:project.Title,13,"Muted");crumb.Margin=new Thickness(0,0,0,2);_heading.Children.Add(crumb);
        var h1=Line("Estadísticas",28,"Ink",true);AutomationProperties.SetHeadingLevel(h1,AutomationHeadingLevel.Level1);_heading.Children.Add(h1);
        RenderSummary();RenderMap();RenderLists();Select(false);
    }

    void RenderSummary()
    {
        if(_report is not {} report||_profile is not {} profile)return;
        var left=new StackPanel();
        var duration=Line("≈ "+ScriptTiming.Format(report.Estimate),_compact?40:46,"Ink",true);duration.LineHeight=_compact?46:52;duration.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
        AutomationProperties.SetName(duration,"Duración estimada "+ScriptTiming.Format(report.Estimate));left.Children.Add(duration);
        var calibrated=profile.Calibration!=1;
        var chipContent=new StackPanel {Orientation=Orientation.Horizontal};var icon=Glyph(calibrated?Symbol.Checkmark24:Symbol.Clock24,"Ink",14);icon.Margin=new Thickness(0,0,6,0);chipContent.Children.Add(icon);
        var state=Line(calibrated?"Calibrada":"Sin calibrar",13,"Ink");state.FontWeight=FontWeights.Medium;state.VerticalAlignment=VerticalAlignment.Center;chipContent.Children.Add(state);
        var chip=new Border {Child=chipContent,Height=28,Padding=new Thickness(10,0,10,0),CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1),BorderBrush=Brush("Control"),Margin=new Thickness(10,0,0,0)};
        var range=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,0)};
        var between=Line($"Entre {ScriptTiming.Format(report.Low)} y {ScriptTiming.Format(report.High)}",14,"Muted");between.VerticalAlignment=VerticalAlignment.Center;range.Children.Add(between);range.Children.Add(chip);left.Children.Add(range);

        var figures=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Bottom};
        void Figure(string value,string label)
        {
            var stack=new StackPanel {Margin=new Thickness(figures.Children.Count==0?0:_compact?28:40,0,0,0)};
            stack.Children.Add(Line(value,22,"Ink",true));stack.Children.Add(Line(label,13,"Muted"));AutomationProperties.SetName(stack,value+" "+label);figures.Children.Add(stack);
        }
        Figure(report.Pages.ToString("#,0",Thousands),"páginas aprox.");Figure(report.Scenes.Count.ToString("#,0",Thousands),report.Scenes.Count==1?"escena":"escenas");
        Figure(report.Words.ToString("#,0",Thousands),report.Words==1?"palabra":"palabras");Figure(Percent(report.DialogueRatio),"es diálogo");
        var row=new DockPanel();DockPanel.SetDock(figures,Dock.Right);row.Children.Add(figures);row.Children.Add(left);
        _summary.Children.Clear();_summary.Children.Add(row);
    }
    static string Percent(double share)=>Math.Round(share*100)+" %";

    static FrameworkElement Swatch(string? color)
    {
        if(color!=null)return new Border {Width=12,Height=12,CornerRadius=new CornerRadius(3),Background=Brush(color),VerticalAlignment=VerticalAlignment.Center};
        return new Border {Width=12,Height=12,CornerRadius=new CornerRadius(3),Background=StatisticsDraw.Hatch(),BorderBrush=Brush("Control"),BorderThickness=new Thickness(1),VerticalAlignment=VerticalAlignment.Center};
    }
    static WrapPanel Legend(TimeSpan voice,TimeSpan action,TimeSpan visible,double gap)
    {
        var legend=new WrapPanel();
        foreach(var (color,label,value) in new (string?,string,TimeSpan)[]{("Accent","Voz",voice),("Control","Acción",action),(null,"Texto en pantalla",visible)})
        {
            var item=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,gap,4)};item.Children.Add(Swatch(color));
            var name=Line(label,13,"Muted");name.Margin=new Thickness(6,0,4,0);item.Children.Add(name);item.Children.Add(Line(ScriptTiming.Format(value),13,"Ink",true));legend.Children.Add(item);
        }
        return legend;
    }

    static Grid MapRow(UIElement? left,UIElement? middle,UIElement? right)
    {
        var grid=new Grid();
        foreach(var width in new[]{new GridLength(136),new GridLength(12),new GridLength(1,GridUnitType.Star),new GridLength(12),new GridLength(104)})grid.ColumnDefinitions.Add(new ColumnDefinition {Width=width});
        var i=0;foreach(var cell in new[]{left,middle,right}){if(cell!=null){Grid.SetColumn(cell,i);grid.Children.Add(cell);}i+=2;}
        return grid;
    }

    string Names(SceneTiming scene)
    {
        var names=_people.Where(c=>scene.CharacterIds.Contains(c.Id)).Select(c=>c.Name).ToList();
        return names.Count>0?string.Join(", ",names):"Sin diálogo";
    }
    string Describe(SceneTiming s)=>$"Escena {SceneNumber(_project!,s.Index)}, {Place(_project!,s.Index)}, {ScriptTiming.Format(s.Duration)}. Voz {ScriptTiming.Format(s.Voice)}, acción {ScriptTiming.Format(s.Action)}, texto en pantalla {ScriptTiming.Format(s.Visible)}. Hablan: {Names(s)}";

    void RenderMap()
    {
        var report=_report!;var scenes=report.Scenes;
        _map.Children.Clear();Columns.Clear();Lanes.Clear();AllPeopleButton=null;_numbers=null;
        var title=Line("Mapa del capítulo",20,"Ink",true);AutomationProperties.SetHeadingLevel(title,AutomationHeadingLevel.Level2);
        var legend=Legend(TimeSpan.FromTicks(scenes.Sum(s=>s.Voice.Ticks)),TimeSpan.FromTicks(scenes.Sum(s=>s.Action.Ticks)),TimeSpan.FromTicks(scenes.Sum(s=>s.Visible.Ticks)),18);
        legend.HorizontalAlignment=HorizontalAlignment.Right;legend.VerticalAlignment=VerticalAlignment.Center;legend.Margin=new Thickness(16,0,-18,-4);
        var top=new DockPanel {Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(title,Dock.Left);top.Children.Add(title);top.Children.Add(legend);_map.Children.Add(top);
        if(scenes.Count==0){_map.Children.Add(Line("No hay escenas.",14,"Muted"));return;}

        var weights=scenes.Select(s=>s.Duration.TotalSeconds).ToArray();
        var ribbon=new StatisticsRibbon(weights){Height=84};AutomationProperties.SetName(ribbon,"Escenas del capítulo por duración");
        foreach(var s in scenes)
        {
            var id=s.SceneId;var column=new StatisticsColumn(id,s.Voice.TotalSeconds,s.Action.TotalSeconds,s.Visible.TotalSeconds,()=>_actions.OpenScene(id)){Height=84,ToolTip=Describe(s)};
            AutomationProperties.SetName(column,Describe(s));column.Click+=(_,_)=>SelectScene(id);Columns.Add(column);ribbon.Children.Add(column);
        }
        var note=Line("Cada columna es una escena. Más ancha, más larga.",13,"Muted");note.TextWrapping=TextWrapping.Wrap;note.LineHeight=18;note.VerticalAlignment=VerticalAlignment.Center;
        _map.Children.Add(MapRow(note,ribbon,null));
        _numbers=new StatisticsNumbers(weights){Height=18,Margin=new Thickness(0,4,0,0)};_map.Children.Add(MapRow(null,_numbers,null));

        var lanes=new StackPanel {Margin=new Thickness(0,4,0,2)};
        var shown=_people.Take(LaneLimit).ToList();var height=shown.Count>4?24d:28d;
        foreach(var person in shown)
        {
            var id=person.Id;var color=_colors[id];
            var content=new DockPanel();var dot=Dot(color.Hex);DockPanel.SetDock(dot,Dock.Left);content.Children.Add(dot);
            var name=Line(person.Name,14,"Ink");name.ClearValue(TextBlock.FontWeightProperty);name.VerticalAlignment=VerticalAlignment.Center;content.Children.Add(name);
            var description=$"{person.Name}, {Percent(person.Share)} de los parlamentos, voz {ScriptTiming.Format(person.Voice)}, {Count(person.Scenes,"escena","escenas")}";
            var button=new Button {Content=content,Style=StudioAppearance.ButtonStyle(false),MinHeight=0,Height=height,Padding=new Thickness(7,0,8,0),Margin=new Thickness(-10,0,0,0),HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip=description};
            AutomationProperties.SetName(button,description);button.Click+=(_,_)=>SelectPerson(id);
            button.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;OpenFirst(id);}};
            var strip=new StatisticsLane(weights,scenes.Select(s=>s.CharacterIds.Contains(id)).ToArray(),(Color)ColorConverter.ConvertFromString(color.Hex)){Height=height};
            AutomationProperties.SetName(strip,description);
            var figures=new DockPanel {VerticalAlignment=VerticalAlignment.Center};var voice=Line(ScriptTiming.Format(person.Voice),14,"Muted");DockPanel.SetDock(voice,Dock.Right);figures.Children.Add(voice);figures.Children.Add(Line(Percent(person.Share),14,"Ink",true));
            lanes.Children.Add(MapRow(button,strip,figures));Lanes[id]=(button,strip);
        }
        if(shown.Count==0){var empty=Line("El guion todavía no tiene diálogos.",14,"Muted");empty.Margin=new Thickness(0,6,0,6);lanes.Children.Add(empty);}
        _map.Children.Add(lanes);
        Button? all=null;
        if(_people.Count>LaneLimit)
        {
            all=new Button {Content=$"Ver los {_people.Count}",Style=StudioAppearance.ButtonStyle(false),MinHeight=0,Height=24,Padding=new Thickness(9,0,9,0),FontSize=13,Margin=new Thickness(-10,0,0,0),HorizontalAlignment=HorizontalAlignment.Left,Background=Brushes.Transparent,BorderBrush=Brushes.Transparent};
            all.SetResourceReference(ForegroundProperty,"Accent");AutomationProperties.SetName(all,$"Ver los {_people.Count} personajes");
            all.Click+=(_,_)=>{ShowList(true);_peopleTab.Focus();_bottom.BringIntoView();};AllPeopleButton=all;
        }
        _map.Children.Add(MapRow(all,new StatisticsAxis(TimeSpan.FromTicks(scenes.Sum(s=>s.Duration.Ticks))){Height=18},null));
    }
    static string Count(int value,string one,string many)=>value+" "+(value==1?one:many);

    void RenderLists()
    {
        var report=_report!;var project=_project!;
        _syncing=true;
        var longest=report.Scenes.Count==0?0:report.Scenes.Max(s=>s.Duration.TotalSeconds);
        _sceneList.Items.Clear();
        foreach(var s in report.Scenes)
        {
            var name=Cell(Place(project,s.Index));name.FontWeight=FontWeights.Medium;var id=s.SceneId;
            var bar=new StatisticsBar(s.Voice.TotalSeconds,s.Action.TotalSeconds,s.Visible.TotalSeconds,longest){Height=20};
            _sceneList.Items.Add(Row(id,Cells(SceneColumns,Cell(SceneNumber(project,s.Index),"Muted"),name,Cell(ScriptTiming.Format(s.Duration)),Cell(Names(s),"Muted"),bar),Describe(s),()=>_actions.OpenScene(id)));
        }
        if(report.Scenes.Count==0)_sceneList.Items.Add(new ListBoxItem {Content=Line("No hay escenas.",14,"Muted"),Focusable=false});
        _peopleBox.Items.Clear();
        foreach(var c in _people)
        {
            var who=new DockPanel {VerticalAlignment=VerticalAlignment.Center};var dot=Dot(_colors[c.Id].Hex);DockPanel.SetDock(dot,Dock.Left);who.Children.Add(dot);var name=Cell(c.Name);name.FontWeight=FontWeights.Medium;who.Children.Add(name);
            var id=c.Id;
            _peopleBox.Items.Add(Row(id,Cells(PeopleColumns,who,Cell(c.Speeches.ToString("#,0",Thousands)),Cell(Percent(c.Share)),Cell(ScriptTiming.Format(c.Voice)),Cell(c.Words.ToString("#,0",Thousands)),Cell(c.Scenes.ToString())),
                $"{c.Name}: {Count(c.Speeches,"parlamento","parlamentos")}, {Percent(c.Share)}, voz {ScriptTiming.Format(c.Voice)}, {Count(c.Words,"palabra","palabras")}, {Count(c.Scenes,"escena","escenas")}",()=>OpenFirst(id)));
        }
        if(_people.Count==0)_peopleBox.Items.Add(new ListBoxItem {Content=Line("El guion todavía no tiene diálogos.",14,"Muted"),Focusable=false});
        _syncing=false;
    }

    void OpenFirst(string id)
    {
        if(_report?.Characters.FirstOrDefault(c=>c.Id==id) is {FirstScene:>=0} person&&person.FirstScene<_report.Scenes.Count)_actions.OpenScene(_report.Scenes[person.FirstScene].SceneId);
    }
    internal void SelectScene(Guid id,bool scroll=true){_scene=id;_showPerson=false;Select(scroll);}
    internal void SelectPerson(string id,bool scroll=true){_person=id;_showPerson=true;_peopleList=true;Select(scroll);}

    internal void ShowList(bool people){_peopleList=people;ShowPage();}
    void ShowPage()
    {
        _scenePage.Visibility=_peopleList?Visibility.Collapsed:Visibility.Visible;
        _peoplePage.Visibility=_peopleList?Visibility.Visible:Visibility.Collapsed;
        _scenesTab.IsChecked=!_peopleList;_peopleTab.IsChecked=_peopleList;
        foreach(var tab in new[]{_scenesTab,_peopleTab}){var on=tab.IsChecked==true;tab.FontWeight=on?FontWeights.Bold:FontWeights.Medium;tab.SetResourceReference(ForegroundProperty,on?"Ink":"Muted");}
    }

    // Lleva la elección al mapa, las listas y el detalle sin reconstruirlos.
    void Select(bool scroll)
    {
        if(_report is not {} report)return;
        var index=report.Scenes.ToList().FindIndex(s=>s.SceneId==_scene);
        var band=_showPerson?-1:index;
        foreach(var column in Columns)column.Chosen=!_showPerson&&column.SceneId==_scene;
        if(_numbers!=null)_numbers.Chosen=band;
        foreach(var (id,lane) in Lanes)
        {
            var on=_showPerson&&id==_person;
            lane.Strip.State(band,_showPerson&&!on);
            lane.Name.Background=on?Brush("Selected"):Brushes.Transparent;lane.Name.BorderBrush=on?Brush("Accent"):Brushes.Transparent;
            lane.Name.BorderThickness=new Thickness(3,0,0,0);lane.Name.FontWeight=on?FontWeights.Bold:FontWeights.Medium;
        }
        ShowPage();
        _syncing=true;
        void Mark(ListBox list,Func<object,bool> match)
        {
            ListBoxItem? chosen=null;
            foreach(ListBoxItem item in list.Items)
            {
                var on=item.Tag!=null&&match(item.Tag);if(on)chosen=item;
                if(item.Content is Grid grid&&grid.Children[list==_sceneList?1:0] is var cell&&(cell as TextBlock??(cell as DockPanel)?.Children.OfType<TextBlock>().FirstOrDefault()) is {} name)
                    name.FontWeight=on?FontWeights.Bold:FontWeights.Medium;
            }
            list.SelectedItem=chosen;if(scroll&&chosen!=null&&list.IsVisible)list.ScrollIntoView(chosen);
        }
        Mark(_sceneList,key=>!_showPerson&&key is Guid id&&id==_scene);
        Mark(_peopleBox,key=>_showPerson&&key is string id&&id==_person);
        _syncing=false;
        RenderDetail(index);
    }

    void RenderDetail(int index)
    {
        var report=_report!;var project=_project!;
        var focused=_detail.IsKeyboardFocusWithin?AutomationProperties.GetName((DependencyObject)Keyboard.FocusedElement):null;
        _detail.Children.Clear();
        var body=new StackPanel();var actions=new DockPanel {Margin=new Thickness(0,8,0,0)};
        DockPanel.SetDock(actions,Dock.Bottom);_detail.Children.Add(actions);
        _detail.Children.Add(new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Focusable=false});
        TextBlock Small(string text){var block=Line(text,13,"Muted");block.Margin=new Thickness(0,0,0,2);return block;}
        if(_showPerson&&report.Characters.FirstOrDefault(c=>c.Id==_person) is {} person)
        {
            var color=_colors[person.Id];
            body.Children.Add(Small(person.FirstScene<0?"Personaje · sin parlamentos hablados":person.FirstScene==person.LastScene?$"Personaje · escena {person.FirstScene+1}":$"Personaje · escenas {person.FirstScene+1}–{person.LastScene+1}"));
            var title=new WrapPanel {Margin=new Thickness(0,0,0,10)};var dot=Dot(color.Hex);dot.Margin=new Thickness(0,0,10,0);title.Children.Add(dot);
            title.Children.Add(Line(person.Name,20,"Ink",true));
            if(color.Temporary){var temporary=Line("Color temporal",13,"Muted");temporary.VerticalAlignment=VerticalAlignment.Center;temporary.Margin=new Thickness(10,2,0,0);title.Children.Add(temporary);}
            body.Children.Add(title);
            var grid=new System.Windows.Controls.Primitives.UniformGrid {Columns=2,Margin=new Thickness(0,0,-22,0)};
            foreach(var (label,value) in new[]{("Parlamentos",person.Speeches.ToString("#,0",Thousands)),("Del total",Percent(person.Share)),("Voz",ScriptTiming.Format(person.Voice)),("Palabras",person.Words.ToString("#,0",Thousands)),("Escenas",person.Scenes.ToString()),("Más largo",person.LongestWords+" pal."),("Pensado",person.Thoughts.ToString()),("Cantado",person.Songs.ToString()),("Mensajes",person.Written.ToString())})
            {
                var cell=new DockPanel {Margin=new Thickness(0,0,22,2)};var number=Line(value,14,"Ink",true);DockPanel.SetDock(number,Dock.Right);cell.Children.Add(number);cell.Children.Add(Line(label,14,"Muted"));AutomationProperties.SetName(cell,label+" "+value);grid.Children.Add(cell);
            }
            body.Children.Add(grid);
            var id=person.Id;GoButton=Command("Ir a su primera escena",Symbol.ArrowRight24,()=>OpenFirst(id),true,true);GoButton.IsEnabled=person.FirstScene>=0;actions.Children.Add(GoButton);
        }
        else if(index>=0)
        {
            var s=report.Scenes[index];var id=s.SceneId;
            body.Children.Add(Small($"Escena {SceneNumber(project,index)}"+(index==_longest&&report.Scenes.Count>1?" · la más larga":"")));
            var place=Line(Place(project,index),17,"Ink",true);place.TextWrapping=TextWrapping.Wrap;body.Children.Add(place);
            var duration=Line(ScriptTiming.Format(s.Duration),28,"Ink",true);duration.Margin=new Thickness(0,6,0,6);body.Children.Add(duration);
            body.Children.Add(Legend(s.Voice,s.Action,s.Visible,14));
            var speakers=new WrapPanel();
            foreach(var c in _people.Where(c=>s.CharacterIds.Contains(c.Id)))
            {
                var item=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,12,2)};var dot=Dot(_colors[c.Id].Hex);dot.Margin=new Thickness(0,0,6,0);item.Children.Add(dot);item.Children.Add(Line(c.Name,14,"Ink"));speakers.Children.Add(item);
            }
            if(speakers.Children.Count==0)speakers.Children.Add(Line("Sin diálogo",14,"Ink"));
            var speak=new DockPanel {Margin=new Thickness(0,4,0,0)};var label=Line("Hablan",14,"Muted");label.Margin=new Thickness(0,0,8,0);DockPanel.SetDock(label,Dock.Left);speak.Children.Add(label);speak.Children.Add(speakers);body.Children.Add(speak);
            Button Step(string name,Symbol symbol,int target)
            {
                var button=Command("",symbol,()=>SelectScene(report.Scenes[target].SceneId));button.Width=44;button.Margin=new Thickness(0,0,8,0);
                AutomationProperties.SetName(button,name);button.ToolTip=name;button.IsEnabled=target>=0&&target<report.Scenes.Count&&target!=index;DockPanel.SetDock(button,Dock.Left);return button;
            }
            actions.Children.Add(Step("Escena anterior",Symbol.ChevronLeft24,Math.Max(0,index-1)));
            actions.Children.Add(Step("Escena siguiente",Symbol.ChevronRight24,Math.Min(report.Scenes.Count-1,index+1)));
            GoButton=Command("Ir a la escena",Symbol.ArrowRight24,()=>_actions.OpenScene(id),true,true);actions.Children.Add(GoButton);
        }
        else body.Children.Add(Line("No hay escenas.",14,"Muted"));
        // Al pasar de escena con el teclado, el foco sigue en el mismo botón.
        if(focused!=null)actions.Children.OfType<Button>().FirstOrDefault(b=>b.IsEnabled&&AutomationProperties.GetName(b)==focused)?.Focus();
    }

    void BuildRhythm()
    {
        _veil.Background=Brush("Veil");
        var panel=new StackPanel();
        var title=Line("Ajustar ritmo",20,"Ink",true);title.Margin=new Thickness(0,0,0,4);AutomationProperties.SetHeadingLevel(title,AutomationHeadingLevel.Level2);panel.Children.Add(title);
        TextBlock Text(string value,double size,string color,Thickness margin,bool bold=false){var block=Line(value,size,color,bold);block.TextWrapping=TextWrapping.Wrap;block.Margin=margin;return block;}
        panel.Children.Add(Text("Se guarda en este equipo, nunca en el guion.",14,"Muted",new Thickness(0,0,0,18)));
        panel.Children.Add(Text("Si ya sabes cuánto dura",15,"Ink",new Thickness(0,0,0,8),true));
        StackPanel Field(string label,string name,TextBox box)
        {
            var stack=new StackPanel();stack.Children.Add(Text(label,13,"Muted",new Thickness(0,0,0,4)));box.Height=44;box.Padding=new Thickness(12,0,12,0);AutomationProperties.SetName(box,name);stack.Children.Add(box);return stack;
        }
        CalibrateButton=Command("Calibrar",null,Calibrate);CalibrateButton.VerticalAlignment=VerticalAlignment.Bottom;CalibrateButton.Margin=new Thickness(12,0,0,0);
        var calibration=new DockPanel();DockPanel.SetDock(CalibrateButton,Dock.Right);calibration.Children.Add(CalibrateButton);calibration.Children.Add(Field("Duración real (mm:ss)","Duración real conocida (mm:ss)",ActualBox));panel.Children.Add(calibration);
        panel.Children.Add(Text("El margen baja de ±20 % a ±10 %.",13,"Muted",new Thickness(0,6,0,18)));
        var rule=new Border {Height=1,Background=Brush("Line"),Margin=new Thickness(0,0,0,16)};panel.Children.Add(rule);
        panel.Children.Add(Text("Palabras por minuto",15,"Ink",new Thickness(0,0,0,8),true));
        var rates=new Grid();rates.ColumnDefinitions.Add(new ColumnDefinition());rates.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(12)});rates.ColumnDefinitions.Add(new ColumnDefinition());
        rates.Children.Add(Field("Diálogo","Diálogo · palabras por minuto",DialogueBox));var action=Field("Acción","Acción · palabras por minuto",ActionBox);Grid.SetColumn(action,2);rates.Children.Add(action);panel.Children.Add(rates);
        Message.Margin=new Thickness(0,10,0,0);panel.Children.Add(Message);
        ResetButton=Command("Restablecer",null,()=>{_actions.SetProfile(null);Message.Text="Ritmo predeterminado restablecido.";});ResetButton.BorderBrush=Brushes.Transparent;
        var cancel=Command("Cancelar",null,CloseRhythm);cancel.Margin=new Thickness(0,0,10,0);
        ApplyButton=Command("Aplicar",null,ApplyRhythm,true);
        var footer=new DockPanel {Margin=new Thickness(0,12,0,0),LastChildFill=false};
        DockPanel.SetDock(ResetButton,Dock.Left);footer.Children.Add(ResetButton);DockPanel.SetDock(ApplyButton,Dock.Right);footer.Children.Add(ApplyButton);DockPanel.SetDock(cancel,Dock.Right);footer.Children.Add(cancel);
        panel.Children.Add(footer);
        var card=Panel(panel,new Thickness(24,22,24,22));card.Width=480;card.VerticalAlignment=VerticalAlignment.Center;card.HorizontalAlignment=HorizontalAlignment.Center;card.Margin=new Thickness(16);
        AutomationProperties.SetName(card,"Ajustar ritmo");
        KeyboardNavigation.SetTabNavigation(card,KeyboardNavigationMode.Cycle);KeyboardNavigation.SetControlTabNavigation(card,KeyboardNavigationMode.Cycle);KeyboardNavigation.SetDirectionalNavigation(card,KeyboardNavigationMode.Contained);
        ActualBox.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;CalibrateButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));}};
        foreach(var box in new[]{DialogueBox,ActionBox})box.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;ApplyButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));}};
        _veil.Children.Add(new ScrollViewer {Content=card,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Focusable=false});
    }

    internal void OpenRhythm()
    {
        Message.Text="";
        if(_profile is {} profile){DialogueBox.Text=Math.Round(profile.DialogueWordsPerMinute).ToString();ActionBox.Text=Math.Round(profile.ActionWordsPerMinute).ToString();}
        _veil.Visibility=Visibility.Visible;
        // El contenido de detrás no recibe teclado mientras el cuadro está abierto.
        KeyboardNavigation.SetTabNavigation(_scroller,KeyboardNavigationMode.None);
        Dispatcher.BeginInvoke(()=>ActualBox.Focus(),System.Windows.Threading.DispatcherPriority.Input);
    }
    internal void CloseRhythm()
    {
        _veil.Visibility=Visibility.Collapsed;KeyboardNavigation.SetTabNavigation(_scroller,KeyboardNavigationMode.Continue);_rhythmButton.Focus();
    }
    void ApplyRhythm()
    {
        if(!double.TryParse(DialogueBox.Text,out var dialogue)||!double.TryParse(ActionBox.Text,out var action)||dialogue is not (>=40 and <=500)||action is not (>=40 and <=500))
        {Message.Text="Escribe palabras por minuto entre 40 y 500.";return;}
        Message.Text="Ritmo aplicado.";
        _actions.SetProfile((_profile??new()) with{DialogueWordsPerMinute=dialogue,ActionWordsPerMinute=action});
        CloseRhythm();
    }
    void Calibrate()
    {
        if(ParseDuration(ActualBox.Text) is not {} actual){Message.Text="Escribe la duración real como mm:ss, por ejemplo 22:30.";return;}
        var profile=_actions.Calibrate(actual);_actions.SetProfile(profile);Message.Text="Estimación calibrada con "+ScriptTiming.Format(actual)+".";
    }

    static IEnumerable<DependencyObject> Tree(DependencyObject root)
    {
        yield return root;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in Tree(VisualTreeHelper.GetChild(root,i)))yield return child;
    }
}

public partial class MainWindow
{
    StatisticsWindow? _statistics;
    (ScriptProject Project,long Revision,TimingProfile Profile,int Cast)? _timingKey;
    TimingReport? _timing;
    TimingProfile Rhythm=>_preferences.Timing??new();
    // Se reutiliza mientras no cambien el guion, el ritmo ni los nombres y colores del reparto.
    TimingReport Timing()
    {
        var names=new HashCode();foreach(var c in _characters){names.Add(c.Id);names.Add(c.Name);names.Add(c.AccentColor);}
        var key=(_project,_project.Revision,Rhythm,names.ToHashCode());
        if(_timing==null||_timingKey!=key){_timing=ScriptTiming.Calculate(_project,_characters,Rhythm);_timingKey=key;}
        return _timing;
    }
    static string DurationLine(TimingReport report)=>$"≈ {StatisticsWindow.Minutes(report.Estimate)} min ({StatisticsWindow.Minutes(report.Low)}–{StatisticsWindow.Minutes(report.High)}) · ≈ {report.Pages} páginas";
    void RefreshStatistics()=>_statistics?.Update(_project,Timing(),Rhythm,_characters);
    void RecalculateStatistics(){_timing=null;RenderStats();if(ReadingView.IsVisible)RenderReading(_preferences.Zoom/100d);}
    void Statistics_Click(object sender,RoutedEventArgs e)=>ShowStatistics();
    void ShowStatistics()
    {
        if(_statistics==null)
        {
            var window=new StatisticsWindow(new(OpenStatisticsScene,
                profile=>{_preferences.Timing=profile;SavePreferences();RecalculateStatistics();},
                actual=>ScriptTiming.Calibrate(_project,_characters,Rhythm,actual),
                ExportStatisticsCsv)){Owner=this};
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
