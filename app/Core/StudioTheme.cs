namespace CheatGuys.Script.Core;

// Tema y énfasis compartidos por WPF y Android. Sin dependencias de plataforma.
// Valores de maquetas/REGLAS.md (secciones de paleta y «Apariencia»).
public enum StudioThemeMode { System, Dark, Light }

public enum StudioAccent { Lavender, Orchid, Turquoise, Coral, Graphite }

public sealed record StudioPalette(
    string Background, string Surface, string Raised, string Bar,
    string Ink, string Muted, string Line, string Control, string Hover, string Veil,
    string Accent, string OnAccent, string Selected,
    string Draft, string Preliminary, string Review, string Final,
    string Error, string Success, string Pending, string Info,
    bool IsDark);

public static class StudioTheme
{
    public const StudioAccent DefaultAccent = StudioAccent.Lavender;
    public const double SmallTextSize = 12;
    public const double BodyTextSize = 15;
    public const double TitleTextSizeMin = 28;
    public const double TitleTextSizeMax = 35;
    public const int SpaceXs = 4, SpaceSm = 8, SpaceMd = 12, SpaceLg = 16, SpaceXl = 24;

    public static StudioPalette Resolve(StudioThemeMode mode, StudioAccent accent, bool systemIsDark = true)
    {
        var dark = mode switch { StudioThemeMode.Dark => true, StudioThemeMode.Light => false, _ => systemIsDark };
        var (a, on, sel) = Emphasis(accent, dark);
        return dark
            ? new("#111317", "#1B1D23", "#24252E", "#16171C", "#EEEAF2", "#B9B5C3", "#3C3B45", "#75727F", "#2C2D36", "#9E000000",
                a, on, sel, "#B9B5C3", "#8EC5FF", "#F2C07A", "#7FD6A4", "#FF9C9C", "#7FD6A4", "#F2C07A", "#8EC5FF", true)
            : new("#F6F5F9", "#FFFFFF", "#EFEDF4", "#FBFAFD", "#1B1A22", "#57536A", "#DEDBE6", "#86829A", "#E8E6EF", "#661B1A22",
                a, on, sel, "#57536A", "#1D5FB4", "#8A5300", "#1B7348", "#B42318", "#1B7348", "#8A5300", "#1D5FB4", false);
    }

    static (string Accent, string OnAccent, string Selected) Emphasis(StudioAccent accent, bool dark) => (accent, dark) switch
    {
        (StudioAccent.Orchid, true) => ("#F2A7CF", "#33122A", "#3A2531"),
        (StudioAccent.Orchid, false) => ("#A8326F", "#FFFFFF", "#F8E3EE"),
        (StudioAccent.Turquoise, true) => ("#7DD3D3", "#0B2A2A", "#1E3334"),
        (StudioAccent.Turquoise, false) => ("#0F7272", "#FFFFFF", "#DDF1F1"),
        (StudioAccent.Coral, true) => ("#FFB199", "#3A1608", "#3A2822"),
        (StudioAccent.Coral, false) => ("#B2441F", "#FFFFFF", "#FBE6DE"),
        (StudioAccent.Graphite, true) => ("#D6D3DE", "#1B1A22", "#2E2D36"),
        (StudioAccent.Graphite, false) => ("#3D3A48", "#FFFFFF", "#E6E4EC"),
        (_, true) => ("#C9ACFA", "#211333", "#30283E"),
        _ => ("#6C45C4", "#FFFFFF", "#ECE4FB"),
    };
}
