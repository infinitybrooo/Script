using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CheatGuys.Script;

public partial class MainWindow
{
    async Task VerifyBrandStartup(string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool ok,string text){if(!ok)throw new IOException(text);checks.Add("PASS "+text);}
        async Task Frame(){UpdateLayout();await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);}
        void Capture(string file)
        {
            ShellRoot.UpdateLayout();var bitmap=new RenderTargetBitmap((int)ShellRoot.ActualWidth,(int)ShellRoot.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(ShellRoot);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(Path.Combine(folder,file));encoder.Save(output);
        }
        StudioStartupView? view=null;
        try
        {
            Width=1280;Height=820;HomeSurface.Visibility=Visibility.Visible;EditorSurface.Visibility=Visibility.Collapsed;var baselineLayers=ShellRoot.Children.Count;
            var destination=new Grid{Background=ExteriorUi.Brush("AppBackground")};
            var text=ExteriorUi.Text("Tu estudio de historias",30);text.HorizontalAlignment=HorizontalAlignment.Center;text.VerticalAlignment=VerticalAlignment.Center;destination.Children.Add(text);HomeSurface.Content=destination;
            var staticView=new StudioStartupView(false);ShellRoot.Children.Add(staticView);await Frame();
            Check(staticView.Logo.Opacity==1&&staticView.ActiveStoryboards==0,"Reduced motion shows the complete brand without animation");staticView.Status.Text="Abriendo tu biblioteca y borradores…";await Frame();Check(staticView.Progress=="3 de 3","Reduced motion keeps the counter in step with the phase");Capture("inicio-reducido-windows.png");
            await staticView.LeaveAsync();staticView.Dispose();ShellRoot.Children.Remove(staticView);
            Check(staticView.IsDisposed,"Reduced-motion view disposes without waiting for a timer");
            view=new StudioStartupView(true);Panel.SetZIndex(view,1000);ShellRoot.Children.Add(view);await Frame();
            Check(Application.Current.Windows.Cast<Window>().Count(w=>w.IsVisible)==1,"Brand entrance uses the existing window");
            var samples=new List<object>();var timer=System.Diagnostics.Stopwatch.StartNew();
            var faded=false;
            for(var i=0;i<22;i++)
            {
                await Task.Delay(60);await Frame();samples.Add(new{Milliseconds=timer.ElapsedMilliseconds,LogoOpacity=view.Logo.Opacity,ClipWidth=(view.Logo.Clip as RectangleGeometry)?.Rect.Width});
                if(view.Logo.Opacity>0&&view.Logo.Opacity<.98)faded=true;
                Capture($"brand-{i:00}.png");
            }
            Check(faded,"Native frames include intermediate logo opacity");
            await view.EntranceCompleted.WaitAsync(TimeSpan.FromSeconds(3));
            Check(view.Logo.Opacity>.99&&(view.Logo.Clip as RectangleGeometry)?.Rect.Width>=283,"Entrance resolves at a fully revealed logo with an open clip");
            view.Status.Text="Recuperando tu cuenta…";await Frame();Check(view.Progress=="2 de 3","Setting the account phase text shows 2 de 3");view.Status.Text="Abriendo tu biblioteca y borradores…";await Frame();Check(view.Progress=="3 de 3","Setting the library phase text shows 3 de 3");Capture("inicio-windows.png");
            Check(view.Status.Text.Contains("biblioteca"),"Loading message reflects the actual startup stage");
            var exit=view.LeaveAsync();await Task.Delay(100);await Frame();Capture("salida-windows.png");await exit.WaitAsync(TimeSpan.FromSeconds(2));
            Check(view.Opacity<.01,"Exit completes before the overlay is removed");
            view.Dispose();ShellRoot.Children.Remove(view);await Task.Delay(40);await Frame();
            Check(view.ActiveStoryboards==0&&view.IsDisposed&&!view.Logo.HasAnimatedProperties&&!view.Logo.RenderTransform.HasAnimatedProperties,"All entrance and ambient clocks are removed after startup");
            await Frame();Check(ShellRoot.Children.Count==baselineLayers,"Startup does not leave an invisible input-blocking layer");
            Capture("destino-windows.png");
            File.WriteAllText(Path.Combine(folder,"animation-samples.json"),JsonSerializer.Serialize(samples,new JsonSerializerOptions{WriteIndented=true}));
            for(var i=0;i<3;i++){var probe=new StudioStartupView(true);ShellRoot.Children.Add(probe);await Frame();probe.Dispose();ShellRoot.Children.Remove(probe);Check(probe.ActiveStoryboards==0,"Closing an unfinished entrance releases its clocks");}
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        finally{view?.Dispose();if(view!=null)ShellRoot.Children.Remove(view);foreach(var session in _sessions)session.Dirty=false;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}

