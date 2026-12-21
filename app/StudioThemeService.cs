using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;

// Reads any JSON token as text so a hand-edited desktop.json can never discard the other preferences.
internal sealed class TolerantTextConverter:JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)
    {
        try{var text=reader.TokenType==JsonTokenType.String?reader.GetString():null;reader.Skip();return text;}
        catch(Exception ex)when(ex is InvalidOperationException or JsonException){return null;}
    }
    public override void Write(Utf8JsonWriter writer,string value,JsonSerializerOptions options)=>writer.WriteStringValue(value);
}

// Single owner of theme and accent. Publishes the palette as application brushes that are updated in place,
// so every open window, and every helper that holds a palette brush, changes without a restart.
internal static class StudioThemeService
{
    internal static StudioThemeMode Mode{get;private set;}=StudioThemeMode.Dark;
    internal static StudioAccent Accent{get;private set;}=StudioTheme.DefaultAccent;
    internal static StudioPalette Palette{get;private set;}=StudioTheme.Resolve(StudioThemeMode.Dark,StudioTheme.DefaultAccent);
    internal static event Action? Changed;
    static bool _watching;

    internal static readonly string[] Keys=
    [
        "AppBackground","Surface","Panel","Page","Raised","Input","Bar","Ink","Muted","Line","IdleLine","Control","ControlBorder","Hover","Veil",
        "Accent","SelectedLine","AccentHover","OnAccent","Selected","Draft","Preliminary","Review","Final","Error","Success","Pending","Info"
    ];

    static readonly Dictionary<string,SolidColorBrush> Live=[];
    // Keys whose held brush was frozen by someone else (diagnostics: such holders keep the old color).
    internal static readonly HashSet<string> Frozen=[];
    // Never placed in a Style or Template, so it is never frozen and can follow the palette in place.
    internal static SolidColorBrush Held(string key)
    {
        if(!Live.TryGetValue(key,out var brush))
        {
            var current=Application.Current?.Resources[key] as SolidColorBrush;
            Live[key]=brush=new SolidColorBrush(current?.Color??Colors.Transparent);
        }
        return brush;
    }

    internal static bool SystemIsDark()
    {
        try{using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");return key?.GetValue("AppsUseLightTheme") is not 1;}
        catch(Exception ex)when(ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException){return true;}
    }

    internal static string ModeKey(StudioThemeMode mode)=>mode switch{StudioThemeMode.Dark=>"dark",StudioThemeMode.Light=>"light",_=>"system"};
    internal static string AccentKey(StudioAccent accent)=>accent.ToString().ToLowerInvariant();
    internal static StudioThemeMode ParseMode(string? value)=>value?.Trim().ToLowerInvariant() switch{"dark"=>StudioThemeMode.Dark,"light"=>StudioThemeMode.Light,_=>StudioThemeMode.System};
    internal static StudioAccent ParseAccent(string? value)=>Enum.TryParse<StudioAccent>(value?.Trim(),true,out var accent)&&Enum.IsDefined(accent)?accent:StudioTheme.DefaultAccent;
    internal static string AccentName(StudioAccent accent)=>accent switch{StudioAccent.Orchid=>"Orquídea",StudioAccent.Turquoise=>"Turquesa",StudioAccent.Coral=>"Coral",StudioAccent.Graphite=>"Grafito",_=>"Lavanda"};
    internal static string ModeName(StudioThemeMode mode)=>mode switch{StudioThemeMode.Dark=>"Oscuro",StudioThemeMode.Light=>"Claro",_=>"Sistema"};

    internal static StudioPalette PaletteFor(StudioThemeMode mode,StudioAccent accent)=>StudioTheme.Resolve(mode,accent,SystemIsDark());

    internal static void Set(StudioThemeMode mode,StudioAccent accent)
    {
        Mode=mode;Accent=accent;
        if(!_watching){_watching=true;SystemEvents.UserPreferenceChanged+=(_,e)=>{if(Mode==StudioThemeMode.System&&e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color)Application.Current?.Dispatcher.BeginInvoke(Publish);};}
        Publish();
    }

    static void Publish()
    {
        var palette=PaletteFor(Mode,Accent);Palette=palette;
        var app=Application.Current;
        if(app!=null)
        {
            Color C(string hex)=>(Color)ColorConverter.ConvertFromString(hex);
            var hover=Mix(palette.Accent,palette.IsDark?"#FFFFFF":"#000000",palette.IsDark?0.30:0.18);
            string Hex(string key)=>key switch
            {
                "AppBackground"=>palette.Background,"Surface" or "Panel" or "Page"=>palette.Surface,"Raised" or "Input"=>palette.Raised,"Bar"=>palette.Bar,
                "Ink"=>palette.Ink,"Muted"=>palette.Muted,"Line" or "IdleLine"=>palette.Line,"Control" or "ControlBorder"=>palette.Control,"Hover"=>palette.Hover,"Veil"=>palette.Veil,
                "Accent" or "SelectedLine"=>palette.Accent,"AccentHover"=>hover,"OnAccent"=>palette.OnAccent,"Selected"=>palette.Selected,
                "Draft"=>palette.Draft,"Preliminary"=>palette.Preliminary,"Review"=>palette.Review,"Final"=>palette.Final,
                "Error"=>palette.Error,"Success"=>palette.Success,"Pending"=>palette.Pending,_=>palette.Info
            };
            foreach(var key in Keys)
            {
                var color=C(Hex(key));
                // Styles and templates may freeze what they reference, so DynamicResource users get a fresh brush each time,
                // while code that holds a brush from ExteriorUi.Brush keeps a separate one that is updated in place.
                app.Resources[key]=new SolidColorBrush(color);
                var held=Held(key);
                if(held.IsFrozen){Frozen.Add(key);Live[key]=new SolidColorBrush(color);}else held.Color=color;
            }
            app.Resources["WindowBackground"]=app.Resources["AppBackground"];
            foreach(var themes in app.Resources.MergedDictionaries.OfType<Wpf.Ui.Markup.ThemesDictionary>())themes.Theme=palette.IsDark?Wpf.Ui.Appearance.ApplicationTheme.Dark:Wpf.Ui.Appearance.ApplicationTheme.Light;
        }
        Changed?.Invoke();
    }

    static string Mix(string from,string to,double amount)
    {
        var a=(Color)ColorConverter.ConvertFromString(from);var b=(Color)ColorConverter.ConvertFromString(to);
        byte M(byte x,byte y)=>(byte)Math.Round(x+(y-x)*amount);
        return $"#{M(a.R,b.R):X2}{M(a.G,b.G):X2}{M(a.B,b.B):X2}";
    }
}
