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

    // Colores que no son del tema (personaje, recurso de lectura): se derivan al mostrarse y nunca se guardan.
    static readonly Dictionary<string,(string Hex,string? Dark)> derived=[];
    internal static string Character(string? hex)=>Register("ink."+hex,(hex??"",null));
    internal static string Wash(string accent,string dark)=>Register("wash."+accent+dark,(accent,dark));
    static string Register(string key,(string,string?) value)
    {
        derived[key]=value;
        if(Application.Current is{} app)
        {
            var resource="ibs."+key;
            var color=Derived(value);
            if(!app.Resources.TryGetValue(resource,out var current)||!color.Equals(current))
                app.Resources[resource]=color;
        }
        return key;
    }
    static Color Derived((string Hex,string? Dark) value)=>Color.FromArgb(value.Dark is{} dark
        ?Palette.IsDark?dark:ThemePreference.Wash(value.Hex,Palette.Surface)
        :Palette.IsDark?ThemePreference.Hex(value.Hex):ThemePreference.Readable(value.Hex,Palette.Selected));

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
        app.Resources["ibs.Transparent"]=Colors.Transparent;
        // Fondo de avisos: 14 % del color de estado sobre la superficie.
        foreach(var (key,hex) in new[]{("Pending",p.Pending),("Success",p.Success),("Error",p.Error),("Info",p.Info)})
        {
            app.Resources["ibs."+key+"Wash"]=Color.FromArgb(ThemePreference.Wash(hex,p.Surface));
            app.Resources["ibs."+key+"Halo"]=Color.FromArgb(ThemePreference.Wash(hex,p.Raised));
        }
        foreach(var entry in derived)app.Resources["ibs."+entry.Key]=Derived(entry.Value);
#if ANDROID
        PaintBars(Platform.CurrentActivity);
#endif
        Changed?.Invoke();
    }

#if ANDROID
    // Iconos oscuros sobre tema claro y claros sobre oscuro, arriba y abajo.
    internal static void PaintBars(Android.App.Activity? activity)
    {
        Paint(activity?.Window);
        // Cada diálogo modal es otra ventana, con sus propios iconos de barra.
        if(activity is AndroidX.Fragment.App.FragmentActivity host)
            foreach(var dialog in host.SupportFragmentManager.Fragments.OfType<AndroidX.Fragment.App.DialogFragment>())Paint(dialog.Dialog?.Window);
    }

    static void Paint(Android.Views.Window? window)
    {
        if(window?.DecorView is not{} decor)return;
        // Antes de Android 15 la franja la pinta la ventana; sin esto se queda oscura en el tema claro.
        if(!OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            window.SetStatusBarColor(Android.Graphics.Color.ParseColor(Palette.Background));
            window.SetNavigationBarColor(Android.Graphics.Color.ParseColor(Palette.Surface));
        }
        var bars=AndroidX.Core.View.WindowCompat.GetInsetsController(window,decor);
        if(bars==null)return;
        bars.AppearanceLightStatusBars=!Palette.IsDark;bars.AppearanceLightNavigationBars=!Palette.IsDark;
    }
#endif
}
