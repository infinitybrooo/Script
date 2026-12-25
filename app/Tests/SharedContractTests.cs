using System.Text.Json;
using CheatGuys.Script.Core;

static class SharedContractTests
{
    public static void Run(Action<bool,string> check)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllBytes(FixturePath()));
        var contract = fixture.RootElement;
        check(SharedScript.SingletonKeys.SequenceEqual(contract.GetProperty("singletonKeys").Deserialize<string[]>()!)
            && SharedScript.SingletonKeys.Distinct().Count() == SharedScript.SingletonKeys.Length, "Shared singleton keys");

        foreach (var vector in contract.GetProperty("vectors").EnumerateArray())
        {
            var name = vector.GetProperty("name").GetString();
            var doc = ProjectCodec.Decode(vector.GetProperty("document").GetRawText());
            var room = vector.GetProperty("room").EnumerateObject()
                .ToDictionary(p => p.Name, p => p.Value.GetProperty("value").GetString()!);
            var expected = vector.GetProperty("fingerprint").GetString();
            var wire = SharedScript.Wire(doc, room);
            check((SharedScript.Fingerprint(wire) == expected) == vector.GetProperty("matches").GetBoolean(),
                $"{name} document matches active room");

            var source = ProjectCodec.Clone(doc);
            if (room.ContainsKey("characters")) source.Characters.Clear();
            var applied = SharedScript.Apply(source, room);
            check(SharedScript.Fingerprint(SharedScript.Wire(applied, room)) == expected, $"{name} Apply round trip");
            if (!room.TryGetValue("characters", out var remote))
            {
                check(Cast(applied) == Cast(doc), $"{name} preserves unshared profiles");
                continue;
            }

            var profiles = JsonSerializer.Deserialize<List<Character>>(remote, ProjectCodec.Options)!;
            check(Cast(applied) == JsonSerializer.Serialize(profiles, ProjectCodec.Options), $"{name} applies room profiles");
            SharedScript.CastChoice Decide(string? seen, bool canEdit = true, bool unsent = true) =>
                SharedScript.DecideCast(applied, remote, seen, canEdit, unsent);
            var mark = SharedScript.CastMark(remote);
            check(SharedScript.ValidCast(remote) && mark == SharedScript.CastMark(Cast(applied))
                && Decide(null) == SharedScript.CastChoice.Same, $"{name} applied profiles match the room");
            applied.Characters.Add(new Character { Id = "local", Name = "Test", Notes = "Local only" });
            var local = SharedScript.CastMark(Cast(applied));
            check(Decide(local) == SharedScript.CastChoice.TakeRoom && Decide(mark) == SharedScript.CastChoice.Send
                && Decide(new string('0', 64)) == SharedScript.CastChoice.Ask, $"{name} decides from the last matching profiles");
            check(Decide(null) == SharedScript.CastChoice.Ask && Decide(null, unsent: false) == SharedScript.CastChoice.TakeRoom
                && Decide(mark, canEdit: false) == SharedScript.CastChoice.TakeRoom, $"{name} decides without a mark or permission");
        }
    }

    static string Cast(ScriptProject doc) => JsonSerializer.Serialize(doc.Characters, ProjectCodec.Options);

    static string FixturePath()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "backend", "tests", "fixtures", "shared-contract.json");
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException("Missing shared-contract.json above " + AppContext.BaseDirectory);
    }
}
