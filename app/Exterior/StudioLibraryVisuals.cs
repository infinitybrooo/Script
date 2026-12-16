using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Symbol = Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

internal sealed partial class StudioLibraryView
{
    UIElement LibraryOverview(IReadOnlyList<StudioProject> projects)
    {
        var metrics = new Grid { Margin = new Thickness(0, 3, 0, 22) };
        for (var i = 0; i < 3; i++) metrics.ColumnDefinitions.Add(new());
        var values = new[] { (projects.Count.ToString(), "PRODUCCIONES", Symbol.Board24), (projects.Sum(p => p.Documents.Count).ToString(), "GUIONES EN BIBLIOTECA", Symbol.Document24), (projects.Sum(p => p.Characters.Count(CharacterHierarchy.HasDossier)).ToString(), "PERSONAJES", Symbol.People24) };
        for (var i = 0; i < values.Length; i++)
        {
            var (number, caption, symbol) = values[i];
            var row = new DockPanel { Margin = new Thickness(0, 0, 12, 0) };
            var tile = StudioAppearance.IconTile(Icon(symbol, 21)); tile.Margin = new Thickness(0, 0, 12, 0); DockPanel.SetDock(tile, Dock.Left); row.Children.Add(tile);
            var labels = new StackPanel(); labels.Children.Add(Text(number, 26)); labels.Children.Add(Text(caption, 9, true)); row.Children.Add(labels);
            Grid.SetColumn(row, i); metrics.Children.Add(row);
        }
        return metrics;
    }

    Border ProductionCard(StudioProject project, bool featured)
    {
        var frame = new Grid();
        frame.ColumnDefinitions.Add(new() { Width = new GridLength(featured ? 148 : 82) });
        frame.ColumnDefinitions.Add(new());
        var cover = new Border { Background = StudioAppearance.Surface("#473457", "#1D3549"), CornerRadius = new CornerRadius(16, 0, 0, 16), MinHeight = featured ? 226 : 220, ClipToBounds = true };
        if (DecodeCover(project.CoverImageBase64) is { } image) cover.Child = new Image { Source = image, Stretch = Stretch.UniformToFill };
        else
        {
            var placeholder = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var tile = StudioAppearance.IconTile(ProductionIcon(34), 68); tile.HorizontalAlignment = HorizontalAlignment.Center; placeholder.Children.Add(tile);
            var caption = Text("SIN CARÁTULA", 8, true); caption.Margin = new Thickness(0, 18, 0, 0); caption.HorizontalAlignment = HorizontalAlignment.Center; placeholder.Children.Add(caption); cover.Child = placeholder;
        }
        frame.Children.Add(cover);
        var content = new StackPanel { Margin = new Thickness(featured ? 26 : 18, 20, 22, 16) }; Grid.SetColumn(content, 1); frame.Children.Add(content);
        var header = new DockPanel();
        var more = Button("", Symbol.MoreHorizontal24, () => ProjectMenu(project)); more.Padding = new Thickness(8); more.MinHeight = 32; more.Background = Brushes.Transparent; more.BorderBrush = Brushes.Transparent;
        AutomationProperties.SetName(more, "Opciones de " + project.Name); DockPanel.SetDock(more, Dock.Right); header.Children.Add(more);
        var pills = new WrapPanel(); pills.Children.Add(StudioAppearance.Pill(project.DriveFolderId == null ? "PRODUCCIÓN LOCAL" : "ESTUDIO", "#CDB6F4")); header.Children.Add(pills); content.Children.Add(header);
        var title = Text(project.Name, featured ? 24 : 20); title.ToolTip = project.Name; title.Margin = new Thickness(0, 9, 0, 10); content.Children.Add(title);
        Label(content, $"{project.DocumentCountLabel}   /   {project.Characters.Count(CharacterHierarchy.HasDossier)} personajes", 12, true);
        var status = Text(project.CoverPending || project.CharacterImagesPending.Count > 0 ? "Imágenes pendientes de sincronizar" : project.DriveFolderId != null ? "Drive del estudio vinculado · consulta el guardado por guion" : "Archivos de esta producción en el equipo", 11, true);
        status.Margin = new Thickness(0, 2, 0, 17); content.Children.Add(status);
        var actions = new WrapPanel(); content.Children.Add(actions);
        actions.Children.Add(Button("Guiones", Symbol.Document24, () => { _state.Tab = "Guiones"; Library(project.ProjectId); }, true));
        actions.Children.Add(Button("Personajes", Symbol.People24, () => { _state.Tab = "Personajes"; Library(project.ProjectId); }));
        actions.Children.Add(Button("Apoyo", Symbol.BookOpen24, () => { _state.Tab = "Material de apoyo"; Library(project.ProjectId); }));
        var result = Card(frame); result.Padding = new Thickness(0); return result;
    }
}
