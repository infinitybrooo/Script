using System.Text.RegularExpressions;
namespace CheatGuys.Script.Core;
public sealed record ClassificationHint(int? Season,string Episode,ScriptCategory? Category,string Evidence);
public static class ClassificationHints
{
    // Folder/name hints are suggestions only; project membership always comes from explicit selection.
    public static ClassificationHint Analyze(string source,ScriptProject document)
    {
        int? season=document.Identity?.Season;string episode=document.Identity?.Episode??"";ScriptCategory? category=document.Identity?.Category;
        if(document.Identity==null){season=document.Season;episode=document.Episode;}
        var seasons=Regex.Matches(source,@"(?:temporada|season|\bT)[ _-]*(\d{1,2})\b",RegexOptions.IgnoreCase).Select(m=>int.Parse(m.Groups[1].Value)).Where(n=>n>0).Distinct().ToList();
        var episodes=Regex.Matches(source,@"(?:episodio|episode|cap[ií]tulo|\bE)[ _-]*(\d+)\b",RegexOptions.IgnoreCase).Select(m=>m.Groups[1].Value).Distinct().ToList();
        if(season==null&&seasons.Count==1)season=seasons[0];if(episode.Length==0&&episodes.Count==1)episode=episodes[0];
        if(Regex.IsMatch(source,"minisodio|mini[ _-]?episode",RegexOptions.IgnoreCase))category=ScriptCategory.Minisode;
        else if(Regex.IsMatch(source,"especial|special",RegexOptions.IgnoreCase))category=ScriptCategory.Special;
        var evidence=seasons.Count>1||episodes.Count>1?"La ruta contiene indicios contradictorios; confirma manualmente.":"Sugerencias de metadatos y ruta; requieren confirmación. El contenido del guion y los encabezados se revisan en el editor.";
        return new(season,episode,category,evidence);
    }
}
