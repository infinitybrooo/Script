namespace CheatGuys.Script.Core;
public static class BlockPresentation {
 public static bool Resource(BlockKind kind)=>kind is BlockKind.Subjective or BlockKind.Hud or BlockKind.Screen or BlockKind.ObjectText;
 public static string Label(ScriptBlock b,IEnumerable<Character> cast){var name=cast.FirstOrDefault(c=>c.Id==b.CharacterId)?.Name??"PERSONAJE POR ASIGNAR";return !string.IsNullOrEmpty(b.VisualHeader)?b.VisualHeader:b.Kind switch {BlockKind.Subjective=>"SUBJETIVA · "+name,BlockKind.Hud=>"HUD · AKANE",BlockKind.Screen=>"EN PANTALLA"+(b.Cue.Length>0?" · "+b.Cue:""),BlockKind.ObjectText=>"OBJETO"+(b.Cue.Length>0?" · "+b.Cue:""),BlockKind.Imported=>ImportedLabel(b)??"SIN CLASIFICAR",_=>b.Kind.ToString()};}
 public static string? ImportedLabel(ScriptBlock block)
 {
  if(block.Kind!=BlockKind.Imported||block.SourceLines is not [{ } source]||source.Text!=block.Text)return null;
  return source.Style switch
  {
   "Scene"=>"ENCABEZADO SECUNDARIO",
   "Transition"=>"TRANSICIÓN",
   "ScreenHeader"=>"INICIO DE TEXTO VISIBLE",
   "VisibleLabel"=>"ETIQUETA DE TEXTO VISIBLE",
   "VisibleText"=>"TEXTO VISIBLE",
   "ScreenEnd"=>"FIN DE TEXTO VISIBLE",
   _=>null
  };
 }
 public static ImportAnalysis Pending(ScriptProject project,IEnumerable<Character> cast)
 {
  var ids=cast.Concat(project.Characters).Select(c=>c.Id).ToHashSet();
  var titles=new List<ImportQuestion>();
  foreach(var scene in project.Scenes)
   for(int i=0;i<scene.Blocks.Count;i++)
   {
    var block=scene.Blocks[i];
    bool missingSpeaker=(block.Kind is BlockKind.Dialogue or BlockKind.Subjective)&&
        (block.CharacterId==null||!ids.Contains(block.CharacterId))&&DialoguePresentation.IncidentalName(block)==null;
    bool importedWithoutRole=block.Kind==BlockKind.Imported && ImportedLabel(block)==null;
    if(!importedWithoutRole&&!missingSpeaker)continue;
    titles.Add(new(block.Id,missingSpeaker?"Identifica quién habla o a quién pertenece la subjetiva.":"Confirma la función del texto importado.",
        scene.Heading,block.Text,i>0?scene.Blocks[i-1].Text:"",i+1<scene.Blocks.Count?scene.Blocks[i+1].Text:""));
   }
  return new(project,titles);
 }
}
