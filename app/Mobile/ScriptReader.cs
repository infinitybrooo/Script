using CheatGuys.Script.Core;
using Microsoft.Maui.Controls.Shapes;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    ScrollView? readerScroll;
    Guid? readerSceneId;
    string? readerSign;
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

        readerSign = ReadingSign();
        var scroll = new ScrollView();
        var article = new LazyBlocks(scroll, () => ReferenceEquals(readerScroll, scroll) && route == "editor" && reading, [])
        {
            Spacing = 22, MaximumWidthRequest = 740, Padding = new Thickness(20, 24, 20, 48)
        };
        var heading = Stack(Text(Doc.Title, 13, Accent, true), Text(ScriptText.Heading(Doc, sceneIndex), 21, Ink, true));
        heading.Spacing = 6;
        article.Add(heading);
        var width = Math.Max(200, Math.Min(Width > 0 ? Width : 400, 740) - 40);
        LazyBlocks.Item Slot(ReadingItem item) => new(new object(), () => ReadingBlock(item),
            item.Lines.Sum(line => EstimateText(line.Text, Math.Max(17, scriptSize), width)) + (item.Kind == ReadingKind.Action ? 0 : 30));
        article.SetItems(ScriptReading.Compose(Scene, DisplayCast).Select(Slot).ToList());
        article.Cover(offset - 100, offset + (Height > 0 ? Height : 800));
        if (next.IsEnabled) article.Add(Button("Escena siguiente   →", () => ReadScene(sceneIndex + 1)));
        scroll.Content = article;
        readerScroll = scroll;
        if (offset > 0) scroll.Loaded += async (_, _) => { await scroll.ScrollToAsync(0, offset, false); article.Settled = true; };
        else article.Settled = true;
        Add(scroll, 1);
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
