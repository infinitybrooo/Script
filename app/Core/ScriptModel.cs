using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;

public enum BlockKind { Action, Dialogue, Hud, Subjective, Screen, ObjectText, Sound, Note, Imported, Transition, SequenceStart, SequenceEnd, Camera, SecondaryHeading, Intercut, Montage, Flashback, ReturnToPresent, InsertShot }
public enum VoiceMode { Spoken, VoiceOver, OffScreen, Phone, AudibleThought, Singing, Written }
public sealed class Character
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string FullName { get; set; } = "";
    public string VoiceT1 { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string BibleProfile {get;set;}="";
    public string WorkingProfile {get;set;}="";
    public string Notes {get;set;}="";
    public string AccentColor {get;set;}="#BCA9DC";
    public string? ReferenceImageBase64 {get;set;}
    public Dictionary<string,string> ProfileFields {get;set;}=[];
    [JsonExtensionData] public Dictionary<string,JsonElement>? AdditionalFields {get;set;}
    public bool Favorite {get;set;}
    public override string ToString() => Name;
}
public sealed class ScriptBlock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public BlockKind Kind { get; set; }
    public string? CharacterId { get; set; }
    public VoiceMode Mode { get; set; } = VoiceMode.Spoken;
    public string Parenthetical { get; set; } = "";
    public string Text { get; set; } = "";
    public string Cue { get; set; } = "";
    public string? SpeakerCue { get; set; }
    public string ExportStyle { get; set; } = "Action";
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public string? VisualHeader { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public string? VisualEnd { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public string? VisualLabel { get; set; }
    public List<PrintLine>? SourceLines { get; set; }
}
public sealed class Scene
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Heading { get; set; } = "INT. [LUGAR] — [MOMENTO]";
    public string? SourceHeading { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public string? DisplayNumber { get; set; }
    public List<ScriptBlock> Blocks { get; set; } = [];
}
public sealed class ScriptProject
{
    public int SchemaVersion { get; set; } = 5;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Nuevo guion";
    // Id remains the permanent DocumentId; Identity null preserves legacy CheatGuys behavior.
    [JsonIgnore] public Guid DocumentId => Id;
    public DocumentIdentity? Identity {get;set;}
    public string Authors { get; set; } = "Ramón Hernández · Ángel Hernández";
    public int Season { get; set; } = 1;
    public int SceneNumberOffset {get;set;}
    public string Episode { get; set; } = "01";
    public string Status { get; set; } = "Borrador · Pendiente de aprobación";
    public long Revision { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<Scene> Scenes { get; set; } = [new() { Blocks = [new() { Kind = BlockKind.Action }] }];
    public List<Character> Characters { get; set; } = [];
    public string? SourceFileName { get; set; }
    public string? SourceSha256 { get; set; }
    public int SourceParagraphs { get; set; }
    public List<string> ImportWarnings { get; set; } = [];
}

public static class ProjectCodec
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new StructuralBlockConverter(), new JsonStringEnumConverter(allowIntegerValues: false) }
    };
    public static string Encode(ScriptProject p) => JsonSerializer.Serialize(p, Options);
    public static ScriptProject Decode(string json)
    {
        var p = JsonSerializer.Deserialize<ScriptProject>(json, Options) ?? throw new InvalidDataException("El archivo no contiene un proyecto.");
        if (p.SchemaVersion is not (1 or 2 or 3 or 4 or 5)) throw new InvalidDataException("Versión de proyecto incompatible. Se conserva el archivo original.");
        p.SchemaVersion=5;
        if(p.Identity is {} identity){StudioCatalog.Validate(p.Title,identity.Category,identity.Season,identity.Episode);if(identity.ProjectId==Guid.Empty)throw new InvalidDataException("ProjectId inválido.");}
        if (p.Id == Guid.Empty || p.Scenes is null || p.Scenes.Count is < 1 or > 10000 || p.Title is null || p.Episode is null || p.Authors is null || p.Status is null || p.Season is < 1 or > 99 || p.SceneNumberOffset is < 0 or > 10000)
            throw new InvalidDataException("Estructura de proyecto no válida.");
        var ids = new HashSet<Guid> { p.Id };
        if(p.Characters?.Any(c=>c!=null&&(c.ProfileFields==null||c.ProfileFields.Count>100||c.ProfileFields.Any(f=>string.IsNullOrWhiteSpace(f.Key)||f.Key.Length>100||f.Value==null||f.Value.Length>2000000)))==true)throw new InvalidDataException("Los apartados editables de un personaje no son válidos.");
        if(p.Characters is null || p.ImportWarnings is null || p.Characters.Count>10000 || p.Characters.Any(c=>c is null||string.IsNullOrWhiteSpace(c.Id)||c.Name is null||c.AccentColor is null||!Regex.IsMatch(c.AccentColor,@"^#[0-9a-fA-F]{6}$")||c.ReferenceImageBase64?.Length>2000000)||p.Characters.Select(c=>c.Id).Distinct().Count()!=p.Characters.Count)
            throw new InvalidDataException("El catálogo local no es válido.");
        foreach (var scene in p.Scenes)
        {
            if (scene is null || scene.Id == Guid.Empty || !ids.Add(scene.Id) || scene.Heading is null || (scene.DisplayNumber is {} number && (number.Length>40||!Regex.IsMatch(number,@"^[\p{L}\p{N}]+(?:[.-][\p{L}\p{N}]+)*$"))) || scene.Blocks is null || scene.Blocks.Count > 100000)
                throw new InvalidDataException("Una escena no es válida o contiene IDs duplicados.");
            foreach (var block in scene.Blocks)
                if (block is null || block.Id == Guid.Empty || !ids.Add(block.Id) || block.Text is null || block.Cue is null || block.Parenthetical is null || block.Text.Length > 2000000 || (block.VisualHeader?.Length>40000 || block.VisualEnd?.Length>40000 || block.VisualLabel?.Length>40000) || !Enum.IsDefined(block.Kind) || !Enum.IsDefined(block.Mode) || (block.SourceLines?.Any(l=>l is null||l.Text is null||!AllowedStyles.Contains(l.Style))??false)||!AllowedStyles.Contains(block.ExportStyle))
                    throw new InvalidDataException("Un bloque no es válido o contiene IDs duplicados.");
        }
        return p;
    }
    public static bool IsPristineDraft(ScriptProject project) =>
        project.Revision == 0 && project.Title == "Nuevo guion" &&
        project.Identity?.ProjectId == null && project.Season == 1 &&
        project.Episode == "01" && project.Authors == "Ramón Hernández · Ángel Hernández" &&
        project.SourceFileName == null && project.Characters.Count == 0 &&
        project.Scenes is [{Heading: "INT. [LUGAR] — [MOMENTO]", SourceHeading: null, Blocks: [{Kind:BlockKind.Action, Text:"", Cue:"", Parenthetical:"", SourceLines:null}]}];

    public static ScriptProject Clone(ScriptProject p) => Decode(Encode(p));
    public static readonly HashSet<string> AllowedStyles=["Scene","Action","Character","Parenthetical","Dialogue","ScreenHeader","VisibleLabel","VisibleText","ScreenEnd","Transition"];
}

