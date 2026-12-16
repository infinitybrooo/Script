namespace CheatGuys.Script.Core;

// Read-time projection. Exact IDs only: names are not identities and documents stay untouched.
public static class CharacterReferences
{
    public static List<Character> Merge(IEnumerable<Character> local,IEnumerable<Character> references)
    {
        var fallback=references.GroupBy(c=>c.Id).ToDictionary(g=>g.Key,g=>g.Aggregate((preferred,next)=>Enrich(preferred,next)),StringComparer.Ordinal);
        return local.Concat(fallback.Values).DistinctBy(c=>c.Id).Select(c=>fallback.TryGetValue(c.Id,out var reference)?Enrich(c,reference):c).ToList();
    }
    public static List<Character> ForProduction(ScriptProject document, IEnumerable<Character> active,
        IEnumerable<Character> archived)
    {
        var used = document.Scenes.SelectMany(scene => scene.Blocks)
            .Select(block => block.CharacterId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return active.Concat(archived.Where(character => used.Contains(character.Id)))
            .Concat(document.Characters.Where(character => used.Contains(character.Id)))
            .DistinctBy(character => character.Id, StringComparer.Ordinal).ToList();
    }

    public static Character Enrich(Character local,Character reference)
    {
        if(local.Id!=reference.Id)return local;
        string Use(string value,string backup)=>string.IsNullOrWhiteSpace(value)?backup:value;
        return new Character{
            Id=local.Id,Name=Use(local.Name,reference.Name),
            FullName=string.IsNullOrWhiteSpace(local.FullName)||local.FullName.Equals(local.Name,StringComparison.OrdinalIgnoreCase)?Use(reference.FullName,local.FullName):local.FullName,
            BibleProfile=Use(local.BibleProfile,reference.BibleProfile),VoiceT1=Use(local.VoiceT1,reference.VoiceT1),SourceUrl=Use(local.SourceUrl,reference.SourceUrl),
            WorkingProfile=local.WorkingProfile,Notes=local.Notes,AccentColor=local.AccentColor,
            ReferenceImageBase64=local.ReferenceImageBase64,Favorite=local.Favorite,
            ProfileFields=reference.ProfileFields.Concat(local.ProfileFields).GroupBy(p=>p.Key).ToDictionary(g=>g.Key,g=>g.Last().Value)
        };
    }
}

