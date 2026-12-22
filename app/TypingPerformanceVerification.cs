using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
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
        // El modelo debe decir exactamente lo mismo que una lectura completa del documento en pantalla.
        void SameAsDocument(string step)
        {
            var seen=new HashSet<(Guid,string)>();var order=new List<Guid>();
            foreach(var p in ScriptEditor.Document.Blocks.Cast<Paragraph>())
            {
                var tag=(EditorPart)p.Tag;var text=ParagraphText(p);
                if(tag.Field=="heading"){if(text!=ActiveScene.Heading)throw new IOException("encabezado distinto · "+step);continue;}
                if(tag.Field=="label"&&text.Length==0)continue;
                var b=ActiveScene.Blocks.Single(b=>b.Id==tag.Id);if(!order.Contains(b.Id))order.Add(b.Id);
                if(!seen.Add((tag.Id,tag.Field)))throw new IOException("párrafo repetido · "+step);
                var same=tag.Field switch{"speaker"=>text==DialoguePresentation.DisplayCue(b,CharacterNameFor(b.CharacterId)),"parenthetical"=>text.Trim().Trim('(',')')==b.Parenthetical.Trim('(',')'),"cue"=>text==b.Cue,_=>text==b.Text};
                if(!same)throw new IOException($"{tag.Field} distinto · {step}: documento «{text}» · modelo «{b.Text}»");
            }
            if(!order.SequenceEqual(ActiveScene.Blocks.Select(b=>b.Id))||ActiveScene.Blocks.Any(b=>b.Text.Length>0&&!seen.Contains((b.Id,"text"))))throw new IOException("bloques distintos · "+step);
            checks.Add("PASS modelo igual a la lectura completa · "+step);
        }
        async Task Type(string text){foreach(var letter in text)await Key(ScriptEditor,letter);}
        async Task Command(RoutedUICommand command){command.Execute(null,ScriptEditor);await Idle();}
        void Press(System.Windows.Input.Key key)=>ScriptEditor.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),0,key){RoutedEvent=Keyboard.PreviewKeyDownEvent});
        TextPointer At(Guid id,int offset,string field="text")=>((Run)ScriptEditor.Document.Blocks.OfType<Paragraph>().Single(p=>p.Tag is EditorPart t&&t.Id==id&&t.Field==field).Inlines.FirstInline).ContentStart.GetPositionAtOffset(offset)!;
        async Task VerifyReading()
        {
            var one=new ScriptBlock{Kind=BlockKind.Action,Text="Primera acción de ensayo."};
            var two=new ScriptBlock{Kind=BlockKind.Dialogue,CharacterId="qa-1",Parenthetical="en voz baja",Text="Segunda intervención de ensayo."};
            var three=new ScriptBlock{Kind=BlockKind.Action,Text="Tercera acción de ensayo."};
            var four=new ScriptBlock{Kind=BlockKind.Action};
            var document=new ScriptProject{Title="Ensayo de lectura",Identity=new(),Characters=Enumerable.Range(1,3).Select(n=>new Character{Id="qa-"+n,Name="PRUEBA "+n,FullName="Persona de prueba "+n,ProfileFields=new(){["hierarchy"]="Principal"}}).ToList(),
                Scenes=[new Scene{Heading="INT. ENSAYO UNO",Blocks=[one,two,three,four]},new Scene{Heading="INT. ENSAYO DOS",Blocks=[new ScriptBlock{Kind=BlockKind.Action,Text="Otra escena."}]}]};
            _session=new DocumentSession{Project=document};_sessions.Add(_session);_path=Path.Combine(folder,"lectura.cgs.json");AcquireInitialLock();
            _preferences.View=0;HideHome();RenderAll();await Idle();
            ScriptBlock Block(Guid id)=>ActiveScene.Blocks.Single(b=>b.Id==id);
            async Task Partial(string step,Func<Task> action){var before=_partialReads;await action();Check(_partialReads>before,"usa la lectura parcial · "+step);SameAsDocument(step);}
            async Task Full(string step,Func<Task> action){var before=_partialReads;await action();Check(_partialReads==before,"usa la lectura completa · "+step);SameAsDocument(step);}

            FocusContinuous(one.Id,"text",8);await Type("x");SameAsDocument("primera tecla tras dibujar");
            await Partial("escribir en medio",()=>Type("yz ñ"));
            Check(Block(one.Id).Text=="Primera xyz ñacción de ensayo.","el texto escrito en medio queda en su sitio");
            await Partial("borrar con Retroceso",()=>Command(EditingCommands.Backspace));
            await Partial("borrar con Suprimir",()=>Command(EditingCommands.Delete));
            Check(Block(one.Id).Text=="Primera xyz cción de ensayo.","borrar quita solo lo indicado");
            FocusContinuous(four.Id);await Partial("escribir en un párrafo vacío",()=>Type("nuevo"));
            Check(Block(four.Id).Text=="nuevo","el párrafo vacío recibe el texto");
            FocusContinuous(two.Id,"parenthetical",3);await Partial("acotación",()=>Type("q"));
            FocusContinuous(two.Id,"speaker",0);await Type("Z");SameAsDocument("nombre de diálogo");
            Check(Block(two.Id).SpeakerCue=="ZPRUEBA 1","el nombre editado se conserva");
            ScriptEditor.CaretPosition=At(two.Id,0,"speaker");await Command(EditingCommands.Delete);SameAsDocument("nombre de diálogo restaurado");
            Check(Block(two.Id).CharacterId=="qa-1","el nombre restaurado conserva su personaje");

            // Partir y unir
            var count=ActiveScene.Blocks.Count;ScriptEditor.CaretPosition=At(one.Id,7);Press(System.Windows.Input.Key.Enter);await Idle();SameAsDocument("partir con Enter");
            Check(ActiveScene.Blocks.Count==count+1&&Block(one.Id).Text=="Primera","Enter parte el bloque sin perder texto");
            var tail=ActiveScene.Blocks[1].Id;ScriptEditor.CaretPosition=At(tail,0);await Full("unir con Retroceso",()=>Command(EditingCommands.Backspace));
            Check(ActiveScene.Blocks.Count==count&&Block(one.Id).Text=="Primera xyz cción de ensayo.","Retroceso une los dos párrafos");
            ScriptEditor.CaretPosition=At(three.Id,7);await Full("partir desde el editor",()=>Command(EditingCommands.EnterParagraphBreak));
            Check(Block(three.Id).Text=="Tercera"&&ActiveScene.Blocks.Count==count+1,"el salto del editor parte el párrafo");
            await Type("k");SameAsDocument("tecla después de partir");await Partial("segunda tecla después de partir",()=>Type("m"));

            // Pegar varias líneas (mismo evento que emite WPF al pegar o arrastrar)
            FocusContinuous(one.Id,"text",7);
            await Full("pegar varias líneas",async()=>{ScriptEditor.RaiseEvent(new DataObjectPastingEventArgs(new DataObject(DataFormats.UnicodeText,"a"),false,DataFormats.UnicodeText));ScriptEditor.Selection.Text=" uno\r\ndos\r\ntres";await Idle();});
            Check(string.Join("|",ActiveScene.Blocks.Select(b=>b.Text)).Contains("Primera uno|dos|tres xyz"),"las líneas pegadas quedan en orden");
            ScriptEditor.CaretPosition=At(two.Id,0);await Type("p");
            await Full("pegar una letra",async()=>{ScriptEditor.RaiseEvent(new DataObjectPastingEventArgs(new DataObject(DataFormats.UnicodeText,"a"),false,DataFormats.UnicodeText));await Type("a");});
            await Full("tecla de composición IME",async()=>{Press(System.Windows.Input.Key.ImeProcessed);await Type("i");});
            await Partial("tecla normal tras IME",async()=>{Press(System.Windows.Input.Key.Right);await Type("n");});

            // Deshacer y rehacer
            var beforeUndo=ProjectCodec.Encode(_project);Undo(false);await Idle();SameAsDocument("deshacer");Undo(true);await Idle();SameAsDocument("rehacer");
            Check(ActiveScene.Blocks.Select(b=>b.Text).SequenceEqual(ProjectCodec.Decode(beforeUndo).Scenes[0].Blocks.Select(b=>b.Text)),"rehacer recupera el texto");

            // Sustituir una selección que cruza bloques
            FocusContinuous(one.Id,"text",2);await Type("s");
            var last=ActiveScene.Blocks[2].Id;ScriptEditor.Selection.Select(At(one.Id,4),At(last,2));
            await Full("sustituir selección entre bloques",()=>Type("W"));
            ScriptEditor.Selection.Select(At(two.Id,1),At(two.Id,3));await Type("R");SameAsDocument("sustituir selección dentro de un bloque");

            // Cambiar de escena justo después de teclear
            FocusContinuous(one.Id,"text",1);await Type("v");await Key(ScriptEditor,'t');var written=Block(one.Id).Text;
            SceneList.SelectedIndex=1;await Idle();SameAsDocument("cambiar de escena tras teclear");
            Check(_project.Scenes[0].Blocks.Single(b=>b.Id==one.Id).Text==written&&written.Contains("vt"),"lo escrito sigue en la primera escena");
            var other=ActiveScene.Blocks[0].Id;FocusContinuous(other,"text",0);await Type("g");SameAsDocument("primera tecla en la otra escena");
            SceneList.SelectedIndex=0;await Idle();SameAsDocument("volver a la primera escena");
            Check(_project.Scenes[0].Blocks.Single(b=>b.Id==one.Id).Text==written&&_project.Scenes[1].Blocks[0].Text=="gOtra escena.","cada escena conserva lo suyo");

            // Lo que se muestra: escenas, pestaña y cifras
            var heading=(Run)_headingParagraph!.Inlines.FirstInline;ScriptEditor.CaretPosition=heading.ContentEnd;await Type(" Z");
            Check(SceneList.Items[0]!.ToString()==ScriptText.Heading(_project,0)&&SceneList.Items[0]!.ToString()!.EndsWith(" Z")&&SceneList.SelectedIndex==0,"la lista de escenas sigue al encabezado y conserva su número");
            string Tab()=>((TextBlock)((StackPanel)((TabItem)DocumentTabs.SelectedItem).Header).Children[0]).Text;
            Check(Tab().StartsWith("● "),"la pestaña avisa de cambios pendientes");
            string Words()=>ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Words)+" palabras";
            FocusContinuous(two.Id);await Type(" otras palabras");await Task.Delay(500);await Idle();
            Check(StatsSummary.Text.Contains(Words()),"las cifras quedan exactas al dejar de escribir");
            await Type(" tres más");Check(SaveNow()&&StatsSummary.Text.Contains(Words()),"guardar adelanta las cifras");
            _autosave.Stop();SavePendingSessions();Check(!Tab().StartsWith("● "),"guardar quita el aviso de la pestaña");
            Check(ProjectStore.Read(_path).Scenes[0].Blocks.Select(b=>b.Text).SequenceEqual(_project.Scenes[0].Blocks.Select(b=>b.Text)),"lo guardado coincide con el modelo");

            // Control: la comprobación de verificación detecta un texto recordado que no corresponde.
            FocusContinuous(one.Id,"text",0);await Type("a");
            var index=_readCache!.FindIndex(x=>((EditorPart)x.Tag!).Id==two.Id&&((EditorPart)x.Tag!).Field=="text");_readCache[index]=_readCache[index] with{Text="desfasado"};
            var caught="";DispatcherUnhandledExceptionEventHandler handler=(_,e)=>{caught=e.Exception.Message;e.Handled=true;};
            Dispatcher.UnhandledException+=handler;
            try{await Type("b");}catch(InvalidOperationException ex){caught=ex.Message;}finally{Dispatcher.UnhandledException-=handler;}
            Check(caught.Contains("difiere"),"la verificación falla si la lectura parcial difiere");
            _live.Remove(document.Id);_autosave.Stop();_projectLock?.Dispose();_sessions.Clear();
        }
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
            await VerifyReading();
            // Las cifras se miden sin la comprobación doble, como en la aplicación.
            _skipReadCheck=true;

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
            // Los avisos se renuevan al refrescar la biblioteca, no en cada tecla.
            string State()=>((dynamic)list.Items[0]).State;
            File.WriteAllText(library.Documents[998].Location+".pending","ensayo");
            search.Text="";await Idle();search.Text="0999";await Idle();var typed=State();
            ((StudioLibraryView)HomeSurface.Content).RefreshAfterBackgroundSync();await Idle();
            Check(typed=="En este equipo"&&State()=="Guardado local · pendiente"&&list.Items.Count==1,"el refresco renueva los avisos sin perder el filtro");
            search.Text="";await Idle();Check(list.Items.Count==1000,"borrar la búsqueda recupera los 1.000 guiones");
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        _autosave.Stop();foreach(var session in _sessions)session.Dirty=false;
        checks.Add(FormattableString.Invariant($"MEASURE ejecución completa: {total.Elapsed.TotalSeconds:0} s"));
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
