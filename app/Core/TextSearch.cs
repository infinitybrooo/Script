namespace CheatGuys.Script.Core;
public sealed record SearchHit(int Scene,Guid Block,int Position,string Text);
public static class TextSearch
{
    public static List<SearchHit> Find(ScriptProject project,string query,bool matchCase=false)
    {
        if(string.IsNullOrEmpty(query))return [];
        var result=new List<SearchHit>();var comparison=matchCase?StringComparison.Ordinal:StringComparison.OrdinalIgnoreCase;
        for(var i=0;i<project.Scenes.Count;i++)foreach(var block in project.Scenes[i].Blocks)
        {
            var start=0;int position;
            while((position=block.Text.IndexOf(query,start,comparison))>=0)
            {result.Add(new(i,block.Id,position,block.Text));start=position+query.Length;if(result.Count>=5000)return result;}
        }
        return result;
    }
    public static int ReplaceAll(ScriptProject project,string query,string replacement,bool matchCase=false)
    {
        if(string.IsNullOrEmpty(query))return 0;var comparison=matchCase?StringComparison.Ordinal:StringComparison.OrdinalIgnoreCase;var total=0;
        foreach(var block in project.Scenes.SelectMany(s=>s.Blocks))
        {
            int index;var start=0;var count=0;
            while((index=block.Text.IndexOf(query,start,comparison))>=0){count++;start=index+query.Length;}
            if(count==0)continue;total+=count;block.Text=block.Text.Replace(query,replacement,comparison);block.SourceLines=null;
        }
        return total;
    }
}
