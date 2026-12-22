using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace CheatGuys.Script;

public partial class MainWindow
{
    Border? startupOverlay;
    StudioStartupView? startupVisual;

    internal void BeginStartupScreen()
    {
        if(startupOverlay!=null)return;
        // The saved appearance is applied before the first frame so the start screen never flashes the wrong theme.
        try
        {
            if(File.Exists(PreferencesPath)&&System.Text.Json.JsonSerializer.Deserialize<DesktopPreferences>(File.ReadAllText(PreferencesPath)) is {} saved)
                StudioThemeService.Set(StudioThemeService.ParseMode(saved.Theme),StudioThemeService.ParseAccent(saved.Accent));
        }
        catch(Exception ex)when(ex is IOException or System.Text.Json.JsonException or UnauthorizedAccessException){ }
        StudioStartupView.Palette=StudioThemeService.Palette;
        startupVisual=new StudioStartupView();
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
    void StartupStatus(string value)=>startupVisual?.SetStatus(value);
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
            startupOverlay=null;startupVisual=null;
        }
    }
}
