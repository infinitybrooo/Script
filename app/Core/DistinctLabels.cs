using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;

public static class DistinctLabels
{
    static string Safe(string? value)=>value==null ||
        Regex.IsMatch(value,@"\A[^\s@]+@[\p{L}\p{N}-]+(?:\.[\p{L}\p{N}-]+)+\z")?"":value;

    public static string[] For<T>(IEnumerable<T>? items,Func<T,string?> label,Func<T,string?> id,
        Func<T,string?>? detail=null,string noun="cuenta")
    {
        var rows=items?.ToArray()??[];
        var names=rows.Select(row=>row is null?"":Safe(label(row))).ToArray();
        var used=new HashSet<string>();
        var pending=new List<int>();
        foreach(var group in Enumerable.Range(0,rows.Length).GroupBy(i=>names[i]))
        {
            if(group.Count()==1 && group.Key!="") used.Add(group.Key);
            else pending.AddRange(group);
        }
        foreach(var i in pending)
        {
            if(names[i]=="") names[i]="Sin nombre";
            var extra=rows[i] is null?"":Safe(detail?.Invoke(rows[i]));
            if(!string.IsNullOrWhiteSpace(extra)) names[i]+=" · "+extra;
        }
        var duplicates=new List<int>();
        foreach(var group in pending.GroupBy(i=>names[i]))
            if(group.Count()>1 || !used.Add(group.Key)) duplicates.AddRange(group);

        var suffixes=Suffixes(duplicates.Select(i=>rows[i] is null?"":id(rows[i])).ToArray());
        for(int j=0;j<duplicates.Count;j++)
        {
            int i=duplicates[j];
            var basis=names[i]+" · "+noun+" "+suffixes[j];
            var candidate=basis;
            for(int number=2;!used.Add(candidate);number++) candidate=$"{basis} ({number})";
            names[i]=candidate;
        }
        return names;
    }

    internal static string[] Suffixes(string?[] ids)
    {
        var values=ids.Select(Safe).ToArray();
        var result=new string[ids.Length];
        var pending=Enumerable.Range(0,ids.Length).ToArray();
        for(int length=4;pending.Length>0;length++)
        {
            foreach(int i in pending)
                result[i]=values[i]==""?$"#{i+1}":"…"+values[i][Math.Max(0,values[i].Length-length)..];
            pending=pending.GroupBy(i=>result[i]).Where(g=>g.Count()>1)
                .SelectMany(g=>g).Where(i=>values[i].Length>length).ToArray();
        }
        return result;
    }
}
