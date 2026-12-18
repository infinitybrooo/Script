using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using CheatGuys.Script.Core;

static class ScriptStatisticsTests
{
    public static void Run(Action<bool,string> check)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "script-statistics.json");
        var cases = JsonNode.Parse(File.ReadAllText(path))!.AsArray();
        var original = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "es-MX", "sv-SE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                foreach (var item in cases)
                {
                    var doc = item!["script"].Deserialize<ScriptProject>(ProjectCodec.Options)!;
                    var cast = item["cast"].Deserialize<Character[]>(ProjectCodec.Options)!;
                    var rows = ScriptStatistics.Calculate(doc, cast);
                    var actual = JsonSerializer.SerializeToNode(rows.Select(r => new {
                        characterId = r.Id, name = r.Name, spoken = r.Spoken, words = r.Words,
                        scenes = r.Scenes, thoughts = r.Thoughts, songs = r.Songs, written = r.Written
                    }));
                    check(JsonNode.DeepEquals(actual, item["expectedRows"]),
                        $"{item["name"]} ({culture}) [{string.Join(", ", rows.Select(r => r.Id))}]");
                }
            }
        }
        finally { CultureInfo.CurrentCulture = original; }
    }
}
