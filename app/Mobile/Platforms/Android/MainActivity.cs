using Android.App;
using Android.Content.PM;
using Android.OS;

namespace InfinityScript.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
 protected override void OnCreate(Bundle? savedInstanceState){base.OnCreate(savedInstanceState);Window?.SetSoftInputMode(Android.Views.SoftInput.AdjustResize);StudioThemeService.PaintBars(this);}
 public override void OnConfigurationChanged(Android.Content.Res.Configuration newConfig){base.OnConfigurationChanged(newConfig);StudioThemeService.SystemChanged();}
}
