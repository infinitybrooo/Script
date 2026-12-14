using System.Windows;
using System.Windows.Controls;

namespace CheatGuys.Script;

public partial class MainWindow
{
    Border? startupOverlay;
    TextBlock? startupMessage;
    StudioStartupView? startupVisual;

    internal void BeginStartupScreen()
    {
        if(startupOverlay!=null)return;
        startupVisual=new StudioStartupView();
        startupMessage=startupVisual.Status;
        startupOverlay=new Border{Child=startupVisual,Background=ExteriorUi.Brush("AppBackground")};
        Panel.SetZIndex(startupOverlay,1000);
        var root=(Grid)Content;
        Grid.SetRowSpan(startupOverlay,Math.Max(1,root.RowDefinitions.Count));
        Grid.SetColumnSpan(startupOverlay,Math.Max(1,root.ColumnDefinitions.Count));
        root.Children.Add(startupOverlay);
    }
    async Task RefreshProductionAfterStartup()
    {
        try {
            await ReconcileApiProduction();
            if(!_isClosing&&HomeSurface.Visibility==Visibility.Visible&&HomeSurface.Content is StudioLibraryView library)
                library.RefreshAfterBackgroundSync();
        } catch(Exception ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
    }
    void StartupStatus(string value){if(startupMessage!=null)startupMessage.Text=value;}
    async Task EndStartupScreen()
    {
        var overlay=startupOverlay;var visual=startupVisual;
        if(overlay==null)return;
        try
        {
            if(visual!=null&&IsVisible&&!Dispatcher.HasShutdownStarted)await visual.LeaveAsync();
        }
        finally
        {
            visual?.Dispose();
            ((Grid)Content).Children.Remove(overlay);
            startupOverlay=null;startupMessage=null;startupVisual=null;
        }
    }
}
