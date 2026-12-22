#if INFINITY_MAINTENANCE_QA
using CheatGuys.Script.Core;
using InfinityScript.Client;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    // Mide cada parada del hilo de la pantalla: Android avisa de «no responde» a los 5 s.
    sealed class Messages(Action<string> log) : Java.Lang.Object, Android.Util.IPrinter
    {
        long start;
        public void Println(string? x)
        {
            if(x?.StartsWith('>')==true){start=Stopwatch.GetTimestamp();return;}
            var ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if(ms>=60)log($"tarea {ms:0} {x?.Replace("<<<<< Finished to Handler ","")}");
        }
    }

    sealed class UiWatch : IDisposable
    {
        readonly CancellationTokenSource stop=new();
        readonly object gate=new();
        long total,worst;
        internal UiWatch(Action<string> log)
        {
            var handler=new Android.OS.Handler(Android.OS.Looper.MainLooper!);
            // Qué tarea concreta ocupa la pantalla.
            Android.OS.Looper.MainLooper!.SetMessageLogging(new Messages(log));
            new Thread(()=>{
                using var ran=new AutoResetEvent(false);
                while(!stop.IsCancellationRequested)
                {
                    var watch=Stopwatch.StartNew();
                    handler.Post(()=>ran.Set());
                    ran.WaitOne();
                    var ms=watch.ElapsedMilliseconds;
                    if(ms>=100){lock(gate){total+=ms;worst=Math.Max(worst,ms);}log($"stall {ms}");}
                    Thread.Sleep(15);
                }
            }){IsBackground=true}.Start();
        }
        internal string Take(){lock(gate){var text=$"worst {worst} total {total}";worst=total=0;return text;}}
        public void Dispose()=>stop.Cancel();
    }

    async Task LiveJourney(int port)
    {
        static void Log(string message)=>Android.Util.Log.Info("InfinityPerf",message);
        try
        {
            while(startupView!=null)await Task.Delay(50);
            using var web=new HttpClient(new SocketsHttpHandler()){BaseAddress=new Uri($"http://127.0.0.1:{port}/")};
            api=new StudioClient(new SocketsHttpHandler(),qaEndpoint:web.BaseAddress);
            api.Session=new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new StudioUser("qa:live","Ensayo","administrator"));
            using var ui=new UiWatch(Log);
            var watch=Stopwatch.StartNew();
            await RefreshStudioAccess();
            Log("fase inicio");
            Home();
            async Task Quiet(){for(var i=0;i<20;i++){if(homeRefreshing)i=0;await Task.Delay(100);}}
            await Quiet();
            Log($"inicio-descarga {ui.Take()} en {watch.ElapsedMilliseconds}");
            watch.Restart();
            await RefreshHome();
            Log($"inicio-repaso {ui.Take()} en {watch.ElapsedMilliseconds}");
            var row=(await api.Documents("c4ea7001-11f1-4111-8111-000000000001"))[0];
            watch.Restart();
            Log("fase abrir");
            var opening=OpenStudioDocument(row);
            while(route!="editor"||editorViewport==null||editorViewport.Height<=0)await Task.Delay(20);
            Log($"visible {watch.ElapsedMilliseconds} bloques {blockViews.Count}/{Scene.Blocks.Count}");
            await Task.Delay(300);
            // Como quien empieza a leer mientras aún se está conectando.
            var renders=new HashSet<object>{editorViewport};
            await editorViewport.ScrollToAsync(0,1500,false);
            await opening;
            var positions=new List<double>();
            for(var i=0;i<100;i++){await Task.Delay(100);renders.Add(editorViewport!);positions.Add(editorViewport!.ScrollY);}
            Log($"abrir {ui.Take()} renders {renders.Count} ready {live?.Ready} pos {positions.Min():0}-{positions.Max():0}");
            if(live?.Ready!=true)throw new InvalidDataException("Live");

            Log("fase escribir");
            SelectEditorBlock(Scene.Blocks[10].Id);
            await Task.Delay(1000);
            activeEditor!.Focus();
            await Task.Delay(1000);
            ui.Take();
            for(var burst=0;burst<3;burst++)
            {
                for(var i=0;i<12;i++){activeEditor!.Text+="a";await Task.Delay(80);}
                await Task.Delay(2500);
            }
            Log($"escribir {ui.Take()} pending {live.Pending}");
            var typed=Active!.Text;
            if(!typed.EndsWith(new string('a',36)))throw new InvalidDataException("Texto "+typed);

            Log("fase otra persona");
            activeEditor!.Unfocus();
            await Task.Delay(1000);
            ui.Take();
            // Se lee más abajo del bloque que cambiará: lo que está a la vista no se mueve.
            await editorViewport!.ScrollToAsync(0,BlockY(blockViews[Scene.Blocks[9].Id])-60,false);
            await Task.Delay(500);
            double Seen()=>BlockY(blockViews[Scene.Blocks[9].Id])-editorViewport!.ScrollY;
            var y=editorViewport!.ScrollY;var seen=Seen();
            await web.GetAsync("qa/remote");
            for(var i=0;i<100&&!Scene.Blocks[5].Text.StartsWith("Cambio de otra");i++)await Task.Delay(50);
            if(!Scene.Blocks[5].Text.StartsWith("Cambio de otra"))throw new InvalidDataException("Remoto");
            await Task.Delay(3000);
            Log($"remoto {ui.Take()} pos {y:0}-{editorViewport!.ScrollY:0} visible {seen:0.0}-{Seen():0.0}");
            if(Math.Abs(Seen()-seen)>3)throw new InvalidDataException("Salto");
            // Escribir justo cuando llega un cambio ajeno no pierde ni una letra.
            var remote=web.GetAsync("qa/remote");
            for(var i=0;i<20;i++){activeEditor!.Text+="b";await Task.Delay(40);}
            await remote;
            await Task.Delay(4000);
            if(!Active!.Text.EndsWith(new string('b',20))||!activeEditor!.Text.EndsWith(new string('b',20)))throw new InvalidDataException("Letras "+Active.Text);
            Log($"cruce {ui.Take()} pending {live.Pending} conflicto {live.Conflict}");
            Log("fase reposo");
            await Task.Delay(8000);
            Log($"reposo {ui.Take()} drive {DriveLabel()}");
            void Cost(string name,Action action){watch.Restart();action();Log($"coste {name} {watch.ElapsedMilliseconds}");}
            Cost("clonar",()=>ProjectCodec.Clone(Doc));
            Cost("huella",()=>live.Fingerprint(Doc));
            Cost("captura",()=>live.Capture(Doc));
            Cost("catalogo",()=>ProductionCast("qa:live").Read());
            Cost("reparto",()=>_=DisplayCast);
            Cost("dibujar",RenderEditor);
            Log("done");
        }
        catch(Exception e){Log("failed "+e);}
    }
}
#endif
