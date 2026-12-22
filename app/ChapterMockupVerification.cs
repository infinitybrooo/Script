using System.Text.Json;
using System.Windows.Automation;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
using InfinityScript.Verification;
namespace CheatGuys.Script;

public partial class MainWindow
{
    async Task VerifyChapterMockups(string folder)
    {
        Directory.CreateDirectory(folder);
        var checks=new List<string>();
        void Check(bool ok,string text)=>checks.Add((ok?"PASS ":"FAILED ")+text);
        IEnumerable<T> All<T>(DependencyObject root) where T:DependencyObject
        {
            if(root is T found)yield return found;
            for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                foreach(var child in All<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
        }
        async Task Capture(Window window,string name)
        {
            var view=(FrameworkElement)window.Content;
            window.Content=null;
            foreach(var (mode,accent,key) in new[]{(StudioThemeMode.Dark,StudioAccent.Lavender,"oscuro"),(StudioThemeMode.Light,StudioAccent.Coral,"claro")})
            {
                StudioThemeService.Set(mode,accent);
                var frame=new Border{Child=view,Background=ExteriorUi.Brush("AppBackground"),Width=1100,Height=824};
                System.Windows.Documents.TextElement.SetFontFamily(frame,StudioAppearance.Font);
                System.Windows.Documents.TextElement.SetFontSize(frame,15);
                frame.Measure(new Size(1100,824));frame.Arrange(new Rect(0,0,1100,824));
                await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                frame.UpdateLayout();
                Check(view.ActualWidth==1100&&view.ActualHeight==824,name+" "+key+" 1100×824");
                if(name=="Etapas")
                {
                    var editors=All<ListBoxItem>(view).ToList();
                    Check(editors.Count==5&&editors.Count(item=>item.IsSelected)==3&&editors.Last().IsSelected&&editors.All(item=>item.Template.FindName("Mark",item) is FrameworkElement mark&&(mark.Visibility==Visibility.Visible)==item.IsSelected),"Casillas y cuenta ausente "+key);
                }
                if(name=="Busqueda")Check(All<Button>(view).Count(b=>AutomationProperties.GetName(b)=="Ir al texto")==5&&All<TextBlock>(view).Count(t=>t.Inlines.OfType<System.Windows.Documents.Run>().Any(r=>r.Text=="señal"&&r.Background!=null))==5,"Cinco coincidencias resaltadas "+key);
                if(name=="Revisiones")Check(All<TextBlock>(view).Count(t=>t.Text=="ANTES")==3&&All<TextBlock>(view).Count(t=>t.Text=="DESPUÉS")==3,"Tres pares de impacto "+key);
                var bitmap=new RenderTargetBitmap(1100,824,96,96,PixelFormats.Pbgra32);
                bitmap.Render(frame);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using var output=File.Create(Path.Combine(folder,name+"-"+key+".png"));png.Save(output);
                frame.Child=null;
            }
            window.Close();
        }
        try
        {
            var service=new WorkflowFixtureService();
            var chapter=(await service.Production())[0] with{ProjectName="La última estación",Title="El andén vacío",Episode="E02",Season=1};
            var snapshot=(await service.Workflow(chapter.ProjectId,chapter.DocumentId)) with{Workflow=new("draft",1,["a","c","gone4821"])};
            var detail=new WorkflowDetailWindow(service,chapter,_=>{});
            detail.Render(snapshot,[new("1","b","review","Ya cerré la pausa de la escena 3 y quiero lectura de mesa esta semana.",1,snapshot.Revision,snapshot.Hash!,"pending",new DateTime(2026,12,20,18,5,0,DateTimeKind.Local).ToUniversalTime().Subtract(DateTime.UnixEpoch).Ticks/10000,ActorName:"Bruno")],
                [new("a","Elena · edición"),new("b","Bruno · edición"),new("c","Ana Ruiz · edición"),new("d","Ana Ruiz · lectura")]);
            await Capture(detail,"Etapas");
            var project=new StudioProject{Name="La última estación",Documents=Enumerable.Range(1,8).Select(i=>new CatalogDocument{Season=1}).ToList()};
            SeasonHit Hit(int episode,string title,int scene,string value)=>new(Guid.NewGuid(),1,$"E{episode:00}",title,"","","Escena "+scene,null,value,null);
            var search=SeasonWindow(project,_=>false,new([
                Hit(3,"La señal",2,"…cuando la señal se apagó, nadie en el andén dijo nada."),
                Hit(3,"La señal",5,"…Elena mira cómo la señal roja sigue encendida."),
                Hit(5,"El tren de las 4:10",1,"—Estamos sin señal desde la vía 3 —dice Bruno."),
                Hit(6,"Mara en la vía 3",4,"Mara repite la señal dos veces, despacio."),
                Hit(8,"Iván calla",3,"…Iván no responde a la señal del tren.")],[],null));
            await Capture(search,"Busqueda");
            _project=new ScriptProject{Title="La señal",Episode="E03",Characters=[new(){Id="a",Name="Elena"},new(){Id="b",Name="Bruno"}]};
            _sceneIndex=0;
            var at=new DateTimeOffset(new DateTime(2026,12,18,16,44,0,DateTimeKind.Local)).ToUnixTimeMilliseconds();
            var scene=ActiveScene.Id;
            var board=new ReviewBoard("fixture",null,true,false,
                [new(Guid.NewGuid(),"Lectura de mesa","Bruno",at,"b"),new(Guid.NewGuid(),"Primer borrador","Elena",at-86400000,"a")],
                [new(Guid.NewGuid(),scene,null,scene,"1 · INT. ESTACIÓN — DÍA","Revisar la pausa antes de responder.","Bruno","Elena",at,"open",1)],null);
            ImpactChange Change(int index,string actor,string before,string after)
            {
                ImpactSide Side(string value)=>new(scene.ToString(),index,new(actor,null,value,null,null,null,"Dialogue"),"1",0);
                return new(index.ToString(),Side(before),Side(after),[actor],["modified"],"fixture","Grabar réplica");
            }
            var sources=board.Revisions.AsEnumerable().Reverse().Select(r=>new{id=r.Id,fingerprint=r.Fingerprint}).ToArray();
            var changes=new[]{Change(0,"a","Llegué tarde.","Llegué justo a tiempo."),Change(1,"a","No sé si vuelvo.","Todavía no sé si vuelvo."),Change(2,"b","Ya cerraron.","Cerraron hace una hora.")};
            var reviews=new SceneReviews(_=>Task.FromResult(JsonSerializer.SerializeToElement(new{from=sources[0].id,to=sources[1].id,sources,changes,next=(string?)null})));
            var review=ReviewWindow(reviews,board,()=>true);
            review.ShowInTaskbar=false;review.ShowActivated=false;review.Opacity=0;review.Show();review.UpdateLayout();
            All<Button>(review).Single(b=>AutomationProperties.GetName(b)=="Calcular impacto").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Capture(review,"Revisiones");
            foreach(var (mode,accent,key) in new[]{(StudioThemeMode.Dark,StudioAccent.Lavender,"oscuro"),(StudioThemeMode.Light,StudioAccent.Coral,"claro")})
            {
                StudioThemeService.Set(mode,accent);
                foreach(var success in new[]{true,false})
                {
                    var title="Infinity Script · Acceso "+Guid.NewGuid().ToString("N");
                    var page=StudioAccount.GoogleReturnPage(title,success,"clave");
                    Check(page.Contains("href=\"/volver?k=clave\"")&&page.Contains("Volver a la app")&&page.Contains("href=\"/reintentar?k=clave\"")==!success&&!StudioAccount.GoogleReturnPage(title,success).Contains("<nav"),"Botones del retorno "+key+" "+success);
                    Check(page.Contains("<title>"+System.Net.WebUtility.HtmlEncode(title)+"</title>")&&!page.Contains("https:")&&!page.Contains("http:")&&!page.Contains("<button")&&page.Contains(success?"Acceso completado":"No se completó el acceso"),"Retorno local "+key+" "+success);
                    File.WriteAllText(Path.Combine(folder,(success?"Google-":"Error-")+key+".html"),page);
                }
            }
        }
        catch(Exception ex){Check(false,ex.ToString());}
        finally{File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);}
    }
}
