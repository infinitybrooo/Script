using System.IO;
using System.Net.Http;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

internal sealed partial class StudioAccount
{
    string CharacterCatalogPath(Guid id)=>$"v1/projects/{id}/catalog/characters";
    internal Task<ProjectCharacterPage> ListProjectCharacters(Guid id,string? cursor,CancellationToken token,bool includeArchived=false)=>
        Request<ProjectCharacterPage>(HttpMethod.Get,CharacterCatalogPath(id)+"?status="+(includeArchived?"all":"active")+(cursor==null?"":"&after="+Uri.EscapeDataString(cursor)),null,token);
    internal Task<ProjectCharacter> ReadProjectCharacter(Guid id,string character,CancellationToken token)=>
        Request<ProjectCharacter>(HttpMethod.Get,CharacterCatalogPath(id)+"?id="+Uri.EscapeDataString(character),null,token);
    internal Task<JsonElement> RecoverProjectCharacters(Guid project,Guid document,string hash,IReadOnlyList<string> ids,
        bool apply,CancellationToken token)=>Request<JsonElement>(HttpMethod.Post,CharacterCatalogPath(project)+"/recovery",
        new {documentId=document,expectedHash=hash,characterIds=ids,apply},token);
    internal async Task<ProjectCharacter> WriteProjectCharacter(Guid id,ProjectCharacterDraft draft,CancellationToken token)
    {
        var profile=JsonSerializer.SerializeToElement(draft.Profile,ProjectCodec.Options);
        return await Request<ProjectCharacter>(HttpMethod.Put,CharacterCatalogPath(id),new {profile,expectedRevision=draft.ExpectedRevision},token);
    }
}

public partial class MainWindow
{
    async Task RunStudioCastRecovery(string mode,string planPath,string receiptPath)
    {
        try{
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            using var plan=JsonDocument.Parse(await File.ReadAllTextAsync(planPath,timeout.Token));
            var project=plan.RootElement.GetProperty("projectId").GetGuid();
            var account=NativeAccount;
            if((await account.Current(timeout.Token))?.Role!="administrator")throw new IOException("Hace falta una sesión administrativa vigente de Infinity Script.");
            var expected=plan.RootElement.GetProperty("manifests").EnumerateArray()
                .ToDictionary(r=>r.GetProperty("documentId").GetGuid(),r=>r.GetProperty("hash").GetString());
            async Task<int> CheckManifest(){
                var rows=await account.ApiDocuments(project,timeout.Token);
                if(rows.Count!=expected.Count||rows.Any(r=>!Guid.TryParse(r.Document_id,out var id)||
                    !expected.TryGetValue(id,out var hash)||r.Hash!=hash||string.IsNullOrEmpty(r.Word_id)))
                    throw new IOException("El inventario publicado difiere del manifiesto verificado.");
                return rows.Count;
            }
            var count=await CheckManifest();
            var results=new List<JsonElement>();
            object? synchronization=null;
            if(mode=="sync"){
                _studioCatalog=new StudioCatalog(Path.Combine(Path.GetTempPath(),"InfinityScript-verified-catalog-"+Guid.NewGuid().ToString("N")));
                await ReconcileApiProduction(project,wait:true);
                var downloaded=Catalog.Project(project);
                var hashes=downloaded.Documents.All(d=>expected.TryGetValue(d.DocumentId,out var value)&&
                    CgsHash(d.Location)==value&&File.Exists(d.Location[..^9]+".docx"));
                var allowed=downloaded.Characters.Select(c=>c.Id).ToHashSet();
                var dialogues=downloaded.Documents.SelectMany(d=>ProjectStore.Read(d.Location).Scenes).SelectMany(s=>s.Blocks)
                    .Where(b=>b.Kind==BlockKind.Dialogue).ToList();
                if(downloaded.Documents.Count!=count||!hashes||dialogues.Any(b=>b.CharacterId==null||!allowed.Contains(b.CharacterId)))
                    throw new IOException("Las descargas en la biblioteca nueva no coinciden con el inventario y los vínculos esperados.");
                synchronization=new{scripts=downloaded.Documents.Count,profiles=allowed.Count,linkedDialogues=dialogues.Count,pending=downloaded.RemoteDownloadsPending};
            }
            if(mode is "preview" or "apply"){
                var calls=plan.RootElement.GetProperty("previewCalls").EnumerateArray().Select(r=>(
                    Document:r.GetProperty("documentId").GetGuid(),Hash:r.GetProperty("expectedHash").GetString()!,
                    Ids:r.GetProperty("characterIds").EnumerateArray().Select(i=>i.GetString()!).ToArray())).ToList();
                foreach(var call in calls){
                    if(!expected.TryGetValue(call.Document,out var hash)||hash!=call.Hash)throw new IOException("Una fuente está fuera del manifiesto.");
                    results.Add(await account.RecoverProjectCharacters(project,call.Document,call.Hash,call.Ids,false,timeout.Token));
                }
                if(mode=="apply"){
                    if(results.SelectMany(r=>r.GetProperty("items").EnumerateArray()).Any(r=>r.GetProperty("state").GetString() is "different_revision" or "archived"))
                        throw new IOException("Hay fichas compartidas distintas. Las revisiones vigentes se conservan.");
                    results.Clear();
                    foreach(var call in calls)
                        results.Add(await account.RecoverProjectCharacters(project,call.Document,call.Hash,call.Ids,true,timeout.Token));
                }
                await CheckManifest();
            }
            var shared=new List<ProjectCharacterSummary>();string? after=null;
            if(mode!="inventory")do{
                var page=await account.ListProjectCharacters(project,after,timeout.Token);
                shared.AddRange(page.Items);after=page.Next;
            }while(after!=null);
            LocalStateFile.Write(receiptPath,new {ok=true,mode,projectId=project,documents=count,shared=shared.Select(c=>new {c.Id,c.Revision}),synchronization,results});
        }catch(Exception ex){LocalStateFile.Write(receiptPath,new {ok=false,mode,error=ex.Message});}
    }

    async Task<bool> PullProjectCharacters(StudioAccount account,Guid project,CancellationToken token)
    {
        var owner=_profile?.Sub;
        return await ProjectCastSync.Pull(Catalog,project,after=>account.ListProjectCharacters(project,after,token,includeArchived:true),
            id=>account.ReadProjectCharacter(project,id,token),()=>owner==_profile?.Sub);
    }

    ProjectCharacter SaveStudioCharacter(Guid project,Character profile,long basis)
    {
        var account=_apiAccountOverride??_identityAccount;var owner=_profile?.Sub;
        var saved=SourceProgressWindow.Run(this,token=>ProjectCastSync.Save(Catalog,project,profile,basis,
            draft=>account.WriteProjectCharacter(project,draft,token),()=>owner==_profile?.Sub),
            "Guardando ficha en el catálogo de la producción…");
        if(HomeSurface.Content is StudioLibraryView home)home.RefreshCovers();
        return saved;
    }
}
