using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

internal sealed class DeliveryReviewWindow : Window
{
    internal DeliveryFinding? SelectedFinding { get; private set; }

    internal DeliveryReviewWindow(Window owner, string title, List<DeliveryFinding> findings, bool confirm, bool navigate)
    {
        Title = "Revisar entrega"; Owner = owner; Width = 650; Height = 490;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowTheme.Apply(this); ExteriorUi.Apply(this);
        var panel = new DockPanel { Margin = new Thickness(24) };
        Content = panel;
        var heading = ProductionWindow.Text(title, 23);
        DockPanel.SetDock(heading,Dock.Top); panel.Children.Add(heading);
        var message = ProductionWindow.Text(findings.Count == 0 ? "Revisión completa. El guion está listo para generar los archivos."
            : $"{findings.Count} puntos para revisar. Selecciona uno para localizarlo en el guion.", 14);
        DockPanel.SetDock(message,Dock.Top); panel.Children.Add(message);
        var list = new ListBox { ItemsSource = findings, DisplayMemberPath = nameof(DeliveryFinding.Label) };
        var actions = new WrapPanel { Margin = new Thickness(0,12,0,0) };
        DockPanel.SetDock(actions,Dock.Bottom); panel.Children.Add(actions); panel.Children.Add(list);
        void Jump() { if (list.SelectedItem is DeliveryFinding f) { SelectedFinding = f; DialogResult = false; } }
        if (navigate && findings.Count > 0) {
            var jump = new Button {Content="Ir al texto", IsEnabled=false};
            list.SelectionChanged += (_,_) => jump.IsEnabled = list.SelectedItem != null;
            jump.Click += (_,_) => Jump(); list.MouseDoubleClick += (_,_) => Jump(); actions.Children.Add(jump);
        }
        if (confirm && !findings.Any(f=>f.BlocksExport)) {
            var accept=new Button {Content=findings.Count==0?"Continuar":"Confirmar pendientes intencionales y continuar"};
            accept.Click+=(_,_)=>DialogResult=true; actions.Children.Add(accept);
        }
        actions.Children.Add(new Button {Content="Cerrar",IsCancel=true});
    }

    internal static async Task<bool> Confirm(Window owner,IWorkflowService service,WorkflowChapter chapter,WorkflowSnapshot basis,CancellationToken ct=default)
    {
        var source=await service.ReviewDelivery(chapter.ProjectId,chapter.DocumentId,ct);
        var main=Application.Current.MainWindow as MainWindow;
        var dialog=new DeliveryReviewWindow(owner,chapter.Title,source.Check(basis),true,main!=null);
        var accepted=dialog.ShowDialog()==true;
        if (main!=null && dialog.SelectedFinding is {} finding) await main.OpenWorkflowChapterForReview(chapter,finding);
        return accepted;
    }
}

public partial class MainWindow
{
    void ShowDeliveryReview()
    {
        var dialog=new DeliveryReviewWindow(this,_project.Title,DeliveryReview.Check(_project),false,true);
        dialog.ShowDialog();
        if(dialog.SelectedFinding is {} finding) GoToDeliveryFinding(finding);
    }

    void GoToDeliveryFinding(DeliveryFinding finding)
    {
        if(finding.Scene < 0){ ShowMetadata(); return; }
        int scene=_project.Scenes.FindIndex(s=>s.Id==finding.SceneId);
        if(scene<0 || (finding.Block is Guid id && !_project.Scenes[scene].Blocks.Any(b=>b.Id==id))){
            Error("Ese texto cambió. Vuelve a revisar la entrega."); return;
        }
        _sceneIndex=scene; _selected=finding.Block??_project.Scenes[scene].Blocks.FirstOrDefault()?.Id;
        SetWorkspace("script"); RenderAll();
        if(_selected is Guid block) FocusContinuous(block);
    }
}
