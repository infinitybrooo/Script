using System.IO;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    internal sealed record ProductionDestination(int Season,string Path,string FolderId);
    internal sealed record ProductionSettings(Guid ProjectId,List<ProductionDestination> Destinations,string Mode="desktop");
    static string ProductionConfig=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","production-folders.json");
    string? _productionConfigOverride;
    ProductionSettings? Production(Guid? projectId=null)
    {
        var configured=File.Exists(_productionConfigOverride??ProductionConfig)?JsonSerializer.Deserialize<ProductionSettings>(File.ReadAllText(_productionConfigOverride??ProductionConfig)):null;
        if(projectId==null||configured?.ProjectId==projectId)return configured;
        var project=Catalog.Read().SingleOrDefault(p=>p.ProjectId==projectId);
        return project?.DriveFolderId!=null&&project.StorageState=="ready"?new(project.ProjectId,[],"api"):null;
    }
    ProductionDestination CacheDestination(ProductionSettings settings,int season)
    {
        var target=settings.Destinations.SingleOrDefault(d=>d.Season==season);if(target!=null)return target;
        if(settings.Mode!="api")throw new IOException("Falta configurar la carpeta de producción de esta temporada.");
        target=new(season,Path.Combine(Catalog.Root,"api-cache",settings.ProjectId.ToString(),season.ToString()),"");settings.Destinations.Add(target);return target;
    }
    bool SaveProductionCopy(DocumentSession session,bool deferApi=false)
    {
        // Another account's pending save stays queued for its author instead of going out (or blocking the close) as this one.
        deferApi|=_profile?.Sub is string account&&!PendingDriveQueue.BelongsTo(session.Path,account);
        closingDrive.Add(session.Project.Id);try{
            WaitForAutomaticDrive(session);if(session.Project.Identity?.ProjectId!=null&&File.Exists(session.Path+".api.json")&&!DriveState(session).Pending)return true;
            var settings=session.Project.Identity?.ProjectId is Guid id?Production(id):null;
            if(!(deferApi&&settings?.Mode=="api")&&!EnsureLiveConfirmed(session))return false;
            if(settings==null)return true;
            if(!Catalog.Project(settings.ProjectId).Documents.Any(d=>d.DocumentId==session.Project.Id))return true;
            var target=CacheDestination(settings,session.Project.Season);
            Directory.CreateDirectory(target.Path);var stem=Path.GetFileNameWithoutExtension(session.Path);if(stem.EndsWith(".cgs",StringComparison.OrdinalIgnoreCase))stem=stem[..^4];
            if(!stem.Contains(session.Project.Id.ToString("N"),StringComparison.OrdinalIgnoreCase)&&!stem.Contains(session.Project.Id.ToString(),StringComparison.OrdinalIgnoreCase))stem+="__"+session.Project.Id.ToString("N");
            var editable=Path.Combine(target.Path,stem+".cgs.json");
            if(!Path.GetFullPath(editable).Equals(Path.GetFullPath(session.Path),StringComparison.OrdinalIgnoreCase)){
                if(File.Exists(editable))throw new IOException("Ya existe otra copia de destino. Abre el guion desde su carpeta de producción.");
                ProjectStore.Save(editable,session.Project);foreach(var suffix in new[]{".api.json",".live.json",".pending",".conflict",".drive.json",".queue.json",".workflow.json"})if(File.Exists(session.Path+suffix))File.Copy(session.Path+suffix,editable+suffix,false);session.Lock?.Dispose();session.Path=editable;session.Lock=LockFor(editable);session.DiskHash=LinkedProject.Fingerprint(editable);
            }
            var word=Path.Combine(target.Path,stem+".docx");var temporary=word+".tmp";
            var cast=PublicationCast(session.Project);
            try{ScriptExport.Docx(session.Project,cast,temporary);File.Move(temporary,word,true);}finally{if(File.Exists(temporary))File.Delete(temporary);}
            Catalog.Update(session.Project,session.Path);if(settings.Mode=="api"){
                if(deferApi){PendingDriveQueue.Track(session.Path,session.Project,_profile?.Sub);Catalog.SetSyncState(settings.ProjectId,session.Project.Id,File.Exists(session.Path+".pending")?"En cola · guardado automático en Drive":DriveState(session).Label);}
                else{PublishApiCopy(session,word);PendingDriveQueue.Complete(session.Path);}
            }return true;
        }catch(Exception ex){if(_apiAccountOverride!=null)throw;Error("No se cerró el guion: falta confirmar la pareja editable/Word en Drive. La copia local se conserva. "+ex.Message);return false;}finally{closingDrive.Remove(session.Project.Id);}
    }
    void DiscoverProductionCopies()
    {
        var configurations=Catalog.Read().Select(p=>Production(p.ProjectId)).Where(s=>s!=null).Cast<ProductionSettings>().ToList();if(configurations.Count==0)return;
        var path=Path.Combine(Catalog.Root,"studio-catalog.json");using var gate=new FileStream(Path.Combine(Catalog.Root,"catalog.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var projects=Catalog.Read();var changed=false;
        foreach(var settings in configurations){var project=projects.SingleOrDefault(p=>p.ProjectId==settings.ProjectId);if(project==null)continue;
        var cache=Path.Combine(Catalog.Root,"api-cache",settings.ProjectId.ToString());var files=settings.Destinations.Where(t=>Directory.Exists(t.Path)).SelectMany(t=>Directory.EnumerateFiles(t.Path,"*.cgs.json")).Concat(Directory.Exists(cache)?Directory.EnumerateFiles(cache,"*.cgs.json",SearchOption.AllDirectories):[]).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach(var file in files){
            if(project.Documents.Any(d=>d.Location==file)||project.Materials.Any(m=>m.Location==file))continue;
            try{var doc=ProjectStore.Read(file);if(doc.Identity?.ProjectId!=settings.ProjectId)continue;
                if(!File.Exists(file+".api.json")&&!doc.Scenes.SelectMany(s=>s.Blocks).Any(b=>!string.IsNullOrWhiteSpace(b.Text)))continue;
                if(project.Documents.Any(d=>d.DocumentId==doc.Id)||project.Materials.Any(m=>m.Location==file))continue;
                project.Documents.Add(new(){DocumentId=doc.Id,ProjectId=settings.ProjectId,Category=doc.Identity.Category,Season=doc.Identity.Season,Episode=doc.Identity.Episode,Title=doc.Title,Location=file,SourceFormat=".cgs.json",SyncState=settings.Mode=="api"?"Caché local · pendiente de consulta":"Carpeta de Drive",Revision=doc.Revision});changed=true;
            }catch(Exception ex)when(ex is IOException or JsonException){/* Incomplete synchronized files are not registered. */}
        }}
        if(changed){var temporary=path+".discovery.tmp";File.WriteAllText(temporary,JsonSerializer.Serialize(projects,ProjectCodec.Options));File.Replace(temporary,path,path+".bak");}
    }
    internal void RefreshProductionCatalog(){if(!_verificationMode)DiscoverProductionCopies();}
    void ExportProductionPairs(string receipt)
    {
        var settings=Production()??throw new IOException("Falta la configuración de producción");var project=Catalog.Project(settings.ProjectId);var count=0;
        foreach(var entry in project.Documents){var doc=ProjectStore.Read(entry.Location);var cast=CharacterReferences.ForProduction(doc,project.Characters,project.ArchivedCharacters.Values);ScriptExport.Docx(doc,cast,entry.Location[..^9]+".docx");count++;}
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
