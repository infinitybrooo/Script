using System.Windows;
using System.Windows.Media;
namespace CheatGuys.Script;
internal static class Readability
{
    internal static Brush CharacterAccent(string? hex)
    {
        if(SystemParameters.HighContrast)return SystemColors.WindowTextBrush;
        Color c;try{c=(Color)ColorConverter.ConvertFromString(hex??"#BCA9DC");}catch{c=Color.FromRgb(188,169,220);}
        static double L(Color color){static double F(byte value){var s=value/255d;return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);}return .2126*F(color.R)+.7152*F(color.G)+.0722*F(color.B);}
        // Display-only adjustment against the current paper; the saved color is never touched.
        if(StudioThemeService.Palette.IsDark){var bg=L(Color.FromRgb(34,35,41));for(int i=0;i<32&&(L(c)+.05)/(bg+.05)<4.5;i++)c=Color.FromRgb((byte)Math.Min(255,c.R+8),(byte)Math.Min(255,c.G+8),(byte)Math.Min(255,c.B+8));}
        else{var paper=(Color)ColorConverter.ConvertFromString(StudioThemeService.Palette.Surface);var bg=L(paper);for(int i=0;i<32&&(bg+.05)/(L(c)+.05)<4.5;i++)c=Color.FromRgb((byte)Math.Max(0,c.R-8),(byte)Math.Max(0,c.G-8),(byte)Math.Max(0,c.B-8));}
        return new SolidColorBrush(c);
    }
}