public static class ProjectStore
{
    public static ScriptProject Read(string path)
    {
        if (new FileInfo(path).Length > 50 * 1024 * 1024) throw new InvalidDataException("El proyecto supera el límite de 50 MB de esta prueba.");
        return ProjectCodec.Decode(File.ReadAllText(path));
    }
    public static void Save(string path, ScriptProject project)
    {
        // Validate before touching the existing file. The replacement preserves the previous revision.
        var json = ProjectCodec.Encode(project);
        if(System.Text.Encoding.UTF8.GetByteCount(json)>50*1024*1024)throw new InvalidDataException("El proyecto supera 50 MB. Reduce las imágenes de referencia antes de guardar.");
        ProjectCodec.Decode(json);
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var temporary = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file, new System.Text.UTF8Encoding(false)))
            { writer.Write(json); writer.Flush(); file.Flush(true); }
            if (File.Exists(full)) File.Replace(temporary, full, full + ".bak", true);
            else File.Move(temporary, full);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

public sealed record CharacterStats(string Id, string Name, int Spoken, int Words, int Scenes, int Thoughts, int Songs, int Written);
public static class ScriptStatistics
{
    internal static string NameKey(string name)
    {
        var key=new System.Text.StringBuilder();
        foreach(var rune in name.Normalize(System.Text.NormalizationForm.FormD).EnumerateRunes())
            if(System.Text.Rune.GetUnicodeCategory(rune) is not (System.Globalization.UnicodeCategory.NonSpacingMark
                or System.Globalization.UnicodeCategory.SpacingCombiningMark or System.Globalization.UnicodeCategory.EnclosingMark))
                key.Append(System.Text.Rune.ToUpperInvariant(rune));
        return key.ToString();
    }

