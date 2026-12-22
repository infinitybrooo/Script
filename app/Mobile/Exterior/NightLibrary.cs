using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Layouts;

namespace InfinityScript.Mobile;

// Lo que muestra la biblioteca de una producción; Inicio, la producción y «En este dispositivo» la comparten.
internal sealed record LibraryScreen(IReadOnlyList<RemoteDocument> Rows,Func<RemoteDocument,Task> Open,string Key,string Title)
{
    public bool Local{get;init;}
    public IReadOnlyDictionary<string,string>? Stages{get;init;}
    public string? Cover{get;init;}
    public Func<Task>? ChooseProduction{get;init;}
    public Func<Task>? People{get;init;}
    public Func<Task>? DeepSearch{get;init;}
    public Func<Task>? Refresh{get;init;}
    public (string Code,Func<Task> Open)? Pending{get;init;}
    public string? Notice{get;init;}
}

public partial class WorkbenchPage
{
    readonly Dictionary<string,string> outsideQueries=[];
    readonly Dictionary<string,int> outsideKinds=[];
    readonly Dictionary<string,int> outsideStages=[];
    static readonly string[] LibraryKinds=["Todos","Episodios","Minisodios","Especiales","Sin numerar","Película"];
    static readonly string[] LibraryStages=["Todas","Borrador","Preliminar","Revisión","Final"];
    Action? refreshLibrary;

    async Task ChooseLibraryKind(string key)
    {
        var choice=await AskChoiceIndex("Tipo de guion","Cancelar",null,LibraryKinds);
        if(choice<0)return;
        outsideKinds[key]=choice;refreshLibrary?.Invoke();
    }

    static string EpisodeCode(RemoteDocument row)=>row.Category is null or "Episode"&&!string.IsNullOrWhiteSpace(row.Episode)
        ?$"T{row.Season} · E{EpisodeLibrary.Number(row)}":$"T{row.Season} · {EpisodeLibrary.Kind(row)} {EpisodeLibrary.Number(row)}";

    record LibraryRow(RemoteDocument Source,string? Stage,string? Extra)
    {
        public string Code=>EpisodeCode(Source);
        public string Title=>Source.Title;
        public bool HasExtra=>Extra!=null;
        public string Description=>Code+", "+Title+(Stage==null?"":", etapa "+Stage)+(Extra==null?"":", "+Extra);
    }

