namespace CheatGuys.Script.Core;

public static class UsagePages
{
    public static async Task<UsageReport> ReadAll(Func<SeasonCursor?,CancellationToken,Task<UsagePage>> fetch,
        CancellationToken ct,int minGap=2)
    {
        var pages=new List<UsagePage>();
        SeasonCursor? cursor=null;
        do{
            ct.ThrowIfCancellationRequested();
            var page=await fetch(cursor,ct);
            ct.ThrowIfCancellationRequested();
            if(page.Next is {} next&&(next.DocumentOffset<=(cursor?.DocumentOffset??0)||next.DocumentOffset>=page.TotalDocuments))
                throw new IOException("La consulta no avanzó. Reinicia el informe.");
            pages.Add(page);
            cursor=page.Next;
        }while(cursor!=null);
        try{return SeasonUsage.Aggregate(pages,minGap);}
        catch(InvalidOperationException ex){throw new IOException(ex.Message,ex);}
    }

    public static string Describe(UsageReport report,Func<Guid,string?> title)=>string.Join("\n",Sections(report,title));

    public static string Count(int value,string one,string many)=>value+" "+(value==1?one:many);

    public static IReadOnlyList<string> Sections(UsageReport report,Func<Guid,string?> title)
    {
        var episodes=report.Sources.ToDictionary(e=>e.DocumentOffset,e=>e.Episode);
        var localEpisodes=report.Sources.ToDictionary(e=>e.DocumentId,e=>e.Episode);
        var names=report.Characters.ToDictionary(c=>c.Key,c=>c.Stats.Name+
            (c.Key.LocalDocument is Guid id?" (local del episodio "+localEpisodes[id]+")":""));
        var lines=new List<string>{report.Skipped.Count>0?"Informe parcial":"Estadísticas de temporada",report.Notice};
        foreach(var s in report.Skipped)
            lines.Add($"Omitido · {title(s.DocumentId)??"Guion sin título"} · {s.Describe()}");
        if(report.Sources.Count==0){lines.Add("Sin episodios disponibles para calcular estadísticas.");return lines;}
        if(report.Characters.Count==0)lines.Add("Sin personajes con diálogo.");
        var unassigned=report.UnassignedDialogs;
        if(unassigned>0)
            lines.Add((unassigned==1?"1 diálogo sin personaje asignado":$"{unassigned} diálogos sin personaje asignado")+
                ". El recuento del reparto excluye estos diálogos.");
        lines.Add(report.MinGap==1?"Reparto · Ausencias desde 1 episodio":$"Reparto · Ausencias desde {report.MinGap} episodios");
        foreach(var c in report.Characters){
            var r=c.Stats;
            var entry=new List<string>{
                $"{names[c.Key]} · {Count(c.Episodes,"episodio","episodios")} ({c.SpokenEpisodes} con voz hablada)",
                string.Join(" · ",Count(r.Spoken,"réplica hablada","réplicas habladas"),Count(r.Words,"palabra","palabras"),Count(r.Scenes,"escena hablada","escenas habladas"),
                    Count(r.Thoughts,"pensamiento","pensamientos"),Count(r.Songs,"canto","cantos"),Count(r.Written,"escrito","escritos"))};
            foreach(var gap in c.Gaps)entry.Add(gap.FirstOffset==gap.LastOffset
                ?$"Ausencia · episodio {episodes[gap.FirstOffset]}"
                :$"Ausencia · episodios {episodes[gap.FirstOffset]} a {episodes[gap.LastOffset]}");
            lines.Add(string.Join("\n",entry));
        }
        lines.Add(report.Pairs.Count==0?"Sin parejas en escenas compartidas.":"Parejas · escenas compartidas");
        foreach(var ((a,b),count) in report.Pairs)lines.Add($"{names[a]} y {names[b]} · {count}");
        lines.Add("Fuentes · "+Count(report.Sources.Count,"episodio","episodios"));
        foreach(var e in report.Sources)lines.Add($"Episodio {e.Episode} · {title(e.DocumentId)??"Sin título"}");
        return lines;
    }
}
