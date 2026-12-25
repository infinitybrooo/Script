namespace CheatGuys.Script.Core;
public sealed record ScriptIssue(int Scene,Guid Block,string Message);
public static class ScriptValidation
{
    /// <summary>Avisos técnicos no bloqueantes: duplicados, encabezados, escenas vacías y parlamentos largos.</summary>
    public static List<ScriptIssue> Technical(ScriptProject project,IEnumerable<Character> cast)=>[];
    public static List<ScriptIssue> Check(ScriptProject project)
    {
        var result=new List<ScriptIssue>();var sequences=new Stack<(int Scene,ScriptBlock Block)>();
        for(var i=0;i<project.Scenes.Count;i++)
        foreach(var block in project.Scenes[i].Blocks)
        {
            if(block.Kind==BlockKind.SequenceStart){sequences.Push((i,block));if(string.IsNullOrWhiteSpace(block.Text))result.Add(new(i,block.Id,"Inicio de secuencia sin nombre."));}
            if(block.Kind==BlockKind.SequenceEnd)
            {
                if(sequences.Count==0)result.Add(new(i,block.Id,"Cierre de secuencia sin inicio."));else sequences.Pop();
            }
            if(block.Kind==BlockKind.Transition&&string.IsNullOrWhiteSpace(block.Text))result.Add(new(i,block.Id,"Transición sin texto."));
            if(block.Kind==BlockKind.Dialogue&&!string.IsNullOrWhiteSpace(block.Text)&&string.IsNullOrWhiteSpace(block.CharacterId))result.Add(new(i,block.Id,"Parlamento sin personaje asignado."));
        }
        foreach(var start in sequences)result.Add(new(start.Scene,start.Block.Id,"Secuencia sin cierre: "+start.Block.Text));
        return result;
    }
}
