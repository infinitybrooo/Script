namespace InfinityScript.Mobile;
internal static class StudioMotion
{
 internal static void Attach(VisualElement view)
 {
  EventHandler? once=null;once=async(_,_)=>{view.Loaded-=once;try{await Task.WhenAll(view.FadeToAsync(1,180,Easing.CubicOut),view.TranslateToAsync(0,0,180,Easing.CubicOut));}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}finally{view.Opacity=1;view.TranslationY=0;}};
  // MAUI jumps straight to the final state if Android animations are disabled.
  view.Opacity=.3;view.TranslationY=6;view.Loaded+=once;
 }
}
