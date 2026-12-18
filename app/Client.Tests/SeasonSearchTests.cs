using System.Text.Json;
using CheatGuys.Script.Core;

static class SeasonSearchTests
{
    public static void Run(Action<bool,string> check)
    {
        var web=new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var doc=Guid.NewGuid();var missing=Guid.NewGuid();
        var json=JsonSerializer.Serialize(new{hits=new[]{new{documentId=doc,season=2,episode="5",title="Ensayo",sceneId="s1",blockId="b1",anchor="3 · INT. CASA",speaker="Ana",text="Hola",modality="spoken"}},
            skipped=new[]{new{documentId=missing,reason="document_too_large"}},next=new{documentOffset=3,matchOffset=0}});
        var page=JsonSerializer.Deserialize<SeasonPage>(json,web)!;
        check(page.Hits.Single().Speaker=="Ana"&&page.Skipped.Single().DocumentId==missing&&page.Next==new SeasonCursor(3,0),"Season page decodes hits, skipped episodes and the next cursor");
        check(page.Skipped.Single().Describe().Contains("demasiado grande"),"Skipped episodes explain why in Spanish");
        check(new SkippedDocument(doc,"document_download_failed").Describe().Contains("descargar"),"A failed Drive download is explained as retryable");
        var query=SeasonQuery.Search("hola",2,"char-ana");
        var body=JsonSerializer.SerializeToElement(query.Body(page.Next),web);
        check(body.GetProperty("mode").GetString()=="search"&&body.GetProperty("query").GetString()=="hola"&&body.GetProperty("season").GetInt32()==2&&body.GetProperty("characterId").GetString()=="char-ana"&&
            body.GetProperty("cursor").GetProperty("documentOffset").GetInt32()==3,"The next page resends the server cursor unchanged");
        // Exactly what both apps put on the wire: JsonContent keeps nulls, and the studio rejects a null filter.
        var first=JsonSerializer.SerializeToElement(SeasonQuery.Search("hola",2).Body(null),web);
        check(first.EnumerateObject().Select(p=>p.Name).Order().SequenceEqual(["mode","query","season"]),"A plain text search sends only the filters it has");
        check(new SkippedDocument(doc,"document_invalid").Describe().Contains("dañada")&&new SkippedDocument(doc,"document_busy").Describe().Contains("renumeración"),"Unreadable and busy episodes have their own explanation");
        var continuity=JsonSerializer.SerializeToElement(SeasonQuery.Continuity("char-ana",2,5).Body(null),web);
        check(continuity.GetProperty("mode").GetString()=="continuity"&&continuity.GetProperty("characterId").GetString()=="char-ana"&&continuity.GetProperty("throughEpisode").GetInt32()==5,"Continuity asks for a character through an episode");
        var refused=false;try{SeasonQuery.Continuity(" ",2,5);}catch(ArgumentException){refused=true;}
        check(refused,"Continuity requires a character");
    }
}
