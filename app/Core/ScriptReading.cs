using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;

public enum ReadingKind { Action, Heading, Dialogue, Transition, Screen, Chat, Hud, Subjective, Object }

public sealed record ReadingLine(string Text, string Speaker = "", bool Right = false, int? Percent = null);

public sealed record ReadingItem(ReadingKind Kind, string Title, IReadOnlyList<ReadingLine> Lines, string Detail = "")
{
    public string Accent => Kind switch
    {
        ReadingKind.Hud => "#6FE7CA",
        ReadingKind.Screen => "#9DCBFF",
        ReadingKind.Object => "#F2CB91",
        _ => StudioVisualTokens.Accent
    };

    public string Background => Kind switch
    {
        ReadingKind.Hud => "#102525",
        ReadingKind.Screen => "#151F2C",
        ReadingKind.Object => "#28231F",
        ReadingKind.Subjective => "#221D2E",
        _ => StudioVisualTokens.Surface
    };
}

public static class ScriptReading
{
    static readonly Regex ChatTitle = new(@"\b(chat|mensajes|whatsapp|conversación|sms)\b", RegexOptions.IgnoreCase);
    static readonly Regex Message = new(@"^([\p{L}@][^:\r\n]{0,47}):[ \t]+(.+)$");

    // Older Word imports can spread a single insert across several blocks.
    static IEnumerable<PrintLine> SceneLines(Scene scene, IReadOnlyList<Character> characters)
    {
        var names = characters.ToDictionary(c => c.Id, c => c.Name);
        foreach (var block in scene.Blocks)
        {
            if (block.Kind == BlockKind.Note) continue;
            if (block.SourceLines is { Count: > 0 } source)
            {
                foreach (var line in source)
                {
                    if (line.Style == "Dialogue" && DialoguePresentation.Effective(block) == VoiceMode.Written)
                        yield return new("VisibleText", line.Text);
                    else yield return line;
                }
                continue;
            }
            if (string.IsNullOrWhiteSpace(block.Text)) continue;
            var person = names.GetValueOrDefault(block.CharacterId ?? "", "[PERSONAJE SIN ASIGNAR]");
            switch (block.Kind)
            {
                case BlockKind.Dialogue:
                    var written = DialoguePresentation.Effective(block) == VoiceMode.Written;
                    yield return new("Character", block.SpeakerCue ?? (written ? person : DialoguePresentation.Label(block, person)));
                    if (!string.IsNullOrWhiteSpace(block.Parenthetical))
                        yield return new("Parenthetical", "(" + block.Parenthetical.Trim().Trim('(', ')') + ")");
                    yield return new(written ? "VisibleText" : "Dialogue", block.Text);
                    break;
                case BlockKind.Screen or BlockKind.ObjectText or BlockKind.Hud or BlockKind.Subjective:
                    yield return new(block.Kind.ToString(), BlockPresentation.Label(block, characters));
                    if (block.Kind is BlockKind.Hud or BlockKind.Subjective && !string.IsNullOrWhiteSpace(block.Cue))
                        yield return new("Detail", block.Cue);
                    yield return new("VisibleText", block.Text);
                    break;
                case BlockKind.Imported:
                    yield return new(block.ExportStyle, block.Text);
                    break;
                case BlockKind.Action or BlockKind.Camera:
                    yield return new("Action", block.Text);
                    break;
                case BlockKind.Sound:
                    yield return new("Action", "SONIDO: " + block.Text);
                    break;
                case BlockKind.Transition:
                    yield return new("Transition", block.Text);
                    break;
                default:
                    yield return new("Heading", block.Text);
                    break;
            }
        }
    }

