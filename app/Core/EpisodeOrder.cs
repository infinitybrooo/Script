using System.Text.RegularExpressions;
namespace CheatGuys.Script.Core;
public static class EpisodeOrder
{
 public static string Key(string? value)=>string.IsNullOrWhiteSpace(value)?"~":Regex.Replace(value,@"\d+",m=>m.Value.TrimStart('0').PadLeft(12,'0'));
}
