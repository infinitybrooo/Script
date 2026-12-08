using System.Text.Json;
using CheatGuys.Script.Core;
using InfinityScript.Client;
static class WorkflowTests
{
 public static async Task Run(string root,Action<bool,string> check)
 {
  var options=new JsonSerializerOptions{PropertyNameCaseInsensitive=true};
  var state=JsonSerializer.Deserialize<WorkflowSnapshot>("""{"managed":true,"workflow":{"stage":"draft","version":1,"editors":[]},"revision":7,"hash":"abc","capabilities":{"read":true,"edit":true,"comment":true,"request":true,"admin":false},"effectiveRole":"editor"}""",options)!;
  check(state.Capabilities.RequestChange&&!state.Capabilities.Administer&&state.Version==1,"Workflow API maps request/admin capability names and stable stage version");
  var doc=DocumentWorkspace.New("Workflow recovery",[]);var shared=ProjectCodec.Clone(doc);
  object Snapshot(int version,string stage)=>new{type="snapshot",workflow=new{stage,version,editors=Array.Empty<string>()},workflowRevision=7,values=SharedScript.Elements(shared).ToDictionary(e=>e.Key,e=>new{value=e.Value,revision=7}),history=Array.Empty<object>()};
  var path=Path.Combine(root,"workflow-recovery.live.json");
  using(var link=new LiveSession(path)){
   link.ConfigureWorkflow(state,"editor","writer");await link.Accept(JsonSerializer.SerializeToElement(Snapshot(1,"draft")),doc,false);
   doc.Scenes[0].Blocks[0].Text="Offline proposal retained";link.Capture(doc);
  }
  using(var otherOwner=new LiveSession(path)){otherOwner.ConfigureWorkflow(state,"editor","other-writer");check(otherOwner.Pending&&otherOwner.Rejection!=null,"A different account cannot automatically submit the saved owner's proposal");}
  using(var restored=new LiveSession(path)){
   restored.ConfigureWorkflow(state with{Workflow=new("draft",2,[])},"editor","writer");
   await restored.Accept(JsonSerializer.SerializeToElement(Snapshot(2,"draft")),doc,true);
   check(restored.Pending&&restored.Rejection!=null&&!restored.Conflict&&doc.Scenes[0].Blocks[0].Text=="Offline proposal retained","Reconnect preserves old-version offline proposal and classifies workflow change separately from text conflict");
   using var saved=JsonDocument.Parse(File.ReadAllText(path));check(saved.RootElement.GetProperty("proposalWorkflowVersion").GetInt64()==1,"Reconnect never silently upgrades the proposal's captured workflow version");
   restored.RetryLocal(doc,restored.Review(doc));check(restored.Rejection==null&&restored.Pending,"Explicit review can rebase a proposal when current permissions allow editing");
   var encoded=ProjectCodec.Encode(doc);var update=await restored.Accept(JsonSerializer.SerializeToElement(new{type="workflow",workflow=new{stage="final",version=3,editors=Array.Empty<string>()},workflowRevision=7}),doc,true);
   check(update==null&&ProjectCodec.Encode(doc)==encoded&&!restored.Workflow!.Capabilities.Edit&&restored.Rejection!=null,"Live Final notification changes access without rebuilding or replacing local text");
   try{restored.RetryLocal(doc,restored.Review(doc));throw new Exception("Final retry was permitted");}catch(IOException){check(restored.Pending,"Read-only Final keeps the proposal and denies reviewed retry");}
   try{await restored.Comment("change","comment","Forbidden");throw new Exception("Final comment was permitted");}catch(IOException){check(true,"Final comment is blocked before sending and the editor retains its text");}
   var taken=await restored.TakeRemote(doc,restored.Review(doc));check(!restored.Pending&&taken.Scenes[0].Blocks[0].Text==shared.Scenes[0].Blocks[0].Text,"Explicitly taking the shared version clears the proposal state");
  }
  var disconnectedDoc=ProjectCodec.Clone(doc);disconnectedDoc.Scenes[0].Blocks[0].Text="Typed before a live link existed";
  using(var disconnected=new LiveSession(Path.Combine(root,"workflow-no-link.live.json"))){disconnected.ConfigureWorkflow(state,"editor","writer");await disconnected.Accept(JsonSerializer.SerializeToElement(Snapshot(2,"draft")),disconnectedDoc,true);check(disconnected.Rejection!=null&&disconnected.Pending,"Offline edits made before creating a live link require review of their unknown workflow basis");}
  var bootPath=Path.Combine(root,"workflow-bootstrap.live.json");using(var boot=new LiveSession(bootPath)){
   boot.ConfigureWorkflow(state,"editor","writer");var fetched=false;boot.Bootstrap=()=>{fetched=true;return Task.FromResult(ProjectCodec.Clone(shared));};
   try{await boot.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",workflow=new{stage="draft",version=1,editors=Array.Empty<string>()},workflowRevision=0,values=new{},history=Array.Empty<object>()}),disconnectedDoc,true);}catch(Exception ex)when(ex is System.Net.WebSockets.WebSocketException or InvalidOperationException){}
   check(fetched&&disconnectedDoc.Scenes[0].Blocks[0].Text=="Typed before a live link existed","An empty managed room loads the official revision without using or replacing the offline proposal");
   using var persisted=JsonDocument.Parse(File.ReadAllText(bootPath));check(persisted.RootElement.GetProperty("proposalCaptured").GetBoolean()&&persisted.RootElement.GetProperty("proposalWorkflowVersion").ValueKind==JsonValueKind.Null,"Managed-room initialization cannot grant a fresh workflow basis to an unknown offline proposal");
  }
  var deliveredBytes=System.Text.Encoding.UTF8.GetBytes("Verified production delivery");var assetHash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(deliveredBytes)).ToLowerInvariant();var delivery=new ProductionDelivery("delivery-receipt",1,state.Revision,state.Hash!,"fingerprint","production-clean-v1","infinity-export-1",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),"admin",new(){["pdf"]=new("drive-file",assetHash)});delivery.Verify("pdf",deliveredBytes);
  check(delivery.Matches(state with{Workflow=new("final",1,[])})&&!delivery.Matches(state),"A receipt is official only for the exact Final stage, workflow version and content revision");
  try{delivery.Verify("pdf",System.Text.Encoding.UTF8.GetBytes("Tampered download"));throw new Exception("Tampered delivery accepted");}catch(IOException){check(true,"A tampered full download cannot be saved as a verified production delivery");}
  var officialApi=new StudioClient(new ResponseHandler(_=>new(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(deliveredBytes)})){Session=new(new string('f',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new("me","Author","reader"))};
  var actualBytes=await officialApi.DownloadDelivery(Guid.NewGuid().ToString(),doc.Id.ToString(),delivery,"pdf");check(actualBytes.SequenceEqual(deliveredBytes),"Authorized reader retrieves a complete delivery and verifies its receipt hash before saving");
  var cache=Path.Combine(root,"workflow-owner.json");var project=Guid.NewGuid();WorkflowCache.Save(cache,"owner-a",project,doc.Id,state);
  check(WorkflowCache.Read(cache,"owner-a",project,doc.Id)?.Capabilities.Edit==true&&WorkflowCache.Read(cache,"owner-b",project,doc.Id)==null&&WorkflowCache.Read(cache,"owner-a",Guid.NewGuid(),doc.Id)==null,"Cached editing permission is bound to account, project and document");
  var legacyPath=Path.Combine(root,"workflow-legacy.live.json");File.WriteAllText(legacyPath,JsonSerializer.Serialize(new{known=new{},bases=new Dictionary<string,int>{{"metadata",0}},comments=new{}}));
  using var legacy=new LiveSession(legacyPath);legacy.ConfigureWorkflow(state,"editor","writer");await legacy.Accept(JsonSerializer.SerializeToElement(Snapshot(1,"draft")),doc,true);
  check(legacy.Rejection!=null&&legacy.Pending,"Pending proposals from an older client require review instead of acquiring the new stage version");
 }
}
