using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;

// Lectura tolerante de la preferencia: solo se admite un nombre conocido; lo demás vuelve al valor por defecto.
public static class ThemePreference
{
    public static StudioThemeMode Mode(string? stored)=>Read(stored,StudioThemeMode.System);
    public static StudioAccent Accent(string? stored)=>Read(stored,StudioTheme.DefaultAccent);
    static T Read<T>(string? stored,T fallback)where T:struct,Enum
    {
        foreach(var value in Enum.GetValues<T>())if(string.Equals(value.ToString(),stored?.Trim(),StringComparison.OrdinalIgnoreCase))return value;
        return fallback;
    }
}
