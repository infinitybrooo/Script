using System.Text.RegularExpressions;
namespace InfinityScript.Client;

public static class EpisodeLibrary
{
 public static IEnumerable<RemoteDocument> Order(IEnumerable<RemoteDocument> rows)=>rows.OrderBy(r=>r.Season).ThenBy(r=>r.Category is null or "Episode"?0:1).ThenBy(r=>NaturalKey(r.Episode),StringComparer.OrdinalIgnoreCase).ThenBy(r=>r.Title,StringComparer.CurrentCultureIgnoreCase).ThenBy(r=>r.Document_id,StringComparer.Ordinal);
 static string NaturalKey(string? value)=>string.IsNullOrWhiteSpace(value)?"~":Regex.Replace(value,@"\d+",m=>m.Value.TrimStart('0').PadLeft(12,'0'));
 public static string Code(RemoteDocument row)=>$"T{row.Season:00} · {Kind(row)} {Number(row)}";
 public static string Number(RemoteDocument row)=>string.IsNullOrWhiteSpace(row.Episode)?"sin número":int.TryParse(row.Episode,out var n)?n.ToString("00"):row.Episode;
 public static string Kind(RemoteDocument row)=>row.Category switch{"Minisode"=>"Mini","Special"=>"Especial","Film"=>"Película","Unnumbered"=>"Guion",_=>"Cap."};
 public static string Role(string role)=>role switch{"administrator"=>"Administrador","editor"=>"Editor","commenter"=>"Comentarista","reader"=>"Lector",_=>role};
}
