using System.Windows;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;
public partial class App : Application
{
    internal static bool CheckMode {get;private set;}
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CheckMode=e.Args.Any(a=>a.StartsWith("--verify-",StringComparison.Ordinal)||a is "--ui-self-test" or "--export-fixture" or "--export-project");
        DispatcherUnhandledException += (_, args) =>
        {
            StudioDialog.Show("No se pudo completar la operación. Conserva esta ventana y guarda una copia.\n\n" + args.Exception.Message, "CheatGuys Script", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        StudioThemeService.Set(StudioThemeMode.Dark, StudioTheme.DefaultAccent);
        var window = new MainWindow(e.Args);
        MainWindow = window; window.Show();
    }
}
