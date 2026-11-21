using System.Text.Json;
namespace CheatGuys.Script.Core;
public static class SharedScript
{
    // The server accepts at most 500 changes. Publish layout after its new nodes exist.
    public static string[] BatchKeys(IEnumerable<string> keys)=>keys.OrderBy(k=>k=="layout"?1:0).Take(500).ToArray();
    public static string Fingerprint(Dictionary<string,string> values)
    {
        var text=string.Concat(values.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>$"{p.Key.Length}:{p.Key}{p.Value.Length}:{p.Value}"));
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }
    public static Dictionary<string,string> Elements(ScriptProject project,bool includeCharacters=false)
    {
        var values=new Dictionary<string,string> { ["metadata"]=JsonSerializer.Serialize(new {project.Title,project.Authors,project.Season,project.Episode,project.SceneNumberOffset}),["layout"]=JsonSerializer.Serialize(project.Scenes.Select(s=>new {s.Id,Blocks=s.Blocks.Select(b=>b.Id).ToArray()}))};
        if(includeCharacters)values["characters"]=JsonSerializer.Serialize(project.Characters,ProjectCodec.Options);
        foreach(var scene in project.Scenes){values["scene:"+scene.Id]=scene.DisplayNumber==null
            ?JsonSerializer.Serialize(new {scene.Heading,scene.SourceHeading})
            :JsonSerializer.Serialize(new {scene.Heading,scene.SourceHeading,scene.DisplayNumber});foreach(var b in scene.Blocks)values["block:"+b.Id]=JsonSerializer.Serialize(b,ProjectCodec.Options);}return values;
    }
    public static ScriptProject Apply(ScriptProject source,Dictionary<string,string> values)
    {
        var result=ProjectCodec.Clone(source);using var meta=JsonDocument.Parse(values["metadata"]);var m=meta.RootElement;result.Title=m.GetProperty("Title").GetString()!;result.Authors=m.GetProperty("Authors").GetString()!;result.Season=m.GetProperty("Season").GetInt32();result.Episode=m.GetProperty("Episode").GetString()!;result.SceneNumberOffset=m.GetProperty("SceneNumberOffset").GetInt32();if(result.Identity!=null){result.Identity.Season=source.Identity?.Season==null?null:result.Season;result.Identity.Episode=result.Episode;}
        if(values.TryGetValue("characters",out var characters))
            result.Characters=JsonSerializer.Deserialize<List<Character>>(characters,ProjectCodec.Options)??throw new InvalidDataException("Catálogo compartido inválido.");
        using var layout=JsonDocument.Parse(values["layout"]);result.Scenes=[];foreach(var item in layout.RootElement.EnumerateArray()){var id=item.GetProperty("Id").GetGuid();using var heading=JsonDocument.Parse(values["scene:"+id]);var scene=new Scene {Id=id,Heading=heading.RootElement.GetProperty("Heading").GetString()!,SourceHeading=heading.RootElement.GetProperty("SourceHeading").GetString(),DisplayNumber=heading.RootElement.TryGetProperty("DisplayNumber",out var number)?number.GetString():null};foreach(var block in item.GetProperty("Blocks").EnumerateArray()){var b=JsonSerializer.Deserialize<ScriptBlock>(values["block:"+block.GetGuid()],ProjectCodec.Options)!;if(b.Id!=block.GetGuid())throw new InvalidDataException("Identidad de bloque remoto diferente.");scene.Blocks.Add(b);}result.Scenes.Add(scene);}return ProjectCodec.Decode(ProjectCodec.Encode(result));
    }
}
