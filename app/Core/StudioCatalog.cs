using System.Text.Json;
namespace CheatGuys.Script.Core;

public enum ScriptCategory { Episode, Minisode, Special, Unnumbered, Film }
public sealed class DocumentIdentity
{
    public Guid? ProjectId {get;set;}
    public ScriptCategory Category {get;set;}=ScriptCategory.Unnumbered;
    public int? Season {get;set;}
    public string Episode {get;set;}="";
}
public sealed class CatalogDocument
{
    public Guid DocumentId {get;set;}
    public Guid ProjectId {get;set;}
    public ScriptCategory Category {get;set;}
    public int? Season {get;set;}
    public string Episode {get;set;}="";
    public string Title {get;set;}="";
    public string SourceFormat {get;set;}="";
    public string WorkingFormat {get;set;}=".cgs.json";
    public string Location {get;set;}="";
    public string? Original {get;set;}
    public long Revision {get;set;}
    public string SyncState {get;set;}="Local";
    public DateTimeOffset Opened {get;set;}=DateTimeOffset.UtcNow;
}
public sealed class SupportMaterial
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public string Title {get;set;}="";
    public string Location {get;set;}="";
}
public sealed class StudioProject
{
    public Guid ProjectId {get;set;}=Guid.NewGuid();
    public string Name {get;set;}="";
    public string Provider {get;set;}="Local";
    public string? SystemKey {get;set;}
    public string? DriveFolderId {get;set;}
    public string? DriveFolderName {get;set;}
    public string StorageState {get;set;}="unconfigured";
    public List<StudioStorageFolder> StorageFolders {get;set;}=[];
    public string? CoverImageBase64 {get;set;}
    public Dictionary<string,long> CharacterImageVersions {get;set;}=[];
    public HashSet<string> CharacterImagesPending {get;set;}=[];
    public long CoverRevision {get;set;}
    public bool CoverPending {get;set;}
    public List<Character> Characters {get;set;}=[];
    public List<CatalogDocument> Documents {get;set;}=[];
    public List<SupportMaterial> Materials {get;set;}=[];
}
public sealed record StudioStorageFolder(string Key,string Path,string DriveId);
public interface IDocumentRepository
{
    (ScriptProject Project,string Revision) Read(string location);
    string Save(string location,ScriptProject document,string? expectedRevision);
}
public sealed class LocalDocumentRepository:IDocumentRepository
{
    public (ScriptProject Project,string Revision) Read(string location){var r=LinkedProject.Read(location);return(r.Project,r.Hash);}
    public string Save(string location,ScriptProject document,string? expectedRevision)=>LinkedProject.Save(location,document,expectedRevision);
}
// Cache, synchronization and backups deliberately remain separate from this local repository.
public sealed class StudioCatalog(string root)
{
    public string Root {get;}=Path.GetFullPath(root);
    string CatalogPath=>Path.Combine(Root,"studio-catalog.json");
    readonly LocalDocumentRepository _documents=new();
    FileStream Gate(){Directory.CreateDirectory(Root);return new FileStream(Path.Combine(Root,"catalog.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
    public List<StudioProject> Read()
    {
        if(!File.Exists(CatalogPath))return [];
        if(new FileInfo(CatalogPath).Length>50*1024*1024)throw new InvalidDataException("Catálogo demasiado grande.");
        var list=JsonSerializer.Deserialize<List<StudioProject>>(File.ReadAllText(CatalogPath),ProjectCodec.Options)??throw new InvalidDataException("Catálogo inválido.");
        if(list.Any(p=>p.ProjectId==Guid.Empty||string.IsNullOrWhiteSpace(p.Name)||p.Documents==null||p.Characters==null||p.Materials==null)||list.Select(p=>p.ProjectId).Distinct().Count()!=list.Count)throw new InvalidDataException("Proyectos inválidos o duplicados.");
        return list;
    }
    void Write(List<StudioProject> list)
    {
        var json=JsonSerializer.Serialize(list,ProjectCodec.Options);
        if(System.Text.Encoding.UTF8.GetByteCount(json)>50*1024*1024)throw new InvalidDataException("El catálogo supera 50 MB. Reduce las carátulas o referencias.");
        var temp=CatalogPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,json);if(File.Exists(CatalogPath))File.Replace(temp,CatalogPath,CatalogPath+".bak");else File.Move(temp,CatalogPath);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public StudioProject Create(string name,IEnumerable<Character>? characters=null)
    {
        if(string.IsNullOrWhiteSpace(name)||name.Trim().Length>160)throw new InvalidDataException("Escribe un nombre de proyecto de hasta 160 caracteres.");
        using var gate=Gate();var list=Read();if(list.Any(p=>p.Name.Equals(name.Trim(),StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Ya existe un proyecto con ese nombre.");
        var p=new StudioProject {Name=name.Trim(),Characters=characters?.ToList()??[]};list.Add(p);Write(list);return p;
    }
    public StudioProject Project(Guid id)=>Read().SingleOrDefault(p=>p.ProjectId==id)??throw new InvalidDataException("Proyecto no registrado.");
    public StudioProject EnsureCheatGuys(IEnumerable<Character> cast)
    {
        using var gate=Gate();var list=Read();var existing=list.FirstOrDefault(p=>p.SystemKey=="cheatguys")??list.FirstOrDefault(p=>p.Name.Equals("CheatGuys!",StringComparison.OrdinalIgnoreCase));
        if(existing!=null){if(existing.SystemKey==null){existing.SystemKey="cheatguys";Write(list);}return existing;}
        var defaultId=Guid.Parse("c4ea7001-11f1-4111-8111-000000000001");if(list.Any(p=>p.ProjectId==defaultId))throw new InvalidDataException("La identidad reservada para CheatGuys! ya pertenece a otro registro. Revisa la biblioteca antes de vincularla.");var project=new StudioProject {ProjectId=defaultId,Name="CheatGuys!",SystemKey="cheatguys",Characters=cast.ToList()};list.Add(project);Write(list);return project;
    }
    public void RegisterStudioProject(Guid id,string name,string? systemKey,string? folderId,string? folderName,string state,IEnumerable<StudioStorageFolder> folders,IEnumerable<Character>? initialCast=null)
    {
        if(id==Guid.Empty||string.IsNullOrWhiteSpace(name))throw new InvalidDataException("Proyecto del estudio inválido.");
        using var gate=Gate();var list=Read();var project=list.FirstOrDefault(p=>p.ProjectId==id);
        if(list.Any(p=>p.ProjectId!=id&&p.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Ya existe otro proyecto local con ese nombre. Sus documentos se conservan separados.");
        if(project==null){if(list.Any(p=>p.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Ya hay un proyecto local con ese nombre y otra identidad. Conserva su registro antes de vincularlo.");project=new StudioProject {ProjectId=id,Name=name,Characters=initialCast?.ToList()??[]};list.Add(project);}
        project.Name=name;project.SystemKey=systemKey;project.Provider=folderId==null?"Local":"GoogleDrive";project.DriveFolderId=folderId;project.DriveFolderName=folderName;project.StorageState=state;project.StorageFolders=folders.ToList();Write(list);
    }
    public void SetCover(Guid id,string? image)
    {
        if(image!=null){if(image.Length>2000000)throw new InvalidDataException("La carátula supera el tamaño permitido.");try{Convert.FromBase64String(image);}catch(FormatException){throw new InvalidDataException("Carátula inválida.");}}
        using var gate=Gate();var list=Read();var project=list.Single(p=>p.ProjectId==id);project.CoverImageBase64=image;project.CoverPending=true;Write(list);
    }
    public void AcceptCover(Guid id,string? image,long version){using var gate=Gate();var list=Read();var p=list.Single(p=>p.ProjectId==id);p.CoverImageBase64=image;p.CoverRevision=version;p.CoverPending=false;Write(list);}
    public string CreateDocument(Guid id,string title,ScriptCategory kind,int? season,string episode)
    {
        Validate(title,kind,season,episode);using var gate=Gate();var list=Read();var p=list.Single(x=>x.ProjectId==id);
        if(p.Documents.Any(d=>d.Category==kind&&d.Season==season&&d.Episode==episode.Trim()&&d.Title.Equals(title.Trim(),StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Ese guion ya está registrado.");
        var doc=new ScriptProject {Title=title.Trim(),Identity=new(){ProjectId=id,Category=kind,Season=season,Episode=episode.Trim()},Season=season??1,Episode=episode.Trim(),Characters=[]};
        var path=Path.Combine(Root,"projects",id.ToString("N"),"documents",doc.Id.ToString("N")+".cgs.json");
        _documents.Save(path,doc,null);
        try{p.Documents.Add(Entry(doc,path,null));Write(list);}catch{File.Delete(path);throw;}
        return path;
    }
    public static void Validate(string title,ScriptCategory kind,int? season,string episode)
    {
        if(string.IsNullOrWhiteSpace(title)||title.Length>250||!Enum.IsDefined(kind)||season is <1 or >99||episode.Length>80)throw new InvalidDataException("Revisa título, tipo, temporada (opcional, 1–99) y episodio.");
    }
    static CatalogDocument Entry(ScriptProject d,string path,string? original)=>new(){DocumentId=d.Id,ProjectId=d.Identity!.ProjectId!.Value,Category=d.Identity.Category,Season=d.Identity.Season,Episode=d.Identity.Episode,Title=d.Title,Location=Path.GetFullPath(path),Original=original,SourceFormat=original==null?"Nativo":Path.GetExtension(original),Revision=d.Revision};
    public string Import(Guid id,ScriptProject source,string original,string title,ScriptCategory kind,int? season,string episode)
    {
        Validate(title,kind,season,episode);using var gate=Gate();var list=Read();var p=list.Single(x=>x.ProjectId==id);
        if(p.Documents.Any(d=>d.DocumentId==source.Id||d.Original!=null&&Path.GetFullPath(d.Original).Equals(Path.GetFullPath(original),StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Documento ya registrado. Ábrelo desde la biblioteca.");
        var doc=ProjectCodec.Clone(source);
        if(doc.Identity?.ProjectId is Guid prior&&prior!=id)throw new InvalidDataException("El documento pertenece a otro proyecto. Crea una copia independiente antes de incorporarlo.");
        doc.Title=title.Trim();doc.Identity=new(){ProjectId=id,Category=kind,Season=season,Episode=episode.Trim()};doc.Season=season??1;doc.Episode=episode.Trim();
        var path=Path.Combine(Root,"projects",id.ToString("N"),"documents",doc.Id.ToString("N")+".cgs.json");_documents.Save(path,doc,null);
        try{p.Documents.Add(Entry(doc,path,original));Write(list);}catch{File.Delete(path);throw;}return path;
    }
    public void Update(ScriptProject doc,string location)
    {
        if(doc.Identity?.ProjectId is not Guid id)return;
        using var gate=Gate();var list=Read();var p=list.SingleOrDefault(p=>p.ProjectId==id);if(p==null)return;
        var entry=p.Documents.SingleOrDefault(d=>d.DocumentId==doc.Id);if(entry==null)return;
        entry.Category=doc.Identity.Category;entry.Season=doc.Identity.Season;entry.Episode=doc.Identity.Episode;entry.Location=Path.GetFullPath(location);entry.Title=doc.Title;entry.Revision=doc.Revision;entry.Opened=DateTimeOffset.UtcNow;Write(list);
    }
    public void SetSyncState(Guid projectId,Guid documentId,string state)
    {
        using var gate=Gate();var list=Read();var entry=list.Single(p=>p.ProjectId==projectId).Documents.Single(d=>d.DocumentId==documentId);if(entry.SyncState==state)return;entry.SyncState=state;Write(list);
    }
    public void SaveCharacter(Guid id,Character character)
    {
        using var gate=Gate();var list=Read();var p=list.Single(p=>p.ProjectId==id);if(p.Characters.FirstOrDefault(c=>c.Id==character.Id)?.ReferenceImageBase64!=character.ReferenceImageBase64)p.CharacterImagesPending.Add(character.Id);p.Characters.RemoveAll(c=>c.Id==character.Id);p.Characters.Add(character);Write(list);
    }
    public void AcceptCharacterImage(Guid id,string character,string? image,long version){using var gate=Gate();var list=Read();var p=list.Single(p=>p.ProjectId==id);var c=p.Characters.FirstOrDefault(c=>c.Id==character);if(c!=null)c.ReferenceImageBase64=image;p.CharacterImageVersions[character]=version;p.CharacterImagesPending.Remove(character);Write(list);}
    public void AddMaterial(Guid id,string path)
    {
        if(!File.Exists(path))throw new FileNotFoundException("No se encontró el material.");using var gate=Gate();var list=Read();var p=list.Single(x=>x.ProjectId==id);
        if(p.Materials.Any(m=>m.Location.Equals(Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Material ya registrado.");p.Materials.Add(new(){Title=Path.GetFileName(path),Location=Path.GetFullPath(path)});Write(list);
    }
}
