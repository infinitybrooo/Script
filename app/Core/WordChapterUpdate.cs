namespace CheatGuys.Script.Core;

/// <summary>Imports screenplay content into an existing document without changing its identity.</summary>
public static class WordChapterUpdate
{
    /// <param name="cast">Cast of the chapter's own project; names are linked to it again because the import may have used another one.</param>
    public static void Apply(ScriptProject target, ScriptProject imported, IEnumerable<Character>? cast = null)
    {
        var copy = ProjectCodec.Clone(imported);
        if (cast != null) Relink(copy, cast.ToList());
        var oldScenes = target.Scenes.ToList();
        var usedScenes = new HashSet<Guid>();
        var numbers = copy.Scenes.Select(s => s.DisplayNumber).ToHashSet();
        foreach (var scene in copy.Scenes)
        {
            var prior = oldScenes.FirstOrDefault(s => !usedScenes.Contains(s.Id) && s.Heading == scene.Heading);
            if (prior == null) continue;
            usedScenes.Add(prior.Id);
            scene.Id = prior.Id;
            if (scene.DisplayNumber == null && prior.DisplayNumber != null && numbers.Add(prior.DisplayNumber)) scene.DisplayNumber = prior.DisplayNumber;
            var usedBlocks = new HashSet<Guid>();
            // Match unchanged paragraphs first so insertions do not shift their identities.
            foreach (var block in scene.Blocks)
            {
                var old = prior.Blocks.FirstOrDefault(b => !usedBlocks.Contains(b.Id) &&
                    b.Kind == block.Kind && b.CharacterId == block.CharacterId && b.Mode == block.Mode &&
                    b.Text == block.Text && b.Parenthetical == block.Parenthetical && b.Cue == block.Cue);
                if (old == null) continue;
                block.Id = old.Id;
                usedBlocks.Add(old.Id);
            }
            for (var i = 0; i < scene.Blocks.Count && i < prior.Blocks.Count; i++)
            {
                var block = scene.Blocks[i]; var old = prior.Blocks[i];
                if (!usedBlocks.Contains(block.Id) && !usedBlocks.Contains(old.Id) &&
                    block.Kind == old.Kind && block.CharacterId == old.CharacterId)
                { block.Id = old.Id; usedBlocks.Add(old.Id); }
            }
        }
        // Keep title, project, numbering, authors and character profiles of the chosen chapter.
        var characters = target.Characters.Concat(copy.Characters).DistinctBy(c => c.Id).ToList();
        var candidate = ProjectCodec.Clone(target);
        candidate.Scenes = copy.Scenes; candidate.Characters = characters;
        candidate.SourceFileName = copy.SourceFileName; candidate.SourceSha256 = copy.SourceSha256;
        candidate.SourceParagraphs = copy.SourceParagraphs; candidate.ImportWarnings = copy.ImportWarnings;
        candidate = ProjectCodec.Clone(candidate); // Validate before touching the live document.
        target.Scenes = candidate.Scenes; target.Characters = candidate.Characters;
        target.SourceFileName = candidate.SourceFileName; target.SourceSha256 = candidate.SourceSha256;
        target.SourceParagraphs = candidate.SourceParagraphs; target.ImportWarnings = candidate.ImportWarnings;
    }

    static void Relink(ScriptProject copy, List<Character> cast)
    {
        var known = cast.Select(c => c.Id).ToHashSet();
        var ids = new Dictionary<string, string>();
        foreach (var person in copy.Characters.Where(c => !known.Contains(c.Id)))
        {
            var matches = cast.Where(c => c.Name.Equals(person.Name, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
            if (matches.Count == 1) ids[person.Id] = matches[0].Id;
        }
        foreach (var block in copy.Scenes.SelectMany(s => s.Blocks))
            if (block.CharacterId != null && ids.TryGetValue(block.CharacterId, out var id)) block.CharacterId = id;
        // Project profiles stay in the project: the chapter only keeps what it needs to show the name.
        var used = copy.Scenes.SelectMany(s => s.Blocks).Select(b => b.CharacterId).ToHashSet();
        copy.Characters = copy.Characters.Where(c => !known.Contains(c.Id) && !ids.ContainsKey(c.Id))
            .Concat(cast.Where(c => used.Contains(c.Id)).Select(Brief)).DistinctBy(c => c.Id).ToList();
    }

    public static Character Brief(Character c) => new() { Id = c.Id, Name = c.Name, FullName = c.FullName, AccentColor = c.AccentColor };
}
