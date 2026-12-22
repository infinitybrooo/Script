using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

// Seguridad del texto escrito. Cada comprobación es independiente: un fallo no oculta los demás.
public partial class MainWindow
{
    async Task VerifyTextSafety(string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool ok,string name)=>checks.Add((ok?"PASS ":"FAILED ")+name);
        async Task Idle()=>await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
        // Como el teclado: primero el evento previo y, si nadie lo detiene, el de texto.
        void Keys(string text)
        {
            foreach(var letter in text)
            {
                TextCompositionEventArgs Args(RoutedEvent routed)=>new(Keyboard.PrimaryDevice,new TextComposition(InputManager.Current,ScriptEditor,letter.ToString())){RoutedEvent=routed};
                var preview=Args(TextCompositionManager.PreviewTextInputEvent);ScriptEditor.RaiseEvent(preview);
                if(!preview.Handled)ScriptEditor.RaiseEvent(Args(TextCompositionManager.TextInputEvent));
            }
        }
        async Task Type(string text){Keys(text);await Idle();}
        void Press(System.Windows.Input.Key key)=>ScriptEditor.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),0,key){RoutedEvent=Keyboard.PreviewKeyDownEvent});
        TextPointer At(Guid id,int offset,string field="text")=>((Run)ScriptEditor.Document.Blocks.OfType<Paragraph>().Single(p=>p.Tag is EditorPart t&&t.Id==id&&t.Field==field).Inlines.FirstInline).ContentStart.GetPositionAtOffset(offset)!;
        const string A="Alfa primera acción.",B="Bravo segunda acción.",C="Charlie tercera acción.",Heading="INT. ENSAYO UNO";
        ScriptBlock a=null!,b=null!,c=null!;
        async Task Fresh(int view=0)
        {
            _autosave.Stop();_live.Clear();foreach(var session in _sessions){session.Dirty=false;session.Lock?.Dispose();}_sessions.Clear();
            a=new(){Kind=BlockKind.Action,Text=A};b=new(){Kind=BlockKind.Action,Text=B};c=new(){Kind=BlockKind.Action,Text=C};
            var document=new ScriptProject{Title="Ensayo de seguridad",Identity=new(),Scenes=[new Scene{Heading=Heading,Blocks=[a,b,c]}]};
            _session=new DocumentSession{Project=document};_sessions.Add(_session);_path=Path.Combine(folder,document.Id.ToString("N")+".cgs.json");AcquireInitialLock();
            _preferences.View=view;ViewPicker.SelectedIndex=view;HideHome();RenderAll();await Idle();
        }
        ScriptBlock? Find(Guid id)=>ActiveScene.Blocks.FirstOrDefault(x=>x.Id==id);
        // Un cambio de otro autor entra por el mismo camino que en la colaboración real.
        async Task Remote(Action<ScriptProject> change){Deliver(change);await Idle();}
        void Deliver(Action<ScriptProject> change)
        {
            var other=ProjectCodec.Clone(_project);change(other);
            var values=SharedScript.Elements(other).ToDictionary(e=>e.Key,e=>new SharedElement(e.Value,2));
            ReceiveNative(NativeLink(_session),JsonSerializer.SerializeToElement(new{type="state",values,history=Array.Empty<object>()}));
        }
        async Task Run(string name,Func<Task> test)
        {try{await test();}catch(Exception ex){Check(false,name+" · "+ex.GetType().Name+": "+ex.Message);}}
        try
        {
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"catalog"));_productionConfigOverride=Path.Combine(folder,"no-production.json");Width=1440;Height=920;

            // 1. El cursor no salta al encabezado cuando el editor se redibuja.
            await Run("cambio remoto",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);var focused=ScriptEditor.IsKeyboardFocused;
                await Remote(p=>p.Scenes[0].Blocks[2].Text="Remoto.");await Type("Z");
                Check(focused,"el editor continuo tenía el foco del teclado");
                Check(ActiveScene.Heading==Heading&&Find(b.Id)!.Text==B.Insert(5,"Z")&&Find(c.Id)!.Text=="Remoto.","tras un cambio remoto se sigue escribiendo en el mismo sitio");
                Check(ScriptEditor.IsKeyboardFocused&&_selected==b.Id,"el cambio remoto conserva foco y bloque activo");
            });
            await Run("deshacer",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);await Type("x");Undo(false);await Idle();await Type("y");
                Check(ActiveScene.Heading==Heading&&Find(b.Id)!.Text==B.Insert(5,"y"),"tras deshacer se sigue escribiendo en el mismo bloque");
            });
            await Run("bloque retirado",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);
                await Remote(p=>p.Scenes[0].Blocks.RemoveAt(1));await Type("Z");
                Check(ActiveScene.Heading==Heading&&Find(a.Id)!.Text==A+"Z"&&_selected==a.Id,"si el bloque desaparece el cursor queda en el más cercano");
            });
            await Run("escena insertada",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);
                await Remote(p=>p.Scenes.Insert(0,new Scene{Heading="INT. ESCENA AJENA",Blocks=[new ScriptBlock{Text="Ajena."}]}));await Type("Z");
                Check(_sceneIndex==1&&Find(b.Id)?.Text==B.Insert(5,"Z")&&_project.Scenes[0].Heading=="INT. ESCENA AJENA","una escena insertada antes no cambia la escena en la que se escribe");
            });
            await Run("bloques · cambio remoto",async()=>
            {
                await Fresh(3);FocusBlock(b.Id,"text",5);var before=_blockInputs[(b.Id,"text")];
                Check(before.IsKeyboardFocused,"la tarjeta tenía el foco del teclado");
                await Remote(p=>p.Scenes[0].Blocks[2].Text="Remoto.");var after=_blockInputs[(b.Id,"text")];
                Check(after!=before&&after.IsKeyboardFocused&&after.CaretIndex==5,"la vista de bloques conserva foco y posición tras un cambio remoto");
            });
            await Run("bloques · deshacer",async()=>
            {
                await Fresh(3);FocusBlock(b.Id,"text",5);var box=_blockInputs[(b.Id,"text")];box.SelectedText="x";box.CaretIndex=6;Undo(false);await Idle();
                var after=_blockInputs[(b.Id,"text")];
                Check(after.IsKeyboardFocused&&after.CaretIndex==5&&Find(b.Id)!.Text==B,"la vista de bloques conserva foco y posición tras deshacer");
            });
            await Run("bloques · sin foco",async()=>
            {
                await Fresh(3);FocusBlock(b.Id,"text",5);SceneList.Focus();
                await Remote(p=>p.Scenes[0].Blocks[2].Text="Remoto.");
                Check(!_blockInputs.Values.Any(x=>x.IsKeyboardFocused),"sin estar escribiendo, redibujar no roba el foco");
            });

            // 2. Enter con una selección de varios bloques.
            foreach(var backwards in new[]{false,true})await Run("Enter con selección",async()=>
            {
                await Fresh();FocusContinuous(a.Id,"text",0);
                var from=At(a.Id,4);var to=At(c.Id,7);ScriptEditor.Selection.Select(backwards?to:from,backwards?from:to);await Idle();
                Press(System.Windows.Input.Key.Enter);await Idle();
                var texts=string.Join("|",ActiveScene.Blocks.Select(x=>x.Text));
                Check(texts==A[..4]+"|"+C[7..],$"Enter sobre una selección {(backwards?"hacia atrás":"hacia delante")} no duplica ni pierde texto · «{texts}»");
            });
            await Run("Enter en la indicación",async()=>
            {
                await Fresh();b.Kind=BlockKind.Screen;b.Cue="Pantalla de ensayo";RenderAll();await Idle();
                FocusContinuous(b.Id,"cue",8);Press(System.Windows.Input.Key.Enter);await Idle();
                Check(Find(b.Id) is {Text:B,Cue:"Pantalla de ensayo"}&&ActiveScene.Blocks.Count==3,$"Enter en la indicación no sustituye el texto del bloque · «{string.Join("|",ActiveScene.Blocks.Select(x=>x.Text))}»");
            });

            // 3. Órdenes de formato de WPF y contenido que no es un párrafo.
            var formats=new[]{EditingCommands.ToggleBullets,EditingCommands.ToggleNumbering,EditingCommands.IncreaseIndentation,EditingCommands.DecreaseIndentation,EditingCommands.ToggleBold,EditingCommands.ToggleItalic,EditingCommands.ToggleUnderline,EditingCommands.ToggleSubscript,EditingCommands.ToggleSuperscript,EditingCommands.IncreaseFontSize,EditingCommands.DecreaseFontSize,EditingCommands.AlignLeft,EditingCommands.AlignCenter,EditingCommands.AlignRight,EditingCommands.AlignJustify};
            string Markup(){using var stream=new MemoryStream();new TextRange(ScriptEditor.Document.ContentStart,ScriptEditor.Document.ContentEnd).Save(stream,DataFormats.Xaml);return Encoding.UTF8.GetString(stream.ToArray());}
            foreach(var command in formats)await Run(command.Name,async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",2);ScriptEditor.Selection.Select(At(b.Id,2),At(c.Id,5));var markup=Markup();
                command.Execute(null,ScriptEditor);await Idle();
                Check(Markup()==markup&&ScriptEditor.Document.Blocks.All(x=>x is Paragraph)&&string.Join("|",ActiveScene.Blocks.Select(x=>x.Text))==string.Join("|",A,B,C),"la orden "+command.Name+" no altera el documento ni el guion");
            });
            await Run("lista ajena",async()=>
            {
                await Fresh();FocusContinuous(a.Id);var paragraph=_textParagraphs[b.Id];var next=paragraph.NextBlock;
                ScriptEditor.BeginChange();ScriptEditor.Document.Blocks.Remove(paragraph);ScriptEditor.Document.Blocks.InsertBefore(next,new List(new ListItem(paragraph)));ScriptEditor.EndChange();await Idle();
                Check(ActiveScene.Blocks.Select(x=>x.Id).SequenceEqual([a.Id,b.Id,c.Id])&&Find(b.Id)!.Text==B,$"un párrafo dentro de una lista no desaparece del guion · «{string.Join("|",ActiveScene.Blocks.Select(x=>x.Text))}» · {string.Join(",",ScriptEditor.Document.Blocks.Select(x=>x.GetType().Name))}");
                ((Run)paragraph.Inlines.FirstInline).Text=B+" Más.";await Idle();
                Check(Find(b.Id)?.Text==B+" Más.",$"lo escrito dentro de la lista llega al guion · «{string.Join("|",ActiveScene.Blocks.Select(x=>x.Text))}»");
            });

            // 4. Una excepción al redibujar no deja el editor sordo.
            void Fail(object sender,SelectionChangedEventArgs e)=>throw new InvalidOperationException("fallo de ensayo");
            await Run("excepción al redibujar",async()=>
            {
                await Fresh();_project.Scenes[0].Heading="INT. CAMBIADO";SceneList.SelectionChanged+=Fail;var thrown=false;
                try{RenderAll();}catch(InvalidOperationException){thrown=true;}finally{SceneList.SelectionChanged-=Fail;}
                Check(thrown&&!_rendering&&!_documentRendering,"tras fallar el redibujado se sigue leyendo lo escrito");_rendering=false;
            });
            await Run("excepción al teclear",async()=>
            {
                await Fresh();FocusContinuous(a.Id);var run=(Run)_headingParagraph!.Inlines.FirstInline;SceneList.SelectionChanged+=Fail;var thrown=false;
                DispatcherUnhandledExceptionEventHandler handler=(_,e)=>{thrown=true;e.Handled=true;};Dispatcher.UnhandledException+=handler;
                try{run.Text="INT. TECLEADO";await Idle();}catch(InvalidOperationException){thrown=true;}finally{SceneList.SelectionChanged-=Fail;Dispatcher.UnhandledException-=handler;}
                Check(thrown&&!_rendering&&!_documentRendering,"tras fallar una tecla se sigue leyendo lo escrito");_rendering=false;_documentRendering=false;
            });

            // 5. Un diálogo abierto mientras se sustituye el guion.
            await Run("hablante incidental",async()=>
            {
                await Fresh();b.Kind=BlockKind.Dialogue;_selected=b.Id;RenderAll();await Idle();var answered=false;
                _=Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,()=>
                {
                    var dialog=Application.Current.Windows.OfType<Window>().Single(w=>w.Title=="Hablante incidental");var body=(StackPanel)dialog.Content;
                    body.Children.OfType<TextBox>().Single().Text="Vecina de ensayo";_session.Project=ProjectCodec.Clone(_project);answered=true;
                    body.Children.OfType<StackPanel>().Single().Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                });
                IncidentalSpeaker_Click(this,new());await Idle();
                Check(answered&&DialoguePresentation.IncidentalName(Find(b.Id)!)=="Vecina de ensayo","el hablante escrito se asigna aunque el guion se haya releído");
            });

            // 6. La biblioteca deja de mostrar «pendiente» al confirmar Drive.
            await Run("aviso de biblioteca",async()=>
            {
                _autosave.Stop();_live.Clear();foreach(var session in _sessions){session.Dirty=false;session.Lock?.Dispose();}_sessions.Clear();
                var project=new StudioProject{Name="Producción de ensayo de avisos"};var document=new ScriptProject{Title="Guion de avisos",Identity=new(){ProjectId=project.ProjectId,Season=1,Episode="01"}};
                var location=Path.Combine(folder,"avisos.cgs.json");ProjectStore.Save(location,document);
                project.Documents=[new CatalogDocument{DocumentId=document.Id,ProjectId=project.ProjectId,Title=document.Title,Season=1,Episode="01",Category=ScriptCategory.Episode,Location=location}];
                Directory.CreateDirectory(Catalog.Root);File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(new[]{project},ProjectCodec.Options));
                var identity=Path.Combine(folder,"identity");
                await new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Ensayo","administrator"),true));
                _nativeAccountOverride=_apiAccountOverride=new StudioAccount(identity,new AccessFixture(project.ProjectId,projects:[new RemoteStudioProject(project.ProjectId.ToString(),project.Name,"drive")]));
                File.WriteAllText(location+".pending","ensayo");
                var loaded=_documentRepository.Read(location);_session=new DocumentSession{Project=loaded.Project,Path=location,DiskHash=loaded.Revision};
                ExteriorNavigation.Project=null;ExteriorNavigation.Search="";ExteriorNavigation.ProjectSearch="";ExteriorNavigation.Category=null;ExteriorNavigation.Tab="Guiones";
                ShowStudioHome();((StudioLibraryView)HomeSurface.Content).Library(project.ProjectId);await Task.Delay(500);await Idle();
                IEnumerable<ListBox> Lists(DependencyObject node){for(var i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);i++){var child=System.Windows.Media.VisualTreeHelper.GetChild(node,i);if(child is ListBox list)yield return list;foreach(var nested in Lists(child))yield return nested;}}
                var rows=Lists(HomeSurface).Single();string State()=>((dynamic)rows.Items[0]).State;
                var before=State();var state=new DriveSaveState();var copy=Path.Combine(folder,"avisos-confirmado.cgs.json");ProjectStore.Save(copy,_session.Project);
                FinishDriveConfirmation(_session,project.ProjectId,state,copy);await Idle();
                Check(before=="Guardado local · pendiente"&&!File.Exists(location+".pending")&&State()!=before,$"la fila se renueva al confirmar Drive · «{before}» → «{State()}»");
            });
            // A. Un dibujado incompleto no autoriza a escribir lo que quedó en pantalla.
            string Snapshot(ScriptProject project,int index)=>project.Scenes[index].Heading+" / "+string.Join("|",project.Scenes[index].Blocks.Select(x=>x.Text+"·"+x.Cue+"·"+x.Parenthetical+"·"+x.SpeakerCue));
            async Task TwoScenes(int view=0)
            {
                await Fresh(view);_project.Scenes.Add(new Scene{Heading="INT. ENSAYO DOS",Blocks=[new ScriptBlock{Text="Otra escena."}]});RenderAll();await Idle();
            }
            void Faulty(Action action){SceneList.SelectionChanged+=Fail;try{action();}catch(InvalidOperationException){}}
            void Healthy()=>SceneList.SelectionChanged-=Fail;
            // Lo que queda escrito en el documento, aunque alguien salte la protección de solo lectura.
            void Scribble()=>((Run)ScriptEditor.Document.Blocks.OfType<Paragraph>().Last().Inlines.FirstInline).Text+=" !";
            await Run("fallo al cambiar de escena",async()=>
            {
                await TwoScenes();FocusContinuous(b.Id,"text",5);var second=Snapshot(_project,1);
                Faulty(()=>SceneList.SelectedIndex=1);Healthy();
                Keys("Z");Scribble();Press(System.Windows.Input.Key.Enter);
                Check(_sceneIndex==1&&Snapshot(_project,1)==second,$"teclear tras fallar el cambio de escena no pisa la otra escena · «{Snapshot(_project,1)}»");
                await Idle();var other=_project.Scenes[1].Blocks[0].Id;FocusContinuous(other,"text",0);await Type("g");
                Check(!ScriptEditor.IsReadOnly&&Find(other)?.Text=="gOtra escena.","el dibujado se reintenta y el editor vuelve a escribir");
            });
            await Run("fallo repetido",async()=>
            {
                await TwoScenes();FocusContinuous(b.Id,"text",5);var second=Snapshot(_project,1);
                Faulty(()=>SceneList.SelectedIndex=1);await Idle();await Idle();Healthy();
                Keys("Z");Scribble();await Idle();
                Check(ScriptEditor.IsReadOnly&&SaveStatus.Text.Contains("solo lectura")&&Snapshot(_project,1)==second,"si el reintento falla se avisa y queda en solo lectura · "+SaveStatus.Text);
                RenderAll();await Idle();
                Check(!ScriptEditor.IsReadOnly&&!HeadingInput.IsReadOnly,"un dibujado correcto devuelve la escritura");
            });
            await Run("fallo al cambiar de pestaña",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);
                var document=new ScriptProject{Title="Otra pestaña de ensayo",Identity=new(),Scenes=[new Scene{Heading="INT. OTRA PESTAÑA",Blocks=[new ScriptBlock{Text="Ajeno."}]}]};
                var other=new DocumentSession{Project=document,Path=Path.Combine(folder,document.Id.ToString("N")+".cgs.json")};other.Lock=LockFor(other.Path);_sessions.Add(other);var before=Snapshot(document,0);
                Faulty(()=>SwitchSession(other));Healthy();Keys("Z");Scribble();
                Check(_session==other&&Snapshot(other.Project,0)==before,$"teclear tras fallar el cambio de pestaña no pisa el otro guion · «{Snapshot(other.Project,0)}»");
            });
            await Run("fallo tras cambio remoto",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);
                Faulty(()=>Deliver(p=>p.Scenes[0].Blocks[2].Text="Remoto."));Healthy();Keys("Z");Scribble();
                Check(Find(c.Id)!.Text=="Remoto."&&Find(b.Id)!.Text==B,"teclear tras fallar un cambio remoto no lo deshace");
            });
            await Run("fallo en bloques",async()=>
            {
                await TwoScenes(3);FocusBlock(b.Id,"text",5);var second=Snapshot(_project,1);var old=_blockInputs[(b.Id,"text")];
                Faulty(()=>SceneList.SelectedIndex=1);Healthy();
                old.Text+=" !";HeadingInput.Text+=" !";
                Check(Snapshot(_project,1)==second,$"una tarjeta vieja o su encabezado no escriben en otra escena · «{Snapshot(_project,1)}»");
            });

            // B. La posición se calcula comparando el texto anterior con el nuevo.
            await Run("deshacer veinte letras",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",5);await Type("abcdefghijklmnopqrst");Undo(false);await Idle();await Type("y");
                Check(Find(b.Id)!.Text==B.Insert(5,"y"),$"deshacer veinte letras deja el cursor donde empezaron · «{Find(b.Id)!.Text}»");
            });
            foreach(var (name,edit,caret) in new (string,Func<string,string>,int)[]{
                ("inserta antes",t=>t.Insert(0,"XX "),13),("borra antes",t=>t.Remove(0,6),4),
                ("inserta después",t=>t.Insert(15,"YY"),10),("borra después",t=>t.Remove(12,5),10),
                ("sustituye alrededor",t=>t[..8]+"###"+t[14..],11),("borra alrededor",t=>t.Remove(8,6),8)})
                await Run(name,async()=>
                {
                    await Fresh();FocusContinuous(b.Id,"text",10);await Remote(p=>p.Scenes[0].Blocks[1].Text=edit(B));await Type("Z");
                    Check(Find(b.Id)!.Text==edit(B).Insert(caret,"Z"),$"otro autor {name} del cursor · «{Find(b.Id)!.Text}»");
                });

            // C. Si el campo desaparece, inicio del texto del mismo bloque.
            await Run("campo retirado",async()=>
            {
                await Fresh();b.Kind=BlockKind.Screen;b.Cue="Pantalla de ensayo";RenderAll();await Idle();FocusContinuous(b.Id,"cue",10);
                await Remote(p=>p.Scenes[0].Blocks[1].Cue="");await Type("Z");
                Check(Find(b.Id)!.Text=="Z"+B,$"sin el campo, el cursor queda al inicio del texto · «{Find(b.Id)!.Text}»");
            });

            // D. Una selección entre campos no traslada texto de un campo a otro.
            async Task Dialogue()
            {
                await Fresh();b.Kind=BlockKind.Dialogue;b.SpeakerCue="VECINA";b.Parenthetical="bajito";RenderAll();await Idle();FocusContinuous(a.Id,"text",0);
            }
            bool Apart()=>ActiveScene.Heading==Heading&&ActiveScene.Blocks.All(x=>!x.Text.Contains("VECINA")&&!x.Text.Contains("bajito")&&!x.Text.Contains("INT.")&&!x.Text.Contains("ENSAYO")&&!x.Text.Contains("Pantalla")&&x.Parenthetical.Trim('(',')') is "" or "bajito"&&(x.SpeakerCue??"") is "" or "VECINA"or "Q");
            string Texts()=>string.Join("|",ActiveScene.Blocks.Select(x=>x.Text));
            var edits=new (string Name,Func<Task> Run)[]{
                ("Enter",async()=>{Press(System.Windows.Input.Key.Enter);await Idle();}),("Supr",async()=>{EditingCommands.Delete.Execute(null,ScriptEditor);await Idle();}),
                ("Retroceso",async()=>{EditingCommands.Backspace.Execute(null,ScriptEditor);await Idle();}),("letra",()=>Type("W"))};
            foreach(var (name,apply) in edits)
            {
                string Head(string rest)=>name=="letra"?"W"+rest:rest;
                // Al recortar puede quedar un renglón vacío: importa que no se pierda ni se mezcle texto.
                string All()=>string.Concat(ActiveScene.Blocks.Select(x=>x.Text));
                await Run(name+" desde el encabezado",async()=>
                {
                    await Dialogue();ScriptEditor.Selection.Select(_headingParagraph!.Inlines.FirstInline.ContentStart.GetPositionAtOffset(5)!,At(c.Id,3));await Idle();await apply();
                    Check(Apart()&&All()==Head(C[3..]),$"{name} desde el encabezado no mueve texto entre campos · «{ActiveScene.Heading}» «{Texts()}»");
                });
                await Run(name+" desde el hablante",async()=>
                {
                    await Dialogue();ScriptEditor.Selection.Select(At(b.Id,2,"speaker"),At(c.Id,3));await Idle();await apply();
                    Check(Apart()&&All()==A+Head(C[3..])&&ActiveScene.Blocks.Any(x=>x.SpeakerCue=="VECINA"),$"{name} desde el hablante no mueve texto entre campos · «{Texts()}»");
                });
                await Run(name+" hasta el hablante",async()=>
                {
                    await Dialogue();ScriptEditor.Selection.Select(At(a.Id,4),At(b.Id,3,"speaker"));await Idle();await apply();
                    var expected=name=="Enter"?A[..4]+"|":name=="letra"?A[..4]+"W":A[..4];
                    Check(Apart()&&Texts()==expected+"|"+B+"|"+C&&Find(b.Id) is {SpeakerCue:"VECINA"},$"{name} hasta el hablante no mueve texto entre campos · «{Texts()}»");
                });
                await Run(name+" solo entre campos",async()=>
                {
                    await Dialogue();ScriptEditor.Selection.Select(At(b.Id,2,"speaker"),At(b.Id,3,"parenthetical"));await Idle();await apply();
                    Check(Apart()&&Texts()==A+"|"+B+"|"+C&&Find(b.Id) is {SpeakerCue:"VECINA",Parenthetical:"bajito"},$"{name} entre hablante y acotación conserva todo · «{Texts()}»");
                });
            }
            foreach(var (name,apply) in edits)await Run(name+" con todo seleccionado",async()=>
            {
                await Dialogue();ApplicationCommands.SelectAll.Execute(null,ScriptEditor);await Idle();await apply();
                Check(Apart()&&string.Concat(ActiveScene.Blocks.Select(x=>x.Text))==(name=="letra"?"W":""),$"{name} con todo seleccionado vacía los textos y conserva el encabezado · «{ActiveScene.Heading}» «{Texts()}»");
            });
            await Run("hablante con el salto de línea",async()=>
            {
                await Dialogue();b.Parenthetical="";RenderAll();await Idle();ScriptEditor.Selection.Select(At(b.Id,0,"speaker"),At(b.Id,0));await Idle();await Type("Q");
                Check(Find(b.Id) is {Text:B,SpeakerCue:"Q"},$"seleccionar el hablante hasta el siguiente renglón solo cambia el hablante · «{Find(b.Id)?.SpeakerCue}» «{Texts()}»");
            });

            // E. Solo lectura: Enter no borra en pantalla.
            await Run("Enter en solo lectura",async()=>
            {
                await Fresh();_project.Identity!.ProjectId=Guid.NewGuid();_workflowTestPolicy=true;
                try
                {
                    RenderAll();await Idle();ScriptEditor.Selection.Select(At(a.Id,4),At(c.Id,7));await Idle();var before=Markup();Press(System.Windows.Input.Key.Enter);await Idle();
                    Check(Markup()==before,"Enter con selección en solo lectura no toca la pantalla");
                }
                finally{_workflowTestPolicy=false;_project.Identity.ProjectId=null;}
            });

            // F. La escena se sigue por identidad; si desaparece no se escribe en el encabezado de otra.
            bool Writing()=>ScriptEditor.IsKeyboardFocusWithin||HeadingInput.IsKeyboardFocused;
            async Task TypeFocused(string text)
            {
                if(Keyboard.FocusedElement is UIElement focused)focused.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice,new TextComposition(InputManager.Current,focused,text)){RoutedEvent=TextCompositionManager.TextInputEvent});
                await Idle();
            }
            await Run("deshacer con escenas movidas",async()=>
            {
                await TwoScenes();Mutate(()=>{_project.Scenes.Insert(0,new Scene{Heading="INT. ANTES",Blocks=[new ScriptBlock()]});_sceneIndex=1;});FocusContinuous(b.Id,"text",5);Undo(false);await Idle();
                Check(_sceneIndex==0&&ActiveScene.Heading==Heading,"deshacer conserva la escena activa por identidad");
            });
            await Run("deshacer la escena activa",async()=>
            {
                await TwoScenes();AddScene_Click(this,new());await Idle();FocusContinuous(ActiveScene.Blocks[0].Id);Undo(false);await Idle();var second=Snapshot(_project,1);await TypeFocused("Z");
                Check(_sceneIndex==1&&!Writing()&&Snapshot(_project,1)==second,$"al deshacer la escena activa no se escribe en el encabezado de otra · «{Snapshot(_project,1)}»");
            });
            await Run("escena activa retirada",async()=>
            {
                await TwoScenes();_project.Scenes.Add(new Scene{Heading="INT. ENSAYO TRES",Blocks=[new ScriptBlock{Text="Final."}]});SceneList.SelectedIndex=0;RenderAll();SceneList.SelectedIndex=1;await Idle();
                FocusContinuous(ActiveScene.Blocks[0].Id);var first=Snapshot(_project,0);await Remote(p=>p.Scenes.RemoveAt(1));await TypeFocused("Z");
                Check(_sceneIndex==0&&!Writing()&&Snapshot(_project,0)==first&&_project.Scenes[1].Heading=="INT. ENSAYO TRES",$"si otro autor retira la escena activa se pasa a la más cercana sin escribir · «{Snapshot(_project,0)}»");
            });

            // G. Dentro de una lista el salto de línea se conserva.
            await Run("salto en lista",async()=>
            {
                await Fresh();FocusContinuous(a.Id);var paragraph=_textParagraphs[b.Id];var next=paragraph.NextBlock;
                ScriptEditor.BeginChange();ScriptEditor.Document.Blocks.Remove(paragraph);ScriptEditor.Document.Blocks.InsertBefore(next,new List(new ListItem(paragraph)));ScriptEditor.EndChange();await Idle();
                ScriptEditor.BeginChange();paragraph.Inlines.Add(new LineBreak());paragraph.Inlines.Add(new Run("Segunda línea."));ScriptEditor.EndChange();await Idle();
                Check(Find(b.Id)?.Text==B+"\nSegunda línea.",$"el salto de línea dentro de una lista se conserva · «{Find(b.Id)?.Text}»");
            });

            // P1. Volver a enseñar una vista que quedó vieja la redibuja antes de poder escribir en ella.
            async Task Found(string query)
            {
                _=Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,()=>
                {
                    var dialog=Application.Current.Windows.OfType<FindReplaceWindow>().Single();var root=(DockPanel)dialog.Content;var top=root.Children.OfType<StackPanel>().Single();
                    top.Children.OfType<TextBox>().First().Text=query;var buttons=top.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToList();
                    void Click(Button x)=>x.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    Click(buttons[0]);root.Children.OfType<ListBox>().Single().SelectedIndex=0;Click(buttons[2]);
                });
                ShowFind();await Idle();
            }
            var routes=new (string Name,Action Leave)[]{("Personajes",()=>PeopleWorkspace_Click(this,new())),("Escenas",()=>StructureWorkspace_Click(this,new())),("Fuentes",()=>ReferenceWorkspace_Click(this,new()))};
            foreach(var (name,leave) in routes)await Run("buscar y volver desde "+name,async()=>
            {
                await Fresh(3);await Found("segunda");await Type("X");var edited=Find(b.Id)!.Text;
                leave();await Idle();ScriptWorkspace_Click(this,new());await Idle();
                var box=_blockInputs[(b.Id,"text")];box.Text+=" +";
                Check(_preferences.View==3&&edited!=B&&Find(b.Id)!.Text==edited+" +",$"Ir al texto, editar, {name} y Guion no pisa lo editado · «{Find(b.Id)!.Text}»");
            });
            await Run("lectura y bloques",async()=>
            {
                await Fresh(0);FocusContinuous(b.Id,"text",0);await Type("X");ViewPicker.SelectedIndex=1;await Idle();ViewPicker.SelectedIndex=3;await Idle();
                _blockInputs[(b.Id,"text")].Text+=" +";
                Check(Find(b.Id)!.Text=="X"+B+" +",$"continua, Lectura y Bloques no pisa lo editado · «{Find(b.Id)!.Text}»");
            });
            await Run("lectura y continua",async()=>
            {
                await Fresh(3);_blockInputs[(b.Id,"text")].Text="X"+B;ViewPicker.SelectedIndex=1;await Idle();ViewPicker.SelectedIndex=0;await Idle();
                FocusContinuous(b.Id);await Type("+");
                Check(Find(b.Id)!.Text=="X"+B+"+",$"Bloques, Lectura y continua no pisa lo editado · «{Find(b.Id)!.Text}»");
            });

            // P2. Sin selección, borrar en el borde de un campo no lo une con el vecino.
            async Task Fields()
            {
                await Fresh();b.Kind=BlockKind.Dialogue;b.SpeakerCue="VECINA";b.Parenthetical="bajito";c.Kind=BlockKind.Screen;c.Cue="Pantalla de ensayo";RenderAll();await Idle();
            }
            string Model()=>ActiveScene.Heading+" / "+string.Join(" / ",ActiveScene.Blocks.Select(x=>x.SpeakerCue+"|"+x.Parenthetical.Trim('(',')')+"|"+x.Cue+"|"+x.Text));
            List<Paragraph> Lines()=>ScriptEditor.Document.Blocks.OfType<Paragraph>().ToList();
            foreach(var (name,command,forward) in new[]{("Supr",EditingCommands.Delete,true),("Ctrl+Supr",EditingCommands.DeleteNextWord,true),("Retroceso",EditingCommands.Backspace,false),("Ctrl+Retroceso",EditingCommands.DeletePreviousWord,false)})
                await Run(name+" en el borde",async()=>
                {
                    await Fields();var fields=Lines().Select(p=>((EditorPart)p.Tag).Field).ToList();
                    for(var i=0;i<fields.Count-1;i++)
                    {
                        if(fields[i]=="text"&&fields[i+1]=="text")continue;
                        await Fields();var lines=Lines();var expected=Model();FocusContinuous(a.Id);
                        ScriptEditor.CaretPosition=forward?lines[i].ContentEnd.GetInsertionPosition(LogicalDirection.Backward):lines[i+1].ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                        command.Execute(null,ScriptEditor);await Idle();
                        Check(Model()==expected,$"{name} entre {fields[i]} y {fields[i+1]} no mueve texto · «{Model()}»");
                    }
                });
            // Mayús+Derecha al final de un campo selecciona solo el salto: borrar no une ni quita letras.
            foreach(var (name,command) in new[]{("Supr",EditingCommands.Delete),("Ctrl+Supr",EditingCommands.DeleteNextWord),("Retroceso",EditingCommands.Backspace),("Ctrl+Retroceso",EditingCommands.DeletePreviousWord)})
                await Run(name+" con el salto seleccionado",async()=>
                {
                    await Fields();var fields=Lines().Select(p=>((EditorPart)p.Tag).Field).ToList();
                    for(var i=0;i<fields.Count-1;i++)
                    {
                        if(fields[i]=="text"&&fields[i+1]=="text"||fields[i]=="label"||fields[i+1]=="label")continue;
                        await Fields();var lines=Lines();var expected=Model();FocusContinuous(a.Id);
                        ScriptEditor.Selection.Select(lines[i].ContentEnd.GetInsertionPosition(LogicalDirection.Backward),lines[i+1].ContentStart.GetInsertionPosition(LogicalDirection.Forward));
                        command.Execute(null,ScriptEditor);await Idle();
                        Check(Model()==expected,$"{name} con el salto entre {fields[i]} y {fields[i+1]} no mueve ni quita texto · «{Model()}»");
                    }
                });
            await Run("unir dos textos",async()=>
            {
                await Fresh();FocusContinuous(b.Id,"text",0);EditingCommands.Backspace.Execute(null,ScriptEditor);await Idle();
                Check(string.Join("|",ActiveScene.Blocks.Select(x=>x.Text))==A+B+"|"+C,"Retroceso entre dos textos sigue uniéndolos");
                await Fresh();FocusContinuous(a.Id);EditingCommands.Delete.Execute(null,ScriptEditor);await Idle();
                Check(string.Join("|",ActiveScene.Blocks.Select(x=>x.Text))==A+B+"|"+C,"Supr entre dos textos sigue uniéndolos");
            });

            // Cortar, pegar y Mayús+Enter entre campos. El portapapeles real no se usa: se detiene la orden
            // después de que el editor haya recortado la selección y se hace aquí el borrado o la sustitución.
            foreach(var (name,command,text) in new[]{("cortar",ApplicationCommands.Cut,""),("pegar",ApplicationCommands.Paste,"PEGADO")})
                await Run(name+" entre campos",async()=>
                {
                    await Fields();FocusContinuous(a.Id,"text",0);ScriptEditor.Selection.Select(At(b.Id,2,"speaker"),At(b.Id,6));await Idle();
                    var reached=false;ExecutedRoutedEventHandler stop=(_,e)=>{if(e.Command==command){reached=true;e.Handled=true;}};
                    CommandManager.AddPreviewExecutedHandler(ScriptEditor,stop);
                    try{command.Execute(null,ScriptEditor);}finally{CommandManager.RemovePreviewExecutedHandler(ScriptEditor,stop);}
                    if(reached)ScriptEditor.Selection.Text=text;await Idle();
                    Check(reached&&Find(b.Id) is {SpeakerCue:"VECINA"} x&&x.Text==text+B[6..]&&ActiveScene.Heading==Heading,$"{name} desde el hablante solo toca el texto · «{Model()}»");
                });
            await Run("Mayús+Enter entre campos",async()=>
            {
                await Fields();FocusContinuous(a.Id,"text",0);ScriptEditor.Selection.Select(At(b.Id,2,"speaker"),At(b.Id,6));await Idle();EditingCommands.EnterLineBreak.Execute(null,ScriptEditor);await Idle();
                Check(Find(b.Id) is {SpeakerCue:"VECINA"} x&&x.Text=="\n"+B[6..]&&ActiveScene.Heading==Heading,$"Mayús+Enter desde el hablante solo toca el texto · «{Model()}»");
            });

            // N1. Tras fallar dos veces el dibujado, las tarjetas que se creen después no se pueden editar.
            await Run("tarjetas tras doble fallo",async()=>
            {
                await TwoScenes(3);Faulty(()=>SceneList.SelectedIndex=1);await Idle();await Idle();Healthy();
                ViewPicker.SelectedIndex=0;await Idle();ViewPicker.SelectedIndex=3;await Idle();
                var drawn=DrawnCurrent;
                Check(drawn||_blockInputs.Values.All(x=>x.IsReadOnly),"no quedan tarjetas editables cuyo texto se ignore");
                RenderAll();await Idle();Check(_blockInputs.Values.All(x=>!x.IsReadOnly),"un dibujado correcto devuelve las tarjetas editables");
            });

            // La etiqueta de un recurso se lee como un espacio: editar su escena no añade bloques.
            foreach(var kind in new[]{BlockKind.Screen,BlockKind.Hud,BlockKind.Subjective,BlockKind.ObjectText,BlockKind.Imported})await Run("etiqueta de "+kind,async()=>
            {
                await Fresh();b.Kind=kind;if(kind==BlockKind.Imported)b.ExportStyle="Action";RenderAll();
                var ids=ActiveScene.Blocks.Select(x=>x.Id).ToList();FocusContinuous(b.Id,"text",0);await Type("Z");
                Check(ActiveScene.Blocks.Select(x=>x.Id).SequenceEqual(ids)&&Find(b.Id)!.Text=="Z"+B,$"editar una escena con {kind} no añade bloques · {ids.Count} y {ActiveScene.Blocks.Count}");
            });

            // N3. Todos los bloques sustituidos: al primer texto, nunca al encabezado.
            foreach(var view in new[]{0,3})await Run("bloques sustituidos",async()=>
            {
                await Fresh(view);if(view==0)FocusContinuous(b.Id,"text",5);else FocusBlock(b.Id,"text",5);
                var fresh=new ScriptBlock{Text="Texto nuevo."};await Remote(p=>p.Scenes[0].Blocks=[fresh]);
                if(view==0)await Type("Z");else if(Keyboard.FocusedElement is TextBox box)box.SelectedText="Z";
                Check(ActiveScene.Heading==Heading&&Find(fresh.Id)!.Text=="ZTexto nuevo.",$"bloques sustituidos en la vista {view}: se escribe al inicio del primer texto · «{ActiveScene.Heading}» «{Find(fresh.Id)!.Text}»");
            });

            // P4. Una excepción no deja el editor sordo.
            async Task Survives(string name,Action<Action> attach,Action act)
            {
                await Fresh();var thrown=false;
                void Boom(){throw new InvalidOperationException("fallo de ensayo");}
                attach(Boom);try{act();}catch(InvalidOperationException){thrown=true;}
                Check(thrown&&!_rendering,name+": se sigue leyendo lo escrito");_rendering=false;
            }
            await Run("P4 selección",async()=>
            {
                SelectionChangedEventHandler? handler=null;
                await Survives("cambiar de bloque",boom=>{handler=(_,_)=>boom();b.Kind=BlockKind.Note;TypePicker.SelectionChanged+=handler;},()=>SelectBlock(b.Id));
                TypePicker.SelectionChanged-=handler;
            });
            await Run("P4 datos",async()=>
            {
                await Survives("cambiar el título o episodio",boom=>SceneList.SelectionChanged+=Fail,()=>EpisodeInput.Text="7");SceneList.SelectionChanged-=Fail;
            });
            await Run("P4 encabezado",async()=>
            {
                await Survives("cambiar el encabezado",boom=>SceneList.SelectionChanged+=Fail,()=>HeadingInput.Text="INT. OTRO");SceneList.SelectionChanged-=Fail;
            });
            await Run("P4 vista",async()=>
            {
                TextChangedEventHandler? handler=null;
                await Survives("cambiar de vista",boom=>{handler=(_,_)=>boom();ScriptEditor.TextChanged+=handler;},()=>ViewPicker.SelectedIndex=3);
                ScriptEditor.TextChanged-=handler;
            });
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        _autosave.Stop();foreach(var session in _sessions)session.Dirty=false;
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
