namespace CheatGuys.Script.Core;
public static class BlockPresentation {
 public static bool Resource(BlockKind kind)=>kind is BlockKind.Subjective or BlockKind.Hud or BlockKind.Screen or BlockKind.ObjectText;
 public static string Label(ScriptBlock b,IEnumerable<Character> cast){var name=cast.FirstOrDefault(c=>c.Id==b.CharacterId)?.Name??"PERSONAJE POR ASIGNAR";return b.Kind switch {BlockKind.Subjective=>"SUBJETIVA · "+name,BlockKind.Hud=>"HUD · AKANE",BlockKind.Screen=>"EN PANTALLA"+(b.Cue.Length>0?" · "+b.Cue:""),BlockKind.ObjectText=>"OBJETO"+(b.Cue.Length>0?" · "+b.Cue:""),BlockKind.Imported when b.ExportStyle=="Action"=>"SIN CLASIFICAR",_=>b.Kind.ToString()};}
 public static ImportAnalysis Pending(ScriptProject p,IEnumerable<Character> cast){var ids=cast.Concat(p.Characters).Select(c=>c.Id).ToHashSet();return new(p,p.Scenes.SelectMany(s=>s.Blocks.Where(b=>b.Kind==BlockKind.Imported&&b.ExportStyle=="Action"||b.Kind is BlockKind.Dialogue or BlockKind.Subjective&&(b.CharacterId==null||!ids.Contains(b.CharacterId))).Select(b=>new ImportQuestion(b.Id,"Asigna la función del texto y, cuando corresponda, su personaje.",s.Heading,b.Text))).ToList());}
}
