using System.Text.RegularExpressions;
namespace CheatGuys.Script.Core;
public sealed record DossierField(string Key,string Title,string Text,string Origin);
public sealed record DossierRelation(string Name,string Description,string? CharacterId);
public sealed record CharacterScene(int Index,Guid BlockId,string Heading,string Excerpt,int Speeches);
public static class CharacterDossier
{
    public static readonly IReadOnlyDictionary<string,string> Sections=new Dictionary<string,string>
    {
        ["personality"]="Personalidad",["acting"]="Lenguaje corporal",["motivation"]="Motivación",["vulnerability"]="Vulnerabilidades",["humor"]="Humor característico",["limits"]="Restricciones interpretativas",["appearance"]="Apariencia y vestuario de referencia",["physical"]="Referencia física",["variants"]="Variantes",["continuity"]="Estado inicial y cambios posteriores",["objects"]="Continuidad física y objetos",["animation"]="Criterio para animación",["relationships"]="Relaciones"
    };
    public static Dictionary<string,string> Parse(string? profile)
    {
        var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);string? heading=null;
        // Production profiles have explicit paragraph headings. Never infer traits from prose.
        foreach(var line in (profile??"").Replace("\r\n","\n").Split('\n').Where(l=>!string.IsNullOrWhiteSpace(l)))
        {
            var match=Regex.Match(line,@"^([\p{L}][\p{L} ,/()\-]{1,90})\.\s+(.+)$");
            if(match.Success){heading=match.Groups[1].Value;result[heading]=match.Groups[2].Value;}
            else if(heading!=null)result[heading]+="\n"+line;
        }
        return result;
    }
    public static string Section(Character c,string heading)=>Parse(c.BibleProfile).GetValueOrDefault(heading,"");
    public static string Attribute(Character c,string key)
    {
        var match=Regex.Match(Section(c,"Identificación"),Regex.Escape(key)+@":\s*([^\r\n.]+(?:!|(?=\.))?)",RegexOptions.IgnoreCase);return match.Success?match.Groups[1].Value.Trim():"";
    }
    public static DossierField Field(Character c,string key,int season,bool production=false)
    {
        var title=key switch {"voice"=>"Cómo habla","personality"=>"Personalidad","acting"=>"Cómo actúa en escena","motivation"=>"Motivación","vulnerability"=>"Qué le afecta","humor"=>"Su humor","limits"=>"Cuidar la interpretación","physical"=>"Referencia física","appearance"=>"Aspecto y vestuario","variants"=>"Variantes","continuity"=>"Evolución y etapas","objects"=>"Objetos y continuidad","animation"=>"Actuación y animación","relationships"=>"Relaciones","notes"=>"Notas para este guion","legacy"=>"Ficha de trabajo anterior",_=>key};
        if(key=="notes")return production?new(key,"Notas de producción",c.Notes,"Catálogo de producción"):new(key,title,c.Notes,"Tu versión");
        if(key=="legacy")return new(key,title,c.WorkingProfile,"Tu versión");
        if(c.ProfileFields.TryGetValue(key,out var edited))return new(key,title,edited,production?"Catálogo de producción":"Tu versión");
        if(key=="voice")return season==1&&!string.IsNullOrWhiteSpace(c.VoiceT1)?new(key,title,c.VoiceT1,"Voz · T1"):new(key,title,Section(c,"Forma de hablar y criterio vocal"),"Biblia · referencia general");
        return new(key,title,Section(c,Sections.GetValueOrDefault(key,key)),"Biblia de producción");
    }
    public static List<DossierRelation> Relations(Character c,IEnumerable<Character> people)
    {
        var catalog=people.ToList();var text=Section(c,"Relaciones");
        var matches=Regex.Matches(text,@"(?:^|(?<=\.)\s+)([\p{L}][\p{L} ‘“”«»'\-]{1,75}):\s*");var result=new List<DossierRelation>();
        for(int i=0;i<matches.Count;i++)
        {
            var name=matches[i].Groups[1].Value;var begin=matches[i].Index+matches[i].Length;var end=i+1<matches.Count?matches[i+1].Index:text.Length;
            var target=catalog.FirstOrDefault(p=>p.FullName.Equals(name,StringComparison.OrdinalIgnoreCase));result.Add(new(name,text[begin..end].Trim(),target?.Id));
        }
        return result;
    }
    public static List<CharacterScene> Scenes(ScriptProject project,string id)
    {
        var result=new List<CharacterScene>();for(int i=0;i<project.Scenes.Count;i++)
        {
            var dialogue=project.Scenes[i].Blocks.Where(b=>b.Kind==BlockKind.Dialogue&&b.CharacterId==id&&!string.IsNullOrWhiteSpace(b.Text)).ToList();
            if(dialogue.Count>0)result.Add(new(i,dialogue[0].Id,ScriptText.Heading(project,i),dialogue[0].Text,dialogue.Count));
        }
        return result;
    }
}
