using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using Character = CheatGuys.Script.Core.Character;
namespace CheatGuys.Script;

public partial class MainWindow
{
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
                ShowStatistics();var statistics=_statistics!;
                for(var tab=0;tab<3;tab++){statistics.Tabs.SelectedIndex=tab;await Frame();CaptureOther(statistics,Image($"02-estadisticas-{tab+1}-{theme}"));}
                statistics.Width=statistics.MinWidth;statistics.Height=statistics.MinHeight;statistics.Tabs.SelectedIndex=0;await Frame();CaptureOther(statistics,Image($"03-estadisticas-compacta-{theme}"));
                statistics.Close();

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
            Check(ProjectCodec.Encode(_project)==before,"ver estadísticas, leer y exportar no modifica el guion");
            checks.Add($"RESULT: {checks.Count} comprobaciones superadas con datos ficticios.");
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        finally{_statistics?.Close();foreach(var session in _sessions)session.Dirty=false;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
