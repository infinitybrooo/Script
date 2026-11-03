namespace CheatGuys.Script.Core;

public static class SceneEditing
{
    public static void Remove(ScriptProject project,int index)
    {
        if(project.Scenes.Count<=1)throw new InvalidOperationException("El guion debe conservar al menos una escena.");
        project.Scenes.RemoveAt(index);
    }
    public static void Move(ScriptProject project,int index,int destination)
    {
        if(index<0||destination<0||index>=project.Scenes.Count||destination>=project.Scenes.Count)throw new ArgumentOutOfRangeException(nameof(destination));
        var scene=project.Scenes[index];project.Scenes.RemoveAt(index);project.Scenes.Insert(destination,scene);
    }
    public static void Merge(ScriptProject project,int first,int last,bool keepHeadings)
    {
        if(first<0||last>=project.Scenes.Count||last<=first)throw new ArgumentOutOfRangeException(nameof(last));
        var target=project.Scenes[first];
        foreach(var source in project.Scenes.Skip(first+1).Take(last-first).ToList())
        {
            if(keepHeadings)target.Blocks.Add(new ScriptBlock {Kind=BlockKind.Action,Text=source.Heading});
            target.Blocks.AddRange(source.Blocks);
        }
        project.Scenes.RemoveRange(first+1,last-first);
    }
}
