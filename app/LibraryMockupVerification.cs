using System.IO;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

public partial class MainWindow
{
    // Datos equivalentes a los de la maqueta Biblioteca.dc.html, en un catálogo aislado y con una cuenta en memoria.
    async Task VerifyLibraryMockup(string folder)
    {
        Directory.CreateDirectory(folder);
        var checks = new List<string>();
        // No interrumpe: un fallo se anota y se siguen generando las demás capturas para poder compararlas.
        void Check(bool ok, string text) => checks.Add((ok ? "PASS " : "FAILED ") + text);
        IEnumerable<T> Children<T>(DependencyObject parent) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) yield return match;
                foreach (var item in Children<T>(child)) yield return item;
            }
        }
        async Task Frame() { UpdateLayout(); await Dispatcher.InvokeAsync(() => {}, System.Windows.Threading.DispatcherPriority.ApplicationIdle); await Task.Delay(150); UpdateLayout(); }
        void Save(BitmapSource bitmap, string name)
        {
            var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
            using var output = File.Create(Path.Combine(folder, name + ".png")); png.Save(output);
        }
        void Capture(string name)
        {
            var view = (FrameworkElement)Content;
            view.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Round(view.ActualWidth), (int)Math.Round(view.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            var canvas = new DrawingVisual();
            using (var drawing = canvas.RenderOpen()) drawing.DrawRectangle(Background, null, new Rect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight));
            bitmap.Render(canvas); bitmap.Render(view);
            Save(bitmap, name);
        }
        // El área cliente, no la ventana, debe medir lo que mide la maqueta sin su barra de título.
        async Task ClientSize(double width, double height)
        {
            var view = (FrameworkElement)Content;
            WindowState = WindowState.Normal;
            for (var i = 0; i < 3; i++)
            {
                if (Math.Abs(view.ActualWidth - width) < .5 && Math.Abs(view.ActualHeight - height) < .5) break;
                Width = ActualWidth + width - view.ActualWidth; Height = ActualHeight + height - view.ActualHeight;
                await Frame();
            }
            if (Math.Abs(view.ActualWidth - width) >= 1 || Math.Abs(view.ActualHeight - height) >= 1)
            {
                // Windows limita el tamaño al escritorio; fuera de pantalla se puede pedir sin ese límite.
                var dpi = VisualTreeHelper.GetDpi(this);
                MockupWindowCapture.Resize(new WindowInteropHelper(this).Handle, (width - view.ActualWidth) * dpi.DpiScaleX, (height - view.ActualHeight) * dpi.DpiScaleY);
                await Frame();
            }
            Check(Math.Abs(view.ActualWidth - width) < 1 && Math.Abs(view.ActualHeight - height) < 1,
                $"Área cliente de {width:0}x{height:0} (medida {view.ActualWidth:0.##}x{view.ActualHeight:0.##})");
        }
        static string Named(ButtonBase button)
        {
            var name = AutomationProperties.GetName(button);
            return name.Length > 0 ? name : button.Content as string ?? "";
        }
        ButtonBase? Find(string name, bool prefix = false) => Children<ButtonBase>(HomeSurface)
            .FirstOrDefault(b => b.IsVisible && (prefix ? Named(b).StartsWith(name, StringComparison.Ordinal) : Named(b) == name));
        // OnClick respeta el comportamiento propio de Button, ToggleButton y RadioButton.
        async Task<bool> Press(string name, bool prefix = false)
        {
            if (Find(name, prefix) is not { } button) { Check(false, $"No se encontró el control «{name}» para pulsarlo"); return false; }
            typeof(ButtonBase).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, null);
            await Frame();
            return true;
        }
        ListBox? Rows() => Children<ListBox>(HomeSurface).FirstOrDefault();
        int RowCount() => Rows()?.Items.OfType<StudioLibraryView.Row>().Count(r => r.Id != Guid.Empty) ?? 0;
        async Task<List<string>> VisibleTexts(StudioLibraryView.Row row)
        {
            var list = Rows()!; list.ScrollIntoView(row); await Frame();
            return list.ItemContainerGenerator.ContainerFromItem(row) is ListBoxItem item
                ? Children<TextBlock>(item).Where(t => t.IsVisible && t.ActualWidth > 0).Select(t => t.Text).ToList() : [];
        }
        try
        {
            _productionConfigOverride = Path.Combine(folder, "no-production.json");
            // Carpetas exclusivas de esta ejecución: no se borra nada que ya estuviera en la carpeta de salida.
            var run = Guid.NewGuid().ToString("N")[..8];
            _studioCatalog = new StudioCatalog(Path.Combine(folder, "fixture-library-mockup-" + run));
            _developmentLibrary = true;
            Directory.CreateDirectory(Catalog.Root);
            Character Person(string name, string hierarchy, string color) => new() { Id = "mockup-" + name.ToLowerInvariant(), Name = name.ToUpperInvariant(), FullName = name, AccentColor = color, ProfileFields = new() { ["hierarchy"] = hierarchy } };
            var main = new StudioProject
            {
                ProjectId = Guid.Parse("91111111-1111-4111-8111-111111111111"), Name = "La última estación",
                Characters = [Person("Elena", "Protagonista", "#D1BAFF"), Person("Bruno", "Principal", "#8CCED0"), Person("Mara", "Secundario", "#F2C07A"), Person("Iván", "Recurrente", "#7FD6A4")]
            };
            var other = new StudioProject { ProjectId = Guid.Parse("92222222-2222-4222-8222-222222222222"), Name = "Horizonte · producción de ensayo" };
            var seasons = new StudioProject { ProjectId = Guid.Parse("93333333-3333-4333-8333-333333333333"), Name = "Dos temporadas · producción de ensayo" };
            void Register(params StudioProject[] projects) => File.WriteAllText(Path.Combine(Catalog.Root, "studio-catalog.json"), JsonSerializer.Serialize(projects, ProjectCodec.Options));
            var chapters = new List<WorkflowChapter>();
            Guid Add(StudioProject project, int season, int number, string title, string stage, bool conflict = false, bool pending = false)
            {
                var path = Catalog.CreateDocument(project.ProjectId, title, ScriptCategory.Episode, season, number.ToString("00"));
                var document = Catalog.Project(project.ProjectId).Documents.Single(d => d.Location.Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase));
                if (conflict) File.WriteAllText(path + ".conflict", "fixture");
                if (pending) File.WriteAllText(path + ".pending", "fixture");
                WorkflowCache.Save(path + ".workflow.json", "fixture", project.ProjectId, document.DocumentId, new(true, new(stage, 1, []), 0, null, new(true, true, true, true, true), EffectiveRole: "administrator"));
                chapters.Add(new(project.ProjectId.ToString(), project.Name, document.DocumentId.ToString(), title, season, document.Episode, stage, 1, 1, "", []));
                return document.DocumentId;
            }
            Register(main, other);
            Add(main, 1, 1, "Última llamada", "final");
            var both = Add(main, 1, 2, "El andén vacío", "draft", conflict: true, pending: true);
            Add(main, 1, 3, "La señal", "review", conflict: true);
            Add(main, 1, 4, "Equipaje sin dueño", "draft", pending: true);
            Add(main, 1, 5, "El tren de las 4:10", "review");
            Add(main, 1, 6, "Mara en la vía 3", "preliminary");
            Add(main, 1, 7, "La sala de espera", "final");
            Add(main, 1, 8, "Iván calla", "preliminary", conflict: true);
            Add(other, 1, 1, "El mapa del regreso", "review");
            Add(other, 1, 2, "Cartas sin remitente", "draft", pending: true);

            var identity = Path.Combine(folder, "fixture-identity-mockup-" + run);
            await new ProtectedTokenStore(identity).StoreAsync("session", new StudioSession(new string('f', 64), DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 600, new("fixture", "Cuenta de ensayo", "administrator"), true));
            void Authorize(params StudioProject[] projects)
            {
                _nativeAccountOverride = new StudioAccount(identity, new AccessFixture(projects[0].ProjectId, chapters: chapters.ToArray(),
                    projects: projects.Select(p => new RemoteStudioProject(p.ProjectId.ToString(), p.Name, "drive")).ToList()));
                _apiAccountOverride = _nativeAccountOverride;
                Check(projects.All(p => RequireStudioProject(p.ProjectId, false)), $"Las {projects.Length} producciones de ensayo quedan autorizadas sin cuenta real");
            }
            Authorize(main, other);

            async Task Open(Guid? production)
            {
                ExteriorNavigation.Project = production; ExteriorNavigation.Search = ""; ExteriorNavigation.ProjectSearch = "";
                ExteriorNavigation.Season = null; ExteriorNavigation.Category = null; ExteriorNavigation.Tab = "Guiones"; ExteriorNavigation.SelectedDocument = null;
                ShowStudioHome(); await Frame(); await Frame();
            }
            await Open(main.ProjectId);
            await ClientSize(1440, 864);

            foreach (var (mode, accent, theme) in new[] { (StudioThemeMode.Dark, StudioAccent.Lavender, "oscuro"), (StudioThemeMode.Light, StudioAccent.Coral, "claro") })
            {
                StudioThemeService.Set(mode, accent);
                await Open(main.ProjectId);
                // El alcance y el chip pueden conservarse entre vistas: se fijan antes de capturar.
                if (Find("Esta producción", true) != null) await Press("Esta producción", true);
                if (Find("Todas", true) != null) await Press("Todas", true);
                Capture("biblioteca-" + theme);
                try
                {
                    var file = Path.Combine(folder, "ventana-" + theme + ".png");
                    if (File.Exists(file)) File.Delete(file);
                    var shot = MockupWindowCapture.Take(new WindowInteropHelper(this).Handle);
                    if (shot == null) checks.Add($"NOTA ventana-{theme}: PrintWindow no devolvió imagen (negra o vacía)");
                    else Save(shot, "ventana-" + theme);
                }
                catch (Exception ex) { checks.Add($"NOTA ventana-{theme}: no se pudo capturar la barra de título ({ex.Message})"); }

                Check(RowCount() == 8, $"[{theme}] La producción muestra 8 filas (hay {RowCount()})");
                if (Rows()?.Items.OfType<StudioLibraryView.Row>().FirstOrDefault(r => r.Id == both) is { } warned)
                {
                    var texts = await VisibleTexts(warned);
                    Check(texts.Contains("Versiones por revisar") && texts.Contains("Guardado local · pendiente"), $"[{theme}] E02 muestra a la vez los dos avisos");
                }
                else Check(false, $"[{theme}] No se encontró la fila de E02");
                foreach (var name in new[] { "Personajes", "Material de apoyo", "Más", "Mi cuenta", "Editor", "Nuevo guion", "Abrir archivo" })
                    Check(Find(name) != null, $"[{theme}] Existe el botón «{name}»");
                Check(Find("Continuar escribiendo", true) != null, $"[{theme}] Existe el botón «Continuar escribiendo»");

                if (await Press("Toda la biblioteca", true))
                {
                    Capture("toda-" + theme);
                    Check(RowCount() == 10, $"[{theme}] «Toda la biblioteca» muestra 10 filas (hay {RowCount()})");
                    var named = new List<string>();
                    foreach (var row in Rows()?.Items.OfType<StudioLibraryView.Row>().ToList() ?? [])
                        named.AddRange((await VisibleTexts(row)).Where(t => t == main.Name || t == other.Name));
                    Check(named.Contains(main.Name) && named.Contains(other.Name), $"[{theme}] «Toda la biblioteca» muestra el nombre de la producción en las filas");
                    if (await Press("Esta producción", true)) Check(RowCount() == 8, $"[{theme}] Volver a «Esta producción» muestra 8 filas (hay {RowCount()})");
                }
                if (Rows() is { Items.Count: > 0 } top) { top.ScrollIntoView(top.Items[0]); await Frame(); }
                if (await Press("Borrador", true))
                {
                    Capture("filtro-" + theme);
                    Check(RowCount() == 2, $"[{theme}] El chip Borrador deja 2 filas (hay {RowCount()})");
                    await Press("Todas", true);
                }
            }

            StudioThemeService.Set(StudioThemeMode.Dark, StudioAccent.Lavender);
            await Open(main.ProjectId);

            // El menú se abre con opacidad cero para que no aparezca nada en el escritorio.
            var hadStyle = Application.Current.Resources.Contains(typeof(ContextMenu));
            var previousStyle = hadStyle ? Application.Current.Resources[typeof(ContextMenu)] : null;
            var hidden = new Style(typeof(ContextMenu), Application.Current.TryFindResource(typeof(ContextMenu)) as Style);
            hidden.Setters.Add(new Setter(UIElement.OpacityProperty, 0d));
            Application.Current.Resources[typeof(ContextMenu)] = hidden;
            try
            {
                if (await Press("Más"))
                {
                    var popups = PresentationSource.CurrentSources.OfType<HwndSource>().Select(s => s.RootVisual).OfType<FrameworkElement>().Where(v => v is not Window).ToList();
                    var menus = popups.SelectMany(p => Children<ContextMenu>(p)).Where(m => m.IsOpen).ToList();
                    var options = menus.SelectMany(m => m.Items.OfType<MenuItem>()).Select(i => i.Header?.ToString() ?? "")
                        .Concat(popups.SelectMany(p => Children<ButtonBase>(p)).Select(Named)).ToList();
                    foreach (var option in new[] { "Recientes", "En este equipo", "Apariencia" })
                        Check(options.Any(o => o.StartsWith(option, StringComparison.Ordinal)), $"El menú «Más» ofrece «{option}»");
                    foreach (var menu in menus) menu.IsOpen = false;
                    await Frame();
                }
            }
            finally
            {
                if (hadStyle) Application.Current.Resources[typeof(ContextMenu)] = previousStyle;
                else Application.Current.Resources.Remove(typeof(ContextMenu));
            }

            await ClientSize(960, 600);
            await Open(main.ProjectId);
            Capture("compacta-oscuro");
            await ClientSize(1440, 864);

            await Open(null);
            if (Find("Inicio") != null) await Press("Inicio");
            else Check(false, "Existe el botón «Inicio»");
            Capture("inicio-oscuro");

            Register(Catalog.Read().Append(seasons).ToArray());
            foreach (var season in new[] { 1, 2 })
                for (var number = 1; number <= 3; number++)
                    Add(seasons, season, number, $"Temporada {season} · capítulo de ensayo {number}", number == 1 ? "final" : number == 2 ? "review" : "draft");
            Authorize(main, other, seasons);
            await Open(seasons.ProjectId);
            if (Find("Esta producción", true) != null) await Press("Esta producción", true);
            if (Find("Todas", true) != null) await Press("Todas", true);
            Capture("temporadas-oscuro");
            Check(RowCount() == 6, $"Con dos temporadas se ven todas por defecto: 6 filas (hay {RowCount()})");
            Check(Children<ComboBox>(HomeSurface).Any(c => c.IsVisible && AutomationProperties.GetName(c).StartsWith("Temporada", StringComparison.Ordinal)),
                "Hay un selector visible con nombre «Temporada»");

            StudioLibraryView View() => (StudioLibraryView)HomeSurface.Content;
            object? Member(string name) => typeof(StudioLibraryView).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(View());
            TextBox SearchBox() => (TextBox)Member("_search")!;
            async Task Go(string method)
            {
                typeof(StudioLibraryView).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(View(), null);
                await Frame();
            }
            void Grow(string title, int number) => Add(main, 1, number, title, "draft");

            await Open(main.ProjectId);
            var second = Rows()!.Items.OfType<StudioLibraryView.Row>().Single(r => r.Id == both);
            await VisibleTexts(second);
            Check(second.AccessibleLabel.Contains("T1 · E02") && Rows()!.ItemContainerGenerator.ContainerFromItem(second) is ListBoxItem spoken &&
                AutomationProperties.GetName(spoken).Contains("T1 · E02"), "2: el nombre accesible del capítulo incluye temporada y episodio");

            var stored = Catalog.Read();
            var edited = stored.Single(p => p.ProjectId == main.ProjectId);
            edited.RemoteDownloadsPending = true;
            foreach (var key in new[] { "uno", "dos" }) edited.CharacterDrafts[key] = new(Person(key, "Secundario", "#F2C07A"), 0);
            Register(stored.ToArray());
            await Open(main.ProjectId);
            var lines = Children<TextBlock>(HomeSurface).Where(t => t.IsVisible).Select(t => t.Text).ToList();
            Check(RowCount() == 8 && lines.Any(t => t.Contains("descarga pendiente")), "3: con filas visibles el subtítulo avisa de la descarga pendiente");
            Check(lines.Any(t => t.Contains("2 borradores conservados")), "6: el subtítulo cuenta los borradores conservados");

            foreach (var page in new[] { "LocalDocuments", "Formats" })
            {
                await Go(page);
                Check(!((FrameworkElement)Member("_searchHost")!).IsVisible, $"7: {page} no deja la lupa sin buscador");
                await Go("Chapters");
                Check(((FrameworkElement)Member("_searchHost")!).IsVisible && SearchBox().IsVisible, $"7: al volver de {page} regresa el buscador");
            }

            // 8 y buscador: ventana baja para que la lista tenga desplazamiento.
            await ClientSize(960, 600);
            await Open(main.ProjectId);
            var list = Rows()!;
            var seventh = list.Items.OfType<StudioLibraryView.Row>().ElementAt(5);
            list.SelectedItem = seventh;
            var scroll = (ScrollViewer)list.Template.FindName("Scroll", list);
            scroll.ScrollToVerticalOffset(2); await Frame();
            ((ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(seventh)).Focus(); await Frame();
            var offset = scroll.VerticalOffset;
            var first = list.Items.OfType<StudioLibraryView.Row>().ElementAt((int)offset).Id;
            void Same(string when)
            {
                var now = Rows()!;
                var view = (ScrollViewer)now.Template.FindName("Scroll", now);
                var top = now.Items.OfType<StudioLibraryView.Row>().ElementAt((int)view.VerticalOffset).Id;
                Check((now.SelectedItem as StudioLibraryView.Row)?.Id == seventh.Id, $"8: se conserva la selección {when}");
                Check(offset > 0 && top == first, $"8: se conserva el desplazamiento {when} (fila {view.VerticalOffset:0})");
                Check(now.IsKeyboardFocusWithin, $"8: se conserva el foco {when}");
            }
            View().RefreshAfterBackgroundSync(); await Frame();
            Check(ReferenceEquals(list, Rows()) && ReferenceEquals(seventh, list.SelectedItem), "9: sin cambios, los avisos no sustituyen las filas");
            Same("tras un refresco de avisos");
            File.WriteAllText(seventh.Location + ".pending", "fixture");
            View().RefreshAfterBackgroundSync(); await Frame();
            Same("cuando cambia un aviso");
            Grow("Capítulo llegado por sincronización", 9);
            View().RefreshAfterBackgroundSync(true); await Frame();
            Check(RowCount() == 9 && !ReferenceEquals(list, Rows()), "8: el catálogo cambiado rehace la lista");
            Same("tras rehacer la vista");

            var box = SearchBox();
            box.Focus(); box.Text = "la"; box.CaretIndex = 1; await Frame();
            Grow("La llegada siguiente", 10);
            View().RefreshAfterBackgroundSync(true); await Frame();
            Check(SearchBox().IsKeyboardFocused && SearchBox().Text == "la" && SearchBox().CaretIndex == 1,
                $"El buscador conserva foco, texto y cursor al sincronizar (cursor {SearchBox().CaretIndex})");
            SearchBox().Text = "";

            Width = MinWidth; Height = MinHeight; await Frame();
            var client = (FrameworkElement)Content;
            var editor = (FrameworkElement)Find("Editor")!;
            var bottom = editor.TransformToAncestor(client).Transform(new Point(0, editor.ActualHeight)).Y;
            Check(bottom <= client.ActualHeight, $"10: en la ventana mínima el riel cabe entero (Editor termina en {bottom:0} de {client.ActualHeight:0})");
            await ClientSize(1440, 864);

            // 11: cambiar la carátula no detiene la ventana aunque el selector, la nube o el servidor tarden.
            await Open(null);
            async Task<(double Gap, int Ticks)> Pulse(Func<Task> work)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew(); double last = 0, gap = 0; var ticks = 0;
                var timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(20) };
                timer.Tick += (_, _) => { var at = clock.Elapsed.TotalMilliseconds; gap = Math.Max(gap, at - last); last = at; ticks++; };
                timer.Start(); await work(); await Task.Delay(60); timer.Stop(); return (gap, ticks);
            }
            var control = await Pulse(async () => { await Task.Delay(50); Thread.Sleep(1200); });
            Check(control.Gap >= 1000, $"11: la medida detecta una ventana detenida ({control.Gap:0} ms)");
            var picture = Path.Combine(folder, "caratula-ensayo.png");
            using (var file = File.Create(picture))
            {
                var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(900, 600, 96, 96, PixelFormats.Bgr24, null, new byte[900 * 600 * 3], 2700))); png.Save(file);
            }
            Func<Task<string?>> Slow(string? path) => () => Task.Run(() => { Thread.Sleep(1500); return path; });
            var normalAccount = _nativeAccountOverride;
            _nativeAccountOverride = new StudioAccount(identity, new SlowFixture(new AccessFixture(main.ProjectId, chapters: chapters.ToArray(),
                projects: new[] { main, other }.Select(p => new RemoteStudioProject(p.ProjectId.ToString(), p.Name, "drive")).ToList())));
            View().PickCover = Slow(picture);
            var changed = await Pulse(() => View().ChangeCover(main.ProjectId));
            Check(changed.Gap < 700 && changed.Ticks > 60, $"11: la ventana responde mientras se elige la carátula (pausa máxima {changed.Gap:0} ms, {changed.Ticks} pulsos)");
            var coverSaved = Catalog.Project(main.ProjectId).CoverImageBase64;
            Check(coverSaved != null && Convert.FromBase64String(coverSaved) is [0xFF, 0xD8, ..] && Catalog.Project(main.ProjectId).CoverPending, "11: la carátula elegida queda guardada y pendiente de subir");
            View().PickCover = Slow(null); await View().ChangeCover(main.ProjectId);
            Check(Catalog.Project(main.ProjectId).CoverImageBase64 == coverSaved, "11: cancelar el selector conserva la carátula");
            var broken = Path.Combine(folder, "caratula-rota.png"); File.WriteAllText(broken, "no es una imagen");
            View().PickCover = () => Task.FromResult<string?>(broken); await View().ChangeCover(main.ProjectId);
            Check(Catalog.Project(main.ProjectId).CoverImageBase64 == coverSaved, "11: un archivo dañado avisa y conserva la carátula");
            var waiting = new TaskCompletionSource<string?>(); View().PickCover = () => waiting.Task;
            var choosing = View().ChangeCover(main.ProjectId); var repeated = View().ChangeCover(main.ProjectId);
            Check(repeated.IsCompleted && !choosing.IsCompleted, "11: no se abren dos selectores a la vez"); waiting.SetResult(null); await choosing;
            _nativeAccountOverride = new StudioAccount(identity, new AccessFixture(main.ProjectId, denied: true));
            Check(!await RequireStudioProjectAsync(main.ProjectId, false) && !CanShowStudioProject(main.ProjectId), "11: sin permiso, la comprobación sin bloqueo también retira el acceso");
            await new ProtectedTokenStore(identity).StoreAsync("session", new StudioSession(new string('f', 64), DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 600, new("fixture", "Cuenta de ensayo", "administrator"), true));
            _nativeAccountOverride = normalAccount = new StudioAccount(identity, new AccessFixture(main.ProjectId, chapters: chapters.ToArray(),
                projects: new[] { main, other }.Select(p => new RemoteStudioProject(p.ProjectId.ToString(), p.Name, "drive")).ToList()));
            _apiAccountOverride = normalAccount; Catalog.SetCover(main.ProjectId, null);
            Check(await RequireStudioProjectAsync(main.ProjectId, false) && RequireStudioProject(main.ProjectId, false), "11: ambas comprobaciones conceden el mismo acceso");

            // 4: un permiso retirado, o una comprobación fallida, no deja filas en «Toda la biblioteca».
            await Open(main.ProjectId);
            await Press("Toda la biblioteca", true);
            bool Shows(string production) => Rows()?.Items.OfType<StudioLibraryView.Row>().Any(r => r.Production == production) == true;
            Check(Shows(other.Name), "4: antes de retirar el permiso aparece la segunda producción");
            _nativeAccountOverride = new StudioAccount(identity, new AccessFixture(main.ProjectId, chapters: chapters.ToArray(),
                projects: new[] { main, seasons }.Select(p => new RemoteStudioProject(p.ProjectId.ToString(), p.Name, "drive")).ToList()));
            _apiAccountOverride = _nativeAccountOverride;
            // Una comprobación posterior que sí responde ya no incluye la segunda producción.
            Check(RequireStudioProject(main.ProjectId, false), "4: la comprobación vuelve sin la segunda producción");
            SearchBox().Text = "a"; await Frame();
            Check(RowCount() > 0 && !Shows(other.Name) && Shows(main.Name), "4: al buscar, la lista se rehace sin la producción retirada");
            _nativeAccountOverride = new StudioAccount(identity, new AccessFixture(main.ProjectId, denied: true));
            _apiAccountOverride = _nativeAccountOverride;
            Check(!RequireStudioProject(main.ProjectId, false), "4: la comprobación de permisos falla");
            View().RefreshAfterBackgroundSync(); await Frame();
            Check(RowCount() == 0, "4: tras el fallo no quedan capítulos visibles");
        }
        catch (Exception ex) { checks.Add("FAILED " + ex); }
        finally
        {
            StudioThemeService.Set(StudioThemeMode.Dark, StudioTheme.DefaultAccent);
            foreach (var session in _sessions) session.Dirty = false;
            if (!checks.Any(line => line.StartsWith("FAILED", StringComparison.Ordinal)))
                checks.Add("RESULT: library mockup captures completed; only isolated fixture files were used.");
            File.WriteAllLines(Path.Combine(folder, "checks.txt"), checks);
        }
    }
}

