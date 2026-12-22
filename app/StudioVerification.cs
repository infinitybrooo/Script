using System.IO;
using System.Windows;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private void RunStudioChecks(string chapter,string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS: "+label);}
        try
        {
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"library"));_developmentLibrary=true;var hash=LinkedProject.Fingerprint(chapter);
            var first=Catalog.Create("Nuevo proyecto");var other=Catalog.Create("Otra producción");UseFixtureAccount(folder,first,other);var path=Catalog.CreateDocument(first.ProjectId,"CheatSad!",ScriptCategory.Minisode,4,"14");Check(OpenProject(path),"abrir minisodio de biblioteca en editor existente");Check(_project.Identity!.ProjectId==first.ProjectId&&_project.Title=="CheatSad!"&&_characters.Count==0,"proyecto elegido y elenco vacío independiente de CheatGuys");
            ViewPicker.SelectedIndex=3;InsertKind(BlockKind.Dialogue);var person=new Character {Id="ana",Name="ANA",FullName="Ana"};SaveCharacter(person,true);CharacterPicker.SelectedValue="ana";_blockInputs[(Selected!.Id,"text")].Text="Hola desde el nuevo proyecto.";
            Check(Selected.Text.Contains("Hola")&&Selected.CharacterId=="ana"&&SaveNow(),"bloques diálogos personaje y autoguardado local");Undo(false);Undo(true);Check(Selected!.Text.Contains("Hola"),"deshacer y rehacer preservados");
            var docid=_project.Id;ViewPicker.SelectedIndex=0;Check(_textParagraphs.Values.Count>0,"escritura continua conservada");ViewPicker.SelectedIndex=3;Check(Catalog.Project(other.ProjectId).Characters.Count==0,"ficha compartida no mezcla proyectos");
            var film=Catalog.CreateDocument(other.ProjectId,"Película",ScriptCategory.Film,null,"");Check(OpenProject(film)&&_characters.Count==0&&_project.Identity!.Season==null,"película independiente sin temporada");SwitchSession(_sessions.Single(s=>s.Project.Id==docid));Check(_characters.Any(c=>c.Id=="ana")&&_project.Title=="CheatSad!","pestañas recuperan contexto y elenco");
            var contentBefore=ProjectCodec.Encode(_project);
            using(var art=Application.GetResourceStream(new Uri("pack://application:,,,/Assets/cheatguys-script.png")).Stream)
            using(var image=new MemoryStream()){art.CopyTo(image);Catalog.SetCover(first.ProjectId,Convert.ToBase64String(image.ToArray()));}
            Check(Catalog.Project(first.ProjectId).CoverImageBase64!=null&&Catalog.Project(other.ProjectId).CoverImageBase64==null,"carátula real queda separada por proyecto y se puede visualizar");
            ShowStudioHome();Check(EditorSurface.Visibility==Visibility.Collapsed&&!ScriptEditor.IsVisible&&HomeSurface.Content is StudioLibraryView&&Application.Current.Windows.Cast<Window>().Count(w=>w.IsVisible)==1,"inicio integrado: exactamente una ventana visible");
            var home=(StudioLibraryView)HomeSurface.Content;home.Projects();CaptureWindow(Path.Combine(folder,"proyectos.png"));home.Library(first.ProjectId);CaptureWindow(Path.Combine(folder,"biblioteca.png"));
            ShowRecentDocuments();Check(HomeSurface.Content is RecentDocumentsView&&Application.Current.Windows.Cast<Window>().Count(w=>w.IsVisible)==1,"recientes en la misma ventana sin modal adicional");
            HideHome();Check(HomeSurface.Content==null&&HomeSurface.Visibility==Visibility.Collapsed&&ProjectCodec.Encode(_project)==contentBefore,"volver al editor conserva guion y libera vista de inicio");
            CaptureWindow(Path.Combine(folder,"editor-minisodio.png"));ScriptExport.Docx(_project,_characters,Path.Combine(folder,"minisodio.docx"));ScriptExport.Pdf(_project,_characters,Path.Combine(folder,"minisodio.pdf"));Check(File.Exists(Path.Combine(folder,"minisodio.pdf")),"exportaciones DOCX y PDF del minisodio");
            var legacy=DocxImporter.Import(chapter,_baseCharacters);var legacyPath=Path.Combine(folder,"legacy.cgs.json");ProjectStore.Save(legacyPath,legacy);Check(OpenProject(legacyPath)&&_characters.Any(c=>c.Id=="akane")&&_project.Scenes.Count==62,"guion anterior abre con elenco y 62 escenas");Check(ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"716 parlamentos del capítulo intactos");
            Check(LinkedProject.Fingerprint(chapter)==hash,"documento de producción de referencia intacto");Check(Catalog.Project(first.ProjectId).Documents.Single().Title=="CheatSad!","clasificación persiste al reabrir catálogo");
            New_Click(this,new());Check(_project.Identity is {ProjectId:null}&&_characters.Count==0,"invitado puede crear documento independiente sin elenco ajeno");
            checks.Add($"RESULT: {checks.Count} studio functional checks passed.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"studio-checks.txt"),checks);foreach(var session in _sessions)session.Dirty=false;
    }
}