    public static IReadOnlyList<ReadingItem> Compose(Scene scene, IEnumerable<Character> cast)
    {
        var characters = cast.ToList();
        var speakers = characters.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var lines = SceneLines(scene, characters).ToList();
        var items = new List<ReadingItem>();
        int index = 0;
        string? Style() => index < lines.Count ? lines[index].Style : null;
        string Take() => lines[index++].Text;
        string Optional(string style) => Style() == style ? Take() : "";
        List<ReadingLine>? messages = null;
        while (index < lines.Count)
        {
            var line = lines[index++];
            var title = line.Text;
            if (line.Style == "Character")
            {
                var detail = Optional("Parenthetical");
                var written = Style() == "VisibleText" ||
                    Style() == "Dialogue" && DialoguePresentation.FromCue(title) == VoiceMode.Written;
                if (written)
                {
                    if (messages == null)
                    {
                        messages = [];
                        items.Add(new(ReadingKind.Chat, "Mensajes", messages));
                    }
                    var body = Take();
                    var right = messages.Count > 0 && title != messages[0].Speaker;
                    messages.Add(new(detail.Length == 0 ? body : detail + "\n" + body, title, right));
                    continue;
                }
                items.Add(new(ReadingKind.Dialogue, title, [new(Optional("Dialogue"))], detail));
                messages = null;
                continue;
            }

            messages = null;
            switch (line.Style)
            {
                case "Screen" or "ObjectText" or "Hud" or "Subjective":
                    var kind = line.Style switch
                    {
                        "ObjectText" => ReadingKind.Object, "Hud" => ReadingKind.Hud,
                        "Subjective" => ReadingKind.Subjective, _ => ReadingKind.Screen
                    };
                    var cue = Optional("Detail");
                    items.Add(Resource(kind, title, Take(), cue, speakers));
                    break;
                case "ScreenHeader" or "VisibleLabel" or "VisibleText":
                    var start = index;
                    if (line.Style == "ScreenHeader")
                    {
                        while (Style() == "Action") index++;
                        if (Style() is not ("VisibleLabel" or "VisibleText" or "ScreenEnd"))
                            index = start;
                    }
                    var notes = string.Join("\n", lines.GetRange(start, index - start).Select(x => x.Text));
                    var label = Optional("VisibleLabel");
                    if (label.Length > 0 && label != "TEXTO VISIBLE:") notes = string.Join("\n", new[] { notes, label }.Where(s => s.Length > 0));
                    var visible = new List<string>();
                    if (line.Style == "VisibleText") { visible.Add(title); title = "En pantalla"; }
                    while (Style() == "VisibleText") visible.Add(Take());
                    if (visible.Count == 0 && notes.Length == 0)
                    {
                        items.Add(new(ReadingKind.Heading, title, []));
                        break;
                    }
                    var resource = ImportedKind(title);
                    if (visible.Count == 0)
                    {
                        visible.Add(notes);
                        notes = "";
                    }
                    items.Add(Resource(resource, title, string.Join("\n", visible), notes, speakers));
                    if (Style() == "ScreenEnd" && lines[index].Text is "FIN DEL HUD" or "FIN DEL INSERTO" or "REGRESO A LA ESCENA") index++;
                    break;
                case "Transition" or "ScreenEnd":
                    items.Add(new(ReadingKind.Transition, title, []));
                    break;
                case "Heading" or "Scene":
                    items.Add(new(ReadingKind.Heading, title, []));
                    break;
                default:
                    items.Add(new(ReadingKind.Action, "", [new(title)]));
                    break;
            }
        }
        return items;
    }

    static ReadingKind ImportedKind(string title)
    {
        if (title.StartsWith("HUD", StringComparison.OrdinalIgnoreCase)) return ReadingKind.Hud;
        if (title.Contains("OBJETO", StringComparison.OrdinalIgnoreCase)) return ReadingKind.Object;
        if (title.Contains("SUBJETIV", StringComparison.OrdinalIgnoreCase)) return ReadingKind.Subjective;
        return ReadingKind.Screen;
    }

    static bool IsConversation(string body, HashSet<string> speakers)
    {
        string? first = null;
        foreach (var line in body.ReplaceLineEndings("\n").Split('\n'))
        {
            var message = Message.Match(line);
            var speaker = message.Groups[1].Value;
            if (!message.Success || !speakers.Contains(speaker)) continue;
            first ??= speaker;
            if (!first.Equals(speaker, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    static ReadingItem Resource(ReadingKind kind, string title, string body, string detail, HashSet<string> speakers)
    {
        if (kind == ReadingKind.Screen && (ChatTitle.IsMatch(title) || IsConversation(body, speakers)))
            kind = ReadingKind.Chat;
        if (kind is not (ReadingKind.Hud or ReadingKind.Chat)) return new(kind, title, [new(body)], detail);

        var rows = new List<ReadingLine>();
        string? first = null;
        foreach (var text in body.ReplaceLineEndings("\n").Split('\n'))
        {
            if (kind == ReadingKind.Hud)
            {
                var value = Regex.Match(text, @"(?<![.,\d+-])(\d{1,3})\s*%");
                int? percent = int.TryParse(value.Groups[1].Value, out var number) && number <= 100 ? number : null;
                rows.Add(new(text, Percent: percent));
                continue;
            }
            var message = Message.Match(text);
            var speaker = message.Groups[1].Value;
            if (message.Success) first ??= speaker;
            rows.Add(message.Success ? new(message.Groups[2].Value, speaker, !speaker.Equals(first, StringComparison.OrdinalIgnoreCase)) : new(text));
        }
        return new(kind, title, rows, detail);
    }
}
