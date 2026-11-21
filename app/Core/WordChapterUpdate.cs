namespace CheatGuys.Script.Core;

/// <summary>Imports screenplay content into an existing document without changing its identity.</summary>
public static class WordChapterUpdate
{
    public static void Apply(ScriptProject target, ScriptProject imported)
    {
        var copy = ProjectCodec.Clone(imported);
        var oldScenes = target.Scenes.ToList();
        var usedScenes = new HashSet<Guid>();
        foreach (var scene in copy.Scenes)
        {
            var prior = oldScenes.FirstOrDefault(s => !usedScenes.Contains(s.Id) && s.Heading == scene.Heading);
            if (prior == null) continue;
            usedScenes.Add(prior.Id);
            scene.Id = prior.Id;
            scene.DisplayNumber ??= prior.DisplayNumber;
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
}
