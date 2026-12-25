using CheatGuys.Script.Core;
using System.Text.Json;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    const string RhythmKey="script.timing.v1";
    static bool ValidTempo(double value)=>value is >=10 and <=1000;
    static TimingProfile LocalRhythm()
    {
        try
        {
            var p=JsonSerializer.Deserialize<TimingProfile>(Preferences.Get(RhythmKey,"{}"));
            if(p!=null&&ValidTempo(p.DialogueWordsPerMinute)&&ValidTempo(p.ActionWordsPerMinute)
                &&p.Calibration is >0 and <=1000)return p;
        }
        catch(Exception e) when(e is JsonException or InvalidCastException or Java.Lang.ClassCastException){}
        return new();
    }

    // Heading llega como «02.08 · INT. …»: aquí el número y el lugar se leen por separado.
    static (string Number,string Place) SceneName(SceneTiming scene)
    {
        var match=System.Text.RegularExpressions.Regex.Match(scene.Heading,@"^[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\.\d+[A-Za-z]*(?:[.-][A-Za-z0-9]+)*(?=\s|$)");
        return match.Success?(match.Value,scene.Heading[match.Length..].TrimStart(' ','·','-','—')):($"{scene.Index+1}",scene.Heading);
    }
    static string Count(int value,string one,string many)=>$"{Grouped(value)} {(value==1?one:many)}";
    static string Grouped(int value)=>value.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture).Replace(",","\u00a0");

    static Label Said(string text,double size=14,string token="Ink",int weight=400)=>StudioKit.Text(text,size,token,weight);
    static Span Part(string text,string token,double size,int weight=400)
    {
        var span=new Span{Text=text,FontSize=size,FontFamily=weight>=600?"InstrumentSansSemiBold":"InstrumentSans"};
        span.SetDynamicResource(Span.TextColorProperty,"ibs."+token);return span;
    }
    static BoxView Dot(Color color)=>new(){Color=color,CornerRadius=5,WidthRequest=10,HeightRequest=10,VerticalOptions=LayoutOptions.Center};
    static FlexLayout Wrapping(params View[] views)
    {
        var flex=new FlexLayout{Wrap=Microsoft.Maui.Layouts.FlexWrap.Wrap,JustifyContent=Microsoft.Maui.Layouts.FlexJustify.SpaceBetween,
            AlignItems=Microsoft.Maui.Layouts.FlexAlignItems.End};
        foreach(var view in views)flex.Add(view);
        return flex;
    }

    async Task StatisticsPage()
    {
        var source=Doc;
        var copy=workspace.Snapshot();
        var cast=DisplayCast;
        var identity=copy.Identity;
        var episode=identity?.Episode??copy.Episode;
        var page=OutsidePage(string.Join(" · ",new[]{(identity==null?copy.Season:identity.Season) is int season?"T"+season:null,
            string.IsNullOrWhiteSpace(episode)?null:"E"+episode,copy.Title}.Where(x=>!string.IsNullOrWhiteSpace(x))));
        var profile=LocalRhythm();
        TimingReport? shown=null;
        StudioPalette? painted=null;
        var selected=-1;
        var people=true;
        var open=new HashSet<string>();
        ScrollView? current=null;
        bool Current()=>ReferenceEquals(source,workspace.Document)&&source.Revision==copy.Revision
            &&Navigation.NavigationStack.LastOrDefault()==page;
        View Waiting(string text){var label=Said(text,15,"Muted");label.Margin=16;return label;}
        page.Body=Waiting("Calculando duración…");

        var rhythm=new Grid{WidthRequest=48,HeightRequest=48};
        var sliders=StatisticsDraw.View(new SlidersDrawable(),24,24);
        rhythm.Add(StudioKit.Tap(sliders,"Ajustar ritmo",()=>Run(async()=>{
            if(shown==null||!Current())return;
            string[] options=shown.Estimate>TimeSpan.Zero?["Cambiar palabras por minuto","Calibrar con duración real","Restablecer"]:["Cambiar palabras por minuto","Restablecer"];
            switch(await AskChoice("Ritmo de este dispositivo","Cancelar",null,options))
            {
                case "Cambiar palabras por minuto":await Adjust();break;
                case "Calibrar con duración real":await Calibrate();break;
                case "Restablecer":await Calculate(new(),true);break;
            }
        })));
        var export=new ImageButton{Source="download.png",WidthRequest=48,HeightRequest=48,Padding=12,CornerRadius=8,BackgroundColor=Colors.Transparent}.Paint(StudioPaint.TintProperty,"Ink");
        SemanticProperties.SetDescription(export,"Exportar copia");
        export.Clicked+=async(_,_)=>{if(!export.IsEnabled||!Current())return;export.IsEnabled=false;try{await Run(()=>ExportCopy());}finally{export.IsEnabled=true;}};
        page.Action=new HorizontalStackLayout{Spacing=4,Children={rhythm,export}};

        // Los puntos y las pistas se vuelven a pintar si el tema cambió mientras tanto.
        void Repaint()
        {
            sliders.Invalidate();
            if(shown!=null&&current!=null&&painted!=StudioThemeService.Palette)Show(current.ScrollY);
        }
        page.Appearing+=(_,_)=>{StudioThemeService.Changed+=Repaint;Repaint();};
        page.Disappearing+=(_,_)=>StudioThemeService.Changed-=Repaint;
        await Navigation.PushAsync(page);
        await Calculate(profile);

        async Task Adjust()
        {
            async Task<int?> Rate(string name,double value)
            {
                var text=await AskText(name,"Palabras por minuto (10–1000)","Continuar",keyboard:Keyboard.Numeric,initialValue:value.ToString("0"));
                if(text==null)return null;
                if(int.TryParse(text,out var rate)&&ValidTempo(rate))return rate;
                await Notice("Ritmo inválido","Escribe un número entero entre 10 y 1000.","Aceptar");
                return null;
            }
            if(await Rate("Diálogo",profile.DialogueWordsPerMinute) is not int dialogue)return;
            if(await Rate("Acción",profile.ActionWordsPerMinute) is int action)
                await Calculate(profile with{DialogueWordsPerMinute=dialogue,ActionWordsPerMinute=action},true);
        }
        async Task Calibrate()
        {
            var input=await AskText("Duración real","Minutos y segundos del capítulo (mm:ss)","Calibrar",placeholder:"12:30");
            if(input==null)return;
            var parts=input.Trim().Split(':');
            if(parts.Length!=2||parts[1].Length!=2||!parts.All(p=>p.All(char.IsAsciiDigit))
                ||!int.TryParse(parts[0],out int m)||m>9999||!int.TryParse(parts[1],out int s)||s>59||m+s==0)
            {
                await Notice("Duración inválida","Usa mm:ss, por ejemplo 04:35.","Aceptar");return;
            }
            await Calculate(profile,true,TimeSpan.FromSeconds(m*60+s));
        }
        async Task Calculate(TimingProfile proposed,bool save=false,TimeSpan? actual=null)
        {
            if(!Current())return;
            shown=null;page.Body=Waiting("Calculando duración…");
            var (next,report)=await Task.Run(()=>{
                var timing=actual.HasValue?ScriptTiming.Calibrate(copy,cast,proposed,actual.Value):proposed;
                return (timing,ScriptTiming.Calculate(copy,cast,timing));
            });
            if(!Current()){page.Body=Waiting("El guion cambió. Vuelve a abrir las estadísticas.");return;}
            profile=next;shown=report;
            if(save)Preferences.Set(RhythmKey,JsonSerializer.Serialize(profile));
            Show(0);
        }

        async Task Visit(SceneTiming scene)
        {
            if(!Current())return;
            await Navigation.PopToRootAsync();
            if(ReferenceEquals(source,workspace.Document)&&source.Revision==copy.Revision)
            {
                reading=false;
                await GoToDeliveryFinding(new(scene.Index,null,"",false,scene.SceneId));
            }
        }

        void Show(double offset)
        {
            var report=shown!;
            var palette=painted=StudioThemeService.Palette;
            var colors=CharacterPalette.Assign(report.Characters,cast,palette);
            Color Tone(string id)=>Color.FromArgb(colors[id].Hex);
            string Name(CharacterTiming c)=>c.Id==""?"Sin asignar":c.Name;
            string Time(TimeSpan time)=>ScriptTiming.Format(time);
            var scenes=report.Scenes;
            // Al abrir, la escena más larga.
            if(selected<0||selected>=scenes.Count)selected=scenes.Count==0?0:scenes.MaxBy(x=>x.Duration)!.Index;
            double peak=Math.Max(1,scenes.Select(x=>x.Duration.TotalSeconds).DefaultIfEmpty().Max());
            var spoken=copy.Scenes.Select(s=>s.Blocks.Where(b=>b.Kind==BlockKind.Dialogue&&!string.IsNullOrWhiteSpace(b.Text)&&ScriptStatistics.Spoken(b.Mode))
                .Select(b=>b.CharacterId??"").ToHashSet()).ToArray();

            var scroll=current=new ScrollView();
            var list=new LazyBlocks(scroll,()=>Current()&&page.Body==scroll,[]){Padding=new Thickness(16,0,16,24),Spacing=0};

            // Resumen.
            var title=Said("Estadísticas",28,"Ink",600);SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);
            var duration=Said($"≈ {Time(report.Estimate)}",44,"Ink",600);duration.Margin=new Thickness(0,0,8,0);
            var chipText=Said(profile.Calibration==1?"Sin calibrar":"Calibrada",13,"Ink",500);chipText.VerticalOptions=LayoutOptions.Center;
            var chip=StudioKit.Box(new HorizontalStackLayout{Spacing=6,Children={StudioKit.Icon("ui_pending",14),chipText}},"Transparent","Control",14,new Thickness(10,4));
            chip.MinimumHeightRequest=28;chip.Margin=new Thickness(0,0,0,8);
            var range=Said($"Entre {Time(report.Low)} y {Time(report.High)}",14,"Muted");range.Margin=new Thickness(0,0,0,10);
            View Figure(string value,string name)
            {
                var box=new VerticalStackLayout{Children={Said(value,22,"Ink",600),Said(name,13,"Muted")}};
                foreach(Label part in box.Children)AutomationProperties.SetIsInAccessibleTree(part,false);
                SemanticProperties.SetDescription(box,$"{value} {name}");return box;
            }
            var figures=Wrapping(Figure(Grouped(report.Pages),report.Pages==1?"página":"páginas"),Figure(Grouped(scenes.Count),scenes.Count==1?"escena":"escenas"),
                Figure(Grouped(report.Words),report.Words==1?"palabra":"palabras"),Figure($"{Math.Round(report.DialogueRatio*100):0} %","diálogo"));
            var rule=StudioKit.Divider();rule.Margin=new Thickness(0,0,0,10);
            list.Add(new VerticalStackLayout{Margin=new Thickness(0,0,0,16),Children={title,Spaced(Wrapping(duration,chip),4),range,rule,figures}});
            static View Spaced(View view,double top){view.Margin=new Thickness(0,top,0,0);return view;}

            // Mapa y escena elegida.
            var mapTitle=Said("Mapa del capítulo",20,"Ink",600);mapTitle.Margin=new Thickness(0,0,0,6);SemanticProperties.SetHeadingLevel(mapTitle,SemanticHeadingLevel.Level2);
            View Legend(View swatch,string name)
            {
                swatch.WidthRequest=12;swatch.HeightRequest=12;swatch.VerticalOptions=LayoutOptions.Center;
                return new HorizontalStackLayout{Spacing=6,Margin=new Thickness(0,0,7,2),Children={swatch,Said(name,13,"Muted")}};
            }
            var legend=Wrapping(Legend(new BoxView{CornerRadius=3}.Paint(BoxView.ColorProperty,"Accent"),"Voz"),
                Legend(new BoxView{CornerRadius=3}.Paint(BoxView.ColorProperty,"Control"),"Acción"),
                Legend(StatisticsDraw.View(new HatchDrawable(),12,12),"Texto en pantalla"));
            legend.JustifyContent=Microsoft.Maui.Layouts.FlexJustify.Start;

            var numberLine=new Label{LineBreakMode=LineBreakMode.WordWrap};
            var place=Said("",15,"Ink",600);place.Margin=new Thickness(0,2,0,0);
            var breakdown=Said("",14,"Muted");breakdown.Margin=new Thickness(0,6,0,6);
            var speakers=Wrapping();speakers.JustifyContent=Microsoft.Maui.Layouts.FlexJustify.Start;speakers.Margin=new Thickness(0,0,0,10);
            Action<int> choose=_=>{};
            ImageButton Arrow(string icon,string name,int step)
            {
                var button=new ImageButton{Source=icon+".png",WidthRequest=48,HeightRequest=48,Padding=12,CornerRadius=8,BackgroundColor=Colors.Transparent,VerticalOptions=LayoutOptions.Center}.Paint(StudioPaint.TintProperty,"Ink");
                SemanticProperties.SetDescription(button,name);
                button.Clicked+=(_,_)=>{choose(selected+step);SemanticScreenReader.Default.Announce(numberLine.FormattedText!.ToString()+". "+place.Text);};
                return button;
            }
            var previous=Arrow("ui_back","Escena anterior",-1);var following=Arrow("ui_next","Escena siguiente",1);
            var map=new ChapterMap([..scenes.Select(x=>(x.Voice.TotalSeconds,x.Action.TotalSeconds,x.Visible.TotalSeconds))],selected,i=>choose(i));
            map.View.Margin=new Thickness(-2,10,-2,0);
            choose=i=>{
                if(i<0||i>=scenes.Count)return;
                selected=map.Selected=i;map.View.Invalidate();
                var scene=scenes[i];var (number,name)=SceneName(scene);
                numberLine.FormattedText=new FormattedString{Spans={Part($"Escena {number} · ","Muted",13),Part(Time(scene.Duration),"Ink",13,600)}};
                place.Text=name;
                breakdown.Text=$"Voz {Time(scene.Voice)} · Acción {Time(scene.Action)} · Texto {Time(scene.Visible)}";
                var who=report.Characters.Where(c=>scene.CharacterIds.Contains(c.Id)).ToList();
                speakers.Clear();
                void Speaker(string name,string? id)
                {
                    var label=Said(name,14);AutomationProperties.SetIsInAccessibleTree(label,false);
                    var item=new HorizontalStackLayout{Spacing=6,Margin=new Thickness(0,0,6,1)};
                    if(id!=null)item.Add(Dot(Tone(id)));
                    item.Add(label);speakers.Add(item);
                }
                foreach(var c in who)Speaker(Name(c),c.Id);
                if(who.Count==0)Speaker("Sin diálogo",null);
                SemanticProperties.SetDescription(speakers,who.Count==0?"Sin diálogo":"Hablan "+string.Join(", ",who.Select(Name)));
                previous.IsEnabled=i>0;previous.Opacity=i>0?1:.35;
                following.IsEnabled=i<scenes.Count-1;following.Opacity=following.IsEnabled?1:.35;
                SemanticProperties.SetDescription(map.View,$"Mapa del capítulo, {Count(scenes.Count,"escena","escenas")}. Elegida la escena {number}, {name}, {Time(scene.Duration)}. Voz {Time(scene.Voice)}, acción {Time(scene.Action)}, texto en pantalla {Time(scene.Visible)}. Usa las flechas para cambiar de escena.");
            };
            var names=new VerticalStackLayout{VerticalOptions=LayoutOptions.Center,Children={numberLine,place}};
            var pick=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=4};
            pick.Add(names);pick.Add(previous,1);pick.Add(following,2);
            var go=PageCommand("Ir a la escena","ui_arrow_right",ActionLook.Primary,()=>selected<scenes.Count?Visit(scenes[selected]):Task.CompletedTask);
            go.ContentLayout=new Microsoft.Maui.Controls.Button.ButtonContentLayout(Microsoft.Maui.Controls.Button.ButtonContentLayout.ImagePosition.Right,8);
            var split=StudioKit.Divider();split.Margin=new Thickness(0,10,0,12);
            var card=StudioKit.Box(new VerticalStackLayout{Children={mapTitle,legend,map.View,split,pick,breakdown,speakers,go}},padding:new Thickness(15,14));
            card.Margin=new Thickness(0,0,0,16);
            list.Add(card);
            choose(selected);

            // Escenas o personajes.
            var tabs=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)}};
            list.Add(new Border{Content=tabs,Padding=0,StrokeThickness=1,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=8},Margin=new Thickness(0,0,0,6)}
                .Paint(Border.StrokeProperty,"Control"));
            void Tabs()
            {
                tabs.Clear();
                for(var i=0;i<2;i++)
                {
                    var forPeople=i==1;var on=people==forPeople;var name=forPeople?"Personajes":"Escenas";
                    var row=new HorizontalStackLayout{Spacing=6,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center};
                    if(on)row.Add(StudioKit.Icon("ui_ok",14));
                    var label=Said(name,15,on?"Ink":"Muted",on?700:500);label.VerticalOptions=LayoutOptions.Center;row.Add(label);
                    var cell=new Grid{MinimumHeightRequest=48,Padding=new Thickness(8,4)}.Paint(VisualElement.BackgroundColorProperty,on?"Selected":"Transparent");
                    cell.Add(row);
                    tabs.Add(StudioKit.Tap(cell,name+(on?", seleccionada":""),()=>{if(people!=forPeople){people=forPeople;Tabs();Rows();}return Task.CompletedTask;}),i);
                }
            }

            View Person(CharacterTiming c)
            {
                var name=Name(c);var color=colors[c.Id];
                var line=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=8};
                var share=$"{Math.Round(c.Share*100):0} %";
                var percent=Said(share,15,"Ink",600);percent.MinimumWidthRequest=44;percent.HorizontalTextAlignment=TextAlignment.End;
                var voice=Said($"{Time(c.Voice)} de voz",13,"Muted");voice.VerticalOptions=LayoutOptions.Center;
                line.Add(Dot(Tone(c.Id)));line.Add(Said(name,15,"Ink",600),1);line.Add(voice,2);line.Add(percent,3);
                var track=StatisticsDraw.View(new TrackDrawable(map.Weights,i=>spoken[i].Contains(c.Id),Tone(c.Id)),14);track.Margin=new Thickness(0,6,0,0);
                var figuresLine=$"{Count(c.Speeches,"parlamento","parlamentos")} · {Count(c.Words,"palabra","palabras")} · {Count(c.Scenes,"escena","escenas")}";
                var summary=Said(figuresLine,13,"Muted");summary.Margin=new Thickness(0,4,0,0);
                var top=new VerticalStackLayout{Padding=new Thickness(0,12),MinimumHeightRequest=76,Children={line,track,summary}};

                var detail=new VerticalStackLayout{Spacing=4,Padding=new Thickness(0,0,0,12),IsVisible=open.Contains(c.Id)};
                var data=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=20,RowSpacing=4};
                (string Name,string Value)[] values=[("Más largo",Count(c.LongestWords,"palabra","palabras")),("Pensado",Grouped(c.Thoughts)),("Cantado",Grouped(c.Songs)),("Mensajes",Grouped(c.Written))];
                for(var i=0;i<values.Length;i++)
                {
                    if(i%2==0)data.RowDefinitions.Add(new(GridLength.Auto));
                    data.Add(new Label{LineBreakMode=LineBreakMode.WordWrap,FormattedText=new FormattedString{Spans={Part(values[i].Name+" ","Muted",14),Part(values[i].Value,"Ink",14,600)}}},i%2,i/2);
                }
                detail.Add(data);
                if(color.Temporary)detail.Add(Said("Color temporal",13,"Muted"));
                if(c.FirstScene>=0&&c.FirstScene<scenes.Count)
                {
                    var first=PageCommand("Ir a su primera escena","ui_arrow_right",ActionLook.Secondary,()=>Visit(scenes[c.FirstScene]));
                    first.ContentLayout=new Microsoft.Maui.Controls.Button.ButtonContentLayout(Microsoft.Maui.Controls.Button.ButtonContentLayout.ImagePosition.Right,8);first.Margin=new Thickness(0,8,0,0);
                    detail.Add(first);
                }

                var description=$"{name}, {share} de los parlamentos, {Time(c.Voice)} de voz, {figuresLine}";
                Microsoft.Maui.Controls.Button? hit=null;
                void Describe()=>SemanticProperties.SetDescription(hit!,description+(detail.IsVisible?". Toca para ocultar el detalle":". Toca para ver el detalle"));
                var tap=StudioKit.Tap(top,description,()=>{
                    detail.IsVisible=!detail.IsVisible;
                    if(detail.IsVisible)open.Add(c.Id);else open.Remove(c.Id);
                    Describe();return Task.CompletedTask;
                });
                hit=tap.Children.OfType<Microsoft.Maui.Controls.Button>().Single();Describe();
                return new VerticalStackLayout{Children={tap,detail,StudioKit.Divider()}};
            }

            View SceneRow(SceneTiming scene)
            {
                var (number,name)=SceneName(scene);
                var line=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=8};
                line.Add(Said(number,14,"Muted"));line.Add(Said(name,14,"Ink",500),1);line.Add(Said(Time(scene.Duration),14,"Ink",600),2);
                var bar=StatisticsDraw.View(new ShareBarDrawable(scene.Voice.TotalSeconds,scene.Action.TotalSeconds,scene.Visible.TotalSeconds,peak),8);bar.Margin=new Thickness(0,8,0,0);
                var content=new VerticalStackLayout{Padding=new Thickness(0,10),MinimumHeightRequest=64,Children={line,bar}};
                var tap=StudioKit.Tap(content,$"Escena {number}, {name}, {Time(scene.Duration)}. Voz {Time(scene.Voice)}, acción {Time(scene.Action)}, texto en pantalla {Time(scene.Visible)}. Toca para verla en el mapa",async()=>{
                    choose(scene.Index);
                    await Task.Delay(50);
                    await scroll.ScrollToAsync(0,card.Y,true);
                });
                return new VerticalStackLayout{Children={tap,StudioKit.Divider()}};
            }

            void Rows()
            {
                var items=new List<LazyBlocks.Item>();
                if(!people)foreach(var scene in scenes)items.Add(new(scene,()=>SceneRow(scene),72));
                else foreach(var c in report.Characters)items.Add(new(c,()=>Person(c),open.Contains(c.Id)?200:92));
                if(items.Count==0)items.Add(new("vacío",()=>{var none=Said("No hay parlamentos en este capítulo.",14,"Muted");none.Margin=new Thickness(0,12);return none;},44));
                list.SetItems(items);
            }
            Tabs();Rows();
            scroll.Content=list;page.Body=scroll;
            list.Settled=true;list.Cover(0,offset+(Height>0?Height:800));
            if(offset>0)scroll.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100),()=>_=scroll.ScrollToAsync(0,offset,false));
        }
    }
}
