using System.Diagnostics;
using System.Text.Json;
using CheatGuys.Script.Core;

// M2-W: measures the pure logic behind the per-keystroke search of Producción (W-11) and the library (W-24)
// with 1,000 synthetic items. The WPF card construction and layout cannot be measured from a console project
// without opening the application, so they are NOT covered here.
static class SearchPerformanceTests
{
    const double ThresholdMs=100;
    static (double Median,double P95) Measure(Action action,int runs=20)
    {
        action();// warm-up
        var times=new List<double>();
        for(var i=0;i<runs;i++){var watch=Stopwatch.StartNew();action();watch.Stop();times.Add(watch.Elapsed.TotalMilliseconds);}
        times.Sort();return (times[runs/2],times[(int)Math.Ceiling(runs*.95)-1]);
    }

    public static void Run(Action<bool,string> check)
    {
        // W-11: same predicate and ordering as ProductionWindow.Matches/Render, over 1,000 chapters in 5 productions.
        var chapters=Enumerable.Range(0,1000).Select(i=>new WorkflowChapter($"p{i%5}",$"Producción {i%5}",$"d{i}",$"Capítulo sintético {i}",1+i%4,(i%40+1).ToString("00"),
            new[]{"draft","review","preliminary","final"}[i%4],1,1,"h",[])).ToList();
        foreach(var term in new[]{"","c","capítulo 7","T3","zzz"})
        {
            var (median,p95)=Measure(()=>{
                var shown=chapters.Where(c=>(c.Title+" "+c.ProjectName+" "+c.Episode+" T"+c.Season).Contains(term,StringComparison.CurrentCultureIgnoreCase))
                    .GroupBy(c=>c.ProjectId).OrderBy(g=>g.First().ProjectName)
                    .Select(g=>g.OrderBy(c=>c.Season).ThenBy(c=>int.TryParse(c.Episode,out var n)?n:int.MaxValue).ThenBy(c=>c.Title).ToList()).ToList();
                GC.KeepAlive(shown);
            });
            Console.WriteLine($"PERF producción 1000 capítulos, filtro «{term}»: mediana {median:F2} ms, p95 {p95:F2} ms");
            check(p95<ThresholdMs,$"Filtrar 1.000 capítulos de Producción tarda menos de {ThresholdMs} ms (p95 {p95:F2})");
        }

        // W-24: library list for a 1,000-script production (same predicate and ordering as NightLibrary.Filter).
        var project=new StudioProject{Name="Sintética"};
        project.Documents=Enumerable.Range(0,1000).Select(i=>new CatalogDocument{DocumentId=Guid.NewGuid(),ProjectId=project.ProjectId,Season=1+i%4,Episode=(i%250+1).ToString(),Title=$"Guion sintético {i}",
            Location=$"C:\\ensayo\\{i}.cgs.json"}).ToList();
        foreach(var term in new[]{"","guion","12","zzz"})
        {
            var (median,p95)=Measure(()=>{
                var shown=project.Documents.Where(d=>d.Season==2&&(d.Title+" "+d.Episode).Contains(term,StringComparison.CurrentCultureIgnoreCase))
                    .OrderBy(d=>EpisodeOrder.Key(d.Episode),StringComparer.OrdinalIgnoreCase).ThenBy(d=>d.Title).ToList();
                GC.KeepAlive(shown);
            });
            Console.WriteLine($"PERF biblioteca 1000 guiones, filtro «{term}»: mediana {median:F2} ms, p95 {p95:F2} ms");
            check(p95<ThresholdMs,$"Filtrar 1.000 guiones de la biblioteca tarda menos de {ThresholdMs} ms (p95 {p95:F2})");
        }

        // W-24: the project search re-reads and deserializes the whole catalog on each keystroke (StudioCatalog.Read).
        var root=Path.Combine(Path.GetTempPath(),"cgs-perf-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var projects=Enumerable.Range(0,10).Select(p=>{var x=new StudioProject{Name="Producción "+p};
                x.Documents=Enumerable.Range(0,100).Select(i=>new CatalogDocument{DocumentId=Guid.NewGuid(),ProjectId=x.ProjectId,Season=1+i%4,Episode=(i+1).ToString(),Title=$"Guion {p}-{i}",Location=$"C:\\ensayo\\{p}\\{i}.cgs.json"}).ToList();return x;}).ToList();
            File.WriteAllText(Path.Combine(root,"studio-catalog.json"),JsonSerializer.Serialize(projects,ProjectCodec.Options));
            var catalog=new StudioCatalog(root);
            var (median,p95)=Measure(()=>GC.KeepAlive(catalog.Read()));
            Console.WriteLine($"PERF catálogo 10 producciones x 100 guiones (1000), lectura completa: mediana {median:F2} ms, p95 {p95:F2} ms");
            check(p95<ThresholdMs,$"Leer un catálogo de 1.000 guiones tarda menos de {ThresholdMs} ms (p95 {p95:F2})");
        }
        finally{Directory.Delete(root,true);}
    }
}