    public static CharacterStats ForCharacter(IReadOnlyList<CharacterStats> rows, Character character) =>
        rows.FirstOrDefault(row => row.Id == character.Id) ?? new(character.Id, character.Name, 0, 0, 0, 0, 0, 0);

    public static bool Spoken(VoiceMode mode) => mode is VoiceMode.Spoken or VoiceMode.VoiceOver or VoiceMode.OffScreen or VoiceMode.Phone;
    public static int WordCount(string text) => Regex.Matches(text, @"[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*").Count;
    public static List<CharacterStats> Calculate(ScriptProject p, IEnumerable<Character> characters)
    {
        var names = characters.ToDictionary(c => c.Id, c => c.Name);
        var blocks = p.Scenes.SelectMany(s => s.Blocks.Where(b => b.Kind == BlockKind.Dialogue && !string.IsNullOrWhiteSpace(b.Text)).Select(b => (Scene: s.Id, Block: b)));
        return blocks.GroupBy(x => x.Block.CharacterId ?? "").Select(g =>
            new CharacterStats(g.Key, names.GetValueOrDefault(g.Key, g.Select(x=>DialoguePresentation.IncidentalName(x.Block)).FirstOrDefault(name=>name!=null)??"SIN ASIGNAR"),
                g.Count(x => Spoken(x.Block.Mode)), g.Where(x => Spoken(x.Block.Mode)).Sum(x => WordCount(x.Block.Text)),
                g.Where(x => Spoken(x.Block.Mode)).Select(x => x.Scene).Distinct().Count(),
                g.Count(x => x.Block.Mode == VoiceMode.AudibleThought), g.Count(x => x.Block.Mode == VoiceMode.Singing), g.Count(x => x.Block.Mode == VoiceMode.Written)))
            .OrderByDescending(s => s.Spoken).ThenBy(s => NameKey(s.Name), StringComparer.Ordinal).ThenBy(s => s.Name, StringComparer.Ordinal).ToList();
    }
}

