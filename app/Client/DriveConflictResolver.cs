using CheatGuys.Script.Core;
namespace InfinityScript.Client;

public sealed record DriveConflictView(RemoteDocument Row,ScriptProject Local,string LocalRevision,ScriptProject Remote,byte[] RemoteWord);

// Android counterpart of the Windows «Resolver versiones» dialog: compares the local copy with
// the current Drive revision, backs up both, then either publishes this device's version over
// the compared revision or continues with Drive. Nothing is overwritten before the backup.
public sealed class DriveConflictResolver(StudioClient api,Func<ScriptProject,IReadOnlyList<Character>>? cast=null)
{
    const string Compare="Este guion se comparte en la sala del estudio. Compara las versiones por bloques para resolverlo.";
    // With shared-room state on the device, replacing Drive would leave the room (the authority) behind.
    public static bool NeedsComparison(string path)=>File.Exists(path+".live.json");
    public async Task<DriveConflictView> Inspect(string path,CancellationToken ct=default)
    {
        if(NeedsComparison(path))throw new IOException(Compare);
        var (local,revision)=new LocalDocumentRepository().Read(path);
        var project=local.Identity?.ProjectId??throw new IOException("El guion no pertenece a una producción del estudio.");
        var row=(await api.Documents(project.ToString(),ct)).SingleOrDefault(r=>r.Document_id==local.Id.ToString())
            ??throw new IOException("El capítulo ya no está en Drive del estudio.");
        var remote=await api.Download(row,ct);
        if(remote.Id!=local.Id||remote.Identity?.ProjectId!=project)throw new IOException("La identidad o huella de Drive no coincide.");
        return new(row,local,revision,remote,await api.DownloadWord(row,ct));
    }

    public async Task<RemoteDocument> Resolve(DocumentWorkspace workspace,string path,DriveConflictView view,bool keepLocal,string backupRoot,CancellationToken ct=default)
    {
        var account=api.Session?.User.Sub;
        if(account==null)throw new DriveHoldException(DriveHold.Session,"session","Inicia sesión de nuevo");
        PendingDriveQueue.RequireAuthor(path,account);
        var repository=new LocalDocumentRepository();
        if(repository.Read(path).Revision!=view.LocalRevision)throw new IOException("La copia local cambió durante la revisión. Vuelve a comparar.");
        var backup=Path.Combine(backupRoot,view.Local.Id.ToString(),DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(backup);
        File.Copy(path,Path.Combine(backup,"local.cgs.json"));
        await File.WriteAllTextAsync(Path.Combine(backup,"drive.cgs.json"),ProjectCodec.Encode(view.Remote),ct);
        await File.WriteAllBytesAsync(Path.Combine(backup,"drive.docx"),view.RemoteWord,ct);
        RemoteDocument confirmed;
        if(keepLocal)try{confirmed=await api.Publish(view.Local,view.Row.Hash,null,ct,null,cast?.Invoke(view.Local),account);}
        catch(StudioApiException ex)when(ex.Code is "workflow_protocol_required" or "workflow_shared_snapshot_required" or "shared_fingerprint_required"){throw new IOException(Compare,ex);}
        else{repository.Save(path,view.Remote,view.LocalRevision);confirmed=view.Row;}
        workspace.RememberRemote(view.Local.Id,confirmed);
        foreach(var sidecar in new[]{".pending",".conflict",".drive.json"})File.Delete(path+sidecar);
        PendingDriveQueue.Complete(path);
        return confirmed;
    }
}
