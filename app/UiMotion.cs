using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace CheatGuys.Script;

internal static class UiMotion
{
 internal static bool Enabled=>!App.CheckMode&&SystemParameters.ClientAreaAnimation;
 internal static void Attach(FrameworkElement view)
 {
  RoutedEventHandler? loaded=null;loaded=(_,_)=>{view.Loaded-=loaded;Enter(view);};view.Loaded+=loaded;
 }
 internal static void Enter(FrameworkElement? view)
 {
  if(view==null||!Enabled)return;
  var duration=TimeSpan.FromMilliseconds(180);var easing=new CubicEase{EasingMode=EasingMode.EaseOut};
  view.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.3,1,duration){EasingFunction=easing,FillBehavior=FillBehavior.Stop});
  // Render transforms don't remeasure text, move the caret, or change scrolling.
  if(view.RenderTransform==Transform.Identity){var move=new TranslateTransform();view.RenderTransform=move;move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(6,0,duration){EasingFunction=easing,FillBehavior=FillBehavior.Stop});}
 }
}
