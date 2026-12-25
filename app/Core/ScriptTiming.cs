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
    public static TimingReport Calculate(ScriptProject project, IEnumerable<Character> cast, TimingProfile? profile = null) => throw new NotImplementedException();
    /// <summary>Perfil cuya estimación para este guion coincide con la duración real indicada.</summary>
    public static TimingProfile Calibrate(ScriptProject project, IEnumerable<Character> cast, TimingProfile profile, TimeSpan actual) => throw new NotImplementedException();
    /// <summary>«4:05» o «1:02:09».</summary>
    public static string Format(TimeSpan value) => throw new NotImplementedException();
}
