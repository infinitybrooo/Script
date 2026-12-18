using System.Text.Json;

namespace CheatGuys.Script.Core;

public sealed record NamedRevision(Guid Id,string Name,string Author,long At,string Fingerprint)
{
    public override string ToString()=>$"{Name} · {Author} · {DateTimeOffset.FromUnixTimeMilliseconds(At).LocalDateTime:dd/MM/yyyy HH:mm:ss}";
}
public sealed record SceneNote(Guid Id,Guid SceneId,Guid? BlockId,Guid? CurrentSceneId,string Anchor,
    string Text,string Assignee,string Author,long At,string Status,int Version,string? AssigneeSub=null)
{
    public bool Open=>Status=="open";
    public string Caption=>(Open?"Pendiente":"Resuelta")+" · "+(Assignee.Length==0?"Sin asignar":Assignee);
    public string Reference=>Anchor+(CurrentSceneId==null?" · Referencia histórica":CurrentSceneId!=SceneId?" · Bloque trasladado":"");
    public int Locate(ScriptProject doc)=>CurrentSceneId==null?-1:doc.Scenes.FindIndex(s=>s.Id==CurrentSceneId&&
        (BlockId==null||s.Blocks.Any(b=>b.Id==BlockId)));
}
public sealed record AffectedScene(Guid SceneId,string Heading,string? Before,string? After,string[] Changes)
{
    public bool Restorable=>Before!=null;
    public override string ToString()=>$"{Before??"—"} → {After??"—"} · {Heading} · {string.Join(", ",Changes)}";
}
public sealed record ReviewBoard(string Fingerprint,long? WorkflowVersion,bool CanName,bool CanComment,
    List<NamedRevision> Revisions,List<SceneNote> Notes,int? Next)
{
    public IEnumerable<SceneNote> AssignedTo(string sub)=>Notes.Where(n=>n.Open&&n.AssigneeSub==sub);
    public int Pending=>Notes.Count(n=>n.Open);
    public string Summary=>(Revisions.Count==1?"1 revisión":$"{Revisions.Count} revisiones")+" · "+
        (Pending==1?"1 pendiente":$"{Pending} pendientes");
    public IEnumerable<SceneNote> Inbox(ScriptProject doc){
        var order=doc.Scenes.Select((s,i)=>(s.Id,i)).ToDictionary(s=>s.Id,s=>s.i);
        return Notes.OrderByDescending(n=>n.Open).ThenBy(n=>order.GetValueOrDefault(n.CurrentSceneId??n.SceneId,int.MaxValue));
    }
}

public sealed record SceneComparison(NamedRevision From,NamedRevision To,List<AffectedScene> Changes)
{
    public string Describe(bool export=false){
        var header=$"De {From}\nA {To}\nEscenas afectadas · {Changes.Count}\n\n";
        return header+string.Join("\n",Changes.Select(c=>c.ToString()+(export?" · "+c.SceneId:"")));
    }
}

public sealed record RestoreResult(string Status,string Fingerprint,Guid BackupMilestoneId,int RestoredScenes);

public sealed class SceneReviews(Func<object,Task<JsonElement>> send)
{
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    sealed record Comparison(List<AffectedScene> Changes,int? Next);
    string? lastCommand;
    Guid request;
    public async Task<ReviewBoard> Read()
    {
        ReviewBoard? result=null;
        int offset=0;
        while(true){
            var page=(await send(new{action="list",offset})).Deserialize<ReviewBoard>(Json)??throw new InvalidDataException();
            if(result==null)result=page;
            else{
                if(page.Fingerprint!=result.Fingerprint||page.WorkflowVersion!=result.WorkflowVersion||
                   page.CanName!=result.CanName||page.CanComment!=result.CanComment||
                   page.Notes.Any(n=>result.Notes.Any(old=>old.Id==n.Id))||
                   page.Revisions.Any(r=>result.Revisions.Any(old=>old.Id==r.Id)))
                    throw new IOException("La bandeja cambió. Actualiza antes de continuar.");
                result.Notes.AddRange(page.Notes);
                result.Revisions.AddRange(page.Revisions);
            }
            if(page.Next==null)return result with{Next=null};
            if(page.Next<=offset)throw new InvalidDataException();
            offset=page.Next.Value;
        }
    }
    public async Task<ImpactReport> Impact(NamedRevision from,NamedRevision to)
    {
        if(from.Id==to.Id)throw new IOException("Elige dos revisiones distintas.");
        var changes=new List<ImpactChange>();
        var seen=new HashSet<string>();
        var buffer=new System.Text.StringBuilder();
        string? cursor=null;
        do{
            var page=await send(new{action="impact",from=from.Id,to=to.Id,cursor});
            var sources=page.GetProperty("sources").EnumerateArray().ToArray();
            if(page.GetProperty("from").GetGuid()!=from.Id||page.GetProperty("to").GetGuid()!=to.Id||
                sources.Length!=2||!Matches(sources[0],from)||!Matches(sources[1],to))
                throw new IOException("Las revisiones cambiaron. Vuelve a comparar.");
            foreach(var row in page.GetProperty("changes").EnumerateArray()){
                if(row.TryGetProperty("fragment",out var fragment)){
                    buffer.Append(fragment.GetString());
                    if(!row.GetProperty("last").GetBoolean())continue;
                    changes.Add(JsonSerializer.Deserialize<ImpactChange>(buffer.ToString(),Json)!);
                    buffer.Clear();
                }else{
                    if(buffer.Length>0)throw new InvalidDataException();
                    changes.Add(row.Deserialize<ImpactChange>(Json)!);
                }
            }
            cursor=page.GetProperty("next").GetString();
            if(cursor!=null&&!seen.Add(cursor))throw new IOException("El informe no avanzó.");
        }while(cursor!=null);
        if(buffer.Length>0)throw new IOException("Informe incompleto.");
        return new(from,to,changes);

        static bool Matches(JsonElement source,NamedRevision revision)=>
            source.GetProperty("id").GetGuid()==revision.Id&&source.GetProperty("fingerprint").GetString()==revision.Fingerprint;
    }

