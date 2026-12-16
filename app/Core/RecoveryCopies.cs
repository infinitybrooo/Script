using System.Text.Json;

namespace CheatGuys.Script.Core;

public sealed record RecoveryCopy(string Path, string? Title, string? Error);

public static class RecoveryCopies
{
    public static IEnumerable<RecoveryCopy> List(string directory)
    {
        if (!Directory.Exists(directory)) yield break;
        foreach (var path in Directory.EnumerateFiles(directory, "*.cgs.json").OrderDescending())
        {
            RecoveryCopy entry;
            try { entry = new(path, ProjectStore.Read(path).Title, null); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException or ArgumentException)
            {
                entry = new(path, null, ex.Message);
            }
            yield return entry;
        }
    }
}
