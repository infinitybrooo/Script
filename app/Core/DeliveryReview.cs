using System.Text;
using System.Text.Json;

namespace CheatGuys.Script.Core;

public sealed record DeliveryFinding(int Scene, Guid? Block, string Message, bool BlocksExport, Guid? SceneId = null)
{
    public string Label => (Scene < 0 ? "Portada" : $"Escena {Scene + 1}") + " · " + Message;
}

public sealed record DeliveryReviewSource(long Version, long Revision, string Hash, JsonElement Script)
{
    public List<DeliveryFinding> Check(WorkflowSnapshot basis)
    {
        if (Version != (basis.Version ?? 0) || Revision != basis.Revision || Hash != basis.Hash)
            throw new IOException("El capítulo cambió. Actualiza el estado y vuelve a revisar la entrega.");
        var document = Script.Deserialize<ScriptProject>(ProjectCodec.Options)
            ?? throw new InvalidDataException("Falta el guion de la revisión compartida.");
        return DeliveryReview.Check(document);
    }
}

public static class DeliveryReview
{
    // Character coverage of the regular Noto Sans Mono embedded by productionPdf.
    private static readonly Lazy<HashSet<int>> Supported = new(() => {
        using var stream = typeof(DeliveryReview).Assembly.GetManifestResourceStream("DeliveryFontRanges.txt")!;
        using var reader = new StreamReader(stream);
        var points = new HashSet<int> { 9, 10, 13 };
        while (reader.ReadLine() is string range) {
            var ends = range.Split('-');
            for (int n = Convert.ToInt32(ends[0], 16), last = Convert.ToInt32(ends[1], 16); n <= last; n++)
                points.Add(n);
        }
        return points;
    });

    public static List<DeliveryFinding> Check(ScriptProject document)
    {
        var findings = new List<DeliveryFinding>();
        foreach (var issue in ScriptValidation.Check(document))
            findings.Add(new(issue.Scene, issue.Block, issue.Message, false));
        var editorialImports = new HashSet<Guid>();
        static bool Editorial(string? style) => style is "Note" or "Comment" or "Diagnostic" or "Warning" or "Internal";
        var known = document.Characters.Select(c => c.Id).ToHashSet();
        for (var i = 0; i < document.Scenes.Count; i++) {
            foreach (var block in document.Scenes[i].Blocks) {
                if (block.Kind == BlockKind.Imported) {
                    if (Editorial(block.ExportStyle)) editorialImports.Add(block.Id);
                    else if (block.SourceLines == null && string.IsNullOrWhiteSpace(block.Text) && !ProjectCodec.AllowedStyles.Contains(block.ExportStyle))
                        findings.Add(new(i, block.Id, $"Estilo de entrega desconocido: {block.ExportStyle}.", true));
                }
                if (block.SourceLines != null || string.IsNullOrWhiteSpace(block.Text)) continue;
                if ((block.Kind == BlockKind.Subjective || block.Kind == BlockKind.Dialogue && !string.IsNullOrWhiteSpace(block.CharacterId))
                    && !known.Contains(block.CharacterId ?? ""))
                    findings.Add(new(i, block.Id, "Personaje sin identificar en el reparto.", false));
                if (block.Kind is BlockKind.Screen or BlockKind.ObjectText && string.IsNullOrWhiteSpace(block.Cue))
                    findings.Add(new(i, block.Id, "Falta identificar el soporte del texto visible.", false));
            }
        }
        var seen = new HashSet<(int, Guid?, int)>();
        void Inspect(int scene, Guid? block, string text)
        {
            foreach (var glyph in text.EnumerateRunes())
                if (!Supported.Value.Contains(glyph.Value) && seen.Add((scene, block, glyph.Value)))
                    findings.Add(new(scene, block, $"El PDF no admite «{glyph}» (U+{glyph.Value:X4}).", true));
        }
        Inspect(-1, null, document.Title);
        Inspect(-1, null, document.Authors);
        Inspect(-1, null, ScriptText.DocumentLabel(document));
        ScriptText.Lines(document, document.Characters, (scene, block, line) => {
            if (Editorial(line.Style) || (block is Guid id && editorialImports.Contains(id))) return;
            if (!ProjectCodec.AllowedStyles.Contains(line.Style))
                findings.Add(new(scene, block, $"Estilo de entrega desconocido: {line.Style}.", true));
            else Inspect(scene, block, line.Text);
        });
        return findings.Select(f => f.Scene < 0 ? f : f with { SceneId = document.Scenes[f.Scene].Id }).ToList();
    }
}
