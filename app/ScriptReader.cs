using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

    void Reading_Click(object sender, RoutedEventArgs e)
    {
        ViewPicker.SelectedIndex = _preferences.View == 1 ? _preferences.EditorView : 1;
        if (ReadingView.IsVisible) ReaderScroll.Focus();
        else ReadingButton.Focus();
    }

    void ReaderPrevious_Click(object sender, RoutedEventArgs e) => ReaderScenes.SelectedIndex--;
    void ReaderNext_Click(object sender, RoutedEventArgs e) => ReaderScenes.SelectedIndex++;

    void ReaderScene_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (updatingReaderScenes || ReaderScenes.SelectedIndex < 0 || ReaderScenes.SelectedIndex == _sceneIndex) return;
        _sceneIndex = ReaderScenes.SelectedIndex;
        _selected = null;
        RenderAll();
        ReaderScroll.Focus();
    }

    void RenderReading(double zoom)
    {
        updatingReaderScenes = true;
        ReaderTitle.Text = _project.Title;
        ReaderScenes.ItemsSource = _project.Scenes.Select((_, i) => ScriptText.Heading(_project, i)).ToList();
        ReaderScenes.SelectedIndex = _sceneIndex;
        PreviousScene.IsEnabled = _sceneIndex > 0;
        NextScene.IsEnabled = _sceneIndex + 1 < _project.Scenes.Count;
        ReaderZoom.Content = ZoomLabel.Content;
        updatingReaderScenes = false;

        if (readerScene != ActiveScene.Id) ReaderScroll.ScrollToTop();
        readerScene = ActiveScene.Id;
        ReaderArticle.Children.Clear();
        ReaderArticle.LayoutTransform = new ScaleTransform(zoom, zoom);
        ReaderArticle.Children.Add(ReaderText($"ESCENA {_sceneIndex + 1:00}   /   {_project.Scenes.Count:00}", 12, "Accent", true));
        ReaderArticle.Children.Add(ReaderText(ScriptText.Heading(_project, _sceneIndex), 25, "Ink", true));
        foreach (var item in ScriptReading.Compose(ActiveScene, _characters))
        {
            var view = ReadingBlock(item);
            view.Margin = new Thickness(0, 24, 0, 0);
            ReaderArticle.Children.Add(view);
        }
        if (NextScene.IsEnabled)
        {
            var next = new Button { Content = "Escena siguiente   →", HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 32, 0, 0), Style = (Style)FindResource("QuietButton") };
            next.Click += ReaderNext_Click;
            ReaderArticle.Children.Add(next);
        }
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
