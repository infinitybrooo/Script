using CheatGuys.Script.Core;

static class StudioThemeTests
{
    static double Lum(string hex)
    {
        double C(int i) { var v = Convert.ToInt32(hex.Substring(1 + i * 2, 2), 16) / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        return 0.2126 * C(0) + 0.7152 * C(1) + 0.0722 * C(2);
    }
    static double Ratio(string a, string b) { var x = Lum(a); var y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }

    public static void Run(Action<bool, string> check)
    {
        var modes = new[] { StudioThemeMode.Dark, StudioThemeMode.Light };
        var accents = Enum.GetValues<StudioAccent>();
        check(accents.Length == 5, "tema: cinco énfasis cerrados");
        var all = true;
        foreach (var m in modes) foreach (var a in accents)
        {
            var p = StudioTheme.Resolve(m, a);
            string n = $"{m}/{a}";
            bool ok = true;
            foreach (var bg in new[] { p.Background, p.Surface })
            {
                foreach (var t in new[] { p.Ink, p.Muted, p.Draft, p.Preliminary, p.Review, p.Final, p.Error, p.Success, p.Pending, p.Info })
                    if (Ratio(t, bg) < 4.5) { ok = false; Console.WriteLine($"  contraste texto {t} sobre {bg} en {n}: {Ratio(t, bg):0.00}"); }
                if (Ratio(p.Control, bg) < 3) { ok = false; Console.WriteLine($"  control sobre {bg} en {n}: {Ratio(p.Control, bg):0.00}"); }
                if (Ratio(p.Accent, bg) < 3) { ok = false; Console.WriteLine($"  énfasis sobre {bg} en {n}"); }
            }
            if (Ratio(p.OnAccent, p.Accent) < 4.5) { ok = false; Console.WriteLine($"  texto sobre énfasis en {n}: {Ratio(p.OnAccent, p.Accent):0.00}"); }
            if (p.IsDark != (m == StudioThemeMode.Dark)) ok = false;
            all &= ok;
        }
        check(all, "tema: contraste de texto, estados, control y énfasis en las 10 combinaciones");
        check(StudioTheme.Resolve(StudioThemeMode.System, StudioTheme.DefaultAccent, true).IsDark
            && !StudioTheme.Resolve(StudioThemeMode.System, StudioTheme.DefaultAccent, false).IsDark, "tema: Sistema resuelve según el parámetro");
        var d = StudioTheme.Resolve(StudioThemeMode.Dark, StudioAccent.Lavender);
        check(d.Background == StudioVisualTokens.Background && d.Surface == StudioVisualTokens.Surface && d.Raised == StudioVisualTokens.Raised
            && d.Ink == StudioVisualTokens.Ink && d.Muted == StudioVisualTokens.Muted && d.Accent == StudioVisualTokens.Accent
            && d.OnAccent == StudioVisualTokens.OnAccent && d.Selected == StudioVisualTokens.Selected && d.Line == StudioVisualTokens.Line
            && d.Hover == StudioVisualTokens.Hover, "tema: oscuro Lavanda coincide con las constantes existentes");
    }
}
