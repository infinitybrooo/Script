using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using Character = CheatGuys.Script.Core.Character;
namespace CheatGuys.Script;

public partial class MainWindow
{
    // Guion ficticio de la maqueta aprobada: 14 escenas y 4 personajes, o su variante de 62 escenas y 9 personajes.
    static ScriptProject StatisticsSample(bool large)
    {
        var names=large?new[]{"Elena","Bruno","Mara","Iván","Jefa Ruiz","Tomás","La voz","Niña","Revisor"}:["Elena","Bruno","Mara","Iván"];
        var cast=names.Select((n,i)=>new Character {Id="est-"+i,Name=n,FullName=n,ProfileFields=new(){["hierarchy"]="Principal"}}).ToList();
        cast[0].AccentColor="#F7A8D8";cast[2].AccentColor="#9DDFB4";
        (string Place,int[] Words,int Action,int Visible)[] data=[
            ("EXT. ESTACIÓN — AMANECER",[38,0,0,0],168,8),("INT. ANDÉN — DÍA",[96,82,0,0],74,0),
            ("INT. TAQUILLA — DÍA",[54,0,61,0],62,6),("INT. SALA DE ESPERA — DÍA",[112,94,38,0],88,0),
            ("EXT. VÍAS — DÍA",[0,66,0,0],142,0),("INT. OFICINA DEL JEFE — DÍA",[0,88,0,124],70,9),
            ("INT. ANDÉN — TARDE",[74,0,58,0],81,0),("INT. VAGÓN DETENIDO — TARDE",[148,136,52,0],176,14),
            ("EXT. PUENTE — ATARDECER",[0,0,0,0],196,0),("INT. TÚNEL — NOCHE",[62,58,0,0],154,5),
            ("INT. CASETA DE SEÑALES — NOCHE",[0,72,44,86],66,21),("INT. SALA DE ESPERA — NOCHE",[86,0,78,0],58,0),
            ("EXT. ANDÉN — NOCHE",[104,98,0,42],118,0),("INT. TREN — NOCHE",[46,34,0,0],92,12)];
        if(large)data=Enumerable.Range(0,62).Select(i=>
        {
            var b=data[i*5%14];var k=.22+i*7%11/16d;var words=new int[9];
            for(var j=0;j<4;j++){var a=j==0?0:j==1?(i%5==3?4:1):j==2?(i%4==1?5:i%7==2?7:2):i%3==0?6:i%5==1?8:3;words[a]+=(int)Math.Round(b.Words[j]*k);}
            return (b.Place,words,(int)Math.Round(b.Action*k),i%6==0?6:0);
        }).ToArray();
        static string Words(int n)=>string.Join(" ",Enumerable.Repeat("ensayo",n));
        var scenes=data.Select(d=>
        {
            var blocks=new List<ScriptBlock> {new() {Kind=BlockKind.Action,Text=Words(d.Action)}};
            for(var j=0;j<d.Words.Length;j++)
            {
                if(d.Words[j]==0)continue;var turns=Math.Max(1,(int)Math.Round(d.Words[j]/11d));
                for(var t=0;t<turns;t++)blocks.Add(new() {Kind=BlockKind.Dialogue,CharacterId=cast[j].Id,Text=Words(d.Words[j]/turns+(t<d.Words[j]%turns?1:0))});
            }
            if(d.Visible>0)blocks.Add(new() {Kind=BlockKind.Screen,Text=Words((int)Math.Round(d.Visible/.3))});
            return new Scene {Heading=d.Place,Blocks=blocks};
        }).ToList();
        return new ScriptProject {Title="El andén vacío",Season=1,Episode="02",Identity=new(){Season=1,Episode="02"},Characters=cast,Scenes=scenes};
    }

