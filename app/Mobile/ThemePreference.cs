using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;

// Lectura tolerante de la preferencia: solo se admite un nombre conocido; lo demás vuelve al valor por defecto.
public static class ThemePreference
{
    public static StudioThemeMode Mode(string? stored)=>Read(stored,StudioThemeMode.System);
    public static StudioAccent Accent(string? stored)=>Read(stored,StudioTheme.DefaultAccent);
    // Color de personaje válido; uno ilegible cae en el lavanda neutro.
    public static string Hex(string? stored)=>stored is{Length:7}&&stored[0]=='#'&&stored.Skip(1).All(Uri.IsHexDigit)?stored:"#BCA9DC";

    // Igual que Readability.CharacterAccent de Windows en Claro: oscurece hasta 4,5:1, solo para mostrar.
    public static string Readable(string? stored,string paper)
    {
        var c=Channels(Hex(stored));var back=Luminance(Channels(paper));
        for(var i=0;i<32&&(back+.05)/(Luminance(c)+.05)<4.5;i++)c=c.Select(v=>Math.Max(0,v-8)).ToArray();
        return Join(c);
    }

    // Fondo tenue de un recurso de lectura en Claro: 14 % de su color sobre la superficie.
    public static string Wash(string accent,string surface)=>Join(Channels(Hex(accent)).Zip(Channels(surface),(a,s)=>(int)Math.Round(s+(a-s)*.14)).ToArray());

    static int[] Channels(string hex)=>[Convert.ToInt32(hex.Substring(1,2),16),Convert.ToInt32(hex.Substring(3,2),16),Convert.ToInt32(hex.Substring(5,2),16)];
    static string Join(int[] c)=>$"#{c[0]:X2}{c[1]:X2}{c[2]:X2}";
    static double Luminance(int[] c)
    {
        static double F(int value){var s=value/255d;return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);}
        return .2126*F(c[0])+.7152*F(c[1])+.0722*F(c[2]);
    }

    static T Read<T>(string? stored,T fallback)where T:struct,Enum
    {
        foreach(var value in Enum.GetValues<T>())if(string.Equals(value.ToString(),stored?.Trim(),StringComparison.OrdinalIgnoreCase))return value;
        return fallback;
    }
}
