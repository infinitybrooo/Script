using System.IO;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    internal sealed record ProductionDestination(int Season,string Path,string FolderId);
    internal sealed record ProductionSettings(Guid ProjectId,List<ProductionDestination> Destinations);
    static string ProductionConfig=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","production-folders.json");
    string? _productionConfigOverride;
    ProductionSettings? Production()=>File.Exists(_productionConfigOverride??ProductionConfig)?JsonSerializer.Deserialize<ProductionSettings>(File.ReadAllText(_productionConfigOverride??ProductionConfig)):null;
    bool SaveProductionCopy(DocumentSession session)
    {
        try{
            var settings=Production();if(settings==null||session.Project.Identity?.ProjectId!=settings.ProjectId)return true;
            if(!Catalog.Project(settings.ProjectId).Documents.Any(d=>d.DocumentId==session.Project.Id))return true;
            var target=settings.Destinations.SingleOrDefault(d=>d.Season==session.Project.Season);if(target==null)throw new IOException("Falta configurar la carpeta de producción de esta temporada.");
            Directory.CreateDirectory(target.Path);var stem=Path.GetFileNameWithoutExtension(session.Path);if(stem.EndsWith(".cgs",StringComparison.OrdinalIgnoreCase))stem=stem[..^4];
            if(!stem.Contains(session.Project.Id.ToString("N"),StringComparison.OrdinalIgnoreCase)&&!stem.Contains(session.Project.Id.ToString(),StringComparison.OrdinalIgnoreCase))stem+="__"+session.Project.Id.ToString("N");
            var editable=Path.Combine(target.Path,stem+".cgs.json");
            if(!Path.GetFullPath(editable).Equals(Path.GetFullPath(session.Path),StringComparison.OrdinalIgnoreCase)){
                if(File.Exists(editable))throw new IOException("Ya existe otra copia de destino. Abre el guion desde su carpeta de producción.");
                ProjectStore.Save(editable,session.Project);session.Path=editable;
            }
            var word=Path.Combine(target.Path,stem+".docx");var temporary=word+".tmp";
            var cast=session.Project.Characters.Concat(Catalog.Project(settings.ProjectId).Characters).GroupBy(c=>c.Id).Select(g=>g.First()).ToList();
            try{ScriptExport.Docx(session.Project,cast,temporary);File.Move(temporary,word,true);}finally{if(File.Exists(temporary))File.Delete(temporary);}
            Catalog.Update(session.Project,session.Path);return true;
        }catch(Exception ex){Error("No se cerró el guion: no se pudo guardar la pareja editable/Word en la carpeta de Drive. "+ex.Message);return false;}
    }
    void DiscoverProductionCopies()
    {
        var settings=Production();if(settings==null)return;
        var path=Path.Combine(Catalog.Root,"studio-catalog.json");using var gate=new FileStream(Path.Combine(Catalog.Root,"catalog.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var projects=Catalog.Read();var project=projects.SingleOrDefault(p=>p.ProjectId==settings.ProjectId);if(project==null)return;var changed=false;
        foreach(var target in settings.Destinations.Where(t=>Directory.Exists(t.Path)))foreach(var file in Directory.EnumerateFiles(target.Path,"*.cgs.json")){
            if(project.Documents.Any(d=>d.Location==file)||project.Materials.Any(m=>m.Location==file))continue;
            try{var doc=ProjectStore.Read(file);if(doc.Identity?.ProjectId!=settings.ProjectId||!doc.Scenes.SelectMany(s=>s.Blocks).Any(b=>!string.IsNullOrWhiteSpace(b.Text)))continue;
                if(project.Documents.Any(d=>d.DocumentId==doc.Id)||project.Materials.Any(m=>m.Location==file))continue;
                project.Documents.Add(new(){DocumentId=doc.Id,ProjectId=settings.ProjectId,Category=doc.Identity.Category,Season=doc.Identity.Season,Episode=doc.Identity.Episode,Title=doc.Title,Location=file,SourceFormat=".cgs.json",SyncState="Carpeta de Drive",Revision=doc.Revision});changed=true;
            }catch(Exception ex)when(ex is IOException or JsonException){/* Incomplete synchronized files are not registered. */}
        }
        if(changed){var temporary=path+".discovery.tmp";File.WriteAllText(temporary,JsonSerializer.Serialize(projects,ProjectCodec.Options));File.Replace(temporary,path,path+".bak");}
    }
    internal void RefreshProductionCatalog(){if(!_verificationMode)DiscoverProductionCopies();}
    void ExportProductionPairs(string receipt)
    {
        var settings=Production()??throw new IOException("Falta la configuración de producción");var project=Catalog.Project(settings.ProjectId);var count=0;
        foreach(var entry in project.Documents){var doc=ProjectStore.Read(entry.Location);var cast=doc.Characters.Concat(project.Characters).GroupBy(c=>c.Id).Select(g=>g.First());ScriptExport.Docx(doc,cast,entry.Location[..^9]+".docx");count++;}
        File.WriteAllText(receipt,$"Exported={count}");
    }
    void VerifyProductionCopies(string root)
    {
        Directory.CreateDirectory(root);try{
            _studioCatalog=new StudioCatalog(Path.Combine(root,"library"));var project=Catalog.Create("Ensayo");var source=Catalog.CreateDocument(project.ProjectId,"Ensayo",ScriptCategory.Episode,1,"01");
            var doc=ProjectStore.Read(source);doc.Scenes[0].Blocks[0].Text="Acción de prueba.";ProjectStore.Save(source,doc);var original=File.ReadAllBytes(source);
            var target=Path.Combine(root,"Guiones editables");_productionConfigOverride=Path.Combine(root,"production.json");File.WriteAllText(_productionConfigOverride,JsonSerializer.Serialize(new ProductionSettings(project.ProjectId,[new(1,target,"fixture")])));
            var session=new DocumentSession {Project=doc,Path=source};if(!SaveProductionCopy(session)||!File.Exists(session.Path[..^9]+".docx")||ProjectStore.Read(session.Path).Id!=doc.Id||!original.SequenceEqual(File.ReadAllBytes(source)))throw new IOException("Fallo de pareja de producción");
            var second=ProjectCodec.Clone(doc);second.Id=Guid.NewGuid();ProjectStore.Save(Path.Combine(target,second.Id.ToString("N")+".cgs.json"),second);DiscoverProductionCopies();if(Catalog.Project(project.ProjectId).Documents.Count!=2)throw new IOException("Fallo de descubrimiento");
            File.WriteAllText(Path.Combine(root,"result.txt"),"PASS: cierre genera editable y Word, conserva identidad/original y descubre nuevos guiones automáticamente.");
        }catch(Exception ex){File.WriteAllText(Path.Combine(root,"result.txt"),"FAILED: "+ex.Message);}
    }
}
