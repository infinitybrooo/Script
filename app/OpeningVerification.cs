using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    internal static void WriteWordFixture(string path,string body)
    {
        ScriptExport.Docx(new ScriptProject(),Array.Empty<Character>(),path);
        using var zip=ZipFile.Open(path,ZipArchiveMode.Update);zip.GetEntry("word/document.xml")!.Delete();
        using var writer=new StreamWriter(zip.CreateEntry("word/document.xml").Open());writer.Write("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>"+body+"<w:sectPr><w:pgSz w:w=\"12240\" w:h=\"15840\"/></w:sectPr></w:body></w:document>");
    }
    private async Task RunOpeningChecks(string chapter,string folder)
    {
        Directory.CreateDirectory(folder);var results=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);results.Add("PASS: "+name);File.WriteAllLines(Path.Combine(folder,"opening-checks.txt"),results);}
        try
        {
            var sources=Path.Combine(folder,"Fuentes");var destination=Path.Combine(folder,"Proyectos");Directory.CreateDirectory(sources);Directory.CreateDirectory(destination);
            var word=Path.Combine(sources,"CheatStart.docx");File.Copy(chapter,word,true);var hash=LinkedProject.Fingerprint(word);
            _chooseImportTarget=_=>null;var reviewed=false;_reviewImport=_=>{reviewed=true;return true;};
            Check(!ImportWord(word)&&Directory.GetFiles(sources).Length==1&&!reviewed,"cancelar destino no escribe en origen ni abre la revisión");
            _chooseImportTarget=_=>Path.Combine(destination,"CheatStart.cgs.json");
            _reviewImport=analysis=>{reviewed=true;foreach(var q in analysis.Questions){var block=analysis.Project!.Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==q.BlockId);ImportReview.Resolve(analysis.Project,q,block.Kind==BlockKind.Dialogue?ImportRole.Dialogue:ImportRole.Action,block.CharacterId);}return true;};
            Check(ImportWord(word)&&reviewed&&File.Exists(Path.Combine(destination,"CheatStart.cgs.json")),"el guion pide destino y revisión de personajes no reconocidos");
            Check(_project.Scenes.Count==62&&ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"clasificación confirmada conserva las 62 escenas y 716 parlamentos");
            Check(Directory.GetFiles(sources).Length==1&&LinkedProject.Fingerprint(word)==hash,"sin archivos laterales ni cambios en la carpeta de origen");
            var unknown=Path.Combine(sources,"Dudas.docx");
            WriteWordFixture(unknown,"<w:p><w:r><w:t>INT. SALA — DÍA</w:t></w:r></w:p><w:p><w:r><w:t>INVITADO</w:t></w:r></w:p><w:p><w:r><w:t>Parlamento sin formato conocido.</w:t></w:r></w:p><w:p><w:pPr><w:ind w:left=\"1440\" w:right=\"2160\"/></w:pPr><w:r><w:t>Texto sin personaje.</w:t></w:r></w:p>");
            var analysis=ImportReview.Analyze(unknown,_baseCharacters);Check(analysis.Project!=null&&analysis.Questions.Count==2,"detecta personaje nuevo y parlamento huérfano en guion sin números");
            var review=new ImportReviewWindow(analysis,_baseCharacters){Owner=this};review.Show();CaptureOther(review,Path.Combine(folder,"revision-clasificacion.png"));review.Close();
            var questioned=analysis.Questions[1];ImportReview.Resolve(analysis.Project!,questioned,ImportRole.Dialogue,"akane");
            Check(analysis.Project!.Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==questioned.BlockId).CharacterId=="akane","la decisión del usuario asigna un parlamento huérfano");
            var regular=Path.Combine(sources,"Documento-comun.docx");
            WriteWordFixture(regular,"<w:p><w:r><w:rPr><w:b/></w:rPr><w:t>Documento de prueba del visor</w:t></w:r></w:p><w:p><w:r><w:t>Un documento común, sin escenas de guion.</w:t></w:r></w:p><w:tbl><w:tblPr/><w:tr><w:tc><w:p><w:r><w:t>Celda uno</w:t></w:r></w:p></w:tc><w:tc><w:p><w:r><w:t>Celda dos</w:t></w:r></w:p></w:tc></w:tr></w:tbl>");
            var allHashes=Directory.GetFiles(sources).ToDictionary(p=>p,LinkedProject.Fingerprint);
            var regularSimple=Path.Combine(sources,"Texto-comun.docx");WriteWordFixture(regularSimple,"<w:p><w:r><w:t>Informe de prueba</w:t></w:r></w:p><w:p><w:r><w:t>Sin encabezados de escena ni diálogos.</w:t></w:r></w:p>");allHashes.Add(regularSimple,LinkedProject.Fingerprint(regularSimple));
            Check(ImportReview.Analyze(regularSimple,_baseCharacters).Project==null,"Word común se detecta como documento de lectura");
            var tabs=_sessions.Count;Check(ImportWord(regular),"Word con tabla se abre en el visor");var viewer=_viewers.Last();
            Check(await viewer.Prepared.Task.WaitAsync(TimeSpan.FromMinutes(2)),"visor Word representa un documento con tabla sin editar la fuente: "+viewer.Failure);
            Check(_sessions.Count==tabs,"el visor no crea proyectos ni pestañas de guion");
            await Task.Delay(1600);CaptureOther(viewer,Path.Combine(folder,"visor-word.png"));await viewer.CapturePage(Path.Combine(folder,"visor-word-pagina.png"));viewer.Close();
            foreach(var ext in new[]{"txt","md"})
            {
                var text=Path.Combine(sources,"Lectura."+ext);File.WriteAllText(text,"# Texto de ensayo\n\nSolo lectura · ñ 日本語\n<script>no ejecutar</script>");allHashes.Add(text,LinkedProject.Fingerprint(text));
                var textViewer=OpenViewer(text);Check(await textViewer.Prepared.Task.WaitAsync(TimeSpan.FromSeconds(10)),"visor de solo lectura para "+ext.ToUpperInvariant());CaptureOther(textViewer,Path.Combine(folder,"visor-"+ext+".png"));textViewer.Close();
            }
            using(var converter=new SourceConversion())
            {
                foreach(var ext in new[]{"doc","rtf","odt","dot","docm","dotx","dotm"})
                {
                    var exported=await converter.ConvertAsync(regular,ext,CancellationToken.None);var input=Path.Combine(sources,"Documento."+ext);File.Copy(exported,input);allHashes.Add(input,LinkedProject.Fingerprint(input));
                    using var reader=new SourceConversion();var pdf=await reader.ConvertAsync(input,"pdf",CancellationToken.None);
                    Check(new FileInfo(pdf).Length>100,"lectura a PDF del formato "+ext.ToUpperInvariant());
                }
            }
            Check(Directory.GetFiles(sources).Length==allHashes.Count&&allHashes.All(p=>LinkedProject.Fingerprint(p.Key)==p.Value),"todas las fuentes permanecen intactas y sin archivos auxiliares");
            _sceneIndex=0;RenderAll();var before=ActiveScene.Blocks.ToDictionary(b=>b.Id,b=>b.Kind);InsertKind(BlockKind.Hud);
            Check(ActiveScene.Blocks.Count==before.Count+1&&ActiveScene.Blocks.Single(b=>!before.ContainsKey(b.Id)).Kind==BlockKind.Hud&&ActiveScene.Blocks.Where(b=>before.ContainsKey(b.Id)).All(b=>b.Kind==before[b.Id]),"menú Insertar añade HUD sin transformar otro bloque");Undo(false);
            var old=ProjectCodec.Encode(_project);var hits=CheatGuys.Script.Core.TextSearch.Find(_project,"Akane");Mutate(()=>CheatGuys.Script.Core.TextSearch.ReplaceAll(_project,"Akane","AKANE-ENSAYO"));Check(hits.Count>0&&CheatGuys.Script.Core.TextSearch.Find(_project,"AKANE-ENSAYO").Count>0,"buscar y reemplazar trabaja en el guion");Undo(false);
            Check(_project.Scenes.Count==62&&ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"deshacer reemplazo conserva estructura y conteos");
            Check(CommandMenu.Items.Cast<MenuItem>().Select(m=>((string)m.Header).Replace("_","")).SequenceEqual(["Archivo","Editar","Ver","Insertar","Guion","Herramientas","Configuración","Ayuda"]),"barra Archivo Editar Ver Insertar Guion Herramientas Configuración Ayuda disponible");
            CaptureWindow(Path.Combine(folder,"editor-v04.png"));SaveNow();
            results.Add($"RESULT: {results.Count} opening/viewer/menu checks passed");
        }
        catch(Exception ex){foreach(var viewer in _viewers.ToArray())viewer.Close();results.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"opening-checks.txt"),results);
    }
}
