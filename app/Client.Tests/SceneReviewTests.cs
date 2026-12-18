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
        var change=JsonSerializer.Serialize(new{blockId="block",facts=new[]{"modified"},characters=new[]{"A","B"},
            before=new{scene="old",number="3A",sceneIndex=2,block=new{Kind="Dialogue",Mode="VoiceOver",CharacterId="A",Text="=\"uno\"\ndos"}},
            after=new{scene="new",number="12",sceneIndex=11,block=new{Kind="Dialogue",Mode="Phone",CharacterId="B",Text="+tres"}},source="milestones",suggestion="Grabar"});
        int part=0;
        var impact=await new SceneReviews(body=>{
            bool end=part++==1;
            return Task.FromResult(JsonSerializer.SerializeToElement(new{from=first.Id,to=second.Id,sources=new[]{first,second}.Select(r=>new{id=r.Id,fingerprint=r.Fingerprint}),
                changes=new[]{new{fragment=end?change[15..]:change[..15],last=end}},characters=new[]{"A","B"},next=end?null:"more"}));
        }).Impact(first,second);
        string ActorName(string key)=>key=="A"?"Alicia":"Betina";
        string Csv(string actor)=>System.Text.Encoding.UTF8.GetString(ProductionCsv.Impact(impact,ActorName,actor));
        check(part==2&&Csv("A")==Csv("B")&&Csv("A").Contains("'=\"\"uno\"\"\ndos")&&Csv("A").Contains("'+tres")&&
            Csv("A").Contains("Grabar")&&!Csv("C").Contains("Grabar"),"Impact CSV protects both sides and filters either actor");
        var csv=Csv("A");
        check(csv.Contains("\"3A\",\"Alicia\"")&&csv.Contains("\"12\",\"Betina\"")&&csv.Contains("Voz superpuesta")&&
            csv.Contains("Teléfono")&&csv.Contains("Comparación de revisiones")&&!csv.Contains("milestones")&&
            !csv.Contains("Evidencia")&&!csv.Contains("\"old\"")&&!csv.Contains("\"new\"")&&
            csv.EndsWith("\"block\",\"A\",\"B\"\r\n"),"Readable impact CSV keeps technical references last");
        var sample=impact.Changes.Single();
        var many=Enumerable.Range(0,101).Reverse().Select(i=>sample with{
            BlockId=$"fila-{i}",After=sample.After! with{Index=i}
        }).ToList();
        many.Add(sample with{BlockId="baja",After=null,Characters=["A"],Facts=["removed"]});
        var complete=new ImpactReport(first,second,many);
        var preview=complete.Preview(ActorName,"B");
        check(preview.Items.Count==100&&preview.Items[0].Contains("Bloque 1 · Betina")&&
            preview.Items[^1].Contains("Bloque 100 · Betina")&&preview.Items[0].Contains("Teléfono")&&
            preview.Summary.Contains("Se muestran 100 de 101 cambios. Exporta el CSV para verlos todos")&&
            complete.Preview(ActorName,"A").Items[0].StartsWith("Baja")&&complete.Preview(ActorName,"C").Items.Count==0,
            "Impact preview filters before limiting, orders removals and sorts blocks");
        check(System.Text.Encoding.UTF8.GetString(ProductionCsv.Impact(complete,ActorName,"B")).Contains("\"fila-100\""),
            "Filtered impact CSV includes changes beyond the preview");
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

        var restores=new List<JsonElement>();
        var restorer=new SceneReviews(body=>{
            var args=JsonSerializer.SerializeToElement(body);restores.Add(args);
            if(restores.Count==1)throw new IOException("Timeout");
            return Task.FromResult(JsonSerializer.SerializeToElement(new{status="accepted",fingerprint="after",backupMilestoneId=Guid.NewGuid(),restoredScenes=1}));
        });
        try{await restorer.Restore(board,first,[scene.Id.ToString()]);}catch(IOException){}
        var restored=await restorer.Restore(board,first,[scene.Id.ToString()]);
        var sent=restores.Last();
        check(sent.GetProperty("action").GetString()=="restore"&&sent.GetProperty("milestoneId").GetGuid()==first.Id&&
            sent.GetProperty("sceneIds")[0].GetString()==scene.Id.ToString()&&sent.GetProperty("expectedFingerprint").GetString()=="basis"&&
            sent.GetProperty("expectedWorkflowVersion").GetInt32()==4,"Scene restore sends the milestone, scenes and both concurrency bases");
        check(restores[0].GetProperty("requestId").GetGuid()==sent.GetProperty("requestId").GetGuid()&&restored is {Status:"accepted",RestoredScenes:1,Fingerprint:"after"},
            "A lost restore acknowledgement reuses the same request");
        await restorer.Restore(board,first,null);
        check(!restores.Last().TryGetProperty("sceneIds",out var none)||none.ValueKind==JsonValueKind.Null,"Full restore omits the scene list");

        var legacy=JsonSerializer.Deserialize<SceneNote>("{\"id\":\""+Guid.NewGuid()+"\",\"sceneId\":\""+scene.Id+"\",\"anchor\":\"1\",\"text\":\"t\",\"assignee\":\"Ana\",\"author\":\"Leo\",\"at\":1,\"status\":\"open\",\"version\":1}",new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        check(legacy.AssigneeSub==null&&legacy.Caption.Contains("Ana"),"A 1.10 note without an account still shows its free-text assignee");
        var ana=new StudioMember("sub-ana","Ana","commenter");
        await service.Add(board,scene.Id,null,"Revisar ritmo",ana);
        check(writes.Last().GetProperty("assigneeSub").GetString()=="sub-ana"&&writes.Last().GetProperty("assignee").GetString()=="Ana","Adding a note assigns a studio account by sub and name");
        await service.Add(board,scene.Id,null,"Sin dueño",(StudioMember?)null);
        check(!writes.Last().TryGetProperty("assigneeSub",out _),"A note without a responsible account omits the field, so readers allowed to comment can add it");
        check(ana.CanReview&&!(ana with{Role="reader"}).CanReview,"Readers are not offered as responsible");
        check(new AffectedScene(scene.Id,"A","1",null,[]).Restorable&&!new AffectedScene(scene.Id,"A",null,"1",[]).Restorable,"Only scenes present in the older revision can be restored one by one");
        check(new[]{"restore_scene_missing","review_assignee_invalid","milestone_missing"}.All(c=>WorkflowMessages.Describe(c)!=WorkflowMessages.Describe("other")),"Restore and assignment refusals explain themselves");
        await service.Update(board,legacy,false,ReviewAssignee.Keep);
        check(!writes.Last().TryGetProperty("assigneeSub",out _)&&writes.Last().GetProperty("status").GetString()=="resolved","Resolving keeps the current assignee by omitting assigneeSub");
        await service.Update(board,legacy,true,ReviewAssignee.Nobody);
        check(writes.Last().GetProperty("assigneeSub").ValueKind==JsonValueKind.Null&&writes.Last().GetProperty("assignee").GetString()=="","Clearing the assignee sends a null account");
        await service.Update(board,legacy,true,ReviewAssignee.To(ana));
        check(writes.Last().GetProperty("assigneeSub").GetString()=="sub-ana","Reassigning sends the new account");
        var mine=board with{Notes=[note with{AssigneeSub="sub-ana"},note with{Id=Guid.NewGuid(),AssigneeSub="sub-ana",Status="resolved"},note with{Id=Guid.NewGuid(),AssigneeSub="sub-leo"}]};
        check(mine.AssignedTo("sub-ana").Count()==1,"Assigned to me lists only my open notes");
        var docA=Guid.NewGuid();var docB=Guid.NewGuid();
        var page=JsonSerializer.Deserialize<AssignmentPage>(JsonSerializer.Serialize(new{items=new[]{new{documentId=docA,noteId=Guid.NewGuid(),anchor="1",text="a",status="open",updatedAt=1L},new{documentId=docA,noteId=Guid.NewGuid(),anchor="2",text="b",status="open",updatedAt=2L}},byDocument=new Dictionary<string,int>{[docA.ToString()]=2}}),new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        check(page.Count(docA)==2&&page.Count(docB)==0&&page.Items.Count==2,"Assignment inbox counts open notes per episode");
        check(page.Label("Revisión",docA)=="Revisión · 2 asignadas a ti"&&page.Label("Revisión",docB)=="Revisión"&&AssignmentPage.Decorate("Final",1)=="Final · 1 asignada a ti","Episode rows show how many open notes are assigned to me");
    }
}
