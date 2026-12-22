using System.IO;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;
public partial class MainWindow
{
    void VerifyWordChapter(string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool value,string message){if(!value)throw new IOException(message);checks.Add("PASS: "+message);}
        try{
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));_developmentLibrary=true;
            _productionConfigOverride=Path.Combine(folder,"no-production.json");
            var project=Catalog.Create("Ensayo de importación");UseFixtureAccount(folder,project);
            var path=Catalog.CreateDocument(project.ProjectId,"Capítulo oficial",ScriptCategory.Episode,2,"03");
            var entry=Catalog.Project(project.ProjectId).Documents.Single();var before=File.ReadAllText(path);
            var word=Path.Combine(folder,"revision.docx");
            WriteWordFixture(word,"<w:p><w:r><w:t>03.01 INT. CASA — DÍA</w:t></w:r></w:p><w:p><w:pPr><w:pStyle w:val=\"Action\"/></w:pPr><w:r><w:t>Texto actualizado desde Word.</w:t></w:r></w:p>");
            var hash=LinkedProject.Fingerprint(word);
            _reviewImport=_=>true;
            _wordChapterChoice=()=>(null,null);
            Check(!ImportWord(word)&&File.ReadAllText(path)==before,"cancelar no modifica el capítulo existente");
            _wordChapterChoice=()=>(true,entry);
            Check(ImportWord(word),"importación de Word por la opción de capítulo existente");
            var saved=ProjectStore.Read(path);
            Check(saved.Id==entry.DocumentId&&saved.Identity!.ProjectId==project.ProjectId&&saved.Title==entry.Title&&saved.Season==2&&saved.Episode=="03","identidad y clasificación originales conservadas");
            Check(saved.Scenes.SelectMany(s=>s.Blocks).Any(b=>b.Text.Contains("Texto actualizado")),"contenido convertido guardado en el editable original");
            var backup=Directory.GetFiles(Path.Combine(Catalog.Root,"ImportBackups",entry.DocumentId.ToString()),"*.cgs.json").Single();
            Check(File.ReadAllText(backup)==before,"respaldo recupera el capítulo anterior completo");
            Check(Catalog.Project(project.ProjectId).Documents.Count==1&&LinkedProject.Fingerprint(word)==hash,"sin duplicado de capítulo y Word original intacto");
            Undo(false);Check(SaveNow()&&ProjectStore.Read(path).Scenes[0].Blocks[0].Text=="","deshacer recupera el contenido anterior");
            _wordChapterChoice=()=>(false,null);_chooseImportTarget=_=>path;
            var protectedHash=LinkedProject.Fingerprint(path);
            try{CommitImport(new ImportAnalysis(ImportReview.Analyze(word,[]).Project,[]),word,path);Check(false,"ruta registrada protegida");}
            catch(IOException){Check(LinkedProject.Fingerprint(path)==protectedHash,"capítulo nuevo no puede pisar el archivo de un capítulo registrado");}
            _wordChapterChoice=()=>(false,null);_chooseImportTarget=_=>Path.Combine(folder,"nuevo.cgs.json");
            Check(ImportWord(word)&&_project.Id!=entry.DocumentId&&File.Exists(Path.Combine(folder,"nuevo.cgs.json")),"capítulo nuevo sigue creando un editable independiente");
        }catch(Exception ex){checks.Add("FAILED: "+ex.Message);}
        finally{_wordChapterChoice=null;_chooseImportTarget=null;_reviewImport=null;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
