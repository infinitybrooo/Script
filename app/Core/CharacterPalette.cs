namespace CheatGuys.Script.Core;

/// <summary>Color con el que un personaje aparece en las estadísticas. Temporary indica que su ficha no tiene uno propio.</summary>
public sealed record CharacterColor(string Hex, bool Temporary);

/// <summary>Reparto de colores para las estadísticas. Solo sirve para mostrar: nunca escribe en las fichas.</summary>
public static class CharacterPalette
{
    // Valor con el que nace toda ficha: equivale a no haber elegido color.
    public const string Unassigned = "#BCA9DC";

    // Mismo orden y tono en ambos temas; contraste ≥3:1 y vecinos distinguibles también con daltonismo.
    static readonly string[] Dark = ["#338CED", "#E76624", "#00A888", "#D28E05", "#E24D8B", "#0AAC23", "#9887EF", "#EB6263"];
    static readonly string[] Light = ["#257DE0", "#E96D2E", "#00A685", "#C48600", "#D6729B", "#008A17", "#6A4CE2", "#EC4647"];
    const double TooClose = 0.09;

    public static bool IsAssigned(string? hex) => Valid(hex) && !hex!.Equals(Unassigned, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Conserva los colores de las fichas y reparte los temporales por primera aparición, de modo que un personaje
    /// nuevo no cambie el color de los anteriores. El identificador vacío (sin asignar) recibe el gris de control.
    /// </summary>
    public static IReadOnlyDictionary<string, CharacterColor> Assign(IEnumerable<CharacterTiming> characters, IEnumerable<Character> cast, StudioPalette palette)
    {
        var saved = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var c in cast) saved[c.Id] = c.AccentColor;
        var result = new Dictionary<string, CharacterColor>(StringComparer.Ordinal);
        var pending = new List<CharacterTiming>();
        foreach (var c in characters)
        {
            if (c.Id == "") result[""] = new(palette.Control, false);
            else if (IsAssigned(saved.GetValueOrDefault(c.Id))) result[c.Id] = new(Readable(saved[c.Id], palette), false);
            else pending.Add(c);
        }

        var basic = palette.IsDark ? Dark : Light;
        // Segunda vuelta para repartos grandes: los mismos tonos, más claros en oscuro y más oscuros en claro.
        string[] slots = [.. basic, .. basic.Select(hex => Mix(hex, palette.IsDark ? "#FFFFFF" : "#000000", 0.42))];
        var owned = result.Where(x => x.Key != "").Select(x => Lab(x.Value.Hex)).ToList();
        var free = slots.Where(slot => owned.All(o => Distance(o, Lab(slot)) >= TooClose)).ToList();
        if (free.Count == 0) free = [.. slots];
        int next = 0;
        foreach (var c in pending.OrderBy(c => c.FirstScene < 0 ? int.MaxValue : c.FirstScene).ThenBy(c => c.Id, StringComparer.Ordinal))
            result[c.Id] = new(free[next++ % free.Count], true);
        return result;
    }

    /// <summary>Ajuste solo de presentación, igual que el color de los diálogos en el editor: 4,5:1 sobre el fondo.</summary>
    public static string Readable(string hex, StudioPalette palette)
    {
        var c = Channels(hex);
        var back = Luminance(palette.IsDark ? [34, 35, 41] : Channels(palette.Surface));
        int step = palette.IsDark ? 8 : -8;
        for (int i = 0; i < 32 && Contrast(Luminance(c), back) < 4.5; i++)
            c = [.. c.Select(v => Math.Clamp(v + step, 0, 255))];
        return Join(c);
    }

    static bool Valid(string? hex) => hex is { Length: 7 } && hex[0] == '#' && hex.Skip(1).All(Uri.IsHexDigit);
    static double Contrast(double a, double b) => (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    static int[] Channels(string hex) => [Convert.ToInt32(hex.Substring(1, 2), 16), Convert.ToInt32(hex.Substring(3, 2), 16), Convert.ToInt32(hex.Substring(5, 2), 16)];
    static string Join(int[] c) => $"#{c[0]:X2}{c[1]:X2}{c[2]:X2}";
    static string Mix(string hex, string with, double amount) =>
        Join([.. Channels(hex).Zip(Channels(with), (a, b) => (int)Math.Round(a + (b - a) * amount))]);
    static double Linear(int value) { var s = value / 255d; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); }
    static double Luminance(int[] c) => .2126 * Linear(c[0]) + .7152 * Linear(c[1]) + .0722 * Linear(c[2]);

    static (double L, double A, double B) Lab(string hex)
    {
        var c = Channels(hex);
        double r = Linear(c[0]), g = Linear(c[1]), b = Linear(c[2]);
        double l = Math.Cbrt(.4122214708 * r + .5363325363 * g + .0514459929 * b);
        double m = Math.Cbrt(.2119034982 * r + .6806995451 * g + .1073969566 * b);
        double s = Math.Cbrt(.0883024619 * r + .2817188376 * g + .6299787005 * b);
        return (.2104542553 * l + .793617785 * m - .0040720468 * s, 1.9779984951 * l - 2.428592205 * m + .4505937099 * s,
            .0259040371 * l + .7827717662 * m - .808675766 * s);
    }
    static double Distance((double L, double A, double B) x, (double L, double A, double B) y) =>
        Math.Sqrt(Math.Pow(x.L - y.L, 2) + Math.Pow(x.A - y.A, 2) + Math.Pow(x.B - y.B, 2));
}
