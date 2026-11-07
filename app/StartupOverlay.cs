using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
namespace CheatGuys.Script;

public partial class MainWindow
{
 Border? startupOverlay;TextBlock? startupMessage;
 internal void BeginStartupScreen()
 {
  if(startupOverlay!=null)return;
  var stack=new StackPanel{Width=360,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  stack.Children.Add(new Image{Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/infinity-logo.png")),Width=224,Height=126,Stretch=Stretch.Uniform});var title=ExteriorUi.Text("Infinity Script",29);title.TextAlignment=TextAlignment.Center;title.Margin=new Thickness(0,24,0,6);stack.Children.Add(title);
  var studio=ExteriorUi.Text("INFINITY BROTHERS STUDIOS",10,true);studio.TextAlignment=TextAlignment.Center;stack.Children.Add(studio);
  var progress=new ProgressBar{IsIndeterminate=UiMotion.Enabled,Height=3,Margin=new Thickness(48,30,48,18),Foreground=ExteriorUi.Brush("Accent"),Background=ExteriorUi.Brush("Selected"),Visibility=UiMotion.Enabled?Visibility.Visible:Visibility.Collapsed};stack.Children.Add(progress);
  startupMessage=ExteriorUi.Text("Preparando tu espacio de escritura…",13,true);startupMessage.TextAlignment=TextAlignment.Center;stack.Children.Add(startupMessage);
  startupOverlay=new Border{Background=ExteriorUi.Brush("AppBackground"),Child=stack};Panel.SetZIndex(startupOverlay,1000);
  var root=(Grid)Content;Grid.SetRowSpan(startupOverlay,Math.Max(1,root.RowDefinitions.Count));Grid.SetColumnSpan(startupOverlay,Math.Max(1,root.ColumnDefinitions.Count));root.Children.Add(startupOverlay);
 }
 void StartupStatus(string value){if(startupMessage!=null)startupMessage.Text=value;}
 async Task EndStartupScreen()
 {
  var overlay=startupOverlay;if(overlay==null)return;
  if(UiMotion.Enabled&&IsVisible&&!Dispatcher.HasShutdownStarted){var done=new TaskCompletionSource();var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(180));fade.Completed+=(_,_)=>done.TrySetResult();overlay.BeginAnimation(OpacityProperty,fade);await done.Task;}
  ((Grid)Content).Children.Remove(overlay);startupOverlay=null;startupMessage=null;
 }
}
