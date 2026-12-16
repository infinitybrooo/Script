namespace InfinityScript.Mobile;
public partial class App : Application {
 public App(){InitializeComponent();UserAppTheme=AppTheme.Dark;}
 protected override Window CreateWindow(IActivationState? state){var page=new WorkbenchPage();var window=new Window(new NavigationPage(page){BarBackgroundColor=Color.FromArgb("#111317"),BarTextColor=Colors.White});window.Stopped+=async(_,_)=>{page.Flush();await page.AutoPublish(true);};window.Resumed+=async(_,_)=>await page.ResumeSync();window.Destroying+=(_,_)=>page.Flush();return window;}
}