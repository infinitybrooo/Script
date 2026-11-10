using System.Text.RegularExpressions;
namespace CheatGuys.Script.Core;
public static class DialoguePresentation {
 public static VoiceMode FromCue(string? cue){var match=Regex.Match(cue??"",@"\(([^()]*)\)\s*$");var value=match.Groups[1].Value.Replace(".","").Replace(" ","").ToUpperInvariant();return value switch {"OS"=>VoiceMode.OffScreen,"VO"=>VoiceMode.VoiceOver,"TELÉFONO" or "TELEFONO" or "PHONE"=>VoiceMode.Phone,"CANTO"=>VoiceMode.Singing,"PENSAMIENTOAUDIBLE"=>VoiceMode.AudibleThought,"MENSAJEESCRITO"=>VoiceMode.Written,_=>VoiceMode.Spoken};}
 public static VoiceMode Effective(ScriptBlock block)=>block.Mode==VoiceMode.Spoken?FromCue(block.SpeakerCue):block.Mode;
 public static string Label(ScriptBlock block,string name){var mode=ScriptText.ModeLabel(Effective(block));return name+(mode.Length>0?" ("+mode+")":"");}
 public static void SetSpeaker(ScriptBlock block,string character){block.Mode=Effective(block);block.CharacterId=character;block.SpeakerCue=null;block.SourceLines=null;}
 public static void SetMode(ScriptBlock block,VoiceMode mode){block.Mode=mode;block.SpeakerCue=null;block.SourceLines=null;}
}
