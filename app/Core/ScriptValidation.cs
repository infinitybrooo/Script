using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;
public sealed record ScriptIssue(int Scene,Guid Block,string Message);
public static class ScriptValidation
{
    /// <summary>Avisos técnicos no bloqueantes: duplicados, encabezados, escenas vacías y parlamentos largos.</summary>
    public static List<ScriptIssue> Technical(ScriptProject project,IEnumerable<Character> cast)
    {
        var issues = new List<ScriptIssue>();
        var names = ScriptStatistics.Calculate(project, cast).ToDictionary(row => row.Id, row => row.Name);
        var seen = new HashSet<string>();
        var first = new Dictionary<string, string>();
        for (int i = 0; i < project.Scenes.Count; i++)
        {
            var scene = project.Scenes[i];
            var anchor = scene.Blocks.FirstOrDefault()?.Id ?? Guid.Empty;
            if (!Regex.IsMatch(scene.Heading, @"^\s*(?:[\p{L}\p{N}.-]+\s+·?\s*)?(?:INT\.?\s*/\s*EXT\.?|INT\.|EXT\.|I/E\.?|EST\.)\s+\S.*\s[-–—]\s*\S", RegexOptions.IgnoreCase)
                || Regex.IsMatch(scene.Heading, @"\[[^\]]+\]"))
                issues.Add(new(i, anchor, "Revisa el encabezado de escena. Indica el tipo de lugar, el lugar y el momento."));
            if (!scene.Blocks.Any(b => !string.IsNullOrWhiteSpace(b.Text)))
                issues.Add(new(i, anchor, "La escena no contiene bloques con texto."));

            foreach (var block in scene.Blocks)
            {
                if (block.Kind != BlockKind.Dialogue || string.IsNullOrWhiteSpace(block.Text)) continue;
                if (ScriptStatistics.WordCount(block.Text) > 120)
                    issues.Add(new(i, block.Id, "El parlamento supera las 120 palabras."));
                if (string.IsNullOrWhiteSpace(block.CharacterId) || !seen.Add(block.CharacterId)) continue;
                var name = names[block.CharacterId];
                if (name == "SIN ASIGNAR") continue;
                var key = Regex.Replace(ScriptStatistics.NameKey(name), @"(?:\s*\([^()]*\))+\s*$", "");
                key = Regex.Replace(key, @"\s+", "");
                if (key.Length > 0 && !first.TryAdd(key, name))
                    issues.Add(new(i, block.Id, $"Posible personaje duplicado. «{first[key]}» y «{name}» tienen identificadores distintos."));
            }
        }
        return issues;
    }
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
