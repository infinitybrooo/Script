#if INFINITY_MAINTENANCE_QA
using CheatGuys.Script.Core;
using InfinityScript.Client;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    static async Task VerifyQaRelease(ScriptProject doc)
    {
        const string key="ibs-performance-probe";
        var path=Path.Combine(FileSystem.CacheDirectory,"ensayo.docx");
        try
        {
            await SecureStorage.SetAsync(key,"ensayo");
            Preferences.Set(key,41);
            if(await SecureStorage.GetAsync(key)!="ensayo" || Preferences.Get(key,0)!=41)
                throw new InvalidDataException("Storage");
            var label=new Label {BindingContext=new OutsideRow("Ensayo","Meta","1",()=>Task.CompletedTask)};
            label.SetBinding(Label.TextProperty,nameof(OutsideRow.Caption));
            if(label.Text!="Meta")throw new InvalidDataException("Binding");
            await Task.Run(()=>{
                DocxWriter.Docx(doc,doc.Characters,path);
                if(!DocxImporter.ReadParagraphs(path).Any(p=>p.Text.Contains("Texto de ensayo",StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("DOCX");
                _=ImportReview.Analyze(path,doc.Characters);
            });
            var context=Android.App.Application.Context;
            var uri=AndroidX.Core.Content.FileProvider.GetUriForFile(context,context.PackageName+".fileProvider",new Java.IO.File(path)) ?? throw new InvalidDataException("URI");
            using var file=context.ContentResolver!.OpenInputStream(uri);
            if(file?.ReadByte()!=80)throw new InvalidDataException("FileProvider");
            DriveQueueWorker.RunSoon(context);
            Android.Util.Log.Info("InfinityPerf","smoke-ok");
        }
        finally
        {
            SecureStorage.Remove(key);
            Preferences.Remove(key);
            File.Delete(path);
        }
    }

    // A mitad de escena: seleccionar, cambiar tipo y personaje, escribir y deshacer sin que salte la posición.
    async Task VerifyDeepEditing(ScrollView scroll,Func<Task> frame,Func<string,Task> capture,Action<string> log)
    {
        double Top(Guid id)=>BlockY(blockViews[id])-editorViewport!.ScrollY;
        async Task<double> Settle(Guid id){await Task.Delay(700);return Top(id);}
        void Same(string what,double before,double after){log($"{what} shift {after-before:0.0}");if(Math.Abs(after-before)>3)throw new InvalidDataException(what);}
        var block=Scene.Blocks[64];
        await scroll.ScrollToAsync(0,BlockY(blockViews[block.Id])-200,false);
        var before=await Settle(block.Id);
        var watch=Stopwatch.StartNew();
        SelectEditorBlock(block.Id);
        await frame();
        log($"deep-tap {watch.ElapsedMilliseconds}");
        Same("deep-tap",before,await Settle(block.Id));
        // La unión entre lotes (64/65) conserva la separación de los demás bloques.
        double Gap(int i){var a=blockViews[Scene.Blocks[i].Id];return BlockY(blockViews[Scene.Blocks[i+1].Id])-BlockY(a)-a.Height;}
        log($"gap {Gap(70):0.0} {Gap(71):0.0} {Gap(72):0.0}");
        if(Math.Abs(Gap(70)-Gap(71))>.6)throw new InvalidDataException("Gap");
        var person=new Character{Id="qa-elena",Name="ELENA",FullName="Elena de ensayo",AccentColor="#B0413E"};
        Changed(p=>{if(p.Characters.All(c=>c.Id!=person.Id))p.Characters.Add(person);DialoguePresentation.SetKind(block,BlockKind.Dialogue);DialoguePresentation.SetSpeaker(block,person.Id);});
        watch.Restart();
        RefreshActiveBlock();
        await frame();
        log($"deep-change {watch.ElapsedMilliseconds}");
        Same("deep-change",before,await Settle(block.Id));
        if(!blockViews[block.Id].GetVisualTreeDescendants().OfType<Label>().Any(l=>l.Text?.Contains("ELENA")==true))throw new InvalidDataException("Speaker");
        await capture("profundo");
        // Ni el teclado ni un diálogo vuelven a crear la escena.
        activeEditor!.Focus();
        await activeEditor.ShowSoftInputAsync(CancellationToken.None);
        await Task.Delay(1200);
        await activeEditor.HideSoftInputAsync(CancellationToken.None);
        activeEditor.Unfocus();
        await Task.Delay(1200);
        if(!ReferenceEquals(editorViewport,scroll))throw new InvalidDataException("Keyboard render");
        await scroll.ScrollToAsync(0,BlockY(blockViews[block.Id])-200,false);
        before=await Settle(block.Id);
        var other=Scene.Blocks[65].Id;
        var otherTop=Top(other);
        selected=other; // Como el botón de opciones de otro bloque, cancelado.
        var choice=AskChoice("Ensayo","Cancelar",null,"Uno","Dos");
        await Task.Delay(1200);
        await Navigation.PopModalAsync();
        await choice;
        await Task.Delay(1200);
        if(!ReferenceEquals(editorViewport,scroll))throw new InvalidDataException("Dialog render");
        if(renderedSelection!=other)throw new InvalidDataException("Dialog selection");
        Same("dialog",otherTop,Top(other));
        SelectEditorBlock(block.Id);
        await Settle(block.Id);
        // Escribir líneas nuevas debe hacer crecer el bloque.
        var height=blockViews[block.Id].Height;
        activeEditor!.Text+="\n\n\n\n\n\nfin";
        await Task.Delay(700);
        if(blockViews[block.Id].Height<height+40)throw new InvalidDataException("Grow");
        var steps=block.Text;
        for(int i=0;i<4 && Scene.Blocks[64].Kind!=BlockKind.Action;i++){HistoryStep(false);await Settle(block.Id);}
        if(Scene.Blocks[64].Kind!=BlockKind.Action)throw new InvalidDataException("Undo");
        if(workspace.Read(Doc.Id)!.Scenes[0].Blocks[64].Text==steps)throw new InvalidDataException("Undo disk");
        while(blockViews.Count<Scene.Blocks.Count)await Task.Delay(10);
        log("deep-ok");
    }

    async Task VerifyImages(Func<string,Task> capture,Action<string> log)
    {
        string Picture(bool png,int? orientation)
        {
            using var bitmap=Android.Graphics.Bitmap.CreateBitmap(2400,1200,Android.Graphics.Bitmap.Config.Argb8888!)!;
            using var canvas=new Android.Graphics.Canvas(bitmap);
            using var paint=new Android.Graphics.Paint{Color=Android.Graphics.Color.Red};
            if(!png)canvas.DrawColor(Android.Graphics.Color.Blue);
            canvas.DrawRect(0,0,1200,1200,paint); // mitad izquierda roja
            var file=Path.Combine(FileSystem.CacheDirectory,"foto");
            using(var stream=File.Create(file))bitmap.Compress(png?Android.Graphics.Bitmap.CompressFormat.Png!:Android.Graphics.Bitmap.CompressFormat.Jpeg!,90,stream);
            if(orientation is int value){using var exif=new Android.Media.ExifInterface(file);exif.SetAttribute(Android.Media.ExifInterface.TagOrientation,value.ToString());exif.SaveAttributes();}
            var data=Convert.ToBase64String(File.ReadAllBytes(file));File.Delete(file);return data;
        }
        var stack=new VerticalStackLayout{Spacing=8,Padding=20,BackgroundColor=Colors.White};
        var results=new List<string>();
        async Task Add(string name,string data)
        {
            var image=new Image{WidthRequest=160,HeightRequest=110,Aspect=Aspect.AspectFit,HorizontalOptions=LayoutOptions.Start};
            stack.Add(new Label{Text=name,TextColor=Colors.Black});stack.Add(image);
            var done=new TaskCompletionSource<bool>();
            StudioImages.Show(image,data,160,110,done.SetResult);
            results.Add(name+"="+await done.Task);
        }
        await Navigation.PushAsync(new ContentPage{Content=stack});
        await Add("normal",Picture(false,null));
        await Add("girada",Picture(false,6));
        await Add("transparente",Picture(true,null));
        await Add("rota",Convert.ToBase64String(new byte[]{1,2,3,4}));
        log("images "+string.Join(" ",results));
        await capture("imagenes");
        await Navigation.PopAsync();
        if(string.Join(",",results)!="normal=True,girada=True,transparente=True,rota=False")throw new InvalidDataException("Images");
    }

    async Task PerformanceJourney()
    {
        static void Log(string message) => Android.Util.Log.Info("InfinityPerf",message);
        async Task Frame()
        {
            var done = new TaskCompletionSource();
            var view = Platform.CurrentActivity!.Window!.DecorView;
            view.PostOnAnimation(new Java.Lang.Runnable(()=>view.PostOnAnimation(new Java.Lang.Runnable(()=>done.SetResult()))));
            await done.Task;
        }
        async Task Capture(string name)
        {
            await Task.Delay(1500);
            Log(name);
            await Task.Delay(4000);
        }
        try
        {
            while(startupView!=null) await Task.Delay(50);
            await Frame();
            Log("home-ready");
            await Capture("inicio");
            var project = new InfinityScript.Client.StudioProject("90222222-2222-4222-8222-0000000000bb","Estudio de ensayo","administrator");
            var rows = Enumerable.Range(1,100).Select(i=>new RemoteDocument(project.Id,
                $"90222222-2222-4222-8222-{i:000000000000}","qa",$"Ensayo {i:000}",1,i.ToString())).ToList();
            homeFixture = new("qa","Ensayo",null,[project],_=>rows,_=>null);
            Home();
            await Capture("biblioteca");
            var query = shell.GetVisualTreeDescendants().OfType<Entry>().Single(x=>x.Placeholder=="Buscar capítulo");
            var library=shell.GetVisualTreeDescendants().OfType<CollectionView>()
                .First(v=>v.ItemsSource is IEnumerable<LibraryRow>);
            var watch = Stopwatch.StartNew();
            foreach(var c in "Ensayo 08") query.Text+=c;
            await Frame();
            while(((IEnumerable<LibraryRow>)library.ItemsSource).Count()!=10)
            {
                if(watch.ElapsedMilliseconds>5000)throw new InvalidDataException("Filtro");
                await Frame();
            }
            await Frame();
            Log($"search {watch.ElapsedMilliseconds}");
            await Task.Delay(500);
            var doc = DocumentWorkspace.New("Ensayo grande",[]);
            doc.Scenes = Enumerable.Range(0,60).Select(i=>new Scene {
                Heading=$"ESCENA {i+1}",
                Blocks=Enumerable.Range(1,i==0?120:i<=23?24:23).Select(j=>new ScriptBlock {
                    Kind=BlockKind.Action, Text=$"Bloque {j}. Texto de ensayo para recorrer el manuscrito en Android."
                }).ToList()
            }).ToList();
            watch.Restart();
            if(!await Open(doc))throw new InvalidOperationException();
            await Frame();
            Log($"open {watch.ElapsedMilliseconds}");
            long gap=0;
            while(blockViews.Count<Scene.Blocks.Count){var start=watch.ElapsedMilliseconds;await Frame();gap=Math.Max(gap,watch.ElapsedMilliseconds-start);}
            Log($"load-gap {gap}");
            Log($"open-all {watch.ElapsedMilliseconds}");
            await Capture("editor");
            watch.Restart();
            SelectEditorBlock(Scene.Blocks[1].Id);
            await Frame();
            Log($"tap {watch.ElapsedMilliseconds}");
            var editor=activeEditor!;
            editor.Focus();
            await Task.Delay(1000);
            long max=0,handlerMax=0;
            watch.Restart();
            for(int i=0;i<100;i++)
            {
                var start=watch.ElapsedMilliseconds;
                editor.Text+="a";
                handlerMax=Math.Max(handlerMax,watch.ElapsedMilliseconds-start);
                await Frame();
                max=Math.Max(max,watch.ElapsedMilliseconds-start);
            }
            Log($"type {watch.ElapsedMilliseconds} max {max} handler {handlerMax}");
            // Guardado diferido del temporizador: nadie llama a Flush aquí.
            for(int i=0;i<60 && workspace.Dirty;i++)await Task.Delay(50);
            if(workspace.Dirty || !workspace.Read(Doc.Id)!.Scenes[0].Blocks[1].Text.EndsWith(new string('a',100)))
                throw new InvalidDataException("SaveAsync");
            Log("deferred-ok");
            await editor.HideSoftInputAsync(CancellationToken.None);
            editor.Unfocus();
            await Task.Delay(1000);
            Flush();
            if(ProjectStore.Read(workspace.PathFor(Doc.Id)).Scenes[0].Blocks[1].Text!=doc.Scenes[0].Blocks[1].Text+new string('a',100))
                throw new InvalidDataException("CGS");
            var scroll=editorViewport!;
            watch.Restart();
            for(int i=1;i<=120;i++)
            {
                await scroll.ScrollToAsync(0,(scroll.ContentSize.Height-scroll.Height)*i/120,false);
                await Frame();
            }
            Log($"scroll {watch.ElapsedMilliseconds}");
            await VerifyDeepEditing(scroll,Frame,Capture,Log);
            await editorViewport!.ScrollToAsync(0,0,false);
            await ToggleReading();
            await Capture("lectura");
            await VerifyQaRelease(Doc);
            await VerifyImages(Capture,Log);
            Log("done");
        }
        catch(Exception e){Log("failed "+e);}
    }
}
#endif
