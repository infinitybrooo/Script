using System.Text.Json;
using CheatGuys.Script.Core;
using InfinityScript.Client;

static class SharedContractTests
{
    public static async Task Run(string root, Action<bool,string> check)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllBytes(FixturePath()));
        foreach (var vector in fixture.RootElement.GetProperty("vectors").EnumerateArray())
        {
            if (!vector.GetProperty("matches").GetBoolean()) continue;
            var name = vector.GetProperty("name").GetString();
            var doc = ProjectCodec.Decode(vector.GetProperty("document").GetRawText());
            using var live = new LiveSession(Path.Combine(root, $"contract-{name}.json"));
            var snapshot = JsonSerializer.SerializeToElement(new {
                type = "snapshot", values = vector.GetProperty("room"), history = Array.Empty<object>()
            });
            await live.Accept(snapshot, doc, false);
            check(live.Ready && !live.Conflict && !live.Pending, $"{name} accepts clean snapshot");
            check(live.Fingerprint(doc) == vector.GetProperty("fingerprint").GetString(), $"{name} live fingerprint");
        }
    }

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
