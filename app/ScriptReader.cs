using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;
using SymbolIcon = Wpf.Ui.Controls.SymbolIcon;
using Button = System.Windows.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

public partial class MainWindow
{
    bool updatingReaderScenes;
    Guid? readerScene;
    bool readerContinuous,readerIsolate;
    string? readerCharacter;
    object? readerKey;
    int readerNext,readerRequest;
    const int ReaderChunk=8;
    sealed record ReaderPerson(string? Id,string Name){public override string ToString()=>Name;}

    void Reading_Click(object sender, RoutedEventArgs e)
    {
        // En lectura continua, el editor continúa donde se estaba leyendo.
        if (ReadingView.IsVisible && readerContinuous && ReaderScenes.SelectedIndex >= 0 && ReaderScenes.SelectedIndex != _sceneIndex)
        {
            _sceneIndex = ReaderScenes.SelectedIndex;
            _selected = null;
            RenderAll();
        }
        ViewPicker.SelectedIndex = _preferences.View == 1 ? _preferences.EditorView : 1;
        if (ReadingView.IsVisible) ReaderScroll.Focus();
        else ReadingButton.Focus();
    }

    void ReaderPrevious_Click(object sender, RoutedEventArgs e) => ReaderScenes.SelectedIndex--;
    void ReaderNext_Click(object sender, RoutedEventArgs e) => ReaderScenes.SelectedIndex++;

