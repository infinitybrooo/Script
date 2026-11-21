using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;

/// <summary>Recognizes bounded visual resources while retaining Word paragraph provenance.</summary>
internal static class VisualImport
{
    static readonly HashSet<string> Styles = ["ScreenHeader","VisibleLabel","VisibleText","ScreenEnd"];
    static string Key(string text) => string.Concat(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).Trim().ToUpperInvariant();
    static bool Label(string text) => Regex.IsMatch(Key(text), @"^TEXTO VISIBLE\s*:\s*$");
    static bool Is(ScriptBlock block, string style) => block.Kind == BlockKind.Imported && block.ExportStyle == style;
    public static bool IsFragment(ScriptBlock block) => block.Kind == BlockKind.Imported && Styles.Contains(block.ExportStyle);

    static BlockKind? Kind(string text)
    {
        var value = Key(text);
        if (Regex.IsMatch(value, @"^HUD(?:\s+DE\s+AKANE)?(?:\s*[-—:][\s\S]*|\s+SOBREIMPRESION[\s\S]*)?$")) return BlockKind.Hud;
        if (Regex.IsMatch(value, @"^(?:RECURSO SUBJETIVO|SUBJETIVA\b|SOBREIMPRESION SUBJETIVA)")) return BlockKind.Subjective;
        if (Regex.IsMatch(value, @"^HUD DE \S")) return BlockKind.Screen;
        if (Regex.IsMatch(value, @"^INSERTO DE OBJETO\b")) return BlockKind.ObjectText;
        if (Regex.IsMatch(value, @"^(?:INSERTO(?: DE PANTALLA)?\b|EN PANTALLA\b|TEXTO EN PANTALLA\b|SOBREIMPRESION\b|ROTULO\b|MATERIAL DE ARCHIVO\b)")) return BlockKind.Screen;
        return null;
    }

    static bool Closes(BlockKind kind, string text) => Regex.IsMatch(Key(text), kind switch {
        BlockKind.Hud => @"^FIN (?:DEL |DE )?HUD[.!]?$",
        BlockKind.Subjective => @"^(?:FIN (?:DEL RECURSO SUBJETIVO|DE LA SUBJETIVA)|REGRESO A LA ESCENA)[.!]?$",
        _ => @"^(?:FIN (?:DEL INSERTO|DE LA SOBREIMPRESION|DEL TEXTO EN PANTALLA|DEL ROTULO|DE PANTALLA|DEL MATERIAL DE ARCHIVO)|REGRESO A LA ESCENA)[.!]?$"
    });

    public static string? Style(SourceParagraph paragraph)
    {
        if (Styles.Contains(paragraph.Style)) return paragraph.Style;
        if (Label(paragraph.Text)) return "VisibleLabel";
        if (Kind(paragraph.Text) != null) return "ScreenHeader";
        if (Enum.GetValues<BlockKind>().Where(k => k is BlockKind.Hud or BlockKind.Subjective or BlockKind.Screen).Any(k => Closes(k,paragraph.Text))) return "ScreenEnd";
        if ((paragraph.Style is "Normal" or "") && (paragraph.Left == 360 && paragraph.Right == 360 || paragraph.Left == 720 && paragraph.Right == 0)) return "VisibleText";
        return null;
    }

    static List<PrintLine> Lines(IEnumerable<ScriptBlock> blocks) => blocks
        .SelectMany(b => b.SourceLines ?? [new(b.ExportStyle,b.Text)]).ToList();

    static ScriptBlock Visible(BlockKind kind, List<ScriptBlock> body, List<PrintLine> source, string header, string end) => new() {
        Id = body.First(b => Is(b,"VisibleText")).Id, Kind = kind, ExportStyle = "VisibleText",
        Text = string.Join('\n',body.Where(b => Is(b,"VisibleText")).Select(b => b.Text)),
        VisualHeader = header, VisualEnd = end, VisualLabel = body.FirstOrDefault(b => Is(b,"VisibleLabel"))?.Text ?? "",
        SourceLines = source
    };

    static IEnumerable<ScriptBlock> SubjectiveBody(List<ScriptBlock> body)
    {
        for (var i = 0; i < body.Count;)
        {
            if (!IsFragment(body[i])) { yield return body[i++]; continue; }
            var start = i;
            while (i < body.Count && IsFragment(body[i])) i++;
            var part = body.GetRange(start,i-start);
            if (part.Any(b => Is(b,"VisibleText"))) yield return Visible(BlockKind.Screen,part,Lines(part),"","");
            else foreach (var block in part) yield return block;
        }
    }

    public static void Normalize(ScriptProject project)
    {
        foreach (var scene in project.Scenes)
        {
            var input = scene.Blocks;
            var output = new List<ScriptBlock>();
            for (var i = 0; i < input.Count; i++)
            {
                var open = input[i];
                if (!Is(open,"ScreenHeader") || Kind(open.Text) is not {} kind) { output.Add(open); continue; }
                var end = i+1;
                while (end < input.Count && !Is(input[end],"ScreenHeader") && !Is(input[end],"ScreenEnd")) end++;
                if (end == input.Count || !Is(input[end],"ScreenEnd") || !Closes(Key(open.Text).StartsWith("HUD DE ",StringComparison.Ordinal)?BlockKind.Hud:kind,input[end].Text) || end == i+1)
                { output.Add(open); continue; }
                var body = input.GetRange(i+1,end-i-1);
                var close = input[end];
                bool Visual(ScriptBlock b) => Is(b,"VisibleText") || Is(b,"VisibleLabel") && Label(b.Text);
                if (body.All(Visual) && body.Any(b => Is(b,"VisibleText")))
                {
                    var block = Visible(kind,body,Lines(input.GetRange(i,end-i+1)),open.Text,close.Text);
                    block.Id = open.Id;
                    output.Add(block);
                }
                else if (kind == BlockKind.Subjective && body.All(b => Visual(b) || b.Kind is BlockKind.Action or BlockKind.Camera or BlockKind.Dialogue))
                {
                    open.Kind = BlockKind.SequenceStart;
                    close.Kind = BlockKind.SequenceEnd;
                    output.Add(open);
                    output.AddRange(SubjectiveBody(body));
                    output.Add(close);
                }
                else { output.Add(open); continue; }
                i = end;
            }
            scene.Blocks = output;
            foreach (var block in output.Where(IsFragment))
                project.ImportWarnings.Add($"Recurso visual pendiente en «{scene.Heading}», bloque {block.Id}: sin delimitadores o clasificación inequívocos.");
        }
    }
}
