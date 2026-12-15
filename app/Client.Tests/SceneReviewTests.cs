using System.Text.Json;
using CheatGuys.Script.Core;
using InfinityScript.Client;

static class SceneReviewTests
{
    public static async Task Run(Action<bool,string> check)
    {
        var doc=DocumentWorkspace.New("Ensayo",[]);
        var scene=doc.Scenes[0];var block=scene.Blocks[0];
        var note=new SceneNote(Guid.NewGuid(),scene.Id,block.Id,scene.Id,"1 · Ensayo","Texto","Ana","Leo",100,"open",2);
        check(note.Locate(doc)==0,"Scene note resolves its stable block ID");
        scene.Blocks.RemoveAt(0);
        check(note.Locate(doc)<0,"Deleted block cannot redirect to a different block in the scene");
        var other=new Scene{Blocks=[block]};doc.Scenes.Add(other);
        check((note with{CurrentSceneId=other.Id}).Locate(doc)==1,"Moved block points to its new scene");
        check((note with{CurrentSceneId=null}).Reference.Contains("histórica"),"Retired anchor retains its historical label");

        var first=new NamedRevision(Guid.NewGuid(),"A","Leo",100,"a");
        var second=new NamedRevision(Guid.NewGuid(),"B","Ana",200,"b");
        var writes=new List<JsonElement>();
        var service=new SceneReviews(body=>{
            var args=JsonSerializer.SerializeToElement(body);
            var offset=args.TryGetProperty("offset",out var o)?o.GetInt32():0;
            switch(args.GetProperty("action").GetString()){
                case "list":
                    return Task.FromResult(JsonSerializer.SerializeToElement(new{
                        fingerprint="basis",workflowVersion=4,canName=true,canComment=true,
                        revisions=new[]{offset==0?second:first},notes=offset==0?new[]{note}:Array.Empty<SceneNote>(),
                        next=offset==0?(int?)40:null}));
                case "compare":
                    return Task.FromResult(JsonSerializer.SerializeToElement(new{
                        changes=new[]{new AffectedScene(offset==0?scene.Id:other.Id,"Ensayo","1","2",["Texto","Numeración"])},
                        next=offset==0?(int?)40:null}));
                default:
                    writes.Add(args);
                    if(writes.Count==1)throw new IOException("Timeout");
                    return Task.FromResult(JsonSerializer.SerializeToElement(new{id=Guid.NewGuid()}));
            }
        });
        var board=await service.Read();
        check(board.Summary=="2 revisiones · 1 pendiente"&&board.Revisions[1].Id==first.Id,"Board loads all pages and counts open notes");
        var report=await service.Compare(first,second);
        check(report.Changes.Count==2&&report.Describe(true).Contains(other.Id.ToString())&&!report.Describe().Contains(other.Id.ToString()),"Export keeps scene IDs across pages without cluttering the reader");
        try{await service.Name(board,"Corte");}catch(IOException){}
        await service.Name(board,"Corte");
        check(writes[0].GetProperty("requestId").GetGuid()==writes[1].GetProperty("requestId").GetGuid(),"A lost acknowledgement reuses the same milestone request");
        await service.Update(board,note,false,note.Assignee);
        var update=writes.Last();
        check(update.GetProperty("expectedWorkflowVersion").GetInt32()==4&&update.GetProperty("expectedVersion").GetInt32()==2&&
            update.GetProperty("status").GetString()=="resolved"&&update.GetProperty("expectedFingerprint").GetString()=="basis",
            "Note resolution carries both concurrency bases and workflow version");
        await service.Add(board,other.Id,block.Id,"Revisar","Ana");
        check(writes.Last().GetProperty("blockId").GetGuid()==block.Id,"Native add sends the selected anchor");
    }
}