    void ReaderScene_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (updatingReaderScenes || ReaderScenes.SelectedIndex < 0 || !readerContinuous && ReaderScenes.SelectedIndex == _sceneIndex) return;
        _sceneIndex = ReaderScenes.SelectedIndex;
        _selected = null;
        readerScene = readerContinuous ? null : readerScene;
        RenderAll();
        ReaderScroll.Focus();
    }

    void ReaderOption_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (updatingReaderScenes || ReaderMode.SelectedIndex < 0 || ReaderFocus.SelectedIndex < 0) return;
        var cursor = readerContinuous && ReaderScenes.SelectedIndex >= 0 ? ReaderScenes.SelectedIndex : _sceneIndex;
        readerContinuous = ReaderMode.SelectedIndex == 1;
        readerCharacter = (ReaderCharacter.SelectedItem as ReaderPerson)?.Id;
        readerIsolate = ReaderFocus.SelectedIndex == 1;
        if (cursor != _sceneIndex) { _sceneIndex = cursor; _selected = null; RenderAll(); }
        else RenderReading(_preferences.Zoom / 100d);
    }

    void RenderReading(double zoom)
    {
        // Tras desplazarse en lectura continua, el selector sigue señalando lo que se está viendo.
        var cursor = readerContinuous && readerScene == ActiveScene.Id && ReaderArticle.Children.Count > 0 ? ReaderScenes.SelectedIndex : -1;
        updatingReaderScenes = true;
        ReaderTitle.Text = _project.Title;
        ReaderScenes.ItemsSource = _project.Scenes.Select((_, i) => ScriptText.Heading(_project, i)).ToList();
        var shown = cursor >= 0 && cursor < _project.Scenes.Count ? cursor : _sceneIndex;
        ReaderScenes.SelectedIndex = shown;
        PreviousScene.IsEnabled = shown > 0;
        NextScene.IsEnabled = shown + 1 < _project.Scenes.Count;
        ReaderZoom.Content = ZoomLabel.Content;
        var people = ScriptStatistics.Calculate(_project, _characters).Select(row => new ReaderPerson(row.Id, row.Name)).Prepend(new(null, "Todos los personajes")).ToList();
        if (people.All(p => p.Id != readerCharacter)) readerCharacter = null;
        ReaderCharacter.ItemsSource = people;
        ReaderCharacter.SelectedItem = people.First(p => p.Id == readerCharacter);
        ReaderMode.SelectedIndex = readerContinuous ? 1 : 0;
        ReaderFocus.SelectedIndex = readerIsolate ? 1 : 0;
        ReaderFocus.IsEnabled = readerCharacter != null;
        updatingReaderScenes = false;

        var timing = Timing();
        ReaderArticle.LayoutTransform = new ScaleTransform(zoom, zoom);
        var key = (_project, _project.Revision, timing, readerContinuous, readerCharacter, readerIsolate, StudioThemeService.Palette.IsDark);
        if (readerContinuous)
        {
            var rebuild = !Equals(readerKey, key) || ReaderArticle.Children.Count == 0;
            if (rebuild) { readerKey = key; readerNext = 0; ReaderArticle.Children.Clear(); ReaderScroll.ScrollToTop(); }
            if (rebuild || readerScene != ActiveScene.Id)
            {
                readerScene = ActiveScene.Id;
                ReachReaderScene(shown, ++readerRequest);
            }
            return;
        }

        readerKey = null;
        readerRequest++;
        if (readerScene != ActiveScene.Id) ReaderScroll.ScrollToTop();
        readerScene = ActiveScene.Id;
        ReaderArticle.Children.Clear();
        if (!AddReaderScene(ReaderArticle, _sceneIndex, timing))
        {
            var none = ReaderText("Este personaje no tiene parlamentos en esta escena.", 16, "Muted");
            none.Margin = new Thickness(0, 24, 0, 0);
            ReaderArticle.Children.Add(none);
        }
        if (NextScene.IsEnabled)
        {
            var next = new Button { Content = "Escena siguiente   →", HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 32, 0, 0), Style = (Style)FindResource("QuietButton") };
            next.Click += ReaderNext_Click;
            ReaderArticle.Children.Add(next);
        }
    }

    // Devuelve false cuando al aislar un personaje la escena no tiene parlamentos suyos.
    bool AddReaderScene(Panel target, int index, TimingReport timing)
    {
        var duration = index < timing.Scenes.Count ? $"   ·   ≈ {ScriptTiming.Format(timing.Scenes[index].Duration)}" : "";
        target.Children.Add(ReaderText($"ESCENA {index + 1:00}   /   {_project.Scenes.Count:00}{duration}", 12, "Accent", true));
        target.Children.Add(ReaderText(ScriptText.Heading(_project, index), 25, "Ink", true));
        var any = false;
        foreach (var (item, mine) in ReaderItems(_project.Scenes[index]))
        {
            var view = ReadingBlock(item);
            if (mine)
            {
                view = new Border { Child = view, BorderBrush = Brush("Accent"), BorderThickness = new Thickness(5, 0, 0, 0),
                    Background = Brush("Selected"), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10, 14, 10) };
                System.Windows.Automation.AutomationProperties.SetName(view, "Parlamento resaltado");
            }
            view.Margin = new Thickness(0, 24, 0, 0);
            target.Children.Add(view);
            any = true;
        }
        return any || readerCharacter == null || !readerIsolate;
    }

    // Se componen tramos de bloques para identificar al personaje por su identificador y no por el rótulo.
    IEnumerable<(ReadingItem Item, bool Mine)> ReaderItems(Scene scene)
    {
        if (readerCharacter == null) return ScriptReading.Compose(scene, _characters).Select(item => (item, false));
        bool Mine(ScriptBlock block) => block.Kind == BlockKind.Dialogue && (block.CharacterId ?? "") == readerCharacter;
        IEnumerable<ReadingItem> Part(IEnumerable<ScriptBlock> blocks) =>
            ScriptReading.Compose(new Scene { Id = scene.Id, Heading = scene.Heading, Blocks = blocks.ToList() }, _characters);
        if (readerIsolate) return Part(scene.Blocks.Where(Mine)).Select(item => (item, false));
        var result = new List<(ReadingItem, bool)>();
        var others = new List<ScriptBlock>();
        void Flush() { if (others.Count > 0) result.AddRange(Part(others).Select(item => (item, false))); others.Clear(); }
        foreach (var block in scene.Blocks)
        {
            if (!Mine(block)) { others.Add(block); continue; }
            Flush();
            result.AddRange(Part([block]).Select(item => (item, true)));
        }
        Flush();
        return result;
    }

    // Añade el siguiente tramo; al aislar, avanza hasta encontrar alguna escena con parlamentos.
    void AppendReaderScenes()
    {
        var timing = Timing();
        var added = 0;
        while (readerNext < _project.Scenes.Count && added < ReaderChunk)
        {
            var panel = new StackPanel { Tag = readerNext, Margin = new Thickness(0, 0, 0, 48) };
            if (AddReaderScene(panel, readerNext, timing)) { ReaderArticle.Children.Add(panel); added++; }
            readerNext++;
        }
        if (readerNext >= _project.Scenes.Count && ReaderArticle.Children.Count == 0)
            ReaderArticle.Children.Add(ReaderText("Este personaje no tiene parlamentos en el guion.", 16, "Muted"));
    }

    // Carga por tramos en segundo plano hasta la escena pedida, sin bloquear la ventana.
    void ReachReaderScene(int target, int request)
    {
        if (request != readerRequest || !readerContinuous) return;
        var needed = Math.Min(_project.Scenes.Count, target + 3);
        if (readerNext < needed || ReaderArticle.Children.Count == 0) AppendReaderScenes();
        if (readerNext < needed)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => ReachReaderScene(target, request));
            return;
        }
        var scene = ReaderArticle.Children.OfType<StackPanel>().FirstOrDefault(p => p.Tag is int i && i >= target);
        if (target == 0) { ReaderScroll.ScrollToTop(); return; }
        if (scene == null) return;
        ReaderScroll.UpdateLayout();
        if (scene.IsDescendantOf(ReaderScroll))
            ReaderScroll.ScrollToVerticalOffset(ReaderScroll.VerticalOffset + scene.TransformToAncestor(ReaderScroll).Transform(new Point()).Y);
    }

    void ReaderScroll_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (!readerContinuous || !ReadingView.IsVisible || ReaderArticle.Children.Count == 0) return;
        if (readerNext < _project.Scenes.Count && ReaderScroll.VerticalOffset + ReaderScroll.ViewportHeight >= ReaderScroll.ExtentHeight - 1200)
            AppendReaderScenes();
        if (e.VerticalChange == 0) return;
        var current = -1;
        foreach (var panel in ReaderArticle.Children.OfType<StackPanel>())
        {
            if (!panel.IsDescendantOf(ReaderScroll) || panel.TransformToAncestor(ReaderScroll).Transform(new Point()).Y > 80) break;
            if (panel.Tag is int index) current = index;
        }
        // Al final, las últimas escenas cortas no llegan arriba: se respeta la elegida si va más adelante.
        if (ReaderScroll.VerticalOffset >= ReaderScroll.ScrollableHeight - 1) current = Math.Max(current, ReaderScenes.SelectedIndex);
        if (current < 0 || current == ReaderScenes.SelectedIndex) return;
        updatingReaderScenes = true;
        ReaderScenes.SelectedIndex = current;
        updatingReaderScenes = false;
        PreviousScene.IsEnabled = current > 0;
        NextScene.IsEnabled = current + 1 < _project.Scenes.Count;
    }

    // Dark keeps the tinted reading colors; in light they follow the palette so text and cards stay legible.
    static string Tone(ReadingItem item) => StudioThemeService.Palette.IsDark ? item.Accent : item.Kind switch { ReadingKind.Hud => "Success", ReadingKind.Screen => "Info", ReadingKind.Object => "Pending", _ => "Accent" };
    static string Fill(ReadingItem item) => StudioThemeService.Palette.IsDark ? item.Background : item.Kind == ReadingKind.Subjective ? "Selected" : "Raised";
    static TextBlock ReaderText(string text, double size = 19, string color = "Ink", bool bold = false) => new()
    {
        Text = text, FontFamily = StudioAppearance.Font, FontSize = size, LineHeight = size * 1.48,
        TextWrapping = TextWrapping.Wrap, Foreground = Brush(color),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
    };

    static FrameworkElement ReadingBlock(ReadingItem item)
    {
        switch (item.Kind)
        {
            case ReadingKind.Action: return ReaderText(item.Lines[0].Text);
            case ReadingKind.Heading: return ReaderText(item.Title, 18, "Ink", true);
            case ReadingKind.Transition:
                var cut = ReaderText(item.Title, 15, "Muted", true);
                cut.TextAlignment = TextAlignment.Right;
                return cut;
        }

        var stack = new StackPanel();
        var dialogue = item.Kind == ReadingKind.Dialogue;
        if (dialogue) stack.Children.Add(ReaderText(item.Title, 15, "Accent", true));
        else
        {
            var icon = item.Kind switch
            {
                ReadingKind.Hud => SymbolRegular.Target24,
                ReadingKind.Chat => SymbolRegular.Chat24,
                ReadingKind.Subjective => SymbolRegular.Eye24,
                ReadingKind.Object => SymbolRegular.Document24,
                _ => SymbolRegular.Desktop24
            };
            var header = new DockPanel();
            header.Children.Add(new SymbolIcon { Symbol = icon, Foreground = Brush(Tone(item)), FontSize = 19, Margin = new Thickness(0, 0, 10, 0) });
            header.Children.Add(ReaderText(item.Title, 14, Tone(item), true));
            stack.Children.Add(header);
            stack.Children.Add(new Border { Height = 1, Background = Brush("Line"), Margin = new Thickness(0, 12, 0, 8) });
        }
        if (item.Detail.Length > 0) stack.Children.Add(ReaderText(item.Detail, 16, "Muted"));
        foreach (var line in item.Lines)
        {
            if (item.Kind == ReadingKind.Chat)
            {
                var text = new StackPanel();
                if (line.Speaker.Length > 0) text.Children.Add(ReaderText(line.Speaker, 13, line.Right ? "Accent" : "Info", true));
                text.Children.Add(ReaderText(line.Text, 18));
                stack.Children.Add(new Border
                {
                    Child = text, Background = Brush(line.Right ? "Selected" : "Raised"),
                    CornerRadius = line.Right ? new(16, 16, 4, 16) : new(16, 16, 16, 4),
                    Padding = new Thickness(16, 10, 16, 10), Margin = new Thickness(line.Right ? 36 : 0, 8, line.Right ? 0 : 36, 0),
                    HorizontalAlignment = line.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left
                });
                continue;
            }
            var body = ReaderText(line.Text, 19, item.Kind == ReadingKind.Hud ? Tone(item) : "Ink");
            body.Margin = new Thickness(0, 4, 0, 0);
            stack.Children.Add(body);
            if (line.Percent is int percent)
                stack.Children.Add(new ProgressBar { Value = percent, Height = 5, BorderThickness = new Thickness(0),
                    Foreground = Brush(Tone(item)), Background = Brush("Raised"), Margin = new Thickness(0, 6, 0, 8) });
        }
        return new Border
        {
            Child = stack, BorderBrush = Brush(dialogue ? "Control" : "Line"),
            BorderThickness = dialogue ? new Thickness(3, 0, 0, 0) : new Thickness(1),
            CornerRadius = new CornerRadius(dialogue ? 0 : 16),
            Background = dialogue ? Brushes.Transparent : Brush(Fill(item)),
            Padding = dialogue ? new Thickness(18, 0, 0, 0) : new Thickness(22, 18, 22, 20)
        };
    }
}
