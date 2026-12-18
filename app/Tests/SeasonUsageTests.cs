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
        var unnamed=new UsageRow("","Sin asignar",1,2,1,1,1,1);
        var mixed=SeasonUsage.Aggregate([new(3,[Episode(0,b with{Name="Bea",Spoken=6},a,unnamed,
            a with{Id="C",Name="Ciro",Spoken=4}),Episode(1,a),Episode(2,unnamed with{Id=" "})],[],null)],1);
        var tied=SeasonUsage.Aggregate([new(1,[Episode(0,a with{Name="Nube"},a with{Id="x",Name="ÑU"})],[],null)]);
        check(tied.Characters[0].Stats.Name=="ÑU","ÑU antes de Nube");
        var sections=UsagePages.Sections(mixed,_=>null);
        check(mixed.Characters.Select(c=>c.Stats.Name).SequenceEqual(["Ana","Bea","Ciro"]),"Reparto ordenado por voz y nombre");
        check(sections.Any(s=>s.Contains("Ausencia · episodio 3")&&!s.Contains("3 a 3")),"Una ausencia de un episodio usa singular");
        check(sections.Any(s=>s.Contains("8 diálogos sin personaje asignado")),"Aviso de diálogos sin personaje de todas las modalidades");
        check(sections.Count(s=>s.Contains("réplicas habladas"))==3,"Un elemento por personaje");
        var single=UsagePages.Sections(SeasonUsage.Aggregate([new(1,[Episode(0,new UsageRow("U","Uno",1,1,1,1,1,1))],[],null)]),_=>null);
        check(single.Any(s=>s.StartsWith("Uno · 1 episodio (1 con voz hablada)")&&s.EndsWith("1 réplica hablada · 1 palabra · 1 escena hablada · 1 pensamiento · 1 canto · 1 escrito"))&&single.Contains("Fuentes · 1 episodio"),"Las cifras de una unidad usan singular");
        foreach(var conflict in new[]{last with {TotalDocuments=6},last with {Episodes=[four with {Fingerprint="otro"},five]},
            last with {Episodes=[four with {DocumentOffset=4},five]}})
        {
            try { SeasonUsage.Aggregate([first,last,conflict]);check(false,"Debía pedir reinicio"); }
            catch(InvalidOperationException){check(true,"Reiniciar por conflicto");}
        }
    }
}
