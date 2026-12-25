using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace CheatGuys.Script.Core;

public sealed record FormatCapability(string Extension,string Support);
public static class ScreenplayAdapters
{
    internal const int Limit=50*1024*1024;
    public static readonly FormatCapability[] Capabilities=[
        new(".cgs.json","Edición y guardado nativos"),
        new(".fdx","Importación y exportación. Apertura en Final Draft sin comprobar."),
        new(".fountain","Importación y exportación. Apertura en programas externos sin comprobar."),
        new(".docx / .rtf / Word","Importación revisada o visualización; no edición del original"),
        new(".txt","Visualización o importación asistida como Fountain"),
        new(".pdf","Consulta; importación asistida de texto seleccionado por el usuario; sin OCR"),
        new(".fd / .fdr / .celtx / .fadein / .wdz","Sin importador nativo; exportar FDX o Fountain desde la aplicación de origen")];

    public static ImportAnalysis Analyze(string path,IEnumerable<Character> cast)
    {
        if(new FileInfo(path).Length>Limit)throw new InvalidDataException("El documento supera los 50 MB.");
        var import=new ScreenplayImport(Path.GetFileNameWithoutExtension(path),cast);
        if(Path.GetExtension(path).Equals(".fdx",StringComparison.OrdinalIgnoreCase))
        {
            try { FdxReader.Read(path,import); }
            catch(XmlException ex){throw new InvalidDataException($"XML de Final Draft no válido o no permitido en la línea {ex.LineNumber}.",ex);}
        }
        else
        {
            var bytes=File.ReadAllBytes(path);
            string text;
            try { text=new UTF8Encoding(false,true).GetString(bytes); }
            catch(DecoderFallbackException)
            {
                text=CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(bytes);
            }
            FountainReader.Read(text,import);
        }
        return import.Finish();
    }

    public static ScriptProject Read(string path)=>Analyze(path,[]).Project!;
    public static ScriptProject Fountain(string text,string title)
    {
        var import=new ScreenplayImport(title,[]);
        FountainReader.Read(text,import);
        return import.Finish().Project!;
    }
}

internal sealed class ScreenplayImport
{
    internal readonly ScriptProject Project;
    readonly Dictionary<string,string> people=new(StringComparer.OrdinalIgnoreCase);
    readonly bool reviewCast;
    readonly List<ImportQuestion> questions=[];
    readonly Dictionary<string,int> warnings=[];
    internal const string Dual="Diálogos simultáneos convertidos en parlamentos seguidos";
    internal ScreenplayImport(string title,IEnumerable<Character> cast)
    {
        Project=new(){Title=string.IsNullOrWhiteSpace(title)?"Sin título":title,Authors="",Identity=new(),Scenes=[]};
        foreach(var c in cast)people.TryAdd(c.Name,c.Id);
        reviewCast=people.Count>0;
    }
    internal void Warn(string reason)=>warnings[reason]=warnings.GetValueOrDefault(reason)+1;
    internal void Scene(string heading,string? number=null)
    {
        if(Project.Scenes.Count>=10000)throw new InvalidDataException("El guion supera las 10 000 escenas.");
        if(number!=null && (number.Length>40 || !Regex.IsMatch(number,@"^[\p{L}\p{N}]+(?:[.-][\p{L}\p{N}]+)*\z")))
        {
            heading+=" #"+number+"#";
            number=null;
        }
        Project.Scenes.Add(new(){Heading=heading,DisplayNumber=number});
    }
    internal ScriptBlock Add(BlockKind kind,string text,string? reason=null)
    {
        if(Project.Scenes.Count==0)Scene("[ENCABEZADO POR REVISAR]");
        var scene=Project.Scenes[^1];
        if(scene.Blocks.Count>=100000 || text.Length>2000000)throw new InvalidDataException("La escena o el texto de un bloque supera el límite permitido.");
        var block=new ScriptBlock{Kind=kind,Text=text};
        scene.Blocks.Add(block);
        if(reason!=null)questions.Add(new(block.Id,reason,scene.Heading,text));
        return block;
    }

    internal void Dialogue(string cue,string text,string parenthetical,bool singing=false)
    {
        var remaining=cue.AsSpan().Trim();
        var mode=VoiceMode.Spoken;
        var unknown=new Stack<string>();
        while(!remaining.IsEmpty && remaining[^1]==')')
        {
            var start=remaining.LastIndexOf('(');
            if(start<=0)break;
            var suffix=remaining[start..].ToString();
            var key=suffix.Replace(".","").Replace(" ","").Replace("’","'").ToUpperInvariant();
            var voice=key=="(OC)"?VoiceMode.OffScreen:DialoguePresentation.FromCue(suffix);
            if(voice!=VoiceMode.Spoken)mode=voice;
            else if(key is not ("(CONT'D)" or "(CONT)"))unknown.Push(suffix);
            remaining=remaining[..start].TrimEnd();
        }
        var name=remaining.ToString();
        if(name.Length==0){ Add(BlockKind.Action,text); return; }
        var fresh=!people.TryGetValue(name,out var id);
        if(fresh)
        {
            if(Project.Characters.Count>=10000)throw new InvalidDataException("El guion supera los 10 000 personajes.");
            id="imported:"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name.ToUpperInvariant())))[..12];
            people.Add(name,id);
            Project.Characters.Add(new(){Id=id,Name=name,FullName=name});
        }
        var block=Add(BlockKind.Dialogue,text,fresh && reviewCast?$"Revisa el personaje nuevo «{name}».":null);
        block.CharacterId=id;
        block.Parenthetical=parenthetical;
        block.Mode=singing?VoiceMode.Singing:mode;
        if(unknown.Count>0)block.SpeakerCue=name+" "+string.Join(" ",unknown);
    }
    internal ImportAnalysis Finish()
    {
        if(Project.Scenes.Count==0)throw new InvalidDataException("El documento no contiene un guion.");
        foreach(var (reason,count) in warnings)Project.ImportWarnings.Add($"{reason} ({count}).");
        StudioCatalog.Validate(Project.Title,Project.Identity!.Category,null,"");
        return new(Project,questions);
    }
}