    async Task VerifyStatistics(string folder,Action<bool,string> check,Func<Task> frame)
    {
        string Image(string name)=>Path.Combine(folder,name+".png");
        async Task Open(ScriptProject document,string file)
        {
            _session=new DocumentSession {Project=document,Path=Path.Combine(folder,file+".cgs.json"),Dirty=true};_session.Lock=LockFor(_session.Path);_sessions.Add(_session);
            RenderAll();check(SaveNow(),"guardado del guion ficticio "+file);await frame();
        }
        static void Click(System.Windows.Controls.Primitives.ButtonBase button)=>button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        static void Press(UIElement element,Key key)=>element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(element),0,key){RoutedEvent=Keyboard.KeyDownEvent});
        _preferences.Timing=null;_preferences.View=3;Width=1440;Height=920;HideHome();

        foreach(var large in new[]{false,true})
        {
            await Open(StatisticsSample(large),large?"estadisticas-larga":"estadisticas-maqueta");
            var document=ProjectCodec.Encode(_project);var tag=large?"62":"14";
            foreach(var mode in new[]{StudioThemeMode.Dark,StudioThemeMode.Light})
            {
                StudioThemeService.Set(mode,StudioTheme.DefaultAccent);var theme=mode==StudioThemeMode.Dark?"oscuro":"claro";
                var watch=System.Diagnostics.Stopwatch.StartNew();ShowStatistics();var window=_statistics!;window.Width=1100;window.Height=860;await frame();
                if(large)CheckOpening(watch.ElapsedMilliseconds);
                var report=Timing();var longest=report.Scenes.OrderByDescending(s=>s.Duration).First();
                check(window.Columns.Count==report.Scenes.Count&&window.SelectedScene==longest.SceneId,$"{tag} {theme}: una columna por escena y la más larga elegida");
                var inner=window.Columns.Sum(c=>c.ActualWidth-2);
                check(window.Columns.Zip(report.Scenes).All(x=>Math.Abs((x.First.ActualWidth-2)/inner-x.Second.Duration/report.Estimate)<.004),$"{tag} {theme}: el ancho de cada columna es proporcional a su duración");
                check(window.Columns.All(c=>AutomationProperties.GetName(c).StartsWith("Escena 02.")&&c.ToolTip is string)&&window.Lanes.Values.All(l=>AutomationProperties.GetName(l.Name).Contains("parlamentos")),$"{tag} {theme}: columnas y pistas tienen descripción completa");
                CaptureOther(window,Image($"20-{tag}-escena-{theme}"));
                if(large)
                {
                    check(window.Lanes.Count==6&&window.AllPeopleButton?.Content is "Ver los 9",$"{theme}: seis pistas y «Ver los 9»");
                    Click(window.AllPeopleButton!);await frame();
                    check(window.PeopleList.IsVisible&&window.PeopleList.Items.Count==9,$"{theme}: «Ver los 9» muestra todos los personajes");
                    CaptureOther(window,Image($"21-{tag}-personajes-{theme}"));
                }
                else
                {
                    var bruno=_project.Characters[1].Id;
                    var colors=window.Colors;
                    check(!colors[_project.Characters[0].Id].Temporary&&!colors[_project.Characters[2].Id].Temporary&&colors[bruno].Temporary&&colors[_project.Characters[3].Id].Temporary&&colors.Values.Select(c=>c.Hex).Distinct().Count()==4,$"{theme}: colores propios y temporales, todos distintos");
                    check(colors.All(c=>window.Lanes[c.Key].Strip.Color==(System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(c.Value.Hex)),$"{theme}: las pistas usan el color repartido");
                    Click(window.Lanes[bruno].Name);await frame();
                    check(window.SelectedPerson==bruno&&window.PeopleList.IsVisible&&window.Texts.Contains("Color temporal")&&window.GoButton.IsEnabled,$"{theme}: elegir una pista muestra al personaje con su color temporal");
                    CaptureOther(window,Image($"21-{tag}-personaje-{theme}"));
                    window.SelectScene(longest.SceneId);await frame();
                }
                window.ShowList(false);window.OpenRhythm();window.ActualBox.Text="22:30";await frame();CaptureOther(window,Image($"22-{tag}-ritmo-{theme}"));window.CloseRhythm();
                window.Width=880;window.Height=620;await frame();await frame();CaptureOther(window,Image($"23-{tag}-compacta-{theme}"));
                check(window.Columns.Count==report.Scenes.Count&&window.Columns.All(c=>c.ActualWidth>0),$"{tag} {theme}: a 880x620 se conservan todas las columnas");
                if(large){var resize=System.Diagnostics.Stopwatch.StartNew();for(var i=0;i<20;i++){window.Width=880+i%2*220;window.UpdateLayout();}CheckResizing(resize.ElapsedMilliseconds/20);}
                window.Close();
            }
            StudioThemeService.Set(StudioThemeMode.Dark,StudioTheme.DefaultAccent);
            check(ProjectCodec.Encode(_project)==document,tag+": abrir y recorrer las estadísticas no modifica el guion");
        }
        void CheckOpening(long ms)=>check(ms<3000,"62 escenas: abre en menos de 3 s");
        void CheckResizing(long ms)=>check(ms<250,"62 escenas: cada cambio de tamaño se recoloca en menos de 250 ms");

        // Interacción, actualización al editar, color de ficha y cambio de tema.
        await Open(StatisticsSample(false),"estadisticas-uso");
        ShowStatistics();var statistics=_statistics!;await frame();
        var third=_project.Scenes[2].Id;var bruno2=_project.Characters[1].Id;var original=ProjectCodec.Encode(_project);_sceneIndex=0;
        Click(statistics.Columns[2]);
        check(statistics.SelectedScene==third&&_sceneIndex==0,"un clic en una columna selecciona sin ir al guion");
        check(statistics.SceneList.SelectedItem is ListBoxItem {Tag:Guid listed}&&listed==third,"la lista marca la escena elegida en el mapa");
        Press(statistics.Columns[4],Key.Enter);await frame();check(_sceneIndex==4,"Enter en una columna va al guion");
        Press((ListBoxItem)statistics.SceneList.Items[6],Key.Enter);await frame();check(_sceneIndex==6,"Enter en una fila va al guion");
        Click(statistics.GoButton);await frame();check(_sceneIndex==2,"«Ir a la escena» abre la elegida");
        var duration=Timing().Scenes[2].Duration;
        Mutate(()=>_project.Scenes[2].Blocks[0].Text+=" y una acción añadida para alargar la escena de ensayo");RenderStats();await frame();
        check(statistics.SelectedScene==third&&Timing().Scenes[2].Duration>duration&&AutomationProperties.GetName(statistics.Columns[2]).Contains(ScriptTiming.Format(Timing().Scenes[2].Duration)),"tras editar se actualiza y conserva la escena elegida");
        Undo(false);await frame();check(statistics.SelectedScene==third&&Timing().Scenes[2].Duration==duration,"deshacer actualiza y conserva la selección");
        statistics.SelectPerson(bruno2);
        var changed=ProjectCodec.Clone(_project).Characters[1];changed.AccentColor="#40C4C4";SaveCharacter(changed);await frame();
        check(statistics.SelectedPerson==bruno2&&!statistics.Colors[bruno2].Temporary&&statistics.Colors[bruno2].Hex==CharacterPalette.Readable("#40C4C4",StudioThemeService.Palette)&&!statistics.Texts.Contains("Color temporal"),"el color guardado en la ficha se refleja y conserva al personaje elegido");
        _project.Characters.First(c=>c.Id==bruno2).AccentColor="#E0B040";RefreshStatistics();
        check(statistics.Colors[bruno2].Hex==CharacterPalette.Readable("#E0B040",StudioThemeService.Palette),"la caché de duración no retiene el color anterior");
        _project.Characters.First(c=>c.Id==bruno2).Name="Bruno Sol";RefreshStatistics();await frame();
        check(statistics.Texts.Contains("Bruno Sol"),"el nombre nuevo de la ficha se refleja");
        var dark=statistics.Colors.ToDictionary(c=>c.Key,c=>c.Value.Hex);
        StudioThemeService.Set(StudioThemeMode.Light,StudioTheme.DefaultAccent);await frame();
        var light=CharacterPalette.Assign(Timing().Characters,_characters,StudioThemeService.Palette);
        check(statistics.Colors.All(c=>c.Value.Hex==light[c.Key].Hex)&&statistics.Colors.Any(c=>c.Value.Hex!=dark[c.Key]),"al cambiar el tema se vuelven a repartir los colores");
        StudioThemeService.Set(StudioThemeMode.Dark,StudioTheme.DefaultAccent);await frame();

        statistics.OpenRhythm();await frame();
        statistics.DialogueBox.Text="12";Click(statistics.ApplyButton);
        check(statistics.RhythmOpen&&statistics.Message.Text=="Escribe palabras por minuto entre 40 y 500.","ritmo fuera de rango: avisa y no cierra");
        statistics.ActualBox.Text="abc";Click(statistics.CalibrateButton);
        check(statistics.Message.Text=="Escribe la duración real como mm:ss, por ejemplo 22:30.","duración real mal escrita: avisa");
        statistics.ActualBox.Text="22:30";Click(statistics.CalibrateButton);await frame();
        check(Math.Abs(Timing().Estimate.TotalSeconds-1350)<=1&&statistics.Texts.Contains("Calibrada"),"calibrar ajusta la duración y marca «Calibrada»");
        Click(statistics.ResetButton);await frame();
        check(statistics.Texts.Contains("Sin calibrar")&&statistics.DialogueBox.Text=="150","«Restablecer» recupera el ritmo predeterminado");
        statistics.DialogueBox.Text="120";Click(statistics.ApplyButton);await frame();
        check(!statistics.RhythmOpen&&Rhythm.DialogueWordsPerMinute==120,"«Aplicar» guarda el ritmo y cierra el cuadro");
        statistics.OpenRhythm();await frame();Escape(statistics);
        check(!statistics.RhythmOpen&&statistics.IsVisible,"Escape cierra primero el cuadro de ritmo");
        Escape(statistics);await frame();check(_statistics==null,"Escape cierra la ventana");
        _preferences.Timing=null;

        ShowStatistics();statistics=_statistics!;await frame();
        var nothing=new ScriptProject {Title="Sin escenas",Scenes=[]};
        statistics.Update(nothing,ScriptTiming.Calculate(nothing,[]),new(),[]);await frame();
        check(statistics.Columns.Count==0&&statistics.Texts.Contains("No hay escenas."),"un guion sin escenas no falla");
        statistics.Close();
        await Open(new ScriptProject {Title="Guion vacío",Identity=new(),Scenes=[new Scene {Heading="INT. SALA - DÍA",Blocks=[new ScriptBlock {Kind=BlockKind.Action}]}]},"estadisticas-vacia");
        ShowStatistics();statistics=_statistics!;await frame();
        check(statistics.Columns.Count==1&&statistics.Lanes.Count==0&&statistics.Texts.Contains("El guion todavía no tiene diálogos."),"un guion vacío de duración cero no falla");
        check(statistics.Title=="Estadísticas · Guion vacío","sin episodio se muestra solo el título");
        CaptureOther(statistics,Image("24-vacio-oscuro"));statistics.Close();

        static void Escape(Window window)=>window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(window),0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});
    }

    // Datos ficticios en una carpeta nueva: estadísticas, exportación selectiva y lectura.
    async Task VerifyInsights(string folder)
    {
        if(Directory.Exists(folder)&&Directory.EnumerateFileSystemEntries(folder).Any())return;
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
        async Task Frame(){UpdateLayout();await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);await Task.Delay(150);UpdateLayout();}
        string Image(string name)=>Path.Combine(folder,name+".png");
        try
        {
            var cast=new[]{("v-zoila","ZOILA"),("v-bruno","BRUNO"),("v-nieves","NIEVES")}.Select(c=>new Character {Id=c.Item1,Name=c.Item2,FullName=c.Item2,ProfileFields=new(){["hierarchy"]="Principal"}}).ToList();
            ScriptBlock Say(int who,int n,VoiceMode mode=VoiceMode.Spoken)=>new(){Kind=BlockKind.Dialogue,CharacterId=cast[who].Id,Mode=mode,Text=$"Parlamento marca{who}x{n} de ensayo para medir la duración y el reparto de la escena."};
            var document=new ScriptProject {Title="Ensayo de estadísticas",Identity=new(),Characters=cast,Scenes=Enumerable.Range(1,24).Select(n=>new Scene {Heading=$"INT. SALA DE ENSAYO {n} - DÍA",Blocks=[
                new ScriptBlock {Kind=BlockKind.Action,Text=$"Accionmarca{n}: la luz cambia mientras el equipo revisa el mapa sobre la mesa."},
                Say(0,n),Say(1,n),Say(n%3,n+100,n%4==0?VoiceMode.VoiceOver:VoiceMode.Spoken),
                new ScriptBlock {Kind=BlockKind.Screen,Cue="MONITOR",Text=$"Pantallamarca{n}"}]}).ToList()};
            _session=new DocumentSession {Project=document,Path=Path.Combine(folder,"ensayo.cgs.json"),Dirty=true};_session.Lock=LockFor(_session.Path);_sessions.Add(_session);
            Width=1440;Height=920;_preferences.View=3;HideHome();RenderAll();Check(SaveNow(),"guardado del guion ficticio");await Frame();
            var before=ProjectCodec.Encode(_project);

            var timing=Timing();
            Check(timing.Scenes.Count==24&&timing.Estimate>TimeSpan.Zero&&timing.Low<=timing.Estimate&&timing.High>=timing.Estimate,"la estimación cubre todas las escenas y queda dentro de su rango");
            _contextOpen=true;ApplyPanelLayout();InspectorTabs.SelectedIndex=1;await Frame();
            Check(StatsSummary.Text.Contains("parlamentos hablados")&&StatsSummary.Text.Contains("páginas"),"el panel lateral resume parlamentos, duración y páginas");
            CaptureWindow(Image("01-panel"));

            foreach(var mode in new[]{StudioThemeMode.Dark,StudioThemeMode.Light})
            {
                StudioThemeService.Set(mode,StudioTheme.DefaultAccent);var theme=mode==StudioThemeMode.Dark?"oscuro":"claro";
                var export=new ExportWindow(_project,_characters,_sceneIndex,(_,_,_)=>{}){Owner=this};
                export.Show();export.Choose(ExportFormat.FinalDraft,[cast[0].Id]);await Frame();
                Check(export.CanExport&&export.TotalText.Contains("24 escenas"),"el total en vivo refleja la selección");
                CaptureOther(export,Image("04-exportar-"+theme));
                export.Width=export.MinWidth;export.Height=export.MinHeight;await Frame();CaptureOther(export,Image("05-exportar-compacta-"+theme));
                var preview=export.CreatePreview();preview.Show();await Frame();CaptureOther(preview,Image("06-vista-previa-"+theme));preview.Close();
                export.Choose(ExportFormat.Word,[]);Check(!export.CanExport,"sin personajes elegidos no se puede exportar");export.Close();

                ViewPicker.SelectedIndex=1;await Frame();
                ReaderMode.SelectedIndex=1;await Frame();CaptureWindow(Image("07-lectura-continua-"+theme));
                Check(ReaderArticle.Children.OfType<StackPanel>().Any(),"la lectura continua muestra escenas seguidas");
                ReaderScroll.ScrollToEnd();await Frame();await Frame();ReaderScroll.ScrollToEnd();await Frame();
                Check(ReaderArticle.Children.OfType<StackPanel>().Count()>ReaderChunk,"la lectura continua carga más escenas al desplazarse");
                var reading=ReaderScenes.SelectedIndex;Check(reading>ReaderChunk,"al ir al final, el selector señala la escena visible");
                _project.Revision++;RenderAll();await Frame();await Frame();
                Check(ReaderScenes.SelectedIndex==reading&&ReaderScroll.VerticalOffset>0,"un cambio del guion conserva la posición de lectura");
                _project.Revision--;RenderAll();ReaderScenes.SelectedIndex=0;await Frame();
                ReaderCharacter.SelectedIndex=1;await Frame();CaptureWindow(Image("08-lectura-resaltada-"+theme));
                ReaderFocus.SelectedIndex=1;await Frame();CaptureWindow(Image("09-lectura-aislada-"+theme));
                ReaderMode.SelectedIndex=0;await Frame();
                Width=960;Height=600;await Frame();CaptureWindow(Image("10-lectura-compacta-"+theme));
                ReaderFocus.SelectedIndex=0;ReaderCharacter.SelectedIndex=0;Width=1440;Height=920;
                Reading_Click(this,new());await Frame();
                Check(!ReadingView.IsVisible,"se vuelve al editor desde la lectura");
            }
            StudioThemeService.Set(StudioThemeMode.Dark,StudioTheme.DefaultAccent);
            _sceneIndex=0;RenderAll();ShowStatistics();OpenStatisticsScene(_project.Scenes[6].Id);
            Check(_sceneIndex==6,"elegir una escena en estadísticas la abre en el editor");_statistics!.Close();

            var options=new ExtractOptions {CharacterIds=new HashSet<string>{cast[0].Id}};
            foreach(var (format,_,extension) in ExportWindow.Formats)
            {
                var path=Path.Combine(folder,$"solo-{format}.{extension}");
                var extract=ExportWindow.Prepare(_project,_characters,options);
                ExportWindow.Write(extract,_characters,format,path);
                string text;
                if(format==ExportFormat.Word){using var zip=ZipFile.OpenRead(path);using var reader=new StreamReader(zip.GetEntry("word/document.xml")!.Open());text=reader.ReadToEnd();}
                // El PDF va comprimido: se comprueba el texto que recibe su generador.
                else if(format==ExportFormat.Pdf){Check(new FileInfo(path).Length>0,"PDF generado");text=string.Join("\n",ScriptText.Lines(extract,_characters).Select(l=>l.Text));}
                else text=File.ReadAllText(path);
                Check(text.Contains(format==ExportFormat.CountCsv?"ZOILA":"marca0x1 "),$"{format}: contiene al personaje elegido");
                Check(new[]{"marca1x","marca2x","Accionmarca","Pantallamarca","BRUNO","NIEVES"}.All(other=>!text.Contains(other,StringComparison.OrdinalIgnoreCase)),$"{format}: no contiene texto ni nombres de los demás");
            }
            var after=ProjectCodec.Encode(_project);var at=before.Zip(after).TakeWhile(x=>x.First==x.Second).Count();
            Check(after==before,"ver estadísticas, leer y exportar no modifica el guion"+(after==before?"":$" · antes «{before[Math.Max(0,at-60)..Math.Min(before.Length,at+60)]}» · después «{after[Math.Max(0,at-60)..Math.Min(after.Length,at+60)]}»"));
            await VerifyStatistics(folder,Check,Frame);
            checks.Add($"RESULT: {checks.Count} comprobaciones superadas con datos ficticios.");
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        finally{_statistics?.Close();foreach(var session in _sessions)session.Dirty=false;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
