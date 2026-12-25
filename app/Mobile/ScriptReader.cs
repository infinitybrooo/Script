using CheatGuys.Script.Core;
using Microsoft.Maui.Controls.Shapes;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    ScrollView? readerScroll;
    Guid? readerSceneId;
    string? readerSign;
    bool continuousReading, isolateReading;
    string? readerCharacter;
    TimingProfile readerRhythm=new();

    async Task ReadingFilter()
    {
        var source=Doc;
        var snapshot=workspace.Snapshot();
        var cast=DisplayCast;
        var choices=await Task.Run(()=>SpeechChoices(snapshot,cast));
        if(!ReferenceEquals(source,workspace.Document)||!reading)return;
        var index=await AskChoiceIndex("Personaje","Cancelar",null,["Todos",..choices.Select(c=>c.Label)]);
        if(index<0)return;
        var mode=index==0?"Todos":await AskChoice("Lectura","Cancelar",null,"Resaltar","Aislar");
        if(mode is not ("Todos" or "Resaltar" or "Aislar")||!ReferenceEquals(source,workspace.Document))return;
        readerCharacter=index==0?null:choices[index-1].Id;
        isolateReading=mode=="Aislar";
        readerSceneId=null;
        RenderReading();
    }

    (Guid? Block, int Cursor, int Length) readingSelection;

    async Task ToggleReading()
    {
        if (!reading)
        {
            readingSelection = (selected, activeEditor?.CursorPosition ?? 0, activeEditor?.SelectionLength ?? 0);
            if (activeEditor is { IsFocused: true } editor)
            {
                await editor.HideSoftInputAsync(CancellationToken.None);
                editor.Unfocus();
            }
            CaptureViewport();
            editorViewport = null;
            renderedScene = null;
            blockViews.Clear();
        }
        else readerScroll = null;
        reading = !reading;
        RenderEditor();
        if (!reading && activeEditor != null && selected == readingSelection.Block)
        {
            int length = activeEditor.Text?.Length ?? 0;
            activeEditor.CursorPosition = Math.Clamp(readingSelection.Cursor, 0, length);
            activeEditor.SelectionLength = Math.Clamp(readingSelection.Length, 0, length - activeEditor.CursorPosition);
        }
    }

    Task ReadScene(int index)
    {
        if (index != sceneIndex && index >= 0 && index < Doc.Scenes.Count)
        {
            sceneIndex = index;
            selected = Scene.Blocks.FirstOrDefault()?.Id;
            RenderEditor();
        }
        return Task.CompletedTask;
    }

    async Task ChooseReadingScene()
    {
        var headings = Doc.Scenes.Select((_, i) => ScriptText.Heading(Doc, i)).ToArray();
        var index = await AskChoiceIndex("Escenas", "Cancelar", null, ChoiceLabels.Unique(headings, h => h, h => null, "escena"));
        if (index >= 0) await ReadScene(index);
    }

    void RenderReading()
    {
        var offset = readerSceneId == Scene.Id ? readerScroll?.ScrollY ?? 0 : 0;
        readerSceneId = Scene.Id;
        Clear("editor");
        var bar = new Grid
        {
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto) },
            Padding = new Thickness(8, 4)
        }.Paint(BackgroundColorProperty, Surface);
        var previous = Icon("chevron_right", "Escena anterior", () => ReadScene(sceneIndex - 1));
        previous.Rotation = 180;
        previous.IsEnabled = sceneIndex > 0;
        if (!previous.IsEnabled) previous.Opacity = .3;
        var next = Icon("chevron_right", "Escena siguiente", () => ReadScene(sceneIndex + 1));
        next.IsEnabled = sceneIndex + 1 < Doc.Scenes.Count;
        if (!next.IsEnabled) next.Opacity = .3;
        var close = Icon("eye", "Volver al editor", ToggleReading);
        close.Paint(BackgroundColorProperty, "Selected");
        var scenes = Button($"Escena {sceneIndex + 1:00} / {Doc.Scenes.Count:00}", ChooseReadingScene);
        scenes.Padding = new Thickness(4, 0);
        bar.Add(previous, 0);
        bar.Add(scenes, 1);
        bar.Add(next, 2);
        bar.Add(close, 3);
        Add(bar, 0);

        readerRhythm=LocalRhythm();
        var sceneJson=System.Text.Json.JsonSerializer.Serialize(Scene);
        readerSign=ReadingSign(sceneJson);
        var scroll = new ScrollView();
        var article = new LazyBlocks(scroll, () => ReferenceEquals(readerScroll, scroll) && route == "editor" && reading, [])
        {
            Spacing = 22, MaximumWidthRequest = 740, Padding = new Thickness(20, 24, 20, 48)
        };
        article.Add(Text(Doc.Title,13,Accent,true));
        article.Add(Button(readerCharacter==null?"Personaje · Todos":isolateReading?"Personaje · Aislado":"Personaje · Resaltado",ReadingFilter));
        article.Add(OptionRow("Lectura continua",continuousReading,value=>{
            continuousReading=value;readerSceneId=null;RenderReading();
        }));
        var loading=Text("Preparando lectura…",14,Muted);
        article.Add(loading);
        scroll.Content=article;
        readerScroll=scroll;
        Add(scroll,1);
        // In single-scene mode copy only the scene already captured by ReadingSign.
        var first=continuousReading?sceneIndex:0;
        var full=continuousReading?workspace.Snapshot():null;
        var firstHeading=ScriptText.Heading(Doc,sceneIndex);
        var cast=DisplayCast;
        var end=full?.Scenes.Count??1;
        var focus=readerCharacter;
        var solo=isolateReading;
        var rhythm=readerRhythm;
        var width=Math.Max(200,Math.Min(Width>0?Width:400,740)-40);
        var size=Math.Max(17,scriptSize);
        bool Current()=>ReferenceEquals(scroll,readerScroll)&&route=="editor"&&reading;
        _=Run(async()=>{
            var snapshot=full??await Task.Run(()=>new ScriptProject{
                Scenes=[System.Text.Json.JsonSerializer.Deserialize<Scene>(sceneJson)!]
            });
            var times=await Task.Run(()=>ScriptTiming.Calculate(snapshot,cast,rhythm));
            if(!Current())return;
            var items=new List<LazyBlocks.Item>();
            List<LazyBlocks.Item> Compose(int start,int until)
            {
                var result=new List<LazyBlocks.Item>();
                for(int i=start;i<until;i++)
                {
                    var scene=snapshot.Scenes[i];
                    var title=(i==first?firstHeading:ScriptText.Heading(snapshot,i))+" · ≈ "+ScriptTiming.Format(times.Scenes[i].Duration);
                    result.Add(new(scene.Id,()=>Text(title,21,Ink,true),EstimateText(title,21,width)));
                    // Keep adjacent source lines together for the reader's chat and insert grouping.
                    var run=new Scene{Blocks=[]};
                    bool match=false;
                    void FinishRun()
                    {
                        if(run.Blocks.Count==0)return;
                        var highlighted=match;
                        foreach(var item in ScriptReading.Compose(run,cast))
                            result.Add(new(new object(),()=>ReadingView(item,highlighted),
                                item.Lines.Sum(line=>EstimateText(line.Text,size,width))+(item.Kind==ReadingKind.Action?0:30)));
                        run.Blocks.Clear();
                    }
                    foreach(var block in scene.Blocks)
                    {
                        var selectedLine=focus!=null&&block.Kind==BlockKind.Dialogue&&(block.CharacterId??"")==focus;
                        if(solo&&!selectedLine)continue;
                        if(match!=selectedLine)FinishRun();
                        match=selectedLine;
                        run.Blocks.Add(block);
                    }
                    FinishRun();
                }
                return result;
            }
            int cursor=first;
            bool busy=false;
            async Task Append()
            {
                if(busy||cursor>=end||!Current())return;
                busy=true;
                try
                {
                    int until=Math.Min(end,cursor+8);
                    var chunk=await Task.Run(()=>Compose(cursor,until));
                    if(!Current())return;
                    cursor=until;
                    items.AddRange(chunk);
                    article.SetItems(items);
                }
                finally{busy=false;}
            }
            article.Remove(loading);
            do{await Append();}
            while(Current()&&cursor<end&&items.Sum(x=>x.Estimate+article.Spacing)<offset+Math.Max(800,Height)*2);
            if(!Current())return;
            scroll.Scrolled+=(_,e)=>{
                if(e.ScrollY+scroll.Height*3>=scroll.ContentSize.Height)_=Run(Append);
            };
            article.Cover(offset-100,offset+(Height>0?Height:800));
            if(!continuousReading&&next.IsEnabled)article.Add(Button("Escena siguiente   →",()=>ReadScene(sceneIndex+1)));
            if(offset>0)
            {
                await Task.Yield();
                if(Current())await scroll.ScrollToAsync(0,offset,false);
            }
            article.Settled=true;
        });
    }

    View ReadingView(ReadingItem item,bool highlighted)
    {
        var view=ReadingBlock(item);
        if(!highlighted)return view;
        return Panel(view,new Thickness(10)).Paint(BackgroundColorProperty,"Selected");
    }

    View ReadingBlock(ReadingItem item)
    {
        Label Body(string value, string? color = null)
        {
            var label = Text(value, Math.Max(17, scriptSize), color);
            label.LineHeight = 1.28;
            return label;
        }

        switch (item.Kind)
        {
            case ReadingKind.Action: return Body(item.Lines[0].Text);
            case ReadingKind.Heading: return Text(item.Title, 17, Ink, true);
            case ReadingKind.Transition:
                var cut = Text(item.Title, 14, Muted, true);
                cut.HorizontalTextAlignment = TextAlignment.End;
                return cut;
        }

        var accent = item.Accent == StudioVisualTokens.Accent ? Accent : StudioThemeService.Character(item.Accent);
        var stack = new VerticalStackLayout { Spacing = 7 };
        var dialogue = item.Kind == ReadingKind.Dialogue;
        if (dialogue) stack.Add(Text(item.Title, 14, accent, true));
        else
        {
            var icon = item.Kind switch
            {
                ReadingKind.Hud => "reader_target",
                ReadingKind.Chat => "reader_chat",
                ReadingKind.Subjective => "eye",
                ReadingKind.Object => "reader_note",
                _ => "reader_screen"
            };
            var header = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 9 };
            header.Add(new Image { Source = icon + ".png", WidthRequest = 19, HeightRequest = 19 }.Paint(StudioPaint.TintProperty, accent), 0);
            header.Add(Text(item.Title, 13, accent, true), 1);
            stack.Add(header);
            stack.Add(new BoxView { HeightRequest = 1, Margin = new Thickness(0, 4) }.Paint(BoxView.ColorProperty, "Line"));
        }
        if (item.Detail.Length > 0) stack.Add(Text(item.Detail, 15, Muted));
        foreach (var line in item.Lines)
        {
            if (item.Kind == ReadingKind.Chat)
            {
                var message = new VerticalStackLayout { Spacing = 3 };
                if (line.Speaker.Length > 0)
                    message.Add(Text(line.Speaker, 12, line.Right ? Accent : "Info", true));
                message.Add(Body(line.Text));
                stack.Add(new Border
                {
                    Content = message, StrokeThickness = 0, Padding = new Thickness(13, 9),
                    StrokeShape = new RoundRectangle { CornerRadius = line.Right ? new(16, 16, 16, 4) : new(16, 16, 4, 16) },
                    Margin = new Thickness(line.Right ? 20 : 0, 0, line.Right ? 0 : 20, 0),
                    HorizontalOptions = line.Right ? LayoutOptions.End : LayoutOptions.Start
                }.Paint(BackgroundColorProperty, line.Right ? "Selected" : "Raised"));
                continue;
            }
            stack.Add(Body(line.Text, item.Kind == ReadingKind.Hud ? accent : Ink));
            if (line.Percent is int percent)
                stack.Add(new ProgressBar { Progress = percent / 100d }.Paint(ProgressBar.ProgressColorProperty, accent).Paint(BackgroundColorProperty, "Line"));
        }
        if (dialogue)
        {
            var row = new Grid { ColumnDefinitions = { new(new GridLength(3)), new(GridLength.Star) }, ColumnSpacing = 14 };
            row.Add(new BoxView().Paint(BoxView.ColorProperty, "Control"), 0);
            row.Add(stack, 1);
            return row;
        }
        var panel = Panel(stack);
        panel.Paint(BackgroundColorProperty, item.Background == StudioVisualTokens.Surface ? Surface : StudioThemeService.Wash(item.Accent, item.Background));
        return panel;
    }
}