    View NightLibrary(LibraryScreen screen)
    {
        var rows=EpisodeLibrary.Order(screen.Rows).ToList();
        var key=screen.Key;
        var seasons=rows.Select(r=>r.Season).Distinct().ToList();
        var selected=outsideSeasons.TryGetValue(key,out var saved)&&seasons.Contains(saved)?saved:seasons.FirstOrDefault();

        var header=new VerticalStackLayout{Padding=new Thickness(0,4,0,0)};
        var heading=new VerticalStackLayout{Spacing=2,Padding=new Thickness(16,0,16,10)};
        var title=StudioKit.Text(screen.Title,28,"Ink",600);SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);
        if(screen.ChooseProduction!=null)
        {
            var line=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=6,HorizontalOptions=LayoutOptions.Start};
            line.Add(title);line.Add(StudioKit.Icon("ui_down",18,"Muted"),1);
            heading.Add(StudioKit.Tap(line,screen.Title+". Cambiar de producción",()=>Run(screen.ChooseProduction)));
        }
        else heading.Add(title);
        var total=rows.Count==1?"1 capítulo":rows.Count+" capítulos";
        heading.Add(StudioKit.Text(total+" · "+(screen.Local?"En este dispositivo":seasons.Count==1?"1 temporada":seasons.Count+" temporadas"),14,"Muted"));
        header.Add(heading);

        var queryOpen=outsideQueries.GetValueOrDefault(key,"").Length>0;
        var query=new Entry{Placeholder="Buscar capítulo",Text=outsideQueries.GetValueOrDefault(key,""),ReturnType=ReturnType.Search};
        SemanticProperties.SetDescription(query,"Buscar título o capítulo en la temporada");

        var actions=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},RowDefinitions={new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=8,RowSpacing=8,Padding=new Thickness(16,0)};
        Button Command(string text,string icon,Func<Task> run,ActionLook look,string id)
        {
            var button=StudioKit.Action(text,icon,look);button.AutomationId=id;
            button.Clicked+=async(_,_)=>{if(!button.IsEnabled)return;button.IsEnabled=false;try{await Run(run);}finally{button.IsEnabled=true;}};return button;
        }
        VerticalStackLayout searchHost=new(){Spacing=4,Padding=new Thickness(16,4,16,4),IsVisible=queryOpen};
        var find=Command("Buscar","ui_find",()=>{searchHost.IsVisible=!searchHost.IsVisible;if(searchHost.IsVisible)query.Focus();else query.Text="";return Task.CompletedTask;},ActionLook.Secondary,"ibs_project_search");
        if(screen.People!=null){actions.Add(Command("Personajes","ui_people",screen.People,ActionLook.Secondary,"ibs_project_people"));actions.Add(find,1);}
        else{actions.Add(find);Grid.SetColumnSpan(find,2);}
        if(screen.Refresh!=null){var refresh=Command("Actualizar","ui_refresh",screen.Refresh,ActionLook.Primary,"ibs_project_refresh");actions.Add(refresh,0,1);Grid.SetColumnSpan(refresh,2);}
        header.Add(actions);

        var tabs=new Grid{ColumnSpacing=0,Margin=new Thickness(16,8,16,0)};
        var tabScroll=new ScrollView{Orientation=ScrollOrientation.Horizontal,HorizontalScrollBarVisibility=ScrollBarVisibility.Never,Content=tabs};
        if(seasons.Count>0){header.Add(seasons.Count<=2?tabs:tabScroll);header.Add(StudioKit.Divider());}

        var chips=new FlexLayout{Wrap=FlexWrap.Wrap,AlignItems=FlexAlignItems.Center};
        var stageRow=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=8,Padding=new Thickness(16,4,8,0)};
        var stageLabel=StudioKit.Text("Etapa",13,"Muted",600);stageLabel.HeightRequest=48;stageLabel.VerticalTextAlignment=TextAlignment.Center;stageLabel.VerticalOptions=LayoutOptions.Start;
        stageRow.Add(stageLabel);stageRow.Add(chips,1);
        if(!screen.Local)header.Add(stageRow);

        var erase=new ImageButton{Source="ui_close.png",WidthRequest=44,HeightRequest=44,Padding=12,BackgroundColor=Colors.Transparent};
        SemanticProperties.SetDescription(erase,"Borrar búsqueda");erase.Clicked+=(_,_)=>query.Text="";
        searchHost.Add(StudioKit.Search(query,erase));
        if(screen.DeepSearch!=null){var deep=Command("Buscar dentro de los guiones","ui_file_check",screen.DeepSearch,ActionLook.Outline,"ibs_season_search");searchHost.Add(deep);}
        header.Add(searchHost);

        var kindChip=new ContentView{Padding=new Thickness(16,0,16,4)};header.Add(kindChip);
        if(screen.Notice!=null)header.Add(new ContentView{Padding=new Thickness(16,0,16,6),Content=StudioKit.Box(StudioKit.Text(screen.Notice,13,"Muted"),padding:new Thickness(12,8))});
        if(screen.Pending is{} pending)
        {
            var first=new Span{Text="Guardado local · pendiente  ",FontFamily="InstrumentSansSemiBold",FontSize=13};first.SetDynamicResource(Span.TextColorProperty,"ibs.Pending");
            var second=new Span{Text=pending.Code,FontFamily="InstrumentSans",FontSize=13};second.SetDynamicResource(Span.TextColorProperty,"ibs.Muted");
            var what=new Label{FormattedText=new FormattedString{Spans={first,second}},VerticalOptions=LayoutOptions.Center,LineBreakMode=LineBreakMode.WordWrap};
            var line=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=8};line.Add(StudioKit.Icon("ui_pending",18,"Pending"));line.Add(what,1);
            var box=StudioKit.Box(line,padding:new Thickness(12,8));box.MinimumHeightRequest=40;
            header.Add(new ContentView{Padding=new Thickness(16,4,16,4),Content=StudioKit.Tap(box,"Guardado local pendiente, "+pending.Code+". Ver sincronización",()=>Run(pending.Open))});
        }

        var list=new CollectionView{SelectionMode=SelectionMode.None,ItemSizingStrategy=ItemSizingStrategy.MeasureAllItems,Margin=new Thickness(16,0),
            ItemTemplate=new DataTemplate(()=>{
                var code=StudioKit.Text("",13,"Accent",600);
                code.SetBinding(Label.TextProperty,nameof(LibraryRow.Code));
                var name=StudioKit.Text("",16,"Ink",600);
                name.MaxLines=2;
                name.LineBreakMode=LineBreakMode.TailTruncation;
                name.SetBinding(Label.TextProperty,nameof(LibraryRow.Title));
                var extra=StudioKit.Text("",12,"Muted");
                extra.SetBinding(Label.TextProperty,nameof(LibraryRow.Extra));
                extra.SetBinding(VisualElement.IsVisibleProperty,nameof(LibraryRow.HasExtra));
                var text=new VerticalStackLayout{Children={code,name,extra}};
                var badge=screen.Local?null:new ContentView();
                string? previousStage=null;
                var host=StudioKit.ListRow(text,badge,72,"",()=>
                    text.BindingContext is LibraryRow row?Run(()=>screen.Open(row.Source)):Task.CompletedTask,
                    nameof(LibraryRow.Description));
                host.BindingContextChanged+=(_,_)=>{
                    if(badge==null || host.BindingContext is not LibraryRow row || previousStage==row.Stage)return;
                    previousStage=row.Stage;
                    badge.Content=row.Stage==null?null:StudioKit.Stage(row.Stage);
                };
                return host;
            })};

        var emptyText=StudioKit.Text("",15);emptyText.HorizontalTextAlignment=TextAlignment.Center;
        var clear=StudioKit.Action("Borrar búsqueda");clear.HorizontalOptions=LayoutOptions.Center;
        var emptyBody=new VerticalStackLayout{Spacing=10,Children={StudioKit.Icon("ui_no_results",28,"Info"),emptyText,clear}};
        list.EmptyView=new ContentView{Padding=new Thickness(0,16),Content=StudioKit.Box(emptyBody,padding:new Thickness(16,20))};

        void Filter(bool controls=true)
        {
            outsideSeasons[key]=selected;outsideQueries[key]=query.Text??"";
            var kind=outsideKinds.GetValueOrDefault(key);var stage=screen.Local?0:outsideStages.GetValueOrDefault(key);var term=query.Text??"";

            if(controls)
            {
                tabs.Clear();tabs.ColumnDefinitions.Clear();
                for(var i=0;i<seasons.Count;i++)
                {
                    var number=seasons[i];var on=number==selected;var count=rows.Count(r=>r.Season==number);
                    tabs.ColumnDefinitions.Add(new(seasons.Count<=2?GridLength.Star:new GridLength(150)));
                    var line=new HorizontalStackLayout{Spacing=6,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,MinimumHeightRequest=45};
                    if(on)line.Add(StudioKit.Icon("ui_ok",18,"Accent"));
                    var label=StudioKit.Text("Temporada "+number,15,on?"Accent":"Muted",on?700:500);label.VerticalOptions=LayoutOptions.Center;line.Add(label);
                    var badge=StudioKit.Text(count.ToString(),12,on?"OnAccent":"Muted",600);badge.HorizontalTextAlignment=TextAlignment.Center;
                    line.Add(new Border{Content=badge,StrokeThickness=0,Padding=new Thickness(6,1),MinimumWidthRequest=20,VerticalOptions=LayoutOptions.Center,
                        StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=10}}.Paint(VisualElement.BackgroundColorProperty,on?"Accent":"Raised"));
                    var cell=new VerticalStackLayout{Children={line,new BoxView{HeightRequest=3}.Paint(BoxView.ColorProperty,on?"Accent":"Transparent")}};
                    cell.Paint(VisualElement.BackgroundColorProperty,on?"Selected":"Transparent");
                    tabs.Add(StudioKit.Tap(cell,$"Temporada {number}, {count} guiones{(on?", seleccionada":"")}",()=>{selected=number;Filter();return Task.CompletedTask;}),i);
                }

                chips.Clear();
                for(var i=0;i<LibraryStages.Length;i++)
                {
                    var choice=i;var on=i==stage;
                    var chip=StudioKit.Action(LibraryStages[i],on?"ui_ok":null,ActionLook.Secondary,14);chip.Margin=new Thickness(0,0,4,4);chip.MinimumWidthRequest=48;chip.MinimumHeightRequest=50;
                    chip.FontFamily=on?"InstrumentSansBold":"InstrumentSansMedium";
                    if(on)chip.Paint(VisualElement.BackgroundColorProperty,"Selected").Paint(Microsoft.Maui.Controls.Button.TextColorProperty,"Accent").Paint(Microsoft.Maui.Controls.Button.BorderColorProperty,"Accent").Paint(StudioPaint.TintProperty,"Accent");
                    SemanticProperties.SetDescription(chip,"Etapa "+LibraryStages[i]+(on?", seleccionada":""));
                    chip.Clicked+=(_,_)=>{outsideStages[key]=choice;Filter();};chips.Add(chip);
                }

                kindChip.IsVisible=kind>0;
                if(kind>0)
                {
                    var off=StudioKit.Action("Tipo: "+LibraryKinds[kind],"ui_close",ActionLook.Outline,13);off.HorizontalOptions=LayoutOptions.Start;
                    SemanticProperties.SetDescription(off,"Quitar el filtro de tipo "+LibraryKinds[kind]);
                    off.Clicked+=(_,_)=>{outsideKinds[key]=0;Filter();};kindChip.Content=off;
                }

            }
            var matching=rows.Where(r=>r.Season==selected&&(kind==0||r.Category==((ScriptCategory)(kind-1)).ToString()||kind==1&&r.Category==null)
                &&(r.Title+" "+r.Episode).Contains(term,StringComparison.CurrentCultureIgnoreCase))
                .Select(row=>{
                    var full=screen.Local?null:screen.Stages?.GetValueOrDefault(row.Document_id)??"Etapa por consultar";
                    var cut=full?.IndexOf(" · ",StringComparison.Ordinal)??-1;
                    return new LibraryRow(row,cut<0?full:full![..cut],cut<0?null:full![(cut+3)..]);
                })
                .Where(row=>stage==0||row.Stage==LibraryStages[stage]).ToList();
            emptyText.Text=rows.Count==0?"Todavía no hay guiones que mostrar."
                :term.Length>0?$"No hay capítulos con «{term.Trim()}» en la temporada {selected}."
                :stage>0?$"No hay capítulos en etapa {LibraryStages[stage]} en la temporada {selected}.":"No hay guiones que coincidan.";
            clear.IsVisible=term.Length>0||stage>0||kind>0;
            clear.Text=term.Length>0?"Borrar búsqueda":stage>0?"Ver todas las etapas":"Ver todos los tipos";
            list.ItemsSource=matching;
        }
        clear.Clicked+=(_,_)=>{if(!string.IsNullOrEmpty(query.Text))query.Text="";else if(outsideStages.GetValueOrDefault(key)>0)outsideStages[key]=0;else outsideKinds[key]=0;Filter();};
        query.TextChanged+=(_,_)=>outsideQueries[key]=query.Text??"";
        StudioKit.FilterOnTyping(query,()=>Filter(false));
        refreshLibrary=()=>Filter();

        // En pantallas anchas la cabecera queda a un lado; en teléfono, encima y desplazable.
        var top=new ScrollView{Content=header};
        var root=new Grid{AutomationId="ibs_library",RowDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnDefinitions={new(GridLength.Star)}};
        Image? art=null;
        if(screen.Cover!=null)
        {
            var cover=art=new Image{HeightRequest=200,Aspect=Aspect.AspectFit,IsVisible=false};header.Insert(0,cover);
            StudioImages.Show(cover,screen.Cover,380,200,ok=>{if(!ok)header.Remove(cover);},750000);
        }
        root.Add(top);root.Add(list,0,1);
        root.SizeChanged+=(_,_)=>{
            if(root.Height<=0)return;
            var wide=root.Width>=840;
            if(root.ColumnDefinitions.Count!=(wide?2:1))
            {
                root.ColumnDefinitions.Clear();root.ColumnDefinitions.Add(new(wide?new GridLength(380):GridLength.Star));if(wide)root.ColumnDefinitions.Add(new(GridLength.Star));
            }
            Grid.SetRowSpan(top,wide?2:1);Grid.SetRow(list,wide?0:1);Grid.SetRowSpan(list,wide?2:1);Grid.SetColumn(list,wide?1:0);
            top.MaximumHeightRequest=wide?double.PositiveInfinity:Math.Max(120,root.Height-150);
            if(art!=null)art.IsVisible=wide;
        };
        Filter();return root;
    }
}
