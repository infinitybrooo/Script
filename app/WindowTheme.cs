using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace CheatGuys.Script;
static class WindowTheme
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(nint window,int attribute,ref int value,int size);
    // Modo verificación: nada de activación, barra de tareas ni posición visible. La app normal no se toca.
    internal static void Quiet(Window window)
    {
        if(!App.CheckMode)return;
        void Place(){window.WindowStartupLocation=WindowStartupLocation.Manual;window.Left=-32000;window.Top=-32000;}
        window.ShowActivated=false;window.ShowInTaskbar=false;Place();
        window.SourceInitialized+=(_,_)=>Place();
    }
    public static void Apply(Window window)
    {
        window.SetResourceReference(Window.BackgroundProperty,"AppBackground");
        window.SetResourceReference(Window.ForegroundProperty,"Ink");
        window.FontFamily=StudioAppearance.Font;
        window.FontSize=15;
        Quiet(window);
        var decoder=System.Windows.Media.Imaging.BitmapDecoder.Create(new Uri("pack://application:,,,/Assets/infinity-script.ico"),System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        void Icon(){var target=64*System.Windows.Media.VisualTreeHelper.GetDpi(window).DpiScaleX;window.Icon=decoder.Frames.OrderBy(f=>f.PixelWidth).FirstOrDefault(f=>f.PixelWidth>=target)??decoder.Frames.OrderByDescending(f=>f.PixelWidth).First();}
        Icon();window.DpiChanged+=(_,_)=>Icon();
        if(window is not MainWindow)window.ContentRendered+=(_,_)=>UiMotion.Enter(window.Content as FrameworkElement);
        // Per-window appearance only; never changes the user's Windows theme. Follows the studio theme live.
        void TitleBar(){var handle=new WindowInteropHelper(window).Handle;if(handle==0)return;var enabled=StudioThemeService.Palette.IsDark?1:0;_=DwmSetWindowAttribute(handle,20,ref enabled,sizeof(int));
            void SetColor(int attribute,string hex)
            {
                var color=(System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
                int rgb=color.R|(color.G<<8)|(color.B<<16);
                _=DwmSetWindowAttribute(handle,attribute,ref rgb,sizeof(int));
            }
            SetColor(35,StudioThemeService.Palette.Bar);
            SetColor(36,StudioThemeService.Palette.Ink);
        }
        window.SourceInitialized+=(_,_)=>{TitleBar();StudioThemeService.Changed+=TitleBar;};
        window.Closed+=(_,_)=>StudioThemeService.Changed-=TitleBar;
    }
}
