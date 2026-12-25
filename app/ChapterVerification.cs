using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

public partial class MainWindow
{
    private void CaptureWindow(string path)
    {
        UpdateLayout();var surface=(FrameworkElement)Content;var composite=new DrawingVisual();
        using(var drawing=composite.RenderOpen()){var bounds=new Rect(0,0,surface.ActualWidth,surface.ActualHeight);drawing.DrawRectangle(Background,null,bounds);drawing.DrawRectangle(new VisualBrush(surface){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds},null,bounds);}
        var image=new RenderTargetBitmap((int)surface.ActualWidth,(int)surface.ActualHeight,96,96,PixelFormats.Pbgra32);image.Render(composite);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using var output=File.Create(path);encoder.Save(output);
    }
    private void RunChapterChecks(string source,string folder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();
        void Check(bool value,string name){if(!value)throw new InvalidOperationException(name);results.Add("PASS: "+name);}
        try
        {
            var originalHash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)));
            var clock=Stopwatch.StartNew();var project=DocxImporter.Import(source,_baseCharacters);clock.Stop();var importMs=clock.ElapsedMilliseconds;
            Check(project.Scenes.Count==62,"capítulo completo: 62 escenas importadas");
            Check(project.ImportWarnings.Count==0,"sin encabezados de personaje sin resolver");
            var sourceParagraphs=DocxImporter.ReadParagraphs(source);var start=sourceParagraphs.FindIndex(p=>System.Text.RegularExpressions.Regex.IsMatch(p.Text,@"^\d+\.\d+\s+"));
            var output=ScriptText.Lines(project,_baseCharacters.Concat(project.Characters));
            Check(sourceParagraphs.Skip(start).Select(p=>p.Text).SequenceEqual(output.Select(p=>p.Text)),"texto y orden de todos los párrafos del cuerpo conservados");
            var stats=ScriptStatistics.Calculate(project,_baseCharacters.Concat(project.Characters));
            Check(stats.Sum(s=>s.Spoken)==716,"conteo total de 716 intervenciones del formato original");
            Check(stats.Single(s=>s.Id=="akane").Spoken==303,"Akane: 303 intervenciones, incluidas etapa niña y V.O.");
            Check(stats.Single(s=>s.Id=="rika").Spoken==215,"Rika: 215 intervenciones");
            Check(stats.Single(s=>s.Id=="reiko").Spoken==170,"Reiko: 170 intervenciones, incluidas etapa joven y voces");
            var session=new DocumentSession {Project=project,Path=Path.Combine(folder,"CheatStart-T1-E01.cgs.json"),Dirty=true};session.Lock=LockFor(session.Path);AttachSession(session);SaveNow();
            var snapshot=ProjectCodec.Clone(_project);var firstSession=_session;
            New_Click(this,new RoutedEventArgs());TitleInput.Text="Borrador de prueba · pestaña B";var secondSession=_session;
            Check(_sessions.Count==2,"dos guiones abiertos simultáneamente");
            TypePicker.SelectedValue=BlockKind.Dialogue;
            var block=Selected!;_textParagraphs[block.Id].Inlines.Clear();_textParagraphs[block.Id].Inlines.Add(new System.Windows.Documents.Run("Ensayo independiente de la pestaña B."));SaveNow();
            Check(ScriptStatistics.Calculate(secondSession.Project,_characters).Sum(s=>s.Spoken)==1,"segunda pestaña tiene su conteo independiente");
            SwitchSession(firstSession);
            Check(_project.Title=="CheatStart!"&&ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"volver a CheatStart conserva contenido y estadísticas");
            Check(ProjectCodec.Encode(firstSession.Project)==ProjectCodec.Encode(snapshot),"editar otra pestaña no modifica el capítulo");
            Check(firstSession.Undo.Count==0&&secondSession.Undo.Count>0,"historial de deshacer separado por documento");
            OpenProject(firstSession.Path);Check(_sessions.Count==2,"abrir el mismo archivo activa su pestaña sin duplicarlo");
            SwitchSession(secondSession);Undo(false);
            Check(string.IsNullOrEmpty(Selected!.Text),"deshacer en B afecta solo su texto");
            SwitchSession(firstSession);Check(ProjectCodec.Encode(_project)==ProjectCodec.Encode(snapshot),"el capítulo sigue intacto después de deshacer en B");
            _sceneIndex=61;_selected=null;RenderAll();Check(HeadingInput.Text.Contains("ENTRADA PRINCIPAL"),"navegación hasta la última escena");
            SwitchSession(secondSession);SwitchSession(firstSession);Check(_sceneIndex==61,"la pestaña conserva la escena activa");
            _sceneIndex=0;_selected=ActiveScene.Blocks.FirstOrDefault(b=>b.Kind==BlockKind.Dialogue)?.Id;RenderAll();
            InspectorTabs.SelectedIndex=1;CaptureWindow(Path.Combine(folder,"dark-tabs-chapter.png"));
            CloseSession(secondSession);Check(_sessions.Count==1&&_session==firstSession,"cerrar una pestaña conserva el otro guion");
            Check(ProjectCodec.Encode(ProjectStore.Read(firstSession.Path))==ProjectCodec.Encode(snapshot),"reabrir el archivo guardado conserva el capítulo completo");
            ScriptExport.Docx(snapshot,_characters,Path.Combine(folder,"CheatStart-export.docx"));
            ScriptExport.Pdf(snapshot,_characters,Path.Combine(folder,"CheatStart-export.pdf"));
            ScriptExport.Csv(snapshot,_characters,Path.Combine(folder,"CheatStart-dialogos.csv"));
            Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)))==originalHash,"el Word original de Drive no se modificó");
            var connection=new DriveConnection(Path.Combine(folder,"oauth-empty"));Check(!connection.HasConfiguration&&connection.Api==null,"OAuth sin credenciales se presenta como no conectado");
            var tokenFolder=Path.Combine(folder,"protected-test");var tokenStore=new ProtectedTokenStore(tokenFolder);
            tokenStore.StoreAsync("fixture","token-de-ensayo-no-real").GetAwaiter().GetResult();
            Check(tokenStore.GetAsync<string>("fixture").GetAwaiter().GetResult()=="token-de-ensayo-no-real"&&!File.ReadAllText(Directory.GetFiles(tokenFolder).Single()).Contains("token-de-ensayo"),"almacén OAuth protegido por Windows y recuperable");
            var report=new {Source=source,SourceSha256=originalHash,ImportMilliseconds=importMs,SourceParagraphs=sourceParagraphs.Count,BodyParagraphs=output.Count,Scenes=project.Scenes.Count,Speeches=stats.Sum(s=>s.Spoken),Characters=stats,Checks=results.Count,OAuthLiveVerified=false};
            File.WriteAllText(Path.Combine(folder,"chapter-report.json"),JsonSerializer.Serialize(report,ProjectCodec.Options));
            results.Add($"RESULT: {results.Count} chapter/tab/OAuth-local checks passed");
        }
        catch(Exception ex){results.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"chapter-checks.txt"),results);
    }
}
