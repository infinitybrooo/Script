using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Text.Json;

static class OfflineEditTests
{
 static async Task Permissions(string root,Action<bool,string> check)
 {
  foreach(var mode in new[]{"reader","base","offline","late","lateAll","before"}){
   var path=Path.Combine(root,"permission-"+mode+".live.json");
   var doc=DocumentWorkspace.New("Ensayo",[]);
   var blocks=doc.Scenes[0].Blocks;blocks[0].Text="A";blocks.Add(new(){Kind=BlockKind.Action,Text="B"});
   var room=ProjectCodec.Clone(doc);var reader=mode=="reader";var role=reader?"reader":"editor";
   JsonElement Snapshot(string stage,int version)=>JsonSerializer.SerializeToElement(new{
    type="snapshot",workflow=new{stage,version,editors=Array.Empty<string>()},workflowRevision=version,
    values=SharedScript.Elements(room).ToDictionary(p=>p.Key,p=>new{value=p.Value,revision=version}),history=Array.Empty<object>()});
   var draft=Snapshot("draft",1);var state=WorkflowSnapshot.FromMessage(draft,role,"author");
   using(var first=new LiveSession(path)){
    first.ConfigureWorkflow(state,role,"author");await first.Accept(draft,doc,false);
    if(mode=="base"){blocks[0].Text="A1";first.Capture(doc);}
   }
   using var link=new LiveSession(path);link.ConfigureWorkflow(state,role,"author");
   if(mode is "late" or "lateAll" or "before")await link.Accept(draft,doc,false);
   room.Title="Sala";if(reader)room.Scenes[0].Blocks[1].Text="B2";
   var final=Snapshot("final",2);
   if(mode is "late" or "lateAll"){
    using var started=new ManualResetEventSlim();using var go=new ManualResetEventSlim();
    link.Working=()=>{started.Set();go.Wait();};
    var task=link.AcceptInBackground(final,()=>doc,false,d=>doc=d);
    try{
     if(!started.Wait(5000))throw new TimeoutException();
     blocks[1].Text="B1";if(mode=="late")link.CaptureBlock(blocks[1]);else link.Capture(doc);
    }finally{go.Set();}
    await task;
   }else{
    if(!reader)blocks[1].Text="B1";
    doc=await link.Accept(final,doc,!reader)??doc;
   }
   check(link.Workflow?.Capabilities.Edit==false&&doc.Title=="Sala"&&doc.Scenes[0].Blocks[1].Text==(reader?"B2":"B1")&&
    (mode!="base"||doc.Scenes[0].Blocks[0].Text=="A1"),"Read-only snapshot keeps the correct text: "+mode);
   check(reader?!link.Pending&&!link.Conflict&&link.Rejection==null:link.Pending&&link.Rejection!=null&&link.Status==link.Rejection,
    "Read-only snapshot reports only pending work: "+mode);
   // No socket is connected. An attempted send would throw.
   await link.Flush(doc);check(!link.InFlight&&link.Pending!=reader,"No edit sent after permission loss: "+mode);
  }
 }
 public static async Task Run(string root,Action<bool,string> check)
 {
  await Permissions(root,check);
  foreach(var mode in new[]{"zero","textZero","existing","replayDelete","active","clean","cleanActive","duplicateLayout","workflow","snapshot","version","account","server"}){
   var path=Path.Combine(root,mode+".live.json");
   var doc=DocumentWorkspace.New("Ensayo",[]);
   var blocks=doc.Scenes[0].Blocks;blocks.Add(new(){Kind=BlockKind.Action,Text="B"});
   var key="block:"+blocks[1].Id;var room=ProjectCodec.Clone(doc);
   JsonElement Message(string type="snapshot",int revision=3,int version=1)=>JsonSerializer.SerializeToElement(new{
    type,workflow=new{stage="draft",version,editors=Array.Empty<string>()},workflowRevision=version,
    values=SharedScript.Elements(room).ToDictionary(p=>p.Key,p=>new{value=p.Value,revision}),history=Array.Empty<object>()});
   using var first=new LiveSession(path);
   first.ConfigureWorkflow(null,"editor","author");await first.Accept(Message(),doc,false);
   if(mode is "workflow" or "snapshot" or "version" or "account" or "server"){
    blocks[1].Text="local";first.Capture(doc);first.ConfigureWorkflow(null,"reader","author");
    await first.Accept(Message("workflow"),doc,true);
    check(first.Rejection!=null,"Permission lost "+mode);
    if(mode=="server")await first.Accept(JsonSerializer.SerializeToElement(new{type="ack",error="workflow_edit_forbidden",values=new{}}),doc,true);
    first.ConfigureWorkflow(null,"editor",mode=="account"?"other":"author");
    await first.Accept(Message(mode=="snapshot"?"snapshot":"workflow",version:mode=="version"?2:1),doc,true);
    check(first.Pending&&(first.Rejection==null)==(mode is "workflow" or "snapshot"),"Collaboration recovery: "+mode);
    if(mode is "workflow" or "snapshot"){
     try{await first.Flush(doc);}catch(InvalidOperationException)when(first.InFlight){}
     check(first.InFlight,"Recovered permission reaches transport "+mode);
    }
    continue;
   }
   var op=Guid.NewGuid();
   if(mode=="duplicateLayout"){
    var sent=SharedScript.Elements(doc);
    room.Scenes[0].Blocks.RemoveAt(1);
    File.WriteAllText(path,JsonSerializer.Serialize(new{known=Message().GetProperty("values"),bases=new Dictionary<string,int>{{"layout",3},{key,0}},
     operation=new{opId=op,changes=new[]{"layout",key}.Select(k=>new{key=k,value=sent[k],@base=k==key?0:3})}}));
    blocks[1].Text="posterior";
   }else{
    if(mode=="textZero")blocks[1].Text="local";else blocks.RemoveAt(1);
    if(mode is not ("zero" or "textZero"))first.Capture(doc);
    if(mode=="replayDelete"){
     var state=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
     state["operation"]=JsonSerializer.SerializeToNode(new{opId=op,changes=new[]{new{key="layout",@base=3,value=SharedScript.Elements(doc)["layout"]}}});
     File.WriteAllText(path,state.ToJsonString());
    }
    if(!mode.StartsWith("clean"))room.Scenes[0].Blocks[1].Text="remoto";
   }
   using var reopened=new LiveSession(path);reopened.ConfigureWorkflow(null,"editor","author");
   var link=mode is "active" or "cleanActive"?first:reopened;
   var snapshot=Message(revision:mode is "zero" or "textZero"?0:3);
   doc=await link.Accept(snapshot,doc,true)??doc;
   if(mode=="duplicateLayout"){
    doc=await link.Accept(JsonSerializer.SerializeToElement(new{type="ack",opId=op,status="duplicate",values=snapshot.GetProperty("values"),history=Array.Empty<object>()}),doc,true)??doc;
    check(link.Conflict&&!link.InFlight&&doc.Scenes[0].Blocks.Last().Text=="posterior","Collaboration recovery: duplicateLayout");
   }else if(mode=="replayDelete"){
    check(link.Conflict&&link.InFlight,"Replay must not send a previously valid deletion over changed text");
   }else if(mode is "zero" or "textZero"){
    check(link.Conflict&&!link.InFlight&&link.RemoteValues()[key].Contains("remoto")&&(mode=="zero"?doc.Scenes[0].Blocks.Count==1:doc.Scenes[0].Blocks.Last().Text=="local"),"Collaboration recovery: "+mode);
    if(link.Conflict){
     await link.Flush(doc);
     using var restart=new LiveSession(path);
     check(restart.Conflict,"Unresolved decision survives restart "+mode);
     if(mode=="zero")link.RetryLocal(doc,link.Review(doc));else doc=await link.TakeRemote(doc,link.Review(doc));
     check(!link.Conflict&&(mode=="zero"?link.Pending:!link.Pending&&doc.Scenes[0].Blocks.Last().Text=="remoto"),"Manual resolution "+mode);
    }
   }else{
    using var saved=JsonDocument.Parse(File.ReadAllText(path));
    check(!link.Conflict&&saved.RootElement.GetProperty("bases").GetProperty("layout").GetInt32()==(mode.StartsWith("clean")?3:0),"Collaboration recovery: "+mode);
   }
  }
  foreach(var mode in new[]{"local","both","room","add","delete","legacy","background","structure","removed","unsaved","duplicate","deleteChanged"}){
   var path=Path.Combine(root,"offline-"+mode+".live.json");
   var doc=DocumentWorkspace.New("Ensayo",[]);
   var blocks=doc.Scenes[0].Blocks;blocks[0].Text="A";blocks.Add(new(){Kind=BlockKind.Action,Text="B"});
   var key="block:"+blocks[1].Id;var room=ProjectCodec.Clone(doc);
   JsonElement Snapshot(int revision)=>JsonSerializer.SerializeToElement(new{type="snapshot",values=SharedScript.Elements(room).ToDictionary(p=>p.Key,p=>new{value=p.Value,revision}),history=Array.Empty<object>()});
   using(var first=new LiveSession(path)){
    await first.Accept(Snapshot(3),doc,false);blocks[0].Text="A1";first.Capture(doc);
   }
   if(mode=="legacy")File.WriteAllText(path,JsonSerializer.Serialize(new{bases=new Dictionary<string,int>{{"block:"+blocks[0].Id,3}}}));
   if(mode is "local" or "both" or "legacy" or "removed" or "duplicate")blocks[1].Text="B1";
   if(mode is "both" or "room" or "unsaved" or "deleteChanged")room.Scenes[0].Blocks[1].Text="B2";
   if(mode=="add")blocks.Add(new(){Kind=BlockKind.Action,Text="C"});
   if(mode is "delete" or "deleteChanged")blocks.RemoveAt(1);
   if(mode=="removed")room.Scenes[0].Blocks.RemoveAt(1);
   if(mode=="structure"){doc.Title="Nuevo";doc.Scenes[0].Heading="Interior";doc.Scenes.Add(new(){Blocks=[new(){Kind=BlockKind.Action,Text="D"}]});}
   var op=Guid.NewGuid();var a="block:"+blocks[0].Id;
   if(mode=="duplicate"){
    var pending=new{opId=op,changes=new[]{new{key=a,@base=3,value=SharedScript.Elements(doc)[a]}}};
    File.WriteAllText(path,JsonSerializer.Serialize(new{known=Snapshot(3).GetProperty("values"),bases=new Dictionary<string,int>{{a,3}},operation=pending}));
    room.Scenes[0].Blocks[0].Text="A2";
   }
   if(mode is "local" or "both" or "room" or "legacy"){
    var prior=ProjectCodec.Clone(room);prior.Scenes[0].Blocks[1].Text="B";
    var marks=mode=="legacy"?null:SharedScript.Elements(prior).ToDictionary(p=>p.Key,p=>SharedScript.ElementMark(p.Value));
    var added=SharedScript.OfflineBases(SharedScript.Elements(doc),SharedScript.Elements(room),new Dictionary<string,int>{{a,3}},_=>7,_=>null,marks);
    check(mode=="room"?added.Count==0:added[key].Revision==(mode=="local"?7:0),"Windows restart decision: "+mode);
   }
   using var link=new LiveSession(path){Unsaved=()=>mode=="unsaved"};
   if(mode=="background"){
    using var started=new ManualResetEventSlim();using var go=new ManualResetEventSlim();
    link.Working=()=>{started.Set();go.Wait();};
    var task=link.AcceptInBackground(Snapshot(7),()=>doc,true,d=>doc=d);
    try{if(!started.Wait(5000))throw new TimeoutException();blocks[1].Text="B1";link.CaptureBlock(blocks[1]);}finally{go.Set();}
    await task;
   }else doc=await link.Accept(Snapshot(7),doc,true)??doc;
   if(mode=="duplicate"){
    check(link.InFlight&&doc.Scenes[0].Blocks[0].Text=="A1","Reconnect retains the pending operation");
    var ack=JsonSerializer.SerializeToElement(new{type="ack",status="duplicate",opId=op,values=Snapshot(7).GetProperty("values"),history=Array.Empty<object>()});
    doc=await link.Accept(ack,doc,true)??doc;
   }
   using var state=JsonDocument.Parse(File.ReadAllText(path));var bases=state.RootElement.GetProperty("bases");
   var result=doc.Scenes[0].Blocks;
   check(result[0].Text==(mode=="duplicate"?"A2":"A1")&&!link.Conflict&&(mode switch{
    "duplicate"=>!link.InFlight&&!bases.TryGetProperty(a,out _)&&result[1].Text=="B1"&&bases.GetProperty(key).GetInt32()==7,
    "deleteChanged"=>result.Count==1&&bases.GetProperty("layout").GetInt32()==0,
    "room"=>result[1].Text=="B2"&&!bases.TryGetProperty(key,out _),
    "unsaved"=>state.RootElement.GetProperty("known").GetProperty(key).GetProperty("Value").GetString()==JsonSerializer.Serialize(blocks[1],ProjectCodec.Options),
    "add"=>result.Last().Text=="C"&&bases.GetProperty("layout").GetInt32()==7&&bases.GetProperty("block:"+result.Last().Id).GetInt32()==0,
    "delete"=>result.Count==1&&bases.GetProperty("layout").GetInt32()==7,
    "structure"=>doc.Title=="Nuevo"&&doc.Scenes[0].Heading=="Interior"&&doc.Scenes[1].Blocks[0].Text=="D",
    "removed"=>result.Count==2&&result[1].Text=="B1"&&bases.GetProperty("layout").GetInt32()==0,
    _=>result[1].Text=="B1"&&bases.GetProperty(key).GetInt32()==(mode is "both" or "legacy"?0:7)
   }),"Offline edit with existing base: "+mode);
  }
 }
}
