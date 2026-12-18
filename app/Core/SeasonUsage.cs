using System.Text.Json;
using System.Text.Json.Serialization;

namespace CheatGuys.Script.Core;

public sealed record UsageRow([property:JsonPropertyName("characterId")] string Id,string Name,
    int Spoken,int Words,int Scenes,int Thoughts,int Songs,int Written,bool LocalOnly=false);
public sealed record SceneSpeakers(string SceneId,IReadOnlyList<string> CharacterIds);
public sealed record EpisodeUsage(int DocumentOffset,Guid DocumentId,int Season,string Episode,string Fingerprint,
    IReadOnlyList<UsageRow> Rows,IReadOnlyList<SceneSpeakers> SceneSpeakers);
public sealed record UsagePage(int TotalDocuments,IReadOnlyList<EpisodeUsage> Episodes,
    IReadOnlyList<SkippedDocument> Skipped,SeasonCursor? Next);
public sealed record UsageId(string Id,Guid? LocalDocument);
public sealed record UsageGap(int FirstOffset,int LastOffset);
public sealed record CharacterUsage(UsageId Key,CharacterStats Stats,int Episodes,int SpokenEpisodes,IReadOnlyList<UsageGap> Gaps);
public sealed record UsageReport(IReadOnlyList<EpisodeUsage> Sources,IReadOnlyList<SkippedDocument> Skipped,
    IReadOnlyList<CharacterUsage> Characters,IReadOnlyDictionary<(UsageId,UsageId),int> Pairs,int MinGap)
{
    public string Notice=>"Cada fuente refleja el momento en que se leyó.";
    public int UnassignedDialogs=>Sources.SelectMany(e=>e.Rows).Where(r=>string.IsNullOrWhiteSpace(r.Id))
        .Sum(r=>r.Spoken+r.Thoughts+r.Songs+r.Written);
}

public static class SeasonUsage
{
    static InvalidOperationException Restart()=>new("La temporada cambió o está incompleta. Reinicia la consulta.");

    public static UsageReport Aggregate(IReadOnlyList<UsagePage> pages,int minGap=2)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minGap,1);
        int total=pages.FirstOrDefault()?.TotalDocuments??0;
        var batches=new SortedDictionary<int,UsagePage>();
        foreach(var page in pages)
        {
            int end=page.Next?.DocumentOffset??total;
            int start=end-page.Episodes.Count-page.Skipped.Count;
            if(page.TotalDocuments!=total||start<0||end>total||page.Next is {MatchOffset:not 0}||
                page.Next!=null&&end==total||start==end&&total!=0) throw Restart();
            if(batches.TryGetValue(start,out var previous)&&JsonSerializer.Serialize(previous)!=JsonSerializer.Serialize(page))
                throw Restart();
            batches[start]=page;
        }

        var sources=new List<EpisodeUsage>();
        var skipped=new List<SkippedDocument>();
        var seen=new HashSet<Guid>();
        var missing=new HashSet<int>();
        int offset=0;
        foreach(var (start,page) in batches)
        {
            if(start!=offset) throw Restart();
            int end=page.Next?.DocumentOffset??total;
            using var omissions=page.Skipped.GetEnumerator();
            foreach(var episode in page.Episodes.OrderBy(e=>e.DocumentOffset))
            {
                if(episode.DocumentOffset<offset||episode.DocumentOffset>=end||!seen.Add(episode.DocumentId)) throw Restart();
                while(offset<episode.DocumentOffset) Skip();
                sources.Add(episode);
                offset++;
            }
            while(offset<end) Skip();
            void Skip()
            {
                if(!omissions.MoveNext()||!seen.Add(omissions.Current.DocumentId)) throw Restart();
                skipped.Add(omissions.Current);
                missing.Add(offset++);
            }
        }
        if(offset!=total) throw Restart();

        var rows=new List<(UsageId Key,int Offset,UsageRow Row)>();
        var pairs=new Dictionary<(UsageId,UsageId),int>();
        foreach(var episode in sources)
        {
            var keys=new Dictionary<string,UsageId>(StringComparer.Ordinal);
            foreach(var row in episode.Rows.Where(r=>!string.IsNullOrWhiteSpace(r.Id)))
            {
                var key=new UsageId(row.Id,row.LocalOnly?episode.DocumentId:null);
                if(!keys.TryAdd(row.Id,key)) throw Restart();
                rows.Add((key,episode.DocumentOffset,row));
            }
            foreach(var scene in episode.SceneSpeakers.GroupBy(s=>s.SceneId))
            {
                var ids=scene.SelectMany(s=>s.CharacterIds).Where(keys.ContainsKey).Distinct().Order(StringComparer.Ordinal).ToArray();
                for(int i=0;i<ids.Length;i++)
                    for(int j=i+1;j<ids.Length;j++)
                    {
                        var pair=(keys[ids[i]],keys[ids[j]]);
                        pairs[pair]=pairs.GetValueOrDefault(pair)+1;
                    }
            }
        }

        var characters=new List<CharacterUsage>();
        foreach(var group in rows.GroupBy(x=>x.Key))
        {
            var stats=new CharacterStats(group.Key.Id,group.First().Row.Name,group.Sum(x=>x.Row.Spoken),group.Sum(x=>x.Row.Words),
                group.Sum(x=>x.Row.Scenes),group.Sum(x=>x.Row.Thoughts),group.Sum(x=>x.Row.Songs),group.Sum(x=>x.Row.Written));
            var present=group.Select(x=>x.Offset).ToHashSet();
            var gaps=new List<UsageGap>();
            int start=0;
            for(int i=0;i<=total;i++)
            {
                if(i<total&&!missing.Contains(i)&&!present.Contains(i)) continue;
                if(i-start>=minGap) gaps.Add(new(start,i-1));
                start=i+1;
            }
            characters.Add(new(group.Key,stats,present.Count,group.Count(x=>x.Row.Spoken>0),gaps));
        }
        var sorted=characters.OrderByDescending(c=>c.Stats.Spoken)
            .ThenBy(c=>ScriptStatistics.NameKey(c.Stats.Name),StringComparer.Ordinal)
            .ThenBy(c=>c.Stats.Name,StringComparer.Ordinal).ToList();
        return new(sources,skipped,sorted,pairs,minGap);
    }
}
