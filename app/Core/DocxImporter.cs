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
    static readonly Regex SceneLine=new(@"^(?:(?<number>[\p{L}\p{N}]+(?:[.-][\p{L}\p{N}]+)*)(?:\s+·\s+|(?<=\d)\s+))?(?<heading>(?:INT\./EXT\.|INT\.|EXT\.|I/E\.)\s.+)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);
    public static bool IsScene(string text)=>SceneLine.IsMatch(text);
    static bool IsCue(SourceParagraph p)=>p.Style=="Character"||(p.Left==2880&&p.Right==0);
    static bool IsDialogue(SourceParagraph p)=>p.Style=="Dialogue"||(p.Left==1440&&p.Right is 1440 or 2160);
    static bool IsParenthetical(SourceParagraph p)=>p.Style=="Parenthetical"||(p.Left==2160&&p.Right>=2160);
    static bool LooksLikeCue(string text)=>!new[]{"FIN ","HUD","RECURSO SUBJETIVO","SUBJETIVA","INSERTO","SONIDO","TEXTO VISIBLE","RÓTULO","CORTE","FUNDIDO","SOBREIMPRESIÓN","MATERIAL DE ARCHIVO"}.Any(prefix=>text.StartsWith(prefix,StringComparison.Ordinal))&&Regex.IsMatch(text,@"^[A-ZÁÉÍÓÚÜÑ][A-ZÁÉÍÓÚÜÑ0-9 ]{1,48}(?:\s*\((?:V\.O\.|O\.S\.)\))?$");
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
            var heading=SceneLine.Match(text);
            if(heading.Success)
            {
                var number=heading.Groups["number"].Value;
                scene=new Scene {Heading=heading.Groups["heading"].Value,SourceHeading=text,
                    DisplayNumber=number.Length>0&&!Regex.IsMatch(number,@"^(?:(?:\d+|EX)\.)?\d+$",RegexOptions.IgnoreCase)?number:null};
                project.Scenes.Add(scene);
                continue;
            }
            if(scene==null)throw new InvalidDataException("Contenido sin escena de origen.");
            var visualStyle=VisualImport.Style(paragraph);
            var afterCue=i+1;
            if(afterCue<paragraphs.Count&&IsParenthetical(paragraphs[afterCue]))afterCue++;
            string BareName(string cue)=>Regex.Replace(cue,@"\s*\([^)]*\)\s*$","").Trim();
            var name= BareName(text);
            var identity=Regex.Replace(name,@"\s+(NIÑA|NIÑO|JOVEN)$","",RegexOptions.IgnoreCase);
            var known=catalog.Concat(project.Characters).FirstOrDefault(c=>c.Name.Equals(identity,StringComparison.OrdinalIgnoreCase));
            var explicitCue=IsCue(paragraph);
            var written=text.EndsWith("(MENSAJE ESCRITO)",StringComparison.OrdinalIgnoreCase);
            var validBody=afterCue<paragraphs.Count&&!IsScene(paragraphs[afterCue].Text)&&
                (IsDialogue(paragraphs[afterCue]) || explicitCue && written && VisualImport.Style(paragraphs[afterCue])=="VisibleText");
            if(visualStyle==null && (explicitCue || (known!=null||LooksLikeCue(text))&&validBody))
            {
                var source=new List<PrintLine>{new("Character",text)};var parens="";
                if(i+1<paragraphs.Count&&IsParenthetical(paragraphs[i+1])){i++;parens=paragraphs[i].Text;source.Add(new("Parenthetical",parens));}
                if(validBody)
                {
                    i++;var speech=paragraphs[i].Text;source.Add(new(written&&VisualImport.Style(paragraphs[i])=="VisibleText"?"VisibleText":"Dialogue",speech));
                    var importedId="imported:"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..12];
                    var character=known??project.Characters.FirstOrDefault(c=>c.Id==importedId);
                    if(character==null)
                    {character=new Character {Id=importedId,Name=identity,FullName=name};project.Characters.Add(character);}
                    var mode=Enum.GetValues<VoiceMode>().Where(m=>m!=VoiceMode.Spoken)
                      .FirstOrDefault(m=>text.EndsWith("("+ScriptText.ModeLabel(m)+")",StringComparison.OrdinalIgnoreCase));
                    scene.Blocks.Add(new ScriptBlock {Kind=BlockKind.Dialogue,CharacterId=character.Id,Mode=mode,Text=speech,Parenthetical=parens.Trim().Trim('(',')'),SpeakerCue=text,SourceLines=source});
                }
                else {scene.Blocks.Add(new ScriptBlock {Kind=BlockKind.Imported,Text=string.Join('\n',source.Select(l=>l.Text)),SourceLines=source});project.ImportWarnings.Add($"Encabezado sin parlamento en párrafo {i+1}: {text}");}
                continue;
            }
            // A label binds the next unstyled line only within an explicit visual opening.
            if(visualStyle==null&&(paragraph.Style is "Normal" or "")&&scene.Blocks.LastOrDefault() is {ExportStyle:"VisibleLabel"}&&
                !string.IsNullOrWhiteSpace(text)&&!IsDialogue(paragraph)&&!IsParenthetical(paragraph)&&
                scene.Blocks.FindLast(b=>b.Kind==BlockKind.Imported&&(b.ExportStyle is "ScreenHeader" or "ScreenEnd")) is {ExportStyle:"ScreenHeader"})
                visualStyle="VisibleText";
            var style=visualStyle??(IsDialogue(paragraph)?"Dialogue":IsParenthetical(paragraph)?"Parenthetical":paragraph.Style);
            if(!ProjectCodec.AllowedStyles.Contains(style))
                style=text.StartsWith("CORTE ",StringComparison.OrdinalIgnoreCase)||text.StartsWith("FUNDIDO ",StringComparison.OrdinalIgnoreCase)?"Transition":"Action";
            var kind=style=="Transition"?BlockKind.Transition:style=="Action"?BlockKind.Action:BlockKind.Imported;
            if(kind==BlockKind.Action&&LooksLikeCue(text)&&(paragraph.Style is "Normal" or "")&&i+1<paragraphs.Count&&
               !IsScene(paragraphs[i+1].Text)&&!IsCue(paragraphs[i+1])&&!IsDialogue(paragraphs[i+1])&&
               !IsParenthetical(paragraphs[i+1])&&!LooksLikeCue(paragraphs[i+1].Text)&&
               VisualImport.Style(paragraphs[i+1])==null&&paragraphs[i+1].Text.Length>0)
            {
                var second=paragraphs[++i].Text;
                scene.Blocks.Add(new ScriptBlock {Kind=BlockKind.Imported,Text=text+"\n"+second,SourceLines=[new("Character",text),new("Action",second)]});
                continue;
            }
            scene.Blocks.Add(new ScriptBlock {Kind=kind,Text=text,ExportStyle=style,SourceLines=[new(style,text)]});
        }
        if(project.Scenes.Count==0)throw new InvalidDataException("El documento no contiene escenas utilizables.");
        project.Status="Importado de Word · Clasificación técnica pendiente de aprobación";
        VisualImport.Normalize(project);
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
