using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

// Solo mide: los tiempos son MEASURE; falla únicamente si se pierde o no llega el texto al modelo.
public partial class MainWindow
{
    async Task VerifyTypingPerformance(string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();var total=Stopwatch.StartNew();
        void Check(bool ok,string name){if(!ok)throw new IOException(name);checks.Add("PASS "+name);}
        async Task Idle()=>await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
        async Task<double> Key(UIElement target,char letter)
        {
            var watch=Stopwatch.StartNew();
            target.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice,new TextComposition(InputManager.Current,target,letter.ToString())){RoutedEvent=TextCompositionManager.TextInputEvent});
            await Idle();return watch.Elapsed.TotalMilliseconds;
        }
        void Measure(string name,List<double> all)
        {
            var times=all.Skip(10).Order().ToList();var n=times.Count;
            checks.Add(FormattableString.Invariant($"MEASURE {name}: mediana {(times[(n-1)/2]+times[n/2])/2:0.0} ms · p95 {times[(int)Math.Ceiling(n*.95)-1]:0.0} ms · máx {times[^1]:0.0} ms · n={n}"));
        }
        IEnumerable<T> Descendants<T>(DependencyObject node) where T:DependencyObject{for(var i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){var child=VisualTreeHelper.GetChild(node,i);if(child is T match)yield return match;foreach(var descendant in Descendants<T>(child))yield return descendant;}}
        const string Typed="texto de ensayo para medir cada tecla sin canon ni historia ";
        try
        {
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"catalog"));_productionConfigOverride=Path.Combine(folder,"no-production.json");
            var cast=Enumerable.Range(1,30).Select(n=>new Character{Id="qa-"+n,Name="PRUEBA "+n,FullName="Persona de prueba "+n,ProfileFields=new(){["hierarchy"]="Principal"}}).ToList();
            var studio=new StudioProject{Name="Producción de ensayo del editor",Characters=cast};
            var library=new StudioProject{Name="Producción de ensayo de la biblioteca"};
            library.Documents=Enumerable.Range(1,1000).Select(n=>new CatalogDocument{DocumentId=Guid.NewGuid(),ProjectId=library.ProjectId,Title=$"Guion de ensayo {n:0000}",Season=1,Episode=n.ToString(),Category=ScriptCategory.Episode,Location=Path.Combine(folder,$"fixture-{n}.cgs.json")}).ToList();
            Directory.CreateDirectory(Catalog.Root);
            File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(new[]{studio,library},ProjectCodec.Options));
            foreach(var session in _sessions)session.Lock?.Dispose();_sessions.Clear();
            Width=1440;Height=920;

            // estudio: capítulo de producción con la colaboración marcada como lista (sin socket ni red).
            foreach(var official in new[]{false,true})
            foreach(var scenes in new[]{1,40})
            foreach(var view in new[]{0,3})
            {
                var name=$"{(view==0?"continuo":"bloques")} · {scenes}×{1000/scenes} · {(official?"estudio":"local")}";
                var document=new ScriptProject{Title="Ensayo de rendimiento",Identity=new(){ProjectId=official?studio.ProjectId:null},Characters=official?[]:cast,
                    Scenes=Enumerable.Range(0,scenes).Select(s=>new Scene{Heading="INT. SALA DE PRUEBAS "+(s+1),Blocks=Enumerable.Range(0,1000/scenes).Select(i=>i%2==0
                        ?new ScriptBlock{Kind=BlockKind.Action,Text=$"Acción de ensayo {s}-{i} sin canon."}
                        :new ScriptBlock{Kind=BlockKind.Dialogue,CharacterId=cast[i%30].Id,Text=$"Intervención de ensayo {s}-{i}."}).ToList()}).ToList()};
                _session=new DocumentSession{Project=document};_sessions.Add(_session);_path=Path.Combine(folder,document.Id.ToString("N")+".cgs.json");AcquireInitialLock();
                if(official){var link=NativeLink(_session);link.Known=SharedScript.Elements(document).ToDictionary(e=>e.Key,e=>new SharedElement(e.Value,1));link.Ready=true;}
                _preferences.View=view;HideHome();
                var watch=Stopwatch.StartNew();RenderAll();await Idle();
                checks.Add(FormattableString.Invariant($"MEASURE abrir {name}: {watch.Elapsed.TotalMilliseconds:0} ms"));
                var block=ActiveScene.Blocks[ActiveScene.Blocks.Count/2];var id=block.Id;
                var expected=ActiveScene.Blocks.Select(b=>(b.Id,b.Kind,b.CharacterId,Text:b.Id==id?b.Text+Typed:b.Text)).ToList();
                var others=document.Scenes.Skip(1).SelectMany(s=>s.Blocks).Select(b=>b.Text).ToList();
                UIElement target;
                if(view==0){target=ScriptEditor;FocusContinuous(id);}else{FocusBlock(id);target=_blockInputs[(id,"text")];}
                await Idle();
                var times=new List<double>();foreach(var letter in Typed)times.Add(await Key(target,letter));
                Measure("tecla "+name,times);
                Check(_project.Scenes[0].Blocks.Select(b=>(b.Id,b.Kind,b.CharacterId,Text:b.Text)).SequenceEqual(expected)&&_project.Scenes.Count==scenes&&_project.Scenes.Skip(1).SelectMany(s=>s.Blocks).Select(b=>b.Text).SequenceEqual(others),"texto completo en el modelo y sin pérdidas · "+name);
                _autosave.Stop();watch.Restart();var saved=SaveNow();
                checks.Add(FormattableString.Invariant($"MEASURE guardado tras pausa {name}: {watch.Elapsed.TotalMilliseconds:0} ms"));
                Check(saved&&ProjectStore.Read(_path).Scenes[0].Blocks.Single(b=>b.Id==id).Text==expected.Single(e=>e.Id==id).Text,"guardado y releído · "+name);
                _live.Remove(document.Id);_projectLock?.Dispose();_sessions.Clear();
            }

            var identity=Path.Combine(folder,"identity");
            await new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Ensayo","administrator"),true));
            _nativeAccountOverride=_apiAccountOverride=new StudioAccount(identity,new AccessFixture(library.ProjectId,projects:[new RemoteStudioProject(library.ProjectId.ToString(),library.Name,"drive")]));
            _session=new DocumentSession();
            ExteriorNavigation.Project=null;ExteriorNavigation.Search="";ExteriorNavigation.ProjectSearch="";ExteriorNavigation.Category=null;ExteriorNavigation.Tab="Guiones";
            ShowStudioHome();((StudioLibraryView)HomeSurface.Content).Library(library.ProjectId);await Task.Delay(500);await Idle();
            var search=Descendants<TextBox>(HomeSurface).Single(t=>AutomationProperties.GetName(t)=="Buscar título o capítulo");
            var list=Descendants<ListBox>(HomeSurface).Single();Check(list.Items.Count==1000,"biblioteca con 1.000 documentos");
            search.Focus();
            // Prefijos comunes a todos los títulos y después un número: repinta desde 1.000 filas hasta 1.
            var keys=new List<double>();var queries=new[]{"Guion de ensayo ","ensayo 0999","de ensayo 00","Guion de ensayo 0500"};var sent=0;
            for(var q=0;sent<60;q=(q+1)%queries.Length)
            {
                search.Text="";await Idle();var query="";
                foreach(var letter in queries[q]){if(sent==60)break;keys.Add(await Key(search,letter));query+=letter;sent++;if(search.Text!=query)throw new IOException("la búsqueda no recibió el texto");}
            }
            Measure("búsqueda biblioteca 1.000",keys);
            search.Text="";await Idle();foreach(var letter in "0999")await Key(search,letter);
            Check(list.Items.Count==1&&search.Text=="0999","la búsqueda escrita filtra la biblioteca");
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        _autosave.Stop();foreach(var session in _sessions)session.Dirty=false;
        checks.Add(FormattableString.Invariant($"MEASURE ejecución completa: {total.Elapsed.TotalSeconds:0} s"));
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
