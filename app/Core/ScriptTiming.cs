namespace CheatGuys.Script.Core;

/// <summary>Ritmo de la estimación. Se guarda en las preferencias del equipo, nunca en el guion.</summary>
public sealed record TimingProfile(double DialogueWordsPerMinute = 150, double ActionWordsPerMinute = 190, double Calibration = 1);
/// <summary>Index empieza en 0. Duration ya incluye la calibración y es la suma de Voice, Action y Visible.</summary>
public sealed record SceneTiming(int Index, Guid SceneId, string Heading, TimeSpan Duration, TimeSpan Voice, TimeSpan Action,
    TimeSpan Visible, int Words, IReadOnlyList<string> CharacterIds);
/// <summary>FirstScene y LastScene empiezan en 0. Share es la fracción (0–1) de los parlamentos hablados.</summary>
public sealed record CharacterTiming(string Id, string Name, TimeSpan Voice, double Share, int Speeches, int Words, int Scenes,
    int FirstScene, int LastScene, int LongestWords, int Thoughts, int Songs, int Written);
/// <summary>DialogueRatio es la fracción (0–1) de la duración ocupada por voz. Pages es aproximado.</summary>
public sealed record TimingReport(TimeSpan Estimate, TimeSpan Low, TimeSpan High, int Pages, int Words, double DialogueRatio,
    IReadOnlyList<SceneTiming> Scenes, IReadOnlyList<CharacterTiming> Characters);

public static class ScriptTiming
{
    sealed class Participation
    {
        public double Seconds;
        public int First = -1, Last = -1, Longest;
    }

    static double Safe(double value, double fallback) => double.IsFinite(value) && value > 0 ? value : fallback;

    static double ReadingTime(string text, double rate, int words)
    {
        const string japanese = @"[\u3040-\u30ff\u3400-\u9fff\uf900-\ufaff\uff66-\uff9f]";
        int count = System.Text.RegularExpressions.Regex.Count(text, japanese);
        if (count > 0)
            words = ScriptStatistics.WordCount(System.Text.RegularExpressions.Regex.Replace(text, japanese, " "));
        return count / 7d + words * 60d / rate;
    }

    static int Pages(ScriptProject project, List<Character> cast)
    {
        double lines = 0;
        foreach (var line in ScriptText.Lines(project, cast))
        {
            int width = line.Style switch { "Dialogue" => 35, "Parenthetical" => 25, _ => 60 };
            foreach (var part in line.Text.AsSpan().EnumerateLines())
                lines += Math.Max(1, (part.Length + width - 1) / width);
            if (line.Style is "Dialogue" or "Action") lines += 0.5;
        }
        return Math.Max(1, (int)Math.Ceiling(lines / 54));
    }

    public static TimingReport Calculate(ScriptProject project, IEnumerable<Character> cast, TimingProfile? profile = null)
    {
        profile ??= new();
        var dialogue = Math.Clamp(Safe(profile.DialogueWordsPerMinute, 150), 1, 10000);
        var action = Math.Clamp(Safe(profile.ActionWordsPerMinute, 190), 1, 10000);
        var factor = Math.Clamp(Safe(profile.Calibration, 1), 0.25, 4);
        TimeSpan Duration(double seconds) => TimeSpan.FromTicks((long)Math.Round(seconds * factor * TimeSpan.TicksPerSecond));

        var catalog = cast.ToList();
        var stats = ScriptStatistics.Calculate(project, catalog);
        var participants = stats.ToDictionary(row => row.Id, _ => new Participation());
        var scenes = new List<SceneTiming>();
        for (int i = 0; i < project.Scenes.Count; i++)
        {
            var scene = project.Scenes[i];
            var ids = new HashSet<string>();
            double voice = 0, movement = 0, visible = 0;
            int words = 0;
            foreach (var block in scene.Blocks)
            {
                if (string.IsNullOrWhiteSpace(block.Text)) continue;
                switch (block.Kind)
                {
                    case BlockKind.Dialogue:
                        var id = block.CharacterId ?? "";
                        ids.Add(id);
                        var person = participants[id];
                        int count = ScriptStatistics.WordCount(block.Text);
                        // Las cifras siguen el modo guardado, igual que ScriptStatistics.
                        if (ScriptStatistics.Spoken(block.Mode))
                        {
                            words += count;
                            if (person.First < 0) person.First = i;
                            person.Last = i;
                            person.Longest = Math.Max(person.Longest, count);
                        }
                        var mode = DialoguePresentation.Effective(block);
                        if (mode == VoiceMode.Written) goto case BlockKind.Screen;
                        double seconds = ReadingTime(block.Text, mode == VoiceMode.Singing ? dialogue * 0.6 : dialogue, count) + 0.4;
                        voice += seconds;
                        person.Seconds += seconds;
                        break;
                    case BlockKind.Screen:
                    case BlockKind.Hud or BlockKind.ObjectText:
                        visible += Math.Max(1.5, ReadingTime(block.Text, 200, ScriptStatistics.WordCount(block.Text)));
                        break;
                    case BlockKind.Action or BlockKind.Subjective or BlockKind.Sound or BlockKind.Camera
                        or BlockKind.InsertShot or BlockKind.Montage or BlockKind.Imported:
                        movement += Math.Max(1, ReadingTime(block.Text, action, ScriptStatistics.WordCount(block.Text)));
                        break;
                    case BlockKind.Transition:
                        movement++;
                        break;
                }
            }
            var v = Duration(voice);
            var a = Duration(movement);
            var t = Duration(visible);
            scenes.Add(new(i, scene.Id, ScriptText.Heading(project, i), v + a + t, v, a, t, words, [..ids]));
        }

        int spoken = stats.Sum(row => row.Spoken);
        var characters = stats.Select(row =>
        {
            var person = participants[row.Id];
            return new CharacterTiming(row.Id, row.Name, Duration(person.Seconds), row.Spoken / (double)Math.Max(1, spoken),
                row.Spoken, row.Words, row.Scenes, person.First, person.Last, person.Longest, row.Thoughts, row.Songs, row.Written);
        }).ToList();
        var total = TimeSpan.FromTicks(scenes.Sum(s => s.Duration.Ticks));
        var ratio = total.Ticks == 0 ? 0 : scenes.Sum(s => s.Voice.Ticks) / (double)total.Ticks;
        return new(total, total * (factor == 1 ? 0.8 : 0.9), total * (factor == 1 ? 1.2 : 1.1),
            Pages(project, catalog), stats.Sum(row => row.Words), ratio, scenes, characters);
    }

    /// <summary>Perfil cuya estimación para este guion coincide con la duración real indicada.</summary>
    public static TimingProfile Calibrate(ScriptProject project, IEnumerable<Character> cast, TimingProfile profile, TimeSpan actual)
    {
        if (actual <= TimeSpan.Zero) throw new InvalidDataException("La duración real debe ser mayor que cero.");
        var baseline = Calculate(project, cast, profile with { Calibration = 1 }).Estimate;
        if (baseline == TimeSpan.Zero) throw new InvalidDataException("El guion no tiene contenido para calcular la duración.");
        var factor = Math.Clamp(actual / baseline, 0.25, 4);
        if (Math.Abs(baseline.TotalSeconds * factor - actual.TotalSeconds) > 1)
            throw new InvalidDataException("No se puede alcanzar esa duración con una calibración entre 0,25 y 4.");
        return profile with { Calibration = factor };
    }

    /// <summary>«4:05» o «1:02:09».</summary>
    public static string Format(TimeSpan value) => value.TotalHours >= 1
        ? $"{(long)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}" : $"{value.Minutes}:{value.Seconds:00}";
}
