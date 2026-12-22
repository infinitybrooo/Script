using System.Security.Cryptography;
using CheatGuys.Script.Core;

namespace InfinityScript.Client;

public sealed class ProductionLibraryCache(string root)
{
    public sealed record Inventory(List<RemoteDocument> Documents,bool DownloadsPending);
    sealed record Receipt(string RemoteHash,string LocalHash,bool HasWord);

    string Folder(Guid project)=>Path.Combine(root,project.ToString());
    internal string FileFor(Guid project,Guid document)=>Path.Combine(Folder(project),document+".cgs.json");
    string Index(Guid project)=>Path.Combine(Folder(project),"inventory.json");
    public Inventory? Read(Guid project)=>LocalStateFile.Read<Inventory>(Index(project));
    static string FileHash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    // La huella guardada al descargar basta para saber que la copia sigue intacta; ReadDocument la valida entera al abrirla.
    // En el mismo proceso, un archivo sin cambios de tamaño ni fecha no se vuelve a leer.
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string,(long Size,DateTime Written,string Hash)> intact=new(StringComparer.Ordinal);
    static bool Intact(string path,Receipt? receipt,RemoteDocument row)
    {
        var file=new FileInfo(path);
        if(receipt?.RemoteHash!=row.Hash||!file.Exists)return false;
        var now=(file.Length,file.LastWriteTimeUtc,receipt.LocalHash);
        if(intact.TryGetValue(path,out var seen)&&seen==now)return true;
        if(FileHash(path)!=receipt.LocalHash)return false;
        intact[path]=now;return true;
    }

    public ScriptProject? ReadDocument(RemoteDocument row)
    {
        if(!Guid.TryParse(row.Project_id,out var project)||!Guid.TryParse(row.Document_id,out var document))return null;
        var path=FileFor(project,document);
        var receipt=LocalStateFile.Read<Receipt>(path+".receipt.json");
        if(receipt?.RemoteHash!=row.Hash||!File.Exists(path)||FileHash(path)!=receipt.LocalHash)return null;
        var found=ProjectStore.Read(path);
        return found.Id==document&&found.Identity?.ProjectId==project?found:null;
    }

    public async Task<Inventory> Refresh(Guid project,StudioClient api,CancellationToken token)
    {
        var owner=api.Session;
        void CheckSession(){if(!ReferenceEquals(api.Session,owner))throw new OperationCanceledException("La cuenta cambió durante la descarga.");}
        var rows=await api.Documents(project.ToString(),token);
        CheckSession();
        if(rows.Any(r=>r.Project_id!=project.ToString()||!Guid.TryParse(r.Document_id,out _)))throw new IOException("Identidad remota inválida.");
        var prior=Read(project);
        if(prior==null||!prior.Documents.SequenceEqual(rows))LocalStateFile.Write(Index(project),new Inventory(rows,true));
        var pending=false;
        foreach(var row in rows){
            token.ThrowIfCancellationRequested();
            CheckSession();
            try{
                var id=Guid.Parse(row.Document_id);
                var path=FileFor(project,id);
                var word=path[..^9]+".docx";
                var receipt=LocalStateFile.Read<Receipt>(path+".receipt.json");
                if(Intact(path,receipt,row)&&(row.Word_id==null||receipt?.HasWord==true&&File.Exists(word)))continue;
                var editable=await api.Download(row,token);
                var wordBytes=row.Word_id!=null?await api.DownloadWord(row,token):null;
                CheckSession();
                ProjectStore.Save(path,editable);
                if(wordBytes!=null){
                    var temp=word+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{File.WriteAllBytes(temp,wordBytes);File.Move(temp,word,true);}
                    finally{if(File.Exists(temp))File.Delete(temp);}
                }
                LocalStateFile.Write(path+".receipt.json",new Receipt(row.Hash,FileHash(path),wordBytes!=null));
            }catch(StudioApiException ex)when(ex.Status is 401 or 403){throw;}
            catch(Exception ex)when(ex is IOException or HttpRequestException or InvalidDataException or System.Text.Json.JsonException){pending=true;}
        }
        var result=new Inventory(rows,pending);
        CheckSession();
        if(prior==null||prior.DownloadsPending!=pending||!prior.Documents.SequenceEqual(rows))LocalStateFile.Write(Index(project),result);
        return result;
    }
}
