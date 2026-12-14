using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

public partial class MainWindow
{
    async Task VerifyExteriorViews(string folder,List<string> checks)
    {
        void Check(bool ok,string message){if(!ok)throw new IOException(message);checks.Add("PASS "+message);}
        IEnumerable<T> Descendants<T>(DependencyObject node) where T:DependencyObject{for(var i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){var child=VisualTreeHelper.GetChild(node,i);if(child is T match)yield return match;foreach(var descendant in Descendants<T>(child))yield return descendant;}}
        void Capture(string name){UpdateLayout();var image=new RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);image.Render(this);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using var output=File.Create(Path.Combine(folder,name));encoder.Save(output);}
        var previous=_studioCatalog;var catalog=new StudioCatalog(Path.Combine(folder,"exterior-fixtures"));
        var project=new StudioProject{Name="Producción de ensayo con un nombre extenso para revisar el espacio disponible y la legibilidad de los títulos en la biblioteca",Characters=[new(){Id="qa-a",FullName="Persona de prueba A",Name="PRUEBA A",ProfileFields=new(){["hierarchy"]="Protagonista"}},new(){Id="qa-b",FullName="Persona de prueba B",Name="PRUEBA B",ProfileFields=new(){["hierarchy"]="Principal"}}]};
        project.Documents=Enumerable.Range(1,1000).Select(n=>new CatalogDocument{DocumentId=Guid.NewGuid(),ProjectId=project.ProjectId,Title=$"Guion de ensayo {n:0000} · título extenso para comprobar su lectura",Season=1,Episode=n.ToString(),Category=ScriptCategory.Episode,Location=Path.Combine(catalog.Root,$"fixture-{n}.cgs.json")}).ToList();
        void Write(IReadOnlyList<StudioProject> rows){
            Directory.CreateDirectory(catalog.Root);
            File.WriteAllText(Path.Combine(catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(rows,ProjectCodec.Options));
            var access=rows.Select(p=>new RemoteStudioProject(p.ProjectId.ToString(),p.Name,"drive")).ToList();
            _nativeAccountOverride=new StudioAccount(Path.Combine(folder,"project-access"),new AccessFixture(project.ProjectId,projects:access));
            _apiAccountOverride=_nativeAccountOverride;
        }
        try{
            _studioCatalog=catalog;ExteriorNavigation.Project=null;ExteriorNavigation.Search="";ExteriorNavigation.ProjectSearch="";ExteriorNavigation.Category=null;Write([project]);
            foreach(var size in new[]{(1440d,920d),(960d,600d),(1920d,1080d)}){Width=size.Item1;Height=size.Item2;ShowStudioHome();Capture($"exterior-home-{size.Item1:0}.png");((StudioLibraryView)HomeSurface.Content).Library(project.ProjectId);UpdateLayout();var list=Descendants<ListBox>(HomeSurface).Single();Check(list.Items.Count==1000&&list.ActualHeight>100,$"1000-row library remains usable at {size.Item1:0}x{size.Item2:0}");Check(Descendants<ListBoxItem>(list).Count()<1000,"document list recycles visual containers");Capture($"exterior-library-{size.Item1:0}.png");}
            var query=Descendants<TextBox>(HomeSurface).Single(t=>AutomationProperties.GetName(t)=="Buscar título o capítulo");query.Text="0999";UpdateLayout();Check(Descendants<ListBox>(HomeSurface).Single().Items.Count==1,"episode search filters a large native library");ShowStudioHome();UpdateLayout();Check(Descendants<ListBox>(HomeSurface).Single().Items.Count==1,"returning restores production and search context");
            var people=Descendants<Button>(HomeSurface).Single(b=>AutomationProperties.GetName(b)=="Personajes");people.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));UpdateLayout();Check(Descendants<ListBox>(HomeSurface).Single().Items.Count==2,"external character list keeps the production cast");Capture("exterior-characters.png");
            var many=Enumerable.Range(1,29).Select(n=>new StudioProject{Name=$"Otra producción de ensayo {n:00}"}).Prepend(project).ToList();Write(many);ExteriorNavigation.Project=null;ShowStudioHome();Capture("exterior-30-projects.png");Check(Descendants<Button>(HomeSurface).Count(b=>AutomationProperties.GetName(b).StartsWith("Opciones de "))==30,"all thirty project entries remain reachable");
            var account=new ExteriorAccountWindow(new StudioAccount(Path.Combine(folder,"empty-exterior-identity")),()=>{}){Owner=this};account.Show();await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);await Task.Delay(100);Check(Descendants<Button>(account).Any(b=>AutomationProperties.GetName(b)=="Iniciar con Google"),"exterior account exposes sign-in without an authenticated request");account.UpdateLayout();var bitmap=new RenderTargetBitmap((int)account.ActualWidth,(int)account.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(account);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var output=File.Create(Path.Combine(folder,"exterior-account.png")))png.Save(output);account.Close();
            var dpi=VisualTreeHelper.GetDpi(this);File.WriteAllText(Path.Combine(folder,"native-dpi.json"),JsonSerializer.Serialize(new{dpi.DpiScaleX,dpi.DpiScaleY,Note="Observed native monitor scale; other Windows DPI settings were not changed."}));
        }finally{_studioCatalog=previous;}
    }
}
