namespace CheatGuys.Script.Core;
public static class ReviewPresentation
{
 public static string Content(SyncDifference diff,bool local){
  var text=local?diff.Local:diff.Shared;var other=local?diff.Shared:diff.Local;
  if(!diff.Key.StartsWith("block:",StringComparison.Ordinal))return text;
  var lines=text.Split('\n').ToList();var otherLines=other.Split('\n');
  if(lines.Count>0&&lines[0].StartsWith("Tipo: ")&&otherLines[0]==lines[0])lines.RemoveAt(0);
  if(lines.Count>0&&lines[^1].StartsWith("Estilo de salida: ")&&otherLines[^1]==lines[^1])lines.RemoveAt(lines.Count-1);
  var index=lines.FindIndex(line=>line.StartsWith("Texto: ",StringComparison.Ordinal));if(index>=0)lines[index]=lines[index][7..];
  return string.Join("\n",lines);
 }
}
