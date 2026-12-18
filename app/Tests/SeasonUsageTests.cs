using CheatGuys.Script.Core;
using System.Text.Json;

static class SeasonUsageTests
{
    public static void Run(Action<bool,string> check)
    {
        var a=JsonSerializer.Deserialize<UsageRow>("""{"characterId":"A","name":"Ana","spoken":3,"words":4,"scenes":2}""",JsonSerializerOptions.Web)!;
        var b=a with { Id="B" };
        EpisodeUsage Episode(int i,params UsageRow[] rows)=>new(i,Guid.NewGuid(),1,(i+1).ToString(),"hash",rows,[]);
        var one=Episode(0,a,b) with { SceneSpeakers=[new("x",["A","B","A"]),new("y",["B","A"])] };
        var two=Episode(1,new UsageRow("A","Ana",0,0,0,0,0,1));
        var four=Episode(3,b);
        var five=Episode(4,b);
        var first=new UsagePage(5,[one,two],[new(Guid.NewGuid(),"document_missing")],new(3,0));
        var last=new UsagePage(5,[four,five],[],null);
        var report=SeasonUsage.Aggregate([last,first,first]);
        var ana=report.Characters.Single(c=>c.Stats.Id=="A");
        check(ana.Episodes==2&&ana.SpokenEpisodes==1&&ana.Stats==new CharacterStats("A","Ana",3,4,2,0,0,1),"Presencia y voz por ID");
        check(ana.Gaps.Single()==new UsageGap(3,4)&&report.Skipped.Count==1,"Omisión al final de página");
        check(report.Pairs.Single().Value==2,"Una pareja por escena");
        check(SeasonUsage.Aggregate([first,last],3).Characters.All(c=>c.Gaps.Count==0),"Umbral configurable");
        check(SeasonUsage.Aggregate([new(0,[],[],null)]).Characters.Count==0,"Temporada vacía");
        var other=two with {Rows=[a,b],SceneSpeakers=one.SceneSpeakers};
        check(SeasonUsage.Aggregate([first with {Episodes=[one,other]},last]).Pairs.Single().Value==4,"Escenas por documento");
        var local=a with {LocalOnly=true};
        check(SeasonUsage.Aggregate([new(2,[Episode(0,local),Episode(1,local)],[],null)]).Characters.Count==2,"Incidentales locales");
        foreach(var conflict in new[]{last with {TotalDocuments=6},last with {Episodes=[four with {Fingerprint="otro"},five]},
            last with {Episodes=[four with {DocumentOffset=4},five]}})
        {
            try { SeasonUsage.Aggregate([first,last,conflict]);check(false,"Debía pedir reinicio"); }
            catch(InvalidOperationException){check(true,"Reiniciar por conflicto");}
        }
    }
}
