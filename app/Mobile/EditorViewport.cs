namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 ScrollView? editorViewport,restoredViewport;Guid? renderedScene;
 readonly Dictionary<Guid,double> sceneOffsets=[];
 readonly Dictionary<Guid,View> blockViews=[];
 LazyBlocks? editorBlocks;List<CheatGuys.Script.Core.Character> editorCast=[];
 readonly Dictionary<Guid,string> blockSigns=[];readonly Dictionary<object,double> blockHeights=[];
 (double Width,double Size,string Font) heightsFor;string renderedFrame="";Guid? drawnSelection;
 static double BlockY(View view)=>view.Parent is LazyBlocks.Batch batch?batch.Y+view.Y:view.Y;
 static void ReplaceBlock(View previous,View next){var host=(Layout)previous.Parent;host.Children[host.Children.IndexOf(previous)]=next;}
 double EstimateText(string text,double size,double width)
 {
  var line=Math.Max(10,(int)(width/(size*.6)));
  return text.Split('\n').Sum(part=>part.Length/line+1)*size*1.65;
 }
 // El bloque se busca al crearlo: el guion puede haber cambiado desde que se dibujó la escena.
 LazyBlocks.Item EditorItem(CheatGuys.Script.Core.ScriptBlock block)
 {
  var id=block.Id;var width=(Width>=700?Width-240:Width)-48;
  var estimate=blockHeights.TryGetValue(id,out var known)?known:EstimateText(block.Text,scriptSize,Math.Max(200,width))+(CanEdit?74:40)+(string.IsNullOrWhiteSpace(block.Parenthetical)?0:24);
  return new(id,()=>Scene.Blocks.FirstOrDefault(b=>b.Id==id) is {} current?blockViews[id]=EditorBlock(current,editorCast):new BoxView{HeightRequest=1,Color=Colors.Transparent},estimate);
 }
 // Lo que se ve de un bloque además del texto que se está escribiendo.
 string BlockSign(CheatGuys.Script.Core.ScriptBlock block,List<CheatGuys.Script.Core.Character> cast)
 {
  var c=cast.FirstOrDefault(c=>c.Id==block.CharacterId);var active=block.Id==selected&&CanEdit;
  return string.Join('\u001f',block.Kind,BlockLabel(block,c,cast),c?.AccentColor,block.Parenthetical,active?"*":block.Text);
 }
 string FrameSign()=>string.Join('\u001f',Doc.Title,sceneIndex,Doc.Scenes.Count,CheatGuys.Script.Core.ScriptText.Heading(Doc,sceneIndex),CanEdit,Scene.Blocks.Count==0);
 string ReadingSign(string? sceneJson=null)=>FrameSign()+$"{continuousReading}|{readerCharacter is null}|{readerCharacter}|{isolateReading}|{readerRhythm}|{(continuousReading?Doc.Revision:0)}|"+(sceneJson??System.Text.Json.JsonSerializer.Serialize(Scene))+string.Join('|',DisplayCast.Select(c=>c.Id+c.Name+c.AccentColor));
 void PermissionsChanged(){if(route=="editor"&&!reading&&workspace.Document!=null&&renderedFrame.Length>0&&renderedFrame!=FrameSign())RefreshEditor();}
 // Un cambio que no hizo el autor en esta pantalla: solo se sustituyen los bloques distintos.
 void RefreshEditor()
 {
  if(route!="editor"||workspace.Document==null)return;
  // Si otra persona movió escenas, se sigue en la misma.
  if(renderedScene is Guid shown&&Doc.Scenes.FindIndex(s=>s.Id==shown) is >=0 and var index)sceneIndex=index;
  sceneIndex=Math.Clamp(sceneIndex,0,Doc.Scenes.Count-1);
  if(reading){if(readerSceneId!=Scene.Id||readerSign!=ReadingSign())RenderReading();return;}
  void Whole(){if(IsFocusedEditor()){deferredRender=true;return;}RenderEditor();}
  if(editorBlocks is not {} host||editorFooter==null||renderedScene!=Scene.Id||Width!=renderedWidth||renderedFrame!=FrameSign()){Whole();return;}
  var cast=editorCast=DisplayCast;
  if(!drawnOrder.SequenceEqual(Scene.Blocks.Select(b=>b.Id)))
  {
   if(IsFocusedEditor()){deferredRender=true;return;}
   if(selected is Guid lost&&Scene.Blocks.All(b=>b.Id!=lost)){RenderEditor();return;}
   host.SetItems(Scene.Blocks.Select(EditorItem).ToList());drawnOrder=Scene.Blocks.Select(b=>b.Id).ToList();
   foreach(var gone in blockViews.Keys.Except(drawnOrder).ToList()){blockViews.Remove(gone);blockSigns.Remove(gone);}
  }
  var footer=false;
  foreach(var block in Scene.Blocks)
  {
   if(!blockViews.TryGetValue(block.Id,out var previous))continue;
   var active=block.Id==selected&&CanEdit;
   if(blockSigns.GetValueOrDefault(block.Id)==BlockSign(block,cast))
   {
    // Escribir sobre un texto antiguo borraría el cambio recibido.
    if(active&&activeEditor!=null&&(activeEditor.Text??"")!=block.Text){var cursor=activeEditor.CursorPosition;activeEditor.Text=block.Text;activeEditor.CursorPosition=Math.Min(cursor,block.Text.Length);}
    continue;
   }
   if(active&&IsFocusedEditor()){deferredRender=true;continue;}
   var at=active?activeEditor?.CursorPosition??0:0;
   ReplaceBlock(previous,blockViews[block.Id]=EditorBlock(block,cast));
   if(active){footer=true;if(activeEditor!=null)activeEditor.CursorPosition=Math.Min(at,activeEditor.Text?.Length??0);}
  }
  if(footer||editorReference!=null&&!IsFocusedEditor())RefreshSelectionViews(cast);
 }
 List<Guid> drawnOrder=[];
 (double Offset,Guid? Anchor,double Relative) CaptureViewport()
 {
  if(reviewAnchor is Guid target){reviewAnchor=null;return (0,target,0);}
  var offset=renderedScene is Guid id?sceneOffsets.GetValueOrDefault(id):0;
  if(editorViewport!=null&&renderedScene is Guid previous){offset=editorViewport.ScrollY;sceneOffsets[previous]=offset;}
  if(renderedScene!=Scene.Id)return (sceneOffsets.GetValueOrDefault(Scene.Id),null,0);
  // Una selección nueva se lleva a la vista; si no cambió, se conserva lo que se estaba leyendo.
  var anchor=selected!=drawnSelection?selected:editorBlocks?.FirstVisible(offset) as Guid?;
  return (offset,anchor,anchor is Guid b&&blockViews.TryGetValue(b,out var view)?BlockY(view)-offset:0);
 }
 void AttachViewport(ScrollView scroll,(double Offset,Guid? Anchor,double Relative) restore)
 {
  editorViewport=scroll;renderedScene=Scene.Id;var id=Scene.Id;bool restoring=true,scheduled=false;
  scroll.Scrolled+=(_,e)=>{if(!restoring&&ReferenceEquals(editorViewport,scroll))sceneOffsets[id]=e.ScrollY;};
  void Restore(){if(scheduled||scroll.Height<=0)return;scheduled=true;Dispatcher.Dispatch(async()=>{await Task.Delay(40);if(!ReferenceEquals(editorViewport,scroll))return;var y=restore.Anchor is Guid b&&blockViews.TryGetValue(b,out var anchor)&&anchor.Height>0?BlockY(anchor)-restore.Relative:restore.Offset;
   // Quien ya empezó a desplazarse mientras se abría manda sobre la posición guardada.
   if(y>1&&scroll.ScrollY<=1)await scroll.ScrollToAsync(0,y,false);restoring=false;restoredViewport=scroll;if(editorBlocks!=null)editorBlocks.Settled=true;sceneOffsets[id]=scroll.ScrollY;});}
  scroll.Loaded+=(_,_)=>Restore();scroll.SizeChanged+=(_,_)=>Restore();
 }
}
