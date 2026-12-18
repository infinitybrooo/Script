namespace CheatGuys.Script.Core;

public sealed record ImpactBlock(string? CharacterId,string? SpeakerCue,string? Text,string? Parenthetical,string? Cue,string? Mode,string? Kind);
public sealed record ImpactSide(string Scene,int Index,ImpactBlock Block,string? Number,int SceneIndex)
{
    public string ModeLabel=>Block.Kind!="Dialogue"?"":Block.Mode switch{
        "Written"=>"Escrito","AudibleThought"=>"Pensamiento","Singing"=>"Canto","VoiceOver"=>"Voz superpuesta",
        "OffScreen"=>"Fuera de campo","Phone"=>"Teléfono",_=>"Hablado"};

    public string CharacterName(Func<string,string> name)=>Block.CharacterId is {Length:>0} id?name(id):"";

    public string Describe(Func<string,string> name)=>string.Join(" · ",new[]{"Escena "+Number,"Bloque "+(Index+1),
        CharacterName(name),Block.SpeakerCue,ModeLabel,Block.Parenthetical,Block.Text,Block.Cue}
        .Where(t=>!string.IsNullOrWhiteSpace(t)));
}
public sealed record ImpactChange(string BlockId,ImpactSide? Before,ImpactSide? After,string[] Characters,string[] Facts,string Source,string Suggestion)
{
    public string Labels=>string.Join(", ",Facts.Select(f=>f switch{
        "added"=>"Alta","removed"=>"Baja","moved"=>"Traslado","modified"=>"Modificación",
        "became_dialogue"=>"Pasa a diálogo","ceased_dialogue"=>"Deja de ser diálogo",_=>"Cambio"}));
}
public sealed record ImpactReport(NamedRevision From,NamedRevision To,List<ImpactChange> Changes)
{
    public string[] Actors=>Changes.SelectMany(c=>c.Characters).Distinct().ToArray();
    public IEnumerable<ImpactChange> Ordered(string? characterId)=>Changes
        .Where(c=>characterId==null||c.Characters.Contains(characterId))
        .OrderBy(c=>(c.After??c.Before)?.SceneIndex)
        .ThenBy(c=>(c.After??c.Before)?.Index);

    public (string Summary,IReadOnlyList<string> Items) Preview(Func<string,string> name,string? characterId)
    {
        const int limit=100;
        var rows=Ordered(characterId).ToList();
        var summary=$"{From.Name} → {To.Name} · "+(rows.Count>limit
            ?$"Se muestran {limit} de {rows.Count} cambios. Exporta el CSV para verlos todos"
            :rows.Count==0?"Sin cambios entre estas revisiones":rows.Count==1?"1 cambio":$"{rows.Count} cambios");
        var items=rows.Take(limit).Select(c=>$"{c.Labels} · {c.Suggestion}\nAntes · {c.Before?.Describe(name)??"—"}\nDespués · {c.After?.Describe(name)??"—"}").ToList();
        return (summary,items);
    }
}

public static class ProductionCsv
{
    public static string FileName(string kind,string title)
    {
        var safe=new string(title.Take(55).Select(c=>char.IsControl(c)||"<>:\"/\\|?*".Contains(c)?'-':c).ToArray()).Trim().TrimEnd('.');
        return kind+(safe.Length==0?"":"-"+safe)+".csv";
    }

    public static byte[] Impact(ImpactReport report,Func<string,string> name,string? characterId=null)
    {
        string[] header=["Desde","Hasta","Personajes","Cambio",
            "Escena anterior","Personaje anterior","Texto anterior","Acotación anterior","Indicación anterior","Modalidad anterior","Rótulo anterior",
            "Escena posterior","Personaje posterior","Texto posterior","Acotación posterior","Indicación posterior","Modalidad posterior","Rótulo posterior",
            "Fuente","Sugerencia","ID inicial","Huella inicial","ID final","Huella final","ID de bloque","ID de personaje anterior","ID de personaje posterior"];
        string?[] Side(ImpactSide? s)=>[s?.Number,s?.CharacterName(name),s?.Block.Text,s?.Block.Parenthetical,s?.Block.Cue,s?.ModeLabel,s?.Block.SpeakerCue];
        var a=report.From;var b=report.To;
        return StatisticsCsv.WriteRows(header,report.Ordered(characterId).Select(c=>{
            string?[] row=[a.Name,b.Name,string.Join(", ",c.Characters.Select(name)),c.Labels,..Side(c.Before),..Side(c.After),
                "Comparación de revisiones",c.Suggestion,a.Id.ToString(),a.Fingerprint,b.Id.ToString(),b.Fingerprint,c.BlockId,
                c.Before?.Block.CharacterId,c.After?.Block.CharacterId];
            return row.Select(value=>StatisticsCsv.Cell(value??"")).ToArray();
        }));
    }
}
