using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;

public sealed record StructureFinding(int Scene, Guid SceneId, Guid BlockId, string Reason, string Excerpt, BlockKind? Conversion);

public static class ScriptStructure
{
    private const RegexOptions Match = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Cut = new(@"^(?:(?:CORTA(?:MOS)? A|CORTE A|CUT TO|MATCH CUT TO|DISSOLVE TO|FUNDIDO A)\s*[:.]|(?:CORTE A NEGRO|CUT TO BLACK|FADE OUT|FUNDIDO A NEGRO)[.:]?)$", Match);
    private static readonly Regex Intercut = new(@"^(?:INTERCUT|INTERCORTE|EN PARALELO)(?:$|\s*[·:—–-]|\s+(?:CON|ENTRE|AS NEEDED|CONVERSATION)\b)", Match);
    private static readonly Regex Location = new(@"^(?:(?:\d+(?:\.\d+)*[A-Z]?\s+)?(?:INT\.?\s*/\s*EXT|I/E|INT|EXT|EST)\.\s+\S|.+\s+[·—–-]\s+(?:CONTINUO|CONTINUA|CONTINUOUS|MISMO MOMENTO|MÁS TARDE|PRESENTE DEL RECUERDO)\s*[.]?$)", Match);
    private static readonly Regex Secondary = new(@"^(?:EN (?:EL|LA|LOS|LAS)\s+)[\p{Lu}\p{M} ]{2,55}$", RegexOptions.CultureInvariant);
    private static readonly Regex Sequence = new(@"^(?:(?:FIN|INICIO)\s+(?:DEL?\s+)?)?(?:MONTAJE|MONTAGE|FLASHBACK|SUEÑO|REGRESO AL PRESENTE|VUELTA AL PRESENTE)(?:[.]?$|\s*[·:—–-]|\s+\d+\s*[·:—–-]|\s+BREVE\b)", Match);
    private static readonly Regex Insert = new(@"^(?:INSERT(?:O)?|PLANO DETALLE|PRIMER PLANO|CLOSE[- ]UP)(?:$|\s*[:—–-]|\s+(?:DE|ON)\b)", Match);

    public static bool IsStructuralBlock(BlockKind kind) =>
        kind is BlockKind.SecondaryHeading or BlockKind.Intercut or BlockKind.Montage or
            BlockKind.Flashback or BlockKind.ReturnToPresent or BlockKind.InsertShot;

    public static bool ConvertCut(ScriptBlock block)
    {
        if (!CanConvertCut(block)) return false;
        block.Kind = BlockKind.Transition;
        block.SourceLines = null;
        return true;
    }

    private static bool CanConvertCut(ScriptBlock block) =>
        (block.Kind is BlockKind.Action or BlockKind.Imported) &&
        Cut.IsMatch(block.Text.Trim()) && block.Text.IndexOfAny(['\r', '\n']) < 0 &&
        (block.SourceLines == null || block.SourceLines is [{Style: "Transition"} line] && line.Text == block.Text);

    public static List<StructureFinding> Check(ScriptProject document, int? onlyScene = null)
    {
        var result = new List<StructureFinding>();
        for (int i = 0; i < document.Scenes.Count; i++)
        {
            if (onlyScene is int selected && selected != i) continue;
            var scene = document.Scenes[i];
            foreach (var block in scene.Blocks)
            {
                if (block.Kind is not (BlockKind.Action or BlockKind.Imported)) continue;
                var text = block.Text.Trim();
                if (text.Length == 0) continue;
                var first = text.Split(['\r','\n'], 2)[0].Trim();
                void Add(string reason, BlockKind? conversion = null) =>
                    result.Add(new(i, scene.Id, block.Id, reason, first.Length > 200 ? first[..200] + "…" : first, conversion));
                if (Cut.IsMatch(first) && text == first)
                {
                    Add("Posible transición o corte dentro de la escena.", CanConvertCut(block) ? BlockKind.Transition : null);
                }
                else if (Intercut.IsMatch(first)) Add("Posible intercut. Comprueba qué locaciones se muestran y dónde termina la alternancia.");
                else if (Location.IsMatch(first) || Secondary.IsMatch(first)) Add("Posible cambio de locación o tiempo. Decide si es un encabezado secundario o una escena nueva.");
                else if (Sequence.IsMatch(first)) Add("Posible montaje o salto temporal. Comprueba el inicio y el regreso al momento principal.");
                else if (Insert.IsMatch(first)) Add("Posible inserto. Distingue la indicación de cámara del texto que se lee.");
            }
        }
        return result;
    }
}
