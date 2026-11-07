using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace CheatGuys.Script;

public partial class MainWindow
{
 async Task VerifyPresentation(string folder)
 {
  Directory.CreateDirectory(folder);var checks=new List<string>();
  void Check(bool pass,string text){if(!pass)throw new IOException(text);checks.Add("PASS "+text);}
  void Capture(FrameworkElement view,string name){view.UpdateLayout();var image=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);image.Render(view);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using var f=File.Create(Path.Combine(folder,name));png.Save(f);}
  try{
   EditorSurface.Visibility=Visibility.Collapsed;HomeSurface.Visibility=Visibility.Visible;
   foreach(var width in new[]{360d,700d,1100d,1700d}){
    Width=Math.Max(960,width+80);Height=650;
    var rows=new StackPanel{Width=width,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Background=ExteriorUi.Brush("AppBackground")};
    rows.Children.Add(ExteriorUi.Text("Recientes",20));var row=new RecentDocumentRow("Título extenso de ensayo para comprobar que ningún estado de Drive se superpone al texto del guion","Temporada 1 · Capítulo 01 · Episodio con metadatos extensos y un nombre de producción largo","Confirmado en Drive por API",()=>{});rows.Children.Add(row);
    rows.Children.Add(new RecentDocumentRow("Nuevo guion","1 escena · documento reciente","En este equipo",()=>{}));HomeSurface.Content=rows;UpdateLayout();
    Rect Bounds(FrameworkElement v)=>v.TransformToVisual(row).TransformBounds(new Rect(0,0,v.ActualWidth,v.ActualHeight));
    var metadata=Bounds(row.MetadataText);var status=Bounds(row.StatusText);
    Check(row.ActualWidth>=width-1,$"recent button fills {width}px row");
    Check(width<550?status.Top>=metadata.Bottom+7:status.Left>=metadata.Right+20,$"recent metadata and Drive status do not overlap at {width}px");
    Check(row.StatusText.IsVisible&&row.StatusText.Text=="Confirmado en Drive por API","Drive status remains readable");Capture(rows,$"recent-{width:0}.png");
   }
   BeginStartupScreen();UpdateLayout();Check(startupOverlay?.IsVisible==true,"loading overlay opens inside the existing window");Capture(this,"startup-windows.png");
   Check(Application.Current.Windows.Cast<Window>().Count(w=>w.IsVisible)==1,"startup does not create a second window");
   await EndStartupScreen();Check(startupOverlay==null,"loading overlay is removed when initialization completes");
   Check(!UiMotion.Enabled,"verification mode disables animation without changing system settings");
   checks.Add("RESULT: presentation regression checks passed.");
  }catch(Exception ex){checks.Add("FAILED "+ex.Message);}
  File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
 }
}
