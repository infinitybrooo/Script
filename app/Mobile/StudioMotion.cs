namespace InfinityScript.Mobile;
internal static class StudioMotion
{
 internal static void Attach(VisualElement view,double rise=6,double opacity=.3,uint ms=180)
 {
  EventHandler? once=null;once=async(_,_)=>{view.Loaded-=once;try{await Task.WhenAll(view.FadeToAsync(1,ms,Easing.CubicOut),view.TranslateToAsync(0,0,ms,Easing.CubicOut));}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}finally{view.Opacity=1;view.TranslationY=0;}};
  // MAUI jumps straight to the final state if Android animations are disabled.
  view.Opacity=opacity;view.TranslationY=rise;view.Loaded+=once;
 }
}
