namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 ScrollView? editorViewport;Guid? renderedScene;
 readonly Dictionary<Guid,double> sceneOffsets=[];
 readonly Dictionary<Guid,View> blockViews=[];
 (double Offset,Guid? Anchor,double Relative) CaptureViewport()
 {
  if(reviewAnchor is Guid target){reviewAnchor=null;return (0,target,0);}
  var offset=renderedScene is Guid id?sceneOffsets.GetValueOrDefault(id):0;
  if(editorViewport!=null&&renderedScene is Guid previous){offset=editorViewport.ScrollY;sceneOffsets[previous]=offset;}
  var same=renderedScene==Scene.Id;var anchor=same?selected:null;
  return (same?offset:sceneOffsets.GetValueOrDefault(Scene.Id),anchor,anchor is Guid b&&blockViews.TryGetValue(b,out var view)?view.Y-offset:0);
 }
 void AttachViewport(ScrollView scroll,(double Offset,Guid? Anchor,double Relative) restore)
 {
  editorViewport=scroll;renderedScene=Scene.Id;var id=Scene.Id;bool restoring=true,scheduled=false;
  scroll.Scrolled+=(_,e)=>{if(!restoring&&ReferenceEquals(editorViewport,scroll))sceneOffsets[id]=e.ScrollY;};
  void Restore(){if(scheduled||scroll.Height<=0)return;scheduled=true;Dispatcher.Dispatch(async()=>{await Task.Delay(40);if(!ReferenceEquals(editorViewport,scroll))return;var y=restore.Anchor is Guid b&&blockViews.TryGetValue(b,out var anchor)?anchor.Y-restore.Relative:restore.Offset;await scroll.ScrollToAsync(0,Math.Max(0,y),false);restoring=false;sceneOffsets[id]=scroll.ScrollY;});}
  scroll.Loaded+=(_,_)=>Restore();scroll.SizeChanged+=(_,_)=>Restore();
 }
}
