using CheatGuys.Script.Core;

namespace InfinityScript.Client;

// Workspace drafts and downloaded copies are independent. Never open a cached
// copy over a draft just to find out whether a publication exists.
public sealed class SyncInventory
{
    public sealed record Row(Guid Key,string Title,bool Working,SyncDiagnostics State);
    sealed record Draft(string Path,string Title,RemoteDocument? Receipt,PendingDriveJob? Job);
    readonly Dictionary<(Guid Project,Guid Document),Draft> drafts=[];
    public bool NeedsRecovery {get;private set;}

    public SyncInventory(DocumentWorkspace workspace,string owner)
    {
        foreach(var path in workspace.DocumentPaths()){
            try{
                var job=PendingDriveQueue.Read(path);
                if(job?.Owner!=null&&job.Owner!=owner)continue;
                var name=Path.GetFileName(path);
                if(name.Length<=9||!Guid.TryParse(name[..^9],out var key))continue;
                var receipt=workspace.Remote(key);
                var active=workspace.Document?.Id==key?workspace.Document:null;
                if(receipt==null&&active==null&&!File.Exists(path+".pending")&&!File.Exists(path+".conflict"))continue;
                var doc=active??(receipt==null?workspace.Read(key):null);
                var project=doc?.Identity?.ProjectId??(Guid.TryParse(receipt?.Project_id,out var id)?id:Guid.Empty);
                if(project==Guid.Empty)continue;
                if(doc!=null&&doc.Id!=key||job!=null&&(job.DocumentId!=key||job.ProjectId!=project)||
                    receipt!=null&&(receipt.Document_id!=key.ToString()||receipt.Project_id!=project.ToString())){
                    NeedsRecovery=true;
                    continue;
                }
                drafts[(project,key)]=new(path,doc?.Title??receipt!.Title,receipt,job);
            }catch(Exception ex)when(ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException){
                NeedsRecovery=true;
            }
        }
    }

    public IEnumerable<Row> Rows(Guid project,ProductionLibraryCache library,ProductionLibraryCache.Inventory? inventory,
        Guid? current,bool dirty,StudioSync studio,DriveSaveState? drive)
    {
        var remote=new Dictionary<Guid,RemoteDocument>();
        foreach(var row in inventory?.Documents??[]){
            if(row.Project_id==project.ToString()&&Guid.TryParse(row.Document_id,out var key))remote.TryAdd(key,row);
        }
        var local=drafts.Keys.Where(k=>k.Project==project).Select(k=>k.Document);
        foreach(var key in local.Union(remote.Keys)){
            var draft=drafts.GetValueOrDefault((project,key));
            var active=draft!=null&&current==key;
            var receipt=remote.GetValueOrDefault(key);
            if(draft?.Receipt is {} previous&&previous.Updated_at>=(receipt?.Updated_at??0))receipt=previous;
            var path=draft?.Path??library.FileFor(project,key);
            var state=SyncDiagnostics.Inspect(path,active&&dirty,active?studio:StudioSync.Unknown,active?drive:null,
                receipt?.Cgs_id,receipt?.Word_id,receipt?.Updated_at??0,draft?.Job);
            yield return new(key,draft?.Title??receipt?.Title??"Sin título",draft!=null,state);
        }
    }
}
