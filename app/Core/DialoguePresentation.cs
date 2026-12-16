using System.Text.RegularExpressions;
namespace CheatGuys.Script.Core;
public static class DialoguePresentation {
 public static VoiceMode FromCue(string? cue){var match=Regex.Match(cue??"",@"\(([^()]*)\)\s*$");var value=match.Groups[1].Value.Replace(".","").Replace(" ","").ToUpperInvariant();return value switch {"OS"=>VoiceMode.OffScreen,"VO"=>VoiceMode.VoiceOver,"TELÉFONO" or "TELEFONO" or "PHONE"=>VoiceMode.Phone,"CANTO"=>VoiceMode.Singing,"PENSAMIENTOAUDIBLE"=>VoiceMode.AudibleThought,"MENSAJEESCRITO"=>VoiceMode.Written,_=>VoiceMode.Spoken};}
 public static bool HasIncidentalId(string? id)=>id?.StartsWith("incidental:",StringComparison.OrdinalIgnoreCase)==true;
 public static string? IncidentalName(ScriptBlock block)
 {
  if(block.Kind!=BlockKind.Dialogue||block.CharacterId is not {Length:<=100} id||!Regex.IsMatch(id,@"^incidental:[a-z0-9]+(?:-[a-z0-9]+)*\z")||
     block.SpeakerCue is not {Length:<=100} cue||Regex.IsMatch(cue,@"[\u0000-\u001f\u007f-\u009f\u2028\u2029]"))return null;
  if(FromCue(cue)!=VoiceMode.Spoken)cue=Regex.Replace(cue,@"\s*\([^()]*\)\s*$","");
  return string.IsNullOrWhiteSpace(cue)?null:cue.Trim();
 }
 public static VoiceMode Effective(ScriptBlock block)=>block.Mode==VoiceMode.Spoken&&IncidentalName(block)==null?FromCue(block.SpeakerCue):block.Mode;
 public static string Label(ScriptBlock block,string name){var mode=ScriptText.ModeLabel(Effective(block));return (IncidentalName(block)??name)+(mode.Length>0?" ("+mode+")":"");}
 public static string DisplayCue(ScriptBlock block,string name)=>IncidentalName(block)!=null
  ?Label(block,name):block.SpeakerCue??name+(ScriptText.ModeLabel(block.Mode) is {Length:>0} mode?" ("+mode+")":"");
 public static void SetSpeaker(ScriptBlock block,string character){block.Mode=Effective(block);block.CharacterId=character;block.SpeakerCue=null;block.SourceLines=null;}
 public static bool SetIncidental(ScriptProject document,ScriptBlock block,string cue)
 {
  if(block.Kind!=BlockKind.Dialogue)return false;
  var candidate=new ScriptBlock{Kind=BlockKind.Dialogue,CharacterId="incidental:"+Guid.NewGuid().ToString("N"),SpeakerCue=cue};
  var name=IncidentalName(candidate);
  if(name==null)return false;
  var existing=document.Scenes.SelectMany(scene=>scene.Blocks)
   .FirstOrDefault(other=>string.Equals(IncidentalName(other),name,StringComparison.OrdinalIgnoreCase));
  block.Mode=Effective(block);
  block.CharacterId=existing?.CharacterId??candidate.CharacterId;
  block.SpeakerCue=name;
  block.SourceLines=null;
  return true;
 }
 public static void SetKind(ScriptBlock block,BlockKind kind)
 {
  if(kind!=BlockKind.Dialogue&&HasIncidentalId(block.CharacterId)){
   block.CharacterId=null;block.SpeakerCue=null;block.Mode=VoiceMode.Spoken;block.Parenthetical="";
  }
  block.Kind=kind;block.SourceLines=null;
 }
 public static void SetMode(ScriptBlock block,VoiceMode mode){block.SpeakerCue=IncidentalName(block);block.Mode=mode;block.SourceLines=null;}
}
