namespace InfinityScript.Mobile;
public partial class App : Application {
 public App(){InitializeComponent();StudioThemeService.Start(this);}
 protected override Window CreateWindow(IActivationState? state){var page=new WorkbenchPage();var window=new Window(new NavigationPage(page).Paint(NavigationPage.BarBackgroundColorProperty,"Background").Paint(NavigationPage.BarTextColorProperty,"Ink"));window.Stopped+=async(_,_)=>{page.PausePolling();page.Flush();
#if ANDROID
 DriveQueueWorker.RunSoon(Android.App.Application.Context);
#endif
 await page.AutoPublish(true);};window.Resumed+=async(_,_)=>{page.ResumePolling();await page.ResumeSync();};window.Destroying+=(_,_)=>page.Retire();return window;}
}