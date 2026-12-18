namespace CheatGuys.Script.Core;

public sealed record SeasonCursor(int DocumentOffset,int MatchOffset);
public sealed record SeasonHit(Guid DocumentId,int Season,string Episode,string Title,string SceneId,string BlockId,
    string Anchor,string? Speaker,string Text,string? Modality)
{
    public string Caption=>$"T{Season:00} · {Episode} · {Title} · {Anchor}";
    public string Line=>string.IsNullOrWhiteSpace(Speaker)?Text:$"{Speaker}: {Text}";
}
public sealed record SkippedDocument(Guid DocumentId,string Reason)
{
    public string Describe()=>Reason switch{
        "document_too_large"=>"El guion es demasiado grande para buscar en él.",
        "document_missing" or "drive_missing"=>"Falta la copia del guion en Drive.",
        "hash_mismatch" or "document_changed"=>"La copia de Drive cambió durante la búsqueda.",
        "document_download_failed"=>"No se pudo descargar el guion de Drive; vuelve a intentarlo.",
        _=>"No se pudo leer este guion ("+Reason+")."};
}
public sealed record SeasonPage(List<SeasonHit> Hits,List<SkippedDocument> Skipped,SeasonCursor? Next);

// One season-wide search or character continuity request (same arguments as the MCP tools, by character ID);
// each page resends the server cursor unchanged.
public sealed record SeasonQuery(string Mode,string? Query,string? CharacterId,int Season,int? ThroughEpisode)
{
    public static SeasonQuery Search(string query,int season,string? characterId=null)=>string.IsNullOrWhiteSpace(query)
        ?throw new ArgumentException("Escribe qué buscar."):new("search",query.Trim(),string.IsNullOrWhiteSpace(characterId)?null:characterId,season,null);
    public static SeasonQuery Continuity(string characterId,int season,int throughEpisode)=>string.IsNullOrWhiteSpace(characterId)
        ?throw new ArgumentException("Elige un personaje."):new("continuity",null,characterId,season,throughEpisode);
    public object Body(SeasonCursor? cursor)=>new{mode=Mode,query=Query,characterId=CharacterId,season=Season,throughEpisode=ThroughEpisode,cursor};
}
