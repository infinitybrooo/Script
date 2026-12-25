namespace CheatGuys.Script.Core;

/// <summary>Null en Scenes o CharacterIds significa todo. El identificador "" representa los parlamentos sin asignar.</summary>
public sealed record ExtractOptions
{
    public IReadOnlySet<int>? Scenes { get; init; }
    public IReadOnlySet<string>? CharacterIds { get; init; }
    public bool Headings { get; init; } = true;
    public bool Parentheticals { get; init; } = true;
    public bool Actions { get; init; }
    public bool PreviousCue { get; init; }
}

public static class ScriptExtract
{
    /// <summary>Copia reducida con identidad nueva; nunca modifica el origen. Actions y PreviousCue solo aplican con CharacterIds.</summary>
    public static ScriptProject Apply(ScriptProject project, IEnumerable<Character> cast, ExtractOptions options)
    {
        var copy = ProjectCodec.Clone(project);
        if (options.CharacterIds == null && options.Headings && options.Parentheticals &&
            (options.Scenes == null || Enumerable.Range(0, copy.Scenes.Count).All(options.Scenes.Contains)))
            return copy;

        var catalog = cast.Concat(copy.Characters).DistinctBy(c => c.Id).ToList();
        var names = ScriptStatistics.Calculate(copy, catalog).ToDictionary(r => r.Id, r => r.Name);
        var selected = new List<Scene>();
        var used = new HashSet<string>();
        for (int i = 0; i < copy.Scenes.Count; i++)
        {
            if (options.Scenes?.Contains(i) == false) continue;
            var scene = copy.Scenes[i];
            var blocks = new List<ScriptBlock>();
            ScriptBlock? previous = null;
            bool matched = false;
            foreach (var block in scene.Blocks)
            {
                if (block.Kind == BlockKind.Note) continue;
                if (block.Kind != BlockKind.Dialogue)
                {
                    if (options.CharacterIds == null || (options.Actions && block.Kind == BlockKind.Action))
                        blocks.Add(block);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(block.Text)) continue;
                var id = block.CharacterId ?? "";
                if (options.CharacterIds?.Contains(id) != false)
                {
                    matched = true;
                    used.Add(id);
                    if (options.CharacterIds != null && options.PreviousCue && previous != null &&
                        !options.CharacterIds.Contains(previous.CharacterId ?? ""))
                        blocks.Add(new() { Kind = BlockKind.Action, Text = $"PIE · {names[previous.CharacterId ?? ""]}: {previous.Text}" });
                    if (!options.Parentheticals)
                    {
                        block.Parenthetical = "";
                        block.SourceLines?.RemoveAll(line => line.Style == "Parenthetical");
                    }
                    blocks.Add(block);
                }
                if (ScriptStatistics.Spoken(DialoguePresentation.Effective(block))) previous = block;
            }
            if (!matched && options.CharacterIds != null) continue;
            scene.DisplayNumber ??= Number(project, i);
            scene.Blocks = blocks;
            selected.Add(scene);
        }
        if (selected.Count == 0) throw new InvalidDataException("No hay escenas o parlamentos que coincidan con la selección.");

        copy.Scenes = options.Headings ? selected :
            [new() { Heading = "LÍNEAS SELECCIONADAS", Blocks = selected.SelectMany(s => s.Blocks).ToList() }];
        copy.Id = Guid.NewGuid();
        if (copy.Identity != null) copy.Identity.ProjectId = null;
        var suffix = " · Extracto";
        if (options.CharacterIds != null)
        {
            suffix = " · Líneas de " + string.Join(", ", used.Take(3).Select(id => names[id]));
            if (used.Count > 3) suffix += $" y {used.Count - 3} más";
        }
        if (suffix.Length > 250) suffix = " · Extracto";
        copy.Title = copy.Title[..Math.Min(copy.Title.Length, 250 - suffix.Length)] + suffix;
        copy.Characters = catalog.Where(c => used.Contains(c.Id)).Select(c => new Character
            { Id = c.Id, Name = c.Name, FullName = c.FullName, AccentColor = c.AccentColor }).ToList();
        return ProjectCodec.Clone(copy);
    }

    static string Number(ScriptProject project, int index)
    {
        var scene = project.Scenes[index];
        if (scene.DisplayNumber != null) return scene.DisplayNumber;
        var ordinal = $"{index + 1 + project.SceneNumberOffset:00}";
        var number = project.Identity is { Episode: "" } ? ordinal : $"{project.Episode}.{ordinal}";
        return number.Length <= 40 && System.Text.RegularExpressions.Regex.IsMatch(number, @"^[\p{L}\p{N}]+(?:[.-][\p{L}\p{N}]+)*$")
            ? number : ordinal;
    }

    /// <summary>Parlamentos (todas las modalidades) que incluirá el extracto; el pie no cuenta.</summary>
    public static int CountSpeeches(ScriptProject project, ExtractOptions options) =>
        project.Scenes.Where((_, i) => options.Scenes?.Contains(i) != false)
            .Sum(s => s.Blocks.Count(b => b.Kind == BlockKind.Dialogue && !string.IsNullOrWhiteSpace(b.Text)
                && options.CharacterIds?.Contains(b.CharacterId ?? "") != false));

    /// <summary>CSV con BOM: Escena, Encabezado, Personaje, Modalidad, Acotacion, Texto.</summary>
    public static byte[] LinesCsv(ScriptProject extract, IEnumerable<Character> cast)
    {
        var names = ScriptStatistics.Calculate(extract, cast.Concat(extract.Characters).DistinctBy(c => c.Id))
            .ToDictionary(r => r.Id, r => r.Name);
        var rows = new List<string[]>();
        for (int i = 0; i < extract.Scenes.Count; i++)
        {
            var number = Number(extract, i);
            var heading = ScriptText.Heading(extract, i);
            foreach (var block in extract.Scenes[i].Blocks)
            {
                if (block.Kind != BlockKind.Dialogue || string.IsNullOrWhiteSpace(block.Text)) continue;
                var mode = DialoguePresentation.Effective(block);
                rows.Add([StatisticsCsv.Cell(number), StatisticsCsv.Cell(heading), StatisticsCsv.Cell(names[block.CharacterId ?? ""]),
                    StatisticsCsv.Cell(mode == VoiceMode.Spoken ? "HABLADO" : ScriptText.ModeLabel(mode)),
                    StatisticsCsv.Cell(block.Parenthetical), StatisticsCsv.Cell(block.Text)]);
            }
        }
        return StatisticsCsv.WriteRows(["Escena", "Encabezado", "Personaje", "Modalidad", "Acotacion", "Texto"], rows);
    }
}