public sealed record PrintLine(string Style, string Text);
public static class ScriptText
{
    public static string DocumentLabel(ScriptProject p)=>p.Identity is {} i
        ?string.Join(" · ",new[]{i.Season is int season?$"Temporada {season}":null,i.Category switch {ScriptCategory.Episode=>"Episodio",ScriptCategory.Minisode=>"Minisodio",ScriptCategory.Special=>"Especial",ScriptCategory.Film=>"Cinematográfico",_=>"Sin numeración"},string.IsNullOrWhiteSpace(i.Episode)?null:i.Episode}.Where(s=>s!=null))
        :$"Temporada {p.Season} · Episodio {p.Episode}";
    public static string Heading(ScriptProject project,int index)
    {
        var scene=project.Scenes[index];var number=scene.DisplayNumber??(project.Identity is {Episode:""}?$"{index+1+project.SceneNumberOffset:00}":$"{project.Episode}.{index+1+project.SceneNumberOffset:00}");
        const string prefix=@"^[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\.\d+[A-Za-z]*(?:[.-][A-Za-z0-9]+)*(?=\s|$)";
        return scene.SourceHeading is { } original&&Regex.IsMatch(original,prefix)
            ?Regex.Replace(original,prefix,_=>number):$"{number} · {Regex.Replace(scene.Heading,prefix,"").TrimStart()}";
    }
    public static string ModeLabel(VoiceMode mode) => mode switch
    {
        VoiceMode.VoiceOver => "V.O.", VoiceMode.OffScreen => "O.S.", VoiceMode.Phone => "TELÉFONO",
        VoiceMode.AudibleThought => "PENSAMIENTO AUDIBLE", VoiceMode.Singing => "CANTO", VoiceMode.Written => "MENSAJE ESCRITO", _ => ""
    };
    public static List<PrintLine> Lines(ScriptProject p, IEnumerable<Character> catalog, Action<int, Guid?, PrintLine>? inspect = null)
    {
        var names = catalog.ToDictionary(c => c.Id, c => c.Name);
        var result = new List<PrintLine>();
        for (var i = 0; i < p.Scenes.Count; i++)
        {
            result.Add(new("Scene", Heading(p,i)));
            inspect?.Invoke(i,null,result[^1]);
            foreach (var b in p.Scenes[i].Blocks.Where(b => (b.SourceLines is not null||!string.IsNullOrWhiteSpace(b.Text)) && b.Kind != BlockKind.Note))
            {
                var incidental=DialoguePresentation.IncidentalName(b);
                if(b.SourceLines is not null&&(incidental==null||b.SourceLines.Count(l=>l.Style=="Character")==1))
                {
                    foreach(var source in b.SourceLines){
                        var line=incidental!=null&&source.Style=="Character"?new PrintLine("Character",DialoguePresentation.Label(b,incidental)):source;
                        result.Add(line);inspect?.Invoke(i,b.Id,line);
                    }
                    continue;
                }
                int firstLine=result.Count;
                var person = names.GetValueOrDefault(b.CharacterId ?? "", "[PERSONAJE SIN ASIGNAR]");
                switch (b.Kind)
                {
                    case BlockKind.Dialogue:
                        result.Add(new("Character", DialoguePresentation.DisplayCue(b,person)));
                        if (!string.IsNullOrWhiteSpace(b.Parenthetical)) result.Add(new("Parenthetical", "(" + b.Parenthetical.Trim().Trim('(', ')') + ")"));
                        result.Add(new(b.Mode == VoiceMode.Written ? "VisibleText" : "Dialogue", b.Text)); break;
                    case BlockKind.Hud:
                        result.Add(new("ScreenHeader", b.VisualHeader ?? (p.Season == 3 ? "HUD DE AKANE - SOBREIMPRESIÓN SUBJETIVA" : "HUD DE AKANE — SOBREIMPRESIÓN")));
                        if (!string.IsNullOrWhiteSpace(b.Cue)) result.Add(new("Action", b.Cue));
                        if(b.VisualLabel!="")result.Add(new("VisibleLabel", b.VisualLabel??"TEXTO VISIBLE:"));
                        result.Add(new("VisibleText", b.Text)); result.Add(new("ScreenEnd", b.VisualEnd??"FIN DEL HUD")); break;
                    case BlockKind.Subjective:
                        result.Add(new("ScreenHeader", b.VisualHeader??"SUBJETIVA DE " + person));
                        if(!string.IsNullOrWhiteSpace(b.Cue))result.Add(new("Action", b.Cue));
                        if(b.VisualLabel is {Length:>0})result.Add(new("VisibleLabel", b.VisualLabel));
                        result.Add(new(b.ExportStyle=="VisibleText"?"VisibleText":"Action", b.Text)); result.Add(new("ScreenEnd", b.VisualEnd??"REGRESO A LA ESCENA")); break;
                    case BlockKind.Screen:
                    case BlockKind.ObjectText:
                        if(b.VisualHeader!="")result.Add(new("ScreenHeader", b.VisualHeader??(b.Kind == BlockKind.Screen ? "INSERTO DE PANTALLA — " : "INSERTO DE OBJETO — ") + (string.IsNullOrWhiteSpace(b.Cue) ? "[SOPORTE POR DEFINIR]" : b.Cue)));
                        if(b.VisualLabel!="")result.Add(new("VisibleLabel", b.VisualLabel??"TEXTO VISIBLE:"));
                        result.Add(new("VisibleText", b.Text)); if(b.VisualEnd!="")result.Add(new("ScreenEnd", b.VisualEnd??"FIN DEL INSERTO")); break;
                    case BlockKind.Transition: result.Add(new("Transition",b.Text));break;
                    case BlockKind.SequenceStart: result.Add(new("ScreenHeader",b.Text));break;
                    case BlockKind.SequenceEnd: result.Add(new("ScreenEnd",b.Text));break;
                    case BlockKind.SecondaryHeading:
                    case BlockKind.Intercut:
                    case BlockKind.Montage:
                    case BlockKind.Flashback:
                    case BlockKind.ReturnToPresent:
                    case BlockKind.InsertShot:
                        result.Add(new("ScreenHeader",b.Text));break;
                    case BlockKind.Camera: result.Add(new("Action",b.Text));break;
                    case BlockKind.Sound: result.Add(new("Action", "SONIDO: " + b.Text)); break;
                    case BlockKind.Imported: result.Add(new(b.ExportStyle,b.Text));break;
                    default: result.Add(new("Action", b.Text)); break;
                }
                if(inspect!=null)for(int line=firstLine;line<result.Count;line++)inspect(i,b.Id,result[line]);
            }
        }
        return result;
    }
}
