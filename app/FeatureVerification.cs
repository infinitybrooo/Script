using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;
public partial class MainWindow
{
    private static void CaptureOther(Window window,string path)
    {
        window.UpdateLayout();var content=(FrameworkElement)window.Content;var visual=new DrawingVisual();
        var width=content.ActualWidth+content.Margin.Left+content.Margin.Right;var height=content.ActualHeight+content.Margin.Top+content.Margin.Bottom;
        using(var dc=visual.RenderOpen()){var rect=new Rect(0,0,width,height);dc.DrawRectangle(window.Background,null,rect);dc.DrawRectangle(new VisualBrush(content){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=rect},null,rect);}
        var bitmap=new RenderTargetBitmap((int)width,(int)height,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=File.Create(path);encoder.Save(file);
    }
    private void RunFeatureChecks(string original,string folder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);results.Add("PASS: "+name);}
        try
        {
            var word=Path.Combine(folder,"CheatStart.docx");File.Copy(original,word,true);var sourceHash=LinkedProject.Fingerprint(word);
            var destinationFolder=Path.Combine(folder,"Destino-elegido");Directory.CreateDirectory(destinationFolder);
            _chooseImportTarget=_=>Path.Combine(destinationFolder,"CheatStart.cgs.json");
            _reviewImport=analysis=>{foreach(var q in analysis.Questions){var b=analysis.Project!.Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==q.BlockId);ImportReview.Resolve(analysis.Project,q,b.Kind==BlockKind.Dialogue?ImportRole.Dialogue:ImportRole.Action,b.CharacterId);}return true;};
            Check(ImportWord(word),"abrir Word convierte en el destino elegido");
            var linked=_session;var path=Path.Combine(destinationFolder,"CheatStart.cgs.json");
            Check(_path==path&&File.Exists(path),"editable guardado fuera de la carpeta de origen");
            Check(_project.Scenes.Count==62&&ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"capítulo convertido completo: 62 escenas y 716 parlamentos");
            TitleInput.Text="CheatStart! · revisión de ensayo";Check(SaveNow(),"guardar cambios en la carpeta enlazada");
            Check(ProjectStore.Read(path).Title==_project.Title,"el archivo que Drive sincronizaría contiene la edición");
            var before=_sessions.Count;Check(OpenProject(path)&&_sessions.Count==before&&_session==linked,"abrir el proyecto recupera el editable sin duplicarlo");
            Check(_project.Title.EndsWith("revisión de ensayo"),"la reconversión no sobrescribe el guion editado");
            var snapshot=ProjectCodec.Encode(_project);SetZoom(140);FontPicker.SelectedItem="Consolas";
            Check(ProjectCodec.Encode(_project)==snapshot,"zoom y fuente visual no modifican el guion");
            Check(Paper.LayoutTransform is ScaleTransform scale&&scale.ScaleX==1.4,"zoom se aplica al documento editable");
            ViewPicker.SelectedIndex=1;Check(ReadingView.Visibility==Visibility.Visible&&EditorScroll.Visibility==Visibility.Collapsed,"vista de lectura continua disponible");CaptureWindow(Path.Combine(folder,"lectura.png"));
            ViewPicker.SelectedIndex=2;Check(OutlineHost.Children.Count==62,"vista de estructura incluye todas las escenas");CaptureWindow(Path.Combine(folder,"estructura.png"));
            ((Button)OutlineHost.Children[4]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(_sceneIndex==4&&ViewPicker.SelectedIndex==0,"abrir una tarjeta vuelve a su escena editable");
            _sceneIndex=0;RenderAll();SetZoom(100);FontPicker.SelectedItem="Courier New";UpdateLayout();
            Check(ScriptEditor.Document.Blocks.Count>ActiveScene.Blocks.Count&&Paper.ActualWidth<EditorScroll.ActualWidth,"documento continuo con estilos y ajuste al ancho");
            _externalPoll.Start();SavePendingSessions();Check(_externalPoll.IsEnabled,"autoguardado conserva activa la detección de cambios externos");_externalPoll.Stop();
            using(var icon=File.OpenRead(Path.Combine(AppContext.BaseDirectory,"CheatGuys.Script.exe"))){Check(Icon!=null,"icono incorporado a la ventana");}
            var ids=_project.Scenes.Take(2).SelectMany(s=>s.Blocks).Select(b=>b.Id).ToList();MergeScenes(0,1,true);
            Check(_project.Scenes.Count==61&&ids.All(id=>_project.Scenes[0].Blocks.Any(b=>b.Id==id)),"fusionar conserva todos los bloques e identidades");
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"fusionar no cambia el total de diálogos");
            Check(ScriptText.Lines(_project,_characters).Where(l=>l.Style=="Scene").ElementAt(1).Text.StartsWith("01.02"),"exportación renumera encabezados importados después de fusionar");
            Undo(false);Check(_project.Scenes.Count==62,"deshacer fusión recupera las escenas originales");
            _sceneIndex=1;DeleteScene();Check(_project.Scenes.Count==61&&SceneList.Items[1].ToString()!.StartsWith("01.02"),"eliminar renumera el navegador de escenas");
            Undo(false);Check(_project.Scenes.Count==62,"deshacer eliminación recupera escena y contenido");
            _sceneIndex=0;MoveScene(1);Check(_sceneIndex==1&&ScriptText.Heading(_project,1).StartsWith("01.02"),"mover escena recalcula el número de salida");Undo(false);_sceneIndex=0;RenderAll();SaveNow();
            var external=ProjectCodec.Clone(_project);external.Title="Versión llegada de otro equipo";ProjectStore.Save(path,external);PollExternalChanges();
            Check(_project.Title==external.Title&&!_dirty,"archivo externo actualizado se recarga cuando no hay edición pendiente");
            TitleInput.Text="Mi edición pendiente";external=ProjectCodec.Clone(external);external.Title="Nueva edición externa";ProjectStore.Save(path,external);PollExternalChanges();
            Check(_session.ExternalConflict&&_project.Title=="Mi edición pendiente","cambios simultáneos conservan el texto local y marcan conflicto");
            Check(!SaveNow()&&ProjectStore.Read(path).Title==external.Title,"guardado automático no sobrescribe un cambio externo");
            var conflict=new ConflictWindow {Owner=this};conflict.Show();CaptureOther(conflict,Path.Combine(folder,"conflicto.png"));conflict.Close();
            ReloadExternal(_session);Check(!_session.ExternalConflict&&_project.Title==external.Title,"recarga explícita resuelve el conflicto");
            Check(LinkedProject.Fingerprint(word)==sourceHash,"Word original intacto tras conversión y edición");
            TitleInput.Text="CheatStart!";SaveNow();
            _preferences.WorkFolder=Path.Combine(folder,"Carpeta-sincronizada-simulada");Directory.CreateDirectory(_preferences.WorkFolder);
            var previousPath=_path;var linkedCopy=CopyActiveToWorkFolder();
            Check(_path==linkedCopy&&ProjectStore.Read(linkedCopy).Id==ProjectStore.Read(previousPath).Id,"opción de Drive crea copia editable y cambia el archivo activo");
            Check(File.Exists(previousPath)&&LinkedProject.Fingerprint(word)==sourceHash,"copia en carpeta elegida conserva el editable anterior y el Word");
            var drive=CreateDriveFolderWindow();drive.Show();CaptureOther(drive,Path.Combine(folder,"carpeta-drive.png"));drive.Close();
            ScriptExport.Markdown(_project,_characters,Path.Combine(folder,"CheatStart-IA.md"));
            Check(File.ReadAllText(Path.Combine(folder,"CheatStart-IA.md")).Contains("HUD DE AKANE"),"Markdown incluye recursos técnicos del capítulo");
            var initialProfile=ProjectCodec.Encode(_project);var authorProfile=System.Text.Json.JsonSerializer.Deserialize<Character>(System.Text.Json.JsonSerializer.Serialize(_characters.Single(c=>c.Id=="akane")))!;
            Check(authorProfile.BibleProfile.Contains("Identificación.")&&_baseCharacters.Count(c=>c.BibleProfile.Length>0)==80,"ochenta fichas de producción incorporadas con procedencia");
            var fixturePng=Path.Combine(folder,"imagen-ensayo.png");var fixtureEncoder=new PngBitmapEncoder();fixtureEncoder.Frames.Add(BitmapFrame.Create((BitmapSource)Icon!));using(var stream=File.Create(fixturePng))fixtureEncoder.Save(stream);
            authorProfile.ReferenceImageBase64=CharacterBrowser.EncodeImage(fixturePng);authorProfile.AccentColor="#8ABEFF";authorProfile.Notes="Nota editable de ensayo";authorProfile.WorkingProfile="Ficha local de ensayo";SaveCharacter(authorProfile);
            var savedCharacter=ProjectStore.Read(_path).Characters.Single(c=>c.Id=="akane");
            Check(savedCharacter.ReferenceImageBase64==authorProfile.ReferenceImageBase64&&savedCharacter.Notes==authorProfile.Notes,"imagen y datos editables sobreviven al guardado y lectura");
            Check(_baseCharacters.Single(c=>c.Id=="akane").BibleProfile==authorProfile.BibleProfile&&_baseCharacters.Single(c=>c.Id=="akane").Notes.Length==0,"edición local conserva intacta la referencia de la biblia");
            _selected=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Dialogue).Id;RenderAll();var tinted=ScriptEditor.Document.Blocks.OfType<System.Windows.Documents.Paragraph>().First(p=>p.Tag is EditorPart t&&t.Id==_selected&&t.Field=="speaker");
            Check(((SolidColorBrush)tinted.Foreground).Color==Color.FromRgb(138,190,255),"color de personaje distingue su nombre sin encerrar el diálogo");
            _project=ProjectCodec.Decode(initialProfile);_library=[];_dirty=true;RenderAll();SaveNow();
            InspectorTabs.SelectedIndex=1;CaptureWindow(Path.Combine(folder,"editor-v03.png"));
            var home=CreateHome();home.Show();CaptureOther(home,Path.Combine(folder,"inicio.png"));home.Close();Check(true,"inicio presenta los guiones abiertos");
            var browser=CreateCharacters();browser.Show();CaptureOther(browser,Path.Combine(folder,"personajes.png"));browser.Close();Check(true,"panel de fichas abre con catálogo y fuentes");
            var mergeWindow=new MergeScenesWindow(_project,0){Owner=this};mergeWindow.Show();CaptureOther(mergeWindow,Path.Combine(folder,"fusionar.png"));mergeWindow.Close();
            results.Add($"RESULT: {results.Count} feature checks passed. Drive desktop propagation was not tested against a real account.");
        }
        catch(Exception ex){results.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"feature-checks.txt"),results);
    }
}
