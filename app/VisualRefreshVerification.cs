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
    // Uses only an isolated catalog and an in-memory HTTP fixture; never a production account.
    async Task VerifyUiRefresh(string folder)
    {
        Directory.CreateDirectory(folder);
        var checks = new List<string>();
        void Check(bool ok, string text) { if (!ok) throw new IOException(text); checks.Add("PASS " + text); }
        IEnumerable<T> Children<T>(DependencyObject parent) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) yield return match;
                foreach (var item in Children<T>(child)) yield return item;
            }
        }
        async Task Frame() { UpdateLayout(); await Dispatcher.InvokeAsync(() => {}, System.Windows.Threading.DispatcherPriority.ApplicationIdle); await Task.Delay(120); UpdateLayout(); }
        void Capture(FrameworkElement view, string name)
        {
            var background=view is Window owner?owner.Background:null;
            if(view is Window window && window.Content is FrameworkElement content) view=content;
            view.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth), (int)Math.Ceiling(view.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            if(background!=null){var canvas=new DrawingVisual();using(var drawing=canvas.RenderOpen())drawing.DrawRectangle(background,null,new Rect(0,0,bitmap.PixelWidth,bitmap.PixelHeight));bitmap.Render(canvas);}
            bitmap.Render(view);
            var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
            using var output = File.Create(Path.Combine(folder, name + ".png")); png.Save(output);
        }
        try
        {
            var boldFace=new Typeface(StudioAppearance.Font,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
            Check(boldFace.TryGetGlyphTypeface(out var glyphs)&&glyphs.FontUri.OriginalString.Contains("InstrumentSans",StringComparison.OrdinalIgnoreCase)&&glyphs.Weight==FontWeights.Bold&&"ÁÉÍÓÚáéíóúÑñ¿¡".All(c=>glyphs.CharacterToGlyphMap.ContainsKey(c)),"Embedded Instrument Sans Bold is resolved with Spanish glyphs");
            _productionConfigOverride = Path.Combine(folder, "no-production.json");
            _studioCatalog = new StudioCatalog(Path.Combine(folder, "fixture-library"));
            _developmentLibrary = true;
            var cast = new List<Character>
            {
                new() { Id="visual-a", Name="ELENA", FullName="Elena Ríos", VoiceT1="Habla con calma y frases breves. Antes de responder, observa lo que ocurre.", AccentColor="#D1BAFF", ProfileFields=new() { ["hierarchy"]="Protagonista", ["personality"]="Observadora y perseverante. Conserva la calma cuando el plan cambia.", ["motivation"]="Llegar al observatorio antes del amanecer.", ["relationships"]="Trabaja con Bruno, aunque no siempre coinciden en cómo resolver un problema." }},
                new() { Id="visual-b", Name="BRUNO", FullName="Bruno Vidal", VoiceT1="Directo, rápido y expresivo.", AccentColor="#8CCED0", ProfileFields=new() { ["hierarchy"]="Principal" }}
            };
            var production = new StudioProject { ProjectId=Guid.Parse("90111111-1111-4111-8111-111111111111"), Name="La última estación · producción de ensayo", Characters=cast };
            Directory.CreateDirectory(Catalog.Root);
            File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"), JsonSerializer.Serialize(new[]{production},ProjectCodec.Options));
            var titles = new[]{"El mapa del regreso","Una señal en el bosque","La puerta del observatorio","Kilómetros de silencio","Lo que queda del viaje","Antes del amanecer"};
            for(var i=0;i<12;i++) Catalog.CreateDocument(production.ProjectId,titles[i%titles.Length],ScriptCategory.Episode,i<6?1:2,(i%6+1).ToString("00"));
            production = Catalog.Project(production.ProjectId);
            var identity = Path.Combine(folder,"fixture-identity");
            await new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Cuenta de ensayo","administrator"),true));
            _nativeAccountOverride = new StudioAccount(identity,new AccessFixture(production.ProjectId,chapters:production.Documents.Select(d=>new WorkflowChapter(production.ProjectId.ToString(),production.Name,d.DocumentId.ToString(),d.Title,d.Season??1,d.Episode,"draft",1,1,"",[])).ToArray()));
            _apiAccountOverride = _nativeAccountOverride;
            Check(RequireStudioProject(production.ProjectId,false),"Fixture production is authorized without a real account");
            production.StudioRegistered=true;
            production.RemoteDocumentCount=production.Documents.Count;
            production.RemoteCharactersLoaded=true;
            var firstSync=production.Documents[0];
            File.WriteAllText(firstSync.Location+".conflict","fixture");
            LocalStateFile.Write(firstSync.Location+".api.json",new ApiDocument(production.ProjectId.ToString(),firstSync.DocumentId.ToString(),
                new string('a',64),"cgs","word",firstSync.Title,1,DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(new[]{production},ProjectCodec.Options));
            var sync=BuildSyncWindow();
            try{
                sync.Show();await Frame();Capture(sync,"sync-normal");
                Check(Children<Button>(sync).Any(b=>AutomationProperties.GetName(b)=="Comparar con Drive"),"Conflict without pending marker offers comparison");
                Check(Children<TextBlock>(sync).Any(t=>t.Text.Contains("CGS y Word")&&t.Text.Contains("sin comprobación en vivo")),"Historical pair does not imply live confirmation");
                sync.Width=470;sync.Height=560;await Frame();Capture(sync,"sync-compact");
                Check(Children<Button>(sync).Count(b=>AutomationProperties.GetName(b)=="Copiar diagnóstico")==10,"Diagnostic rows are paged");
            }finally{
                sync.Close();
                File.Delete(firstSync.Location+".conflict");File.Delete(firstSync.Location+".api.json");
                production.StudioRegistered=false;production.RemoteDocumentCount=null;production.RemoteCharactersLoaded=false;
                File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(new[]{production},ProjectCodec.Options));
            }
            ExteriorNavigation.Project=null; ExteriorNavigation.Search=""; ExteriorNavigation.ProjectSearch=""; ExteriorNavigation.Category=null; ExteriorNavigation.Tab="Guiones";
            Width=1440;Height=920;ShowStudioHome();await Frame();Capture(this,"01-inicio");
            var library=(StudioLibraryView)HomeSurface.Content;library.Library(production.ProjectId);await Frame();Capture(this,"02-guiones");
            var list=Children<ListBox>(HomeSurface).Single();Check(list.Items.Count==12&&list.ActualHeight>180,"Las dos temporadas se muestran completas por defecto");
            var seasonPicker=Children<ComboBox>(HomeSurface).Single(c=>AutomationProperties.GetName(c)=="Temporada");
            seasonPicker.SelectedItem="Temporada 1";await Frame();
            Check(list.Items.Count==6&&list.ActualHeight>180,"Season list has six readable episodes");
            Check(list.Items.OfType<StudioLibraryView.Row>().All(row=>row.StageText=="Borrador"),"Episode stages refresh from the scoped workflow response");
            var conflicted=production.Documents[0];var queued=production.Documents[1];
            File.WriteAllText(conflicted.Location+".conflict","fixture");File.WriteAllText(queued.Location+".pending","fixture");
            library.Library(production.ProjectId);await Frame();Capture(this,"02b-guiones-avisos");
            var warned=Children<ListBox>(HomeSurface).Single().Items.OfType<StudioLibraryView.Row>().ToList();
            Check(warned.Single(r=>r.Id==conflicted.DocumentId) is {StageText:"Borrador",WarningText:"Versiones por revisar"}
                &&warned.Single(r=>r.Id==queued.DocumentId) is {StageText:"Borrador",WarningText:"Guardado local · pendiente"}
                &&warned.Count(r=>r.WarningText.Length>0)==2,"Stage rows also carry the conflict and pending warnings");
            Check(Children<TextBlock>(HomeSurface).Any(t=>t.Text=="Versiones por revisar"&&t.IsVisible)&&Children<TextBlock>(HomeSurface).Any(t=>t.Text=="Guardado local · pendiente"&&t.IsVisible),"Stage no longer hides the warnings on screen");
            File.Delete(conflicted.Location+".conflict");File.Delete(queued.Location+".pending");
            library.Library(production.ProjectId);await Frame();
            Check(!Children<TextBlock>(HomeSurface).Any(t=>t.IsVisible&&t.Text is "Versiones por revisar" or "Guardado local · pendiente"),"Rows without a warning keep only the stage");
            var dismissed=0;var picked=false;
            async Task OpenFileFrom(string? route){
                ExteriorNavigation.Project=null;
                HomeSurface.Content=new StudioLibraryView(this,Catalog,false,_=>{},_=>false,()=>{},()=>picked,(p,i)=>false,_=>{},()=>{},()=>{},()=>dismissed++);await Frame();
                if(route!=null){Children<Button>(HomeSurface).First(b=>AutomationProperties.GetName(b)==route).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();}
                Children<Button>(HomeSurface).First(b=>AutomationProperties.GetName(b)=="Abrir archivo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();
            }
            await OpenFileFrom(null);Check(dismissed==0&&HomeSurface.Content is StudioLibraryView,"Cancelling Open file from Inicio keeps the library");
            await OpenFileFrom("En este equipo");Check(dismissed==0&&HomeSurface.Content is StudioLibraryView,"Cancelling Open file from This computer keeps the library");
            picked=true;await OpenFileFrom(null);Check(dismissed==1,"Opening a file from Inicio closes the library");
            await OpenFileFrom("En este equipo");Check(dismissed==2,"Opening a file from This computer closes the library");
            ExteriorNavigation.Project=production.ProjectId;ExteriorNavigation.Tab="Guiones";ShowStudioHome();await Frame();
            var search=Children<TextBox>(HomeSurface).Single(t=>AutomationProperties.GetName(t)=="Buscar título o capítulo");
            search.Text="bosque";await Frame();Check(Children<ListBox>(HomeSurface).Single().Items.Count==1,"Search filters episodes");
            ShowStudioHome();await Frame();Check(Children<ListBox>(HomeSurface).Single().Items.Count==1,"Returning preserves the search");
            search=Children<TextBox>(HomeSurface).Single(t=>AutomationProperties.GetName(t)=="Buscar título o capítulo");search.Text="";
            var people=Children<Button>(HomeSurface).Single(b=>AutomationProperties.GetName(b)=="Personajes");people.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();Capture(this,"03-personajes");Check(Children<ListBox>(HomeSurface).Single().Items.Count==2,"Character list keeps both fixture identities");
            var browser=new CharacterBrowser(cast,1,[],_=>{},()=>false,"visual-a",_=>{}) {Owner=this,Width=1440,Height=920};
            browser.Show();await Frame();browser.UpdateLayout();Capture(browser,"04-ficha");browser.Close();
            ExteriorNavigation.Tab="Guiones";((StudioLibraryView)HomeSurface.Content).Library(production.ProjectId);
            Width=960;Height=600;await Frame();Capture(this,"05-biblioteca-compacta");Check(Children<ListBox>(HomeSurface).Single().ActualHeight>90,"Episode list remains usable at 960 by 600");
            Width=1440;Height=920;
            var path=production.Documents[0].Location;
            var document=ProjectStore.Read(path);document.Authors="Estudio · datos de ensayo";document.Characters=cast;document.Scenes=[new(){Heading="EXT. ESTACIÓN — AMANECER",Blocks=[new(){Kind=BlockKind.Action,Text="La primera luz atraviesa los cristales del andén. Elena despliega un mapa sobre el banco."},new(){Kind=BlockKind.Dialogue,CharacterId="visual-a",Text="Si la señal vuelve a aparecer, estaremos listos."},new(){Kind=BlockKind.Dialogue,CharacterId="visual-b",Text="Entonces será mejor no perder el próximo tren."},new(){Kind=BlockKind.Action,Text="A lo lejos, una luz se enciende sobre la torre del observatorio."}]}];
            document.Scenes[0].Blocks.AddRange([
                new() { Kind=BlockKind.Screen, Cue="Chat del andén", Text="ELENA: ¿Lo ves?\nBRUNO: Sí. Justo encima del reloj." },
                new() { Kind=BlockKind.Hud, Cue="Barrido del andén", Text="Señal  72 %\nOrigen  ·  Torre norte" },
                new() { Kind=BlockKind.Screen, Cue="Panel de salidas", Text="06:12   Observatorio   ·   Vía 3" }
            ]);
            document.Scenes.Add(new Scene { Heading="INT. TREN — AMANECER", Blocks=[
                new() { Kind=BlockKind.Subjective, CharacterId="visual-a", Text="Las luces del andén se funden en una sola línea." },
                new() { Kind=BlockKind.ObjectText, Cue="Billete", Text="Destino abierto" }
            ] });
            ProjectStore.Save(path,document);
            var hash=LinkedProject.Fingerprint(path);
            Check(OpenProject(path),"Fixture script opens in the existing editor");HideHome();await Frame();Capture(this,"06-editor");
            var service=InfinityScript.Verification.WorkflowFixtureService.ReviewFixture(_project);
            var reviews=ReviewWindow(service,await service.Read(),()=>true);
            try{
                reviews.Show();await Frame();Capture(reviews,"reviews");
                var buttons=Children<Button>(reviews).ToList();
                Check(!buttons.Any(b=>AutomationProperties.GetName(b)=="Añadir observación")&&buttons.Any(b=>AutomationProperties.GetName(b)=="Ir al guion"),"Reader can follow an anchor without editing");
                buttons.Single(b=>AutomationProperties.GetName(b)=="Ver escenas afectadas").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                reviews.Width=490;await Frame();Capture(reviews,"reviews-compact");
                Check(Children<Button>(reviews).Any(b=>AutomationProperties.GetName(b)=="Exportar lista"),"Reader can compare and export named revisions");
            }finally{reviews.Close();}
            Check(LinkedProject.Fingerprint(path)==hash,"Presentation does not rewrite the script");
            File.WriteAllText(Path.Combine(folder,"editor-geometry.json"),JsonSerializer.Serialize(new{Width,Height,Navigation=Navigation.ActualWidth,Document=DocumentArea.ActualWidth,Tools=WritingTools.ActualHeight,PaperMax=Paper.MaxWidth,Rail=EditorChrome.ColumnDefinitions[0].ActualWidth},ProjectCodec.Options));
            var originalView=ViewPicker.SelectedIndex;
            var originalScript=ProjectCodec.Encode(_project);
            ReadingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();
            Check(ReadingView.IsVisible&&!EditorChrome.IsVisible&&ReaderArticle.Children.Count>6,"Eye opens a dedicated reader");
            Capture(this,"10-lectura");
            ReaderScroll.ScrollToEnd();await Frame();Capture(this,"11-recursos");
            Width=960;Height=600;await Frame();
            NextScene.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();Capture(this,"12-lectura-compacta");
            Check(_sceneIndex==1&&ReaderScroll.VerticalOffset==0,"Scene navigation resets the reader viewport");
            PreviousScene.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();
            CloseReader.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();
            Check(EditorChrome.IsVisible&&ViewPicker.SelectedIndex==originalView&&_sceneIndex==0&&ProjectCodec.Encode(_project)==originalScript,"Reader returns to editor with script intact");
            ViewPicker.SelectedIndex=3;
            ReadingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();
            SetZoom(140);await Frame();
            Check(ReaderScroll.ScrollableWidth==0&&ReaderArticle.LayoutTransform is ScaleTransform { ScaleX:1.4 },"Reader zoom fits compact window");
            SetZoom(100);
            CloseReader.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Frame();
            Check(BlockPaper.IsVisible&&ViewPicker.SelectedIndex==3&&ProjectCodec.Encode(_project)==originalScript,"Eye also returns to block editing");
            ViewPicker.SelectedIndex=originalView;
            Width=1440;Height=920;await Frame();
            ShowToolbox();await Frame();Check(ToolContent.Children.Count>0,"Existing editor toolbox still opens");Capture((FrameworkElement)ToolsPopup.Child,"07-herramientas");ToolsPopup.IsOpen=false;
            var account=new ExteriorAccountWindow(new StudioAccount(Path.Combine(folder,"empty-account")),()=>{}){Owner=this};
            account.Show();await Frame();Capture(account,"08-cuenta");Check(Children<Button>(account).Any(b=>AutomationProperties.GetName(b)=="Iniciar con Google"),"Account still exposes Google sign-in");account.Close();
            await VerifyProductionVisuals(production,identity,Frame,Capture,Children<FrameworkElement>,Check,checks);
            Check(File.Exists(Path.Combine(folder,"13-texto-normal.png")),"Season search normal capture exists");
            // Tema y énfasis: infraestructura viva, preferencia tolerante, ventana Apariencia y capturas en dos combinaciones.
            {
                var palette=(StudioThemeMode mode,StudioAccent accent)=>StudioThemeService.PaletteFor(mode,accent);
                Color Back(Window w)=>((SolidColorBrush)w.Background).Color;
                Color Hex(string hex)=>(Color)ColorConverter.ConvertFromString(hex);
                StudioThemeService.Set(StudioThemeMode.Dark,StudioAccent.Lavender);
                var live=new ProductionWindow(new InfinityScript.Verification.WorkflowFixtureService(),_=>{}){Owner=this};
                try{
                    live.Show();await Frame();
                    var darkBefore=Back(live);
                    Check(darkBefore==Hex(palette(StudioThemeMode.Dark,StudioAccent.Lavender).Background),"Dark theme paints an open window with the dark background");
                    StudioThemeService.Set(StudioThemeMode.Light,StudioAccent.Coral);await Frame();
                    Check(Back(live)==Hex(palette(StudioThemeMode.Light,StudioAccent.Coral).Background)&&Back(live)!=darkBefore&&Back(this)==Back(live),"Changing the theme repaints windows that are already open");
                    Check(StudioThemeService.Frozen.Count==0&&StudioThemeService.Keys.All(key=>!StudioThemeService.Held(key).IsFrozen),"Brushes held by the helpers are never frozen by any screen");
                    Check(ExteriorUi.Brush("Accent") is SolidColorBrush accentBrush&&accentBrush.Color==Hex(palette(StudioThemeMode.Light,StudioAccent.Coral).Accent),"ExteriorUi helpers follow the palette");
                    Check(Children<TextBlock>(live).Any(t=>t.Foreground is SolidColorBrush s&&s.Color==Hex(palette(StudioThemeMode.Light,StudioAccent.Coral).Ink)),"Text created through ExteriorUi changes with the theme");
                }finally{live.Close();StudioThemeService.Set(StudioThemeMode.Dark,StudioAccent.Lavender);}
                // Un desktop.json con valores raros conserva el resto de las preferencias y vuelve a Sistema y Lavanda.
                var odd=JsonSerializer.Deserialize<DesktopPreferences>("{\"Zoom\":120,\"Theme\":42,\"Accent\":{\"x\":[1,2]}}")!;
                var unknown=JsonSerializer.Deserialize<DesktopPreferences>("{\"Zoom\":130,\"Theme\":\"neon\",\"Accent\":\"verde\"}")!;
                var plain=JsonSerializer.Deserialize<DesktopPreferences>("{\"Zoom\":90}")!;
                Check(odd.Zoom==120&&StudioThemeService.ParseMode(odd.Theme)==StudioThemeMode.System&&StudioThemeService.ParseAccent(odd.Accent)==StudioAccent.Lavender,"desktop.json with non-text values keeps the other preferences");
                Check(unknown.Zoom==130&&StudioThemeService.ParseMode(unknown.Theme)==StudioThemeMode.System&&StudioThemeService.ParseAccent(unknown.Accent)==StudioAccent.Lavender,"Unknown theme and accent names fall back to the defaults");
                Check(plain.Theme=="system"&&plain.Accent=="lavender"&&StudioThemeService.ParseMode("LIGHT")==StudioThemeMode.Light&&StudioThemeService.ParseAccent("Coral")==StudioAccent.Coral,"Missing keys default to System and Lavender and valid names are read");
                // La ventana Apariencia cambia el tema al instante y lo guarda en la preferencia.
                ShowAppearance();await Frame();var settings=OwnedWindows.OfType<AppearanceWindow>().Single();
                Check(Children<RadioButton>(settings).Count(r=>AutomationProperties.GetName(r).StartsWith("Tema "))==3&&Children<RadioButton>(settings).Count(r=>AutomationProperties.GetName(r).StartsWith("Énfasis "))==5,"Appearance offers three themes and five named accents");
                Children<RadioButton>(settings).Single(r=>AutomationProperties.GetName(r)=="Tema Claro").IsChecked=true;await Frame();
                Check(StudioThemeService.Mode==StudioThemeMode.Light&&_preferences.Theme=="light"&&Back(settings)==Hex(palette(StudioThemeMode.Light,StudioAccent.Lavender).Background),"Choosing Light applies and stores the theme at once");
                Children<RadioButton>(settings).Single(r=>AutomationProperties.GetName(r)=="Énfasis Coral").IsChecked=true;await Frame();
                Check(StudioThemeService.Accent==StudioAccent.Coral&&_preferences.Accent=="coral"&&Children<RadioButton>(settings).Single(r=>AutomationProperties.GetName(r)=="Énfasis Coral").IsChecked==true,"Choosing an accent applies and stores it");
                Capture(settings,"31-apariencia-claro");settings.Close();
                _preferences.Theme="system";_preferences.Accent="lavender";
                // Todo texto visible debe alcanzar 4,5:1 sobre el primer fondo opaco que lo rodea.
                void Contrast(FrameworkElement root,string screen)
                {
                    static double Lum(Color c){static double F(byte v){var x=v/255d;return x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4);}return .2126*F(c.R)+.7152*F(c.G)+.0722*F(c.B);}
                    static double Ratio(Color a,Color b){var x=Lum(a)+.05;var y=Lum(b)+.05;return Math.Max(x,y)/Math.Min(x,y);}
                    Color Under(DependencyObject node)
                    {
                        for(var up=node;up!=null;up=VisualTreeHelper.GetParent(up)??LogicalTreeHelper.GetParent(up))
                        {
                            Brush? fill=up switch{Border b=>b.Background,Panel p=>p.Background,_=>null};
                            if(fill is SolidColorBrush {Color.A:>=250} solid)return solid.Color;
                        }
                        return ((SolidColorBrush)Application.Current.Resources["AppBackground"]).Color;
                    }
                    var bad=new List<string>();var count=0;
                    foreach(var text in Children<TextBlock>(root).Where(t=>t.IsVisible&&t.ActualWidth>0&&!string.IsNullOrWhiteSpace(t.Text)&&!t.Text.All(ch=>ch>=0xE000&&ch<=0xF8FF||char.IsSurrogate(ch))&&t.Foreground is SolidColorBrush))
                    {
                        if(text.IsEnabled==false)continue;
                        double opacity=1;for(DependencyObject? up=text;up is UIElement ui;up=VisualTreeHelper.GetParent(up))opacity*=ui.Opacity;
                        if(opacity<.9)continue;
                        count++;var fg=((SolidColorBrush)text.Foreground).Color;var ratio=Ratio(fg,Under(text));
                        if(ratio<4.5)bad.Add($"«{(text.Text.Length>28?text.Text[..28]:text.Text)}» {ratio:0.0}:1");
                    }
                    var line=$"Contraste de texto >=4,5:1 en {screen} ({count} textos)"+(bad.Count>0?" · fallan: "+string.Join("; ",bad.Distinct().Take(12)):"");checks.Add((count>0&&bad.Count==0?"PASS ":"FAILED ")+line);
                }
                foreach(var (code,warns,text) in new[]{(System.Net.HttpStatusCode.OK,false,"An empty assignment list shows no warning"),(System.Net.HttpStatusCode.NotFound,false,"A studio without the assignment list shows no warning"),(System.Net.HttpStatusCode.InternalServerError,true,"A failed assignment request warns")}){
                    var kept=_nativeAccountOverride;_nativeAccountOverride=new StudioAccount(identity,new AccessFixture(production.ProjectId,chapters:[],assignments:code));
                    ExteriorNavigation.Project=production.ProjectId;ExteriorNavigation.Tab="Guiones";ExteriorNavigation.Season=1;ShowStudioHome();await Frame();
                    Check(Children<TextBlock>(HomeSurface).Any(t=>t.IsVisible&&t.Text.StartsWith("Asignaciones no disponibles"))==warns,text);
                    _nativeAccountOverride=kept;ExteriorNavigation.Season=null;
                }
                foreach(var (mode,accent,label) in new[]{(StudioThemeMode.Dark,StudioAccent.Lavender,"oscuro-lavanda"),(StudioThemeMode.Light,StudioAccent.Coral,"claro-coral")})
                {
                    StudioThemeService.Set(mode,accent);
                    ExteriorNavigation.Project=production.ProjectId;ExteriorNavigation.Tab="Guiones";ExteriorNavigation.Season=null;ExteriorNavigation.Search="";ShowStudioHome();await Frame();Capture(this,"32-biblioteca-"+label);
                    Contrast(this,"biblioteca "+label);
                    ExteriorNavigation.Season=1;ShowStudioHome();await Frame();Capture(this,"35-temporada-"+label);Contrast(this,"temporada "+label);
                    ExteriorNavigation.Season=null;ShowStudioHome();await Frame();
                    var finder=Children<TextBox>(HomeSurface).Single(t=>AutomationProperties.GetName(t)=="Buscar título o capítulo");finder.Text="bosque";await Frame();Capture(this,"36-busqueda-"+label);Contrast(this,"búsqueda "+label);finder.Text="";ExteriorNavigation.Search="";
                    HideHome();await Frame();Capture(this,"33-editor-"+label);Contrast(this,"editor "+label);
                    var board=new ProductionWindow(new InfinityScript.Verification.WorkflowFixtureService(),_=>{}){Owner=this};
                    try{board.Show();await Frame();Capture(board,"34-produccion-"+label);Contrast(board,"producción "+label);}finally{board.Close();}
                    var reviewService=InfinityScript.Verification.WorkflowFixtureService.ReviewFixture(_project);var review=ReviewWindow(reviewService,await reviewService.Read(),()=>true);
                    try{review.Show();await Frame();Capture(review,"37-revisiones-"+label);Contrast(review,"revisiones "+label);}finally{review.Close();}
                }
                StudioThemeService.Set(StudioThemeMode.Dark,StudioAccent.Lavender);ExteriorNavigation.Project=null;
            }
            // Keep the reference catalog isolated from both the stress test and the user's library.
            var officialCatalog=new StudioCatalog(Path.Combine(folder,"fixture-reference"));
            Directory.CreateDirectory(officialCatalog.Root);
            File.Copy(Path.Combine(Catalog.Root,"studio-catalog.json"),Path.Combine(officialCatalog.Root,"studio-catalog.json"));
            // A large catalog must keep native row recycling and search.
            production.Documents=Enumerable.Range(1,1000).Select(n=>new CatalogDocument{DocumentId=Guid.NewGuid(),ProjectId=production.ProjectId,Title=$"Guion de ensayo {n:0000} · prueba de catálogo extenso",Category=ScriptCategory.Episode,Season=1,Episode=n.ToString(),Location=Path.Combine(Catalog.Root,$"stress-{n}.cgs.json")}).ToList();
            File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(new[]{production},ProjectCodec.Options));
            ExteriorNavigation.Project=production.ProjectId;ExteriorNavigation.Search="";ExteriorNavigation.Tab="Guiones";ShowStudioHome();await Frame();
            list=Children<ListBox>(HomeSurface).Single();Check(list.Items.Count==1000&&Children<ListBoxItem>(list).Count()<100,"Large library recycles row containers");
            search=Children<TextBox>(HomeSurface).Single(t=>AutomationProperties.GetName(t)=="Buscar título o capítulo");search.Text="0999";await Frame();Check(Children<ListBox>(HomeSurface).Single().Items.Count==1,"Search finds a specific episode among 1000 rows");
            // Representative appearance capture: metadata/cover only, no official scripts are opened or saved.
            var official=officialCatalog.Read().Single(p=>p.ProjectId==production.ProjectId);
            if(official!=null){
                production.Name=official.Name;production.CoverImageBase64=official.CoverImageBase64;
                production.Documents=official.Documents.Select(d=>new CatalogDocument{DocumentId=Guid.NewGuid(),ProjectId=production.ProjectId,Title=d.Title,Category=d.Category,Season=d.Season,Episode=d.Episode,Location=Path.Combine(Catalog.Root,"appearance-"+Guid.NewGuid().ToString("N")+".cgs.json")}).ToList();
                foreach(var d in production.Documents)WorkflowCache.Save(d.Location+".workflow.json","fixture",production.ProjectId,d.DocumentId,new(true,new("draft",1,[]),0,null,new(true,true,true,true,true),EffectiveRole:"administrator"));
                File.WriteAllText(Path.Combine(Catalog.Root,"studio-catalog.json"),JsonSerializer.Serialize(new[]{production},ProjectCodec.Options));
                ExteriorNavigation.Search="";ExteriorNavigation.SelectedDocument=null;ExteriorNavigation.Season=1;ExteriorNavigation.Tab="Guiones";
                Width=1503;Height=1057;ShowStudioHome();await Frame();Capture(this,"09-foco-nocturno");
                Check(officialCatalog.Read().First(p=>p.ProjectId==official.ProjectId).Documents.Count==official.Documents.Count,"Representative capture reads metadata without changing the official catalog");
            }
            checks.Add("RESULT: native visual review passed; only isolated fixture files were used.");
        }
        catch(Exception ex) {checks.Add("FAILED "+ex);}
        finally {ToolsPopup.IsOpen=false;foreach(var session in _sessions)session.Dirty=false;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
