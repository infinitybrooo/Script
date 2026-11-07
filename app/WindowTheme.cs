using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace CheatGuys.Script;
static class WindowTheme
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(nint window,int attribute,ref int value,int size);
    public static void Apply(Window window)
    {
        window.SetResourceReference(Window.BackgroundProperty,"AppBackground");
        window.SetResourceReference(Window.ForegroundProperty,"Ink");
        window.FontFamily=new System.Windows.Media.FontFamily("Segoe UI");
        window.FontSize=14;
        if(App.CheckMode)window.ShowActivated=false;
        var decoder=System.Windows.Media.Imaging.BitmapDecoder.Create(new Uri("pack://application:,,,/Assets/infinity-script.ico"),System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        void Icon(){var target=64*System.Windows.Media.VisualTreeHelper.GetDpi(window).DpiScaleX;window.Icon=decoder.Frames.OrderBy(f=>f.PixelWidth).FirstOrDefault(f=>f.PixelWidth>=target)??decoder.Frames.OrderByDescending(f=>f.PixelWidth).First();}
        Icon();window.DpiChanged+=(_,_)=>Icon();
        if(window is not MainWindow)window.ContentRendered+=(_,_)=>UiMotion.Enter(window.Content as FrameworkElement);
        window.SourceInitialized+=(_,_)=>
    {
        // Per-window appearance only; never changes the user's Windows theme.
        var enabled=1;
        _=DwmSetWindowAttribute(new WindowInteropHelper(window).Handle,20,ref enabled,sizeof(int));
    };
    }
}