// Servidor de ensayo que tarda en responder.
sealed class SlowFixture(System.Net.Http.HttpMessageHandler inner) : System.Net.Http.DelegatingHandler(inner)
{
    protected override async Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken token)
    { await Task.Delay(700, token); return await base.SendAsync(request, token); }
}

// Captura la ventana con su barra de título real, aunque esté fuera de pantalla.
static class MockupWindowCapture
{
    [StructLayout(LayoutKind.Sequential)] struct Rectangle { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint window, out Rectangle rect);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern nint GetDC(nint window);
    [DllImport("user32.dll")] static extern int ReleaseDC(nint window, nint dc);
    [DllImport("user32.dll")] static extern bool PrintWindow(nint window, nint dc, uint flags);
    [DllImport("gdi32.dll")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
    [DllImport("gdi32.dll")] static extern nint SelectObject(nint dc, nint item);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint item);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(nint dc);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint window, int attribute, out Rectangle value, int size);

    internal static void Resize(nint window, double deltaWidth, double deltaHeight)
    {
        if (!GetWindowRect(window, out var r)) return;
        // NOMOVE | NOZORDER | NOACTIVATE | NOSENDCHANGING
        SetWindowPos(window, 0, 0, 0, r.Right - r.Left + (int)Math.Round(deltaWidth), r.Bottom - r.Top + (int)Math.Round(deltaHeight), 0x0002 | 0x0004 | 0x0010 | 0x0400);
    }

    internal static BitmapSource? Take(nint window)
    {
        if (!GetWindowRect(window, out var r)) return null;
        int width = r.Right - r.Left, height = r.Bottom - r.Top;
        if (width <= 0 || height <= 0) return null;
        var screen = GetDC(0); var memory = CreateCompatibleDC(screen); var handle = CreateCompatibleBitmap(screen, width, height);
        BitmapSource source;
        try
        {
            var old = SelectObject(memory, handle);
            var printed = PrintWindow(window, memory, 2); // PW_RENDERFULLCONTENT
            SelectObject(memory, old);
            if (!printed) return null;
            source = new FormatConvertedBitmap(Imaging.CreateBitmapSourceFromHBitmap(handle, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), PixelFormats.Bgr32, null, 0);
        }
        finally { DeleteObject(handle); DeleteDC(memory); ReleaseDC(0, screen); }
        // Quita los bordes invisibles de redimensionado cuando DWM informa el marco visible.
        if (DwmGetWindowAttribute(window, 9, out var frame, Marshal.SizeOf<Rectangle>()) == 0)
        {
            int x = frame.Left - r.Left, y = frame.Top - r.Top, w = frame.Right - frame.Left, h = frame.Bottom - frame.Top;
            if (x >= 0 && y >= 0 && w > 0 && h > 0 && x + w <= width && y + h <= height) source = new CroppedBitmap(source, new Int32Rect(x, y, w, h));
        }
        var pixels = new int[source.PixelWidth * source.PixelHeight];
        source.CopyPixels(pixels, source.PixelWidth * 4, 0);
        var colors = new HashSet<int>();
        for (var i = 0; i < pixels.Length && colors.Count < 4; i += 97) colors.Add(pixels[i] & 0xffffff);
        return colors.Count < 3 ? null : source;
    }
}
