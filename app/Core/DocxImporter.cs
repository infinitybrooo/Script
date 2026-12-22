using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace CheatGuys.Script.Core;

public sealed record SourceParagraph(string Text,string Style,int Left,int Right);
public static class DocxImporter
{
    static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    public static List<SourceParagraph> ReadParagraphs(string path)
    {
        using var zip=ZipFile.OpenRead(path);
        var entry=zip.GetEntry("word/document.xml")??throw new InvalidDataException("No es un Word DOCX válido.");
        if(entry.Length>96*1024*1024)throw new InvalidDataException("Documento demasiado grande para esta versión.");
        using var stream=entry.Open();using var reader=XmlReader.Create(stream,new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=96*1024*1024});
        var document=XDocument.Load(reader);
        if(document.Descendants(W+"tbl").Any()||document.Descendants(W+"drawing").Any())throw new ComplexWordDocumentException();
        return document.Root!.Element(W+"body")!.Elements(W+"p").Select(p=>
        {
            var text=new StringBuilder();
            foreach(var el in p.Descendants())
                if(el.Name==W+"t")text.Append(el.Value);else if(el.Name==W+"br"||el.Name==W+"cr")text.Append('\n');else if(el.Name==W+"tab")text.Append('\t');
            var properties=p.Element(W+"pPr");var indent=properties?.Element(W+"ind");
            int Number(string key)=>int.TryParse(indent?.Attribute(W+key)?.Value,out var value)?value:0;
            return new SourceParagraph(text.ToString(),properties?.Element(W+"pStyle")?.Attribute(W+"val")?.Value??"Normal",Number("left"),Number("right"));
        }).ToList();
    }
    public static bool IsScene(string text)=>Regex.IsMatch(text,@"^(?:(?:\d+|EX)\.\d+\s+)?(?:INT\.|EXT\.|INT\./EXT\.|I/E\.)\s",RegexOptions.IgnoreCase);
    // Episode written in the scene numbers of the source («01.02» → «01»); empty when scenes have no number or mix episodes.
    public static string SceneEpisode(ScriptProject project)
    {
        var episodes=project.Scenes.Select(s=>Regex.Match(s.SourceHeading??"",@"^(\d+|EX)\.\d+\s",RegexOptions.IgnoreCase).Groups[1].Value).Distinct().ToList();
        return episodes.Count==1?episodes[0]:"";
    }
    // Identity of an imported independent document: keeps the source episode so its scenes stay numbered «01.02».
    public static DocumentIdentity SourceIdentity(ScriptProject project)
    {
        var episode=SceneEpisode(project);
        return new(){Episode=episode,Category=episode.Length>0&&episode.All(char.IsDigit)?ScriptCategory.Episode:ScriptCategory.Unnumbered};
    }
    static bool IsCue(SourceParagraph p)=>p.Style=="Character"||(p.Left==2880&&p.Right==0);
    static bool IsDialogue(SourceParagraph p)=>p.Style=="Dialogue"||(p.Left==1440&&p.Right is 1440 or 2160);
    static bool IsParenthetical(SourceParagraph p)=>p.Style=="Parenthetical"||(p.Left==2160&&p.Right>=2160);
    static bool LooksLikeCue(string text)=>!new[]{"FIN DEL","HUD DE","RECURSO SUBJETIVO","INSERTO DE","SONIDO","TEXTO VISIBLE","RÓTULO","CORTE","FUNDIDO"}.Any(prefix=>text.StartsWith(prefix,StringComparison.Ordinal))&&Regex.IsMatch(text,@"^[A-ZÁÉÍÓÚÜÑ][A-ZÁÉÍÓÚÜÑ0-9 ]{1,48}(?:\s*\((?:V\.O\.|O\.S\.)\))?$");
    public static ScriptProject Import(string path,IEnumerable<Character> baseCharacters)
    {
        var paragraphs=ReadParagraphs(path);var catalog=baseCharacters.ToList();
        var project=new ScriptProject {Title=Path.GetFileNameWithoutExtension(path),Scenes=[],SourceFileName=Path.GetFileName(path),SourceSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))),SourceParagraphs=paragraphs.Count};
        Scene? scene=null;var firstScene=paragraphs.FindIndex(p=>IsScene(p.Text));
        if(firstScene<0)throw new InvalidDataException("No se detectaron escenas numeradas. La importación se detuvo sin modificar el Word.");
        var cover=paragraphs.Take(firstScene).Select(p=>p.Text).ToList();
        var title=cover.FirstOrDefault(t=>t.EndsWith('!')&&!t.Equals("CHEATGUYS!",StringComparison.OrdinalIgnoreCase));if(title!=null)project.Title=title;
        foreach(var text in cover)
        {var season=Regex.Match(text,@"TEMPORADA\s+(\d+)",RegexOptions.IgnoreCase);if(season.Success)project.Season=int.Parse(season.Groups[1].Value);var ep=Regex.Match(text,@"EPISODIO\s+(\d+)",RegexOptions.IgnoreCase);if(ep.Success)project.Episode=ep.Groups[1].Value;}
        for(var i=firstScene;i<paragraphs.Count;i++)
        {
            var paragraph=paragraphs[i];var text=paragraph.Text;
            var heading=Regex.Match(text,@"^((?:\d+|EX)\.\d+)\s+(.+)$",RegexOptions.Singleline|RegexOptions.IgnoreCase);
            if(IsScene(text))
            {scene=new Scene {Heading=heading.Success?heading.Groups[2].Value:text,SourceHeading=text};project.Scenes.Add(scene);continue;}
            if(scene==null)throw new InvalidDataException("Contenido sin escena de origen.");
            if(IsCue(paragraph)||LooksLikeCue(text)||catalog.Any(c=>c.Name.Equals(Regex.Replace(text,@"\s*\([^)]*\)\s*$", "").Trim(),StringComparison.OrdinalIgnoreCase)))
            {
                var source=new List<PrintLine>{new("Character",text)};var parens="";
                if(i+1<paragraphs.Count&&IsParenthetical(paragraphs[i+1])){i++;parens=paragraphs[i].Text;source.Add(new("Parenthetical",parens));}
                if(i+1<paragraphs.Count&&(IsDialogue(paragraphs[i+1])||(!IsCue(paragraph)&&!IsScene(paragraphs[i+1].Text)&&paragraphs[i+1].Left==0&&paragraphs[i+1].Text.Length>0)))
                {
                    i++;var speech=paragraphs[i].Text;source.Add(new("Dialogue",speech));
                    var name=Regex.Replace(text,@"\s*\([^)]*\)\s*$","").Trim();
                    var identity=Regex.Replace(name,@"\s+(NIÑA|NIÑO|JOVEN)$","",RegexOptions.IgnoreCase);
                    var importedId="imported:"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..12];
                    var character=catalog.Concat(project.Characters).FirstOrDefault(c=>c.Name.Equals(identity,StringComparison.OrdinalIgnoreCase)||c.Id==importedId);
                    if(character==null)
                    {character=new Character {Id=importedId,Name=identity,FullName=name};project.Characters.Add(character);}
                    var mode=text.Contains("(V.O.)")?VoiceMode.VoiceOver:text.Contains("(O.S.)")?VoiceMode.OffScreen:VoiceMode.Spoken;
                    scene.Blocks.Add(new ScriptBlock {Kind=BlockKind.Dialogue,CharacterId=character.Id,Mode=mode,Text=speech,Parenthetical=parens.Trim().Trim('(',')'),SpeakerCue=text,SourceLines=source});
                }
                else {scene.Blocks.Add(new ScriptBlock {Kind=BlockKind.Imported,Text=string.Join('\n',source.Select(l=>l.Text)),SourceLines=source});project.ImportWarnings.Add($"Encabezado sin parlamento en párrafo {i+1}: {text}");}
                continue;
            }
            string style=IsDialogue(paragraph)?"Dialogue":IsParenthetical(paragraph)?"Parenthetical":paragraph.Style;
            if(!ProjectCodec.AllowedStyles.Contains(style))
            {
                style=text.StartsWith("TEXTO VISIBLE")?"VisibleLabel":paragraph.Left==360&&paragraph.Right==360?"VisibleText":text.StartsWith("FIN DEL")?"ScreenEnd":text.StartsWith("HUD DE ")||text.StartsWith("INSERTO DE ")||text.StartsWith("RECURSO SUBJETIVO")||text.StartsWith("RÓTULO")?"ScreenHeader":text.StartsWith("CORTE ")||text.StartsWith("FUNDIDO ")?"Transition":"Action";
            }
            scene.Blocks.Add(new ScriptBlock {Kind=style=="Action"?BlockKind.Action:BlockKind.Imported,Text=text,ExportStyle=style,SourceLines=[new(style,text)]});
        }
        if(project.Scenes.Count==0)throw new InvalidDataException("El documento no contiene escenas utilizables.");
        if(SceneEpisode(project) is {Length:>0} sceneEpisode)project.Episode=sceneEpisode;
        project.Status="Importado de Word · Clasificación técnica pendiente de aprobación";
        var expected=paragraphs.Skip(firstScene).Select(p=>p.Text).ToArray();
        // A body paragraph can retain Word's Scene style without being a location heading.
        // Replace only each real scene's leading heading in the preservation check.
        var actual=new List<string>();
        foreach(var section in project.Scenes){
            actual.Add(section.SourceHeading!);
            var single=new ScriptProject {Scenes=[section],Season=project.Season,Episode=project.Episode};
            actual.AddRange(ScriptText.Lines(single,catalog.Concat(project.Characters)).Skip(1).Select(l=>l.Text));
        }
        if(!expected.SequenceEqual(actual))throw new InvalidDataException("La comprobación de conservación del texto falló. No se creó el proyecto.");
        return project;
    }
}
