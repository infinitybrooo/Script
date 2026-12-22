using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;

// Resuelve el tema con Core y publica sus colores como recursos de aplicación «ibs.*».
internal static class StudioThemeService
{
    internal static StudioThemeMode Mode{get;private set;}
    internal static StudioAccent Accent{get;private set;}
    internal static StudioPalette Palette{get;private set;}=StudioTheme.Resolve(StudioThemeMode.Dark,StudioTheme.DefaultAccent);
    internal static event Action? Changed;

    internal static void Start(Application app)
    {
        Mode=ThemePreference.Mode(Stored("theme"));Accent=ThemePreference.Accent(Stored("accent"));
        app.RequestedThemeChanged+=(_,_)=>Publish(app);
        Apply(app);
    }

    internal static void Choose(StudioThemeMode mode,StudioAccent accent)
    {
        Mode=mode;Accent=accent;
        Preferences.Default.Set("theme",mode.ToString());Preferences.Default.Set("accent",accent.ToString());
        if(Application.Current is{} app)Apply(app);
    }

    internal static void SystemChanged(){if(Application.Current is{} app)Publish(app);}

    // La muestra de cada énfasis usa el tema que se está viendo.
    internal static StudioPalette Preview(StudioAccent accent)=>StudioTheme.Resolve(Palette.IsDark?StudioThemeMode.Dark:StudioThemeMode.Light,accent);

    static string? Stored(string key){try{return Preferences.Default.Get(key,"");}catch(Exception){return null;}}

    static void Apply(Application app)
    {
        app.UserAppTheme=Mode switch{StudioThemeMode.Dark=>AppTheme.Dark,StudioThemeMode.Light=>AppTheme.Light,_=>AppTheme.Unspecified};
        Publish(app);
    }

    static void Publish(Application app)
    {
        var systemIsDark=app.PlatformAppTheme!=AppTheme.Light;
#if ANDROID
        // Con la aplicación abierta MAUI no siempre avisa del cambio; el modo del teléfono se lee del sistema.
        if(Android.Content.Res.Resources.System?.Configuration is{} phone)systemIsDark=(phone.UiMode&Android.Content.Res.UiMode.NightMask)!=Android.Content.Res.UiMode.NightNo;
#endif
        var p=Palette=StudioTheme.Resolve(Mode,Accent,systemIsDark);
        foreach(var (key,hex) in new[]{("Background",p.Background),("Surface",p.Surface),("Raised",p.Raised),("Bar",p.Bar),("Ink",p.Ink),("Muted",p.Muted),("Line",p.Line),("Control",p.Control),("Hover",p.Hover),("Veil",p.Veil),
            ("Accent",p.Accent),("OnAccent",p.OnAccent),("Selected",p.Selected),("Draft",p.Draft),("Preliminary",p.Preliminary),("Review",p.Review),("Final",p.Final),("Error",p.Error),("Success",p.Success),("Pending",p.Pending),("Info",p.Info)})
            app.Resources["ibs."+key]=Color.FromArgb(hex);
#if ANDROID
        PaintBars(Platform.CurrentActivity);
#endif
        Changed?.Invoke();
    }

#if ANDROID
    // Iconos oscuros sobre tema claro y claros sobre oscuro, arriba y abajo.
    internal static void PaintBars(Android.App.Activity? activity)
    {
        if(activity?.Window is not{DecorView: {} decor} window)return;
        var bars=AndroidX.Core.View.WindowCompat.GetInsetsController(window,decor);
        if(bars==null)return;
        bars.AppearanceLightStatusBars=!Palette.IsDark;bars.AppearanceLightNavigationBars=!Palette.IsDark;
    }
#endif
}
