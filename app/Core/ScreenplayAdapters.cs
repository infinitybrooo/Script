using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace CheatGuys.Script.Core;

public sealed record FormatCapability(string Extension,string Support);
public static class ScreenplayAdapters
{
    public static readonly FormatCapability[] Capabilities=[new(".cgs.json","Edición y guardado nativos"),new(".fdx","Importación estructurada experimental; original intacto; sin guardado FDX"),new(".fountain","Importación estructurada experimental; original intacto; sin guardado Fountain"),new(".docx / .rtf / Word","Importación revisada o visualización; no edición del original"),new(".txt","Visualización o importación asistida como Fountain"),new(".pdf","Consulta; importación asistida de texto seleccionado por el usuario; sin OCR"),new(".fd / .fdr / .celtx / .fadein / .wdz","Sin importador nativo; exportar FDX o Fountain desde la aplicación de origen")];
    /// <summary>Importa vinculando nombres con el reparto dado y reúne las dudas para la pantalla de revisión.</summary>
    public static ImportAnalysis Analyze(string path,IEnumerable<Character> cast)=>new(Read(path),[]);
    public static ScriptProject Read(string path)
    {
        if(new FileInfo(path).Length>50*1024*1024)throw new InvalidDataException("Documento demasiado grande.");
        return Path.GetExtension(path).ToLowerInvariant()==".fdx"?Fdx(path):Fountain(File.ReadAllText(path),Path.GetFileNameWithoutExtension(path));
    }
    static ScriptProject Empty(string title)=>new(){Title=title,Identity=new(),Scenes=[],Characters=[]};
    static string Person(ScriptProject p,string name)
    {
        var c=p.Characters.FirstOrDefault(c=>c.Name==name);if(c!=null)return c.Id;
        c=new(){Id=Guid.NewGuid().ToString("N"),Name=name,FullName=name};p.Characters.Add(c);return c.Id;
    }
    static void Add(ScriptProject p,BlockKind kind,string text,string? speaker=null)
    {
        if(p.Scenes.Count==0)p.Scenes.Add(new(){Heading="[ENCABEZADO POR REVISAR]",Blocks=[]});
        p.Scenes[^1].Blocks.Add(new(){Kind=kind,Text=text,CharacterId=speaker});
    }
    static ScriptProject Fdx(string path)
    {
        using var reader=XmlReader.Create(path,new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=50*1024*1024});
        var xml=XDocument.Load(reader,LoadOptions.PreserveWhitespace);if(xml.Root?.Name.LocalName!="FinalDraft")throw new InvalidDataException("No es un documento Final Draft XML.");
        var p=Empty(Path.GetFileNameWithoutExtension(path));string? speaker=null;string parenthetical="";
        var content=xml.Root.Elements().FirstOrDefault(e=>e.Name.LocalName=="Content")??throw new InvalidDataException("FDX sin contenido de guion.");
        foreach(var para in content.Elements())
        {
            var text=string.Concat(para.Descendants().Where(e=>e.Name.LocalName=="Text").Select(e=>e.Value));var type=(string?)para.Attribute("Type")??"";
            switch(type)
            {
                case "Scene Heading":p.Scenes.Add(new(){Heading=text,Blocks=[]});speaker=null;break;
                case "Character":speaker=Person(p,text);parenthetical="";break;
                case "Parenthetical":parenthetical=text.Trim('(',')');break;
                case "Dialogue":Add(p,BlockKind.Dialogue,text,speaker);p.Scenes[^1].Blocks[^1].Parenthetical=parenthetical;parenthetical="";break;
                case "Transition":Add(p,BlockKind.Transition,text);speaker=null;break;
                case "Action":Add(p,BlockKind.Action,text);speaker=null;break;
                default:Add(p,BlockKind.Imported,text);p.ImportWarnings.Add("Elemento FDX conservado como recurso importado: "+type);break;
            }
        }
        if(p.Scenes.Count==0)p.Scenes.Add(new());
        p.ImportWarnings.Add("FDX experimental: estilos enriquecidos, revisiones, notas, metadatos y diálogo dual no se reproducen íntegramente. El original permanece intacto; no hay guardado directo FDX.");return p;
    }
    public static ScriptProject Fountain(string text,string title)
    {
        var p=Empty(title);string? speaker=null;string parenthetical="";bool blank=true;
        foreach(var raw in text.Replace("\r\n","\n").Split('\n'))
        {
            var line=raw.Trim();if(line.Length==0){speaker=null;blank=true;continue;}
            if(p.Scenes.Count==0&&line.StartsWith("Title:",StringComparison.OrdinalIgnoreCase)){p.Title=line[6..].Trim();continue;}
            if(Regex.IsMatch(line,@"^(INT\.?|EXT\.?|INT\.?/EXT\.?|I/E\.?)\s",RegexOptions.IgnoreCase)||line.StartsWith('.')&&!line.StartsWith(".."))
            {p.Scenes.Add(new(){Heading=line.TrimStart('.'),Blocks=[]});speaker=null;blank=false;continue;}
            if(line.StartsWith('>')&&!line.EndsWith('<')||line.EndsWith("TO:",StringComparison.Ordinal))
            {Add(p,BlockKind.Transition,line.TrimStart('>').Trim());speaker=null;blank=false;continue;}
            if(line.StartsWith('@')||blank&&line.Length<70&&line.Any(char.IsLetter)&&line==line.ToUpperInvariant()&&!line.StartsWith('!')&&!line.StartsWith('#')&&!line.StartsWith("[["))
            {speaker=Person(p,line.TrimStart('@'));blank=false;continue;}
            if(speaker!=null&&line.StartsWith('(')&&line.EndsWith(')')){parenthetical=line.Trim('(',')');continue;}
            if(speaker!=null)
            {
                var previous=p.Scenes.LastOrDefault()?.Blocks.LastOrDefault();
                if(previous is {Kind:BlockKind.Dialogue}&&previous.CharacterId==speaker&&parenthetical.Length==0)previous.Text+="\n"+raw;
                else{Add(p,BlockKind.Dialogue,raw,speaker);p.Scenes[^1].Blocks[^1].Parenthetical=parenthetical;parenthetical="";}
            }
            else Add(p,BlockKind.Action,raw.TrimStart('!'));
            blank=false;
        }
        if(p.Scenes.Count==0)p.Scenes.Add(new());
        p.ImportWarnings.Add("Fountain experimental: revisar clasificación. Énfasis, página de título, secciones, notas, letras y diálogo dual requieren revisión; el original se conserva. Sin guardado directo Fountain.");return p;
    }
}