    public async Task<SceneComparison> Compare(NamedRevision from,NamedRevision to)
    {
        if(from.Id==to.Id)throw new IOException("Elige dos revisiones distintas.");
        var changes=new List<AffectedScene>();
        int offset=0;
        while(true){
            var page=(await send(new{action="compare",from=from.Id,to=to.Id,offset})).Deserialize<Comparison>(Json)??throw new InvalidDataException();
            changes.AddRange(page.Changes);
            if(page.Next==null)break;
            if(page.Next<=offset)throw new InvalidDataException();
            offset=page.Next.Value;
        }
        return new(from,to,changes);
    }
    Task Change(ReviewBoard board,Dictionary<string,object?> fields)=>Change(board,fields,
        result=>result.TryGetProperty("id",out var id)&&id.TryGetGuid(out _));
    async Task<JsonElement> Change(ReviewBoard board,Dictionary<string,object?> fields,Func<JsonElement,bool> confirmed)
    {
        fields["expectedFingerprint"]=board.Fingerprint;
        fields["expectedWorkflowVersion"]=board.WorkflowVersion;
        var command=JsonSerializer.Serialize(fields);
        if(command!=lastCommand){request=Guid.NewGuid();lastCommand=command;}
        fields["requestId"]=request;
        var result=await send(fields);
        if(!confirmed(result))throw new IOException("Falta la confirmación del estudio.");
        lastCommand=null;
        return result;
    }
    // Restores a named revision (whole or chosen scenes) as a new shared revision; the studio saves a milestone first.
    public async Task<RestoreResult> Restore(ReviewBoard board,NamedRevision milestone,IReadOnlyList<string>? sceneIds)
    {
        var fields=new Dictionary<string,object?>{["action"]="restore",["milestoneId"]=milestone.Id};
        if(sceneIds is {Count:>0})fields["sceneIds"]=sceneIds;
        var result=await Change(board,fields,r=>r.TryGetProperty("status",out var s)&&s.GetString() is "accepted" or "duplicate");
        return result.Deserialize<RestoreResult>(Json)??throw new InvalidDataException();
    }
    public Task Name(ReviewBoard board,string name)=>Change(board,new(){["action"]="name",["name"]=name.Trim()});
    public Task Add(ReviewBoard board,Guid scene,Guid? block,string text,string assignee)=>Change(board,new(){
        ["action"]="add",["sceneId"]=scene,["blockId"]=block,["text"]=text.Trim(),["assignee"]=assignee.Trim()});
    public Task Add(ReviewBoard board,Guid scene,Guid? block,string text,StudioMember? assignee)
    {
        var fields=new Dictionary<string,object?>{["action"]="add",["sceneId"]=scene,["blockId"]=block,["text"]=text.Trim(),["assignee"]=assignee?.Name??""};
        if(assignee!=null)fields["assigneeSub"]=assignee.Sub;
        return Change(board,fields);
    }
    public Task Update(ReviewBoard board,SceneNote note,bool open,ReviewAssignee assignee)
    {
        var fields=new Dictionary<string,object?>{["action"]="update",["noteId"]=note.Id,["expectedVersion"]=note.Version,["status"]=open?"open":"resolved"};
        // Omitting assigneeSub keeps the current responsible (including 1.10 free-text names); null clears it.
        if(!assignee.Unchanged){fields["assignee"]=assignee.Member?.Name??"";fields["assigneeSub"]=assignee.Member?.Sub;}
        return Change(board,fields);
    }
    public Task Update(ReviewBoard board,SceneNote note,bool open,string assignee)=>Change(board,new(){
        ["action"]="update",["noteId"]=note.Id,["expectedVersion"]=note.Version,["status"]=open?"open":"resolved",["assignee"]=assignee.Trim()});
}
