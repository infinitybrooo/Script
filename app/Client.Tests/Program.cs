using CheatGuys.Script.Core;using InfinityScript.Client;using System.Text.Json;using System.IO.Compression;
var root=Path.Combine(Path.GetTempPath(),"ibs-android-test-"+Guid.NewGuid());Directory.CreateDirectory(root);int checks=0;
void Check(bool ok,string description){if(!ok)throw new Exception(description);checks++;Console.WriteLine("PASS "+description);}
await OfflineEditTests.Run(root,Check);
var cast=new[]{new Character{Id="fixture",Name="PRUEBA",FullName="Personaje de prueba",AccentColor="#AA77FF"}};
var p=DocumentWorkspace.New("Ensayo técnico · no canon",cast);p.Authors="Prueba";p.Scenes[0].Blocks[0].Text="Acción con ñ, tildes y 🙂";var w=new DocumentWorkspace(root);w.Open(p);w.Flush();Check(File.Exists(w.PathFor(p.Id)),"New editable saved in application workspace");
w.Change(d=>{foreach(var kind in Enum.GetValues<BlockKind>())d.Scenes[0].Blocks.Add(new(){Kind=kind,CharacterId="fixture",Text="Texto de "+kind,Parenthetical="con pausa"});});w.Flush();var saved=ProjectStore.Read(w.PathFor(p.Id));Check(saved.Id==p.Id&&saved.Scenes[0].Id==p.Scenes[0].Id,"Document and scene identities preserved");Check(saved.Scenes[0].Blocks.Count==Enum.GetValues<BlockKind>().Length+1,"All existing block kinds round trip");Check(w.Undo()&&w.Document!.Scenes[0].Blocks.Count==1,"Undo preserves previous scene");Check(w.Redo()&&w.Document!.Scenes[0].Blocks.Count>1,"Redo restores block set");
w.Change(d=>d.Scenes.Add(new(){Blocks=[new(){Text="Segunda escena"}]}));var sourceId=w.Document!.Scenes[1].Blocks[0].Id;w.Change(d=>SceneEditing.Merge(d,0,1,true));Check(w.Document.Scenes.Count==1&&w.Document.Scenes[0].Blocks.Any(b=>b.Id==sourceId),"Merge retains block identity and removes scene slot");w.Flush();Check(ProjectStore.Read(w.PathFor(p.Id)).Scenes[0].Blocks[0].Text.Contains("ñ"),"Unicode survives save and reopen");
var docx=Path.Combine(root,"export.docx");DocxWriter.Docx(w.Document,cast,docx);using(var zip=ZipFile.OpenRead(docx)){Check(zip.GetEntry("word/document.xml")!=null&&zip.GetEntry("word/styles.xml")!=null,"Portable Word package generated");using var reader=new StreamReader(zip.GetEntry("word/document.xml")!.Open());Check(reader.ReadToEnd().Contains("Segunda escena"),"Word contains the current merged text");}
Check(MarkdownExport.Write(w.Document,cast).Contains(w.Document.Id.ToString()),"Markdown carries editable identity");Check(w.Documents().Count()==1,"Workspace lists only CGS documents");
var live=new LiveSession(Path.Combine(root,"live.json"));var elements=SharedScript.Elements(w.Document);var values=elements.ToDictionary(e=>e.Key,e=>new{value=e.Value,revision=1});var snapshot=JsonSerializer.SerializeToElement(new{type="snapshot",values,history=Array.Empty<object>()});await live.Accept(snapshot,w.Document,false);Check(live.Ready&&!live.Pending,"Live snapshot establishes semantic bases");w.Change(d=>d.Scenes[0].Blocks[0].Text="Edición local");live.Capture(w.Document);Check(live.Pending,"Local semantic edit records pending base");live.Dispose();var recovered=new LiveSession(Path.Combine(root,"live.json"));Check(recovered.Pending,"Pending collaborative bases survive restart");recovered.Dispose();
// Work uses compact JSON, while native block serialization is indented.
using(var workLive=new LiveSession(Path.Combine(root,"work-format.json"))){
 var native=SharedScript.Elements(w.Document!);var wire=native.ToDictionary(p=>p.Key,p=>JsonSerializer.Serialize(JsonDocument.Parse(p.Value).RootElement));
 var remoteValues=wire.ToDictionary(p=>p.Key,p=>new{value=p.Value,revision=3});
 await workLive.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=remoteValues,history=Array.Empty<object>()}),w.Document!,false);
 workLive.Capture(w.Document!);Check(!workLive.Pending&&!workLive.Conflict,"Work JSON formatting creates no phantom local edit");
 Check(workLive.Fingerprint(w.Document!)==SharedScript.Fingerprint(wire),"Drive fingerprint preserves Work wire representation");
 var stalePath=Path.Combine(root,"work-stale-conflict.json");var opId=Guid.NewGuid();
 File.WriteAllText(stalePath,JsonSerializer.Serialize(new{known=remoteValues,bases=wire.ToDictionary(p=>p.Key,p=>0),operation=new{type="edit",opId,changes=new[]{new{key=wire.Keys.First(),@base=0,value=wire.Values.First()}}},comments=new{}}));
 using(var stale=new LiveSession(stalePath)){
  await stale.Accept(JsonSerializer.SerializeToElement(new{type="ack",opId,status="conflict",values=remoteValues,history=Array.Empty<object>()}),w.Document!,true);
  await stale.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=remoteValues,history=Array.Empty<object>()}),w.Document!,true);
  Check(!stale.Conflict&&!stale.Pending,"Refreshing an identical Work revision clears a persisted phantom conflict");
 }

 var changed=ProjectCodec.Clone(w.Document!);changed.Scenes[0].Blocks[0].Text+=" cambio real";workLive.Capture(changed);Check(workLive.Pending,"Real text edits remain pending after semantic comparison");
}
var remote=new RemoteDocument(Guid.NewGuid().ToString(),p.Id.ToString(),"hash","fixture",1);w.RememberRemote(p.Id,remote);Check(w.Remote(p.Id)==remote,"Drive base version persists separately from editor");
var replacement=ProjectCodec.Clone(w.Document!);replacement.Title="Revisión descargada";w.Open(replacement);Check(ProjectStore.Read(w.PathFor(replacement.Id)).Title==replacement.Title,"Opening a replacement persists it before process exit");
var remoteProject=Guid.NewGuid();replacement.Identity=new(){ProjectId=remoteProject,Season=1,Episode="01",Category=ScriptCategory.Episode};
var bytes=System.Text.Encoding.UTF8.GetBytes(ProjectCodec.Encode(replacement));var digest=StudioClient.Hash(System.Text.Encoding.UTF8.GetString(bytes));
var handler=new FixtureHandler(bytes);var client=new StudioClient(handler){Session=new("f".PadRight(64,'f'),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+1000,new("fixture","Fixture","editor"))};
var row=new RemoteDocument(remoteProject.ToString(),replacement.Id.ToString(),digest,"fixture",1);
Check((await client.Download(row)).Id==replacement.Id,"API download checks hash and document identity");
try{await client.Download(row with{Hash="0".PadRight(64,'0')});throw new Exception("Invalid download accepted");}catch(IOException){checks++;Console.WriteLine("PASS Changed download hash rejected");}
handler.Conflict=true;try{await client.Publish(replacement,"fixture-base");throw new Exception("Conflict accepted");}catch(IOException ex){Check(ex is StudioApiException {Status:409},"CAS conflict reported without replacing local editable");}
Check(handler.MultipartVerified,"Native upload sends matching CGS, Word and base version");
var library=new[]{new RemoteDocument("p","ten","h","Z",1,"10"),new RemoteDocument("p","two","h","A",1,"2"),new RemoteDocument("p","one","h","B",1,"01"),new RemoteDocument("p","next","h","A",2,"01")};
Check(EpisodeLibrary.Order(library).Select(d=>d.Document_id).SequenceEqual(new[]{"one","two","ten","next"}),"Library sorts seasons and numeric episodes rather than titles");
Check(EpisodeLibrary.Code(library[2])=="T01 · Cap. 01"&&EpisodeLibrary.Code(library[0] with{Episode=null}).Contains("sin número"),"Chapter labels preserve real numbering and do not invent missing numbers");
using(var rejected=new LiveSession(Path.Combine(root,"rejected.json"))){await rejected.Accept(JsonSerializer.SerializeToElement(new{type="ack",status="invalid",values=new{},history=Array.Empty<object>()}),w.Document!,false);Check(!rejected.Conflict&&!rejected.Ready&&rejected.Status.Contains("estructura"),"Rejected initialization is not presented as a permission error or destructive conflict");}
var valid=new StudioSession(new string('a',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+900,new("qa","Ensayo","editor"));
var calls=0;var authHandler=new ResponseHandler(_=>{calls++;return new(System.Net.HttpStatusCode.Unauthorized){Content=new StringContent("{}")};});
var expired=new StudioClient(authHandler){Session=valid with{ExpiresAt=1}};int invalidations=0;expired.SessionInvalidated=()=>invalidations++;
try{await expired.Profile();throw new Exception("Expired session accepted");}catch(StudioApiException ex){Check(ex.Status==401&&expired.Session==null&&calls==0&&invalidations==1,"Expired session is cleared locally before any network request");}
var revoked=new StudioClient(authHandler){Session=valid};try{await revoked.Profile();throw new Exception("Revoked session accepted");}catch(StudioApiException ex){Check(ex.Status==401&&revoked.Session==null,"Server 401 clears revoked session so sign-in can be shown again");}
var forbidden=new StudioClient(new ResponseHandler(_=>new(System.Net.HttpStatusCode.Forbidden){Content=new StringContent("{}")})){Session=valid};try{await forbidden.Profile();throw new Exception("Forbidden operation accepted");}catch(StudioApiException ex){Check(ex.Status==403&&forbidden.Session==valid,"Project 403 does not sign out or elevate the account");}
StudioClient? racing=null;var newer=valid with{Session=new string('b',64)};racing=new(new ResponseHandler(_=>{racing!.Session=newer;return new(System.Net.HttpStatusCode.Unauthorized){Content=new StringContent("{}")};})){Session=valid};try{await racing.Profile();}catch(StudioApiException){}Check(racing.Session==newer,"Late 401 from an old request cannot erase a newer session");
Check(!SessionSafety.CanEdit(Guid.NewGuid(),null,null)&&!SessionSafety.CanEdit(Guid.NewGuid(),"reader","editor")&&SessionSafety.CanEdit(Guid.NewGuid(),"editor","editor")&&SessionSafety.CanEdit(null,null,null),"Unknown or reader permissions never unlock studio editing; local documents remain available");
Check(SessionSafety.GooglePicture("https://lh3.googleusercontent.com/a")&&!SessionSafety.GooglePicture("https://evilgoogleusercontent.com/a")&&!SessionSafety.GooglePicture("https://user@lh3.googleusercontent.com/a"),"Avatar URL checks require a real Google host and no credentials");
var protectedPath=w.PathFor(w.Document!.Id);var untouched=File.ReadAllText(protectedPath);File.WriteAllText(protectedPath+".remote.json","{broken");Check(w.Remote(w.Document.Id)==null&&Directory.GetFiles(root,"*.remote.json.damaged-*").Length==1&&File.ReadAllText(protectedPath)==untouched,"Damaged remote state is preserved separately and does not block or alter the editable");
var brokenLive=Path.Combine(root,"broken.live.json");File.WriteAllText(brokenLive,"{");using(var broken=new LiveSession(brokenLive)){Check(!broken.Ready&&Directory.GetFiles(root,"broken.live.json.damaged-*").Length==1,"Damaged collaboration cache is quarantined without preventing local recovery");broken.Dispose();}
var undoWorkspace=new DocumentWorkspace(Path.Combine(root,"undo"));var undoDoc=DocumentWorkspace.New("Ensayo undo",cast);undoDoc.Identity=new(){ProjectId=Guid.NewGuid(),Category=ScriptCategory.Episode,Season=1,Episode="01"};undoWorkspace.Open(undoDoc);undoWorkspace.Change(d=>d.Scenes[0].Blocks[0].Text="Cambio");undoWorkspace.Flush();var pending=undoWorkspace.PathFor(undoDoc.Id)+".pending";File.Delete(pending);Check(undoWorkspace.Undo()&&File.Exists(pending),"Undo marks a studio document pending publication");File.Delete(pending);Check(undoWorkspace.Redo()&&File.Exists(pending),"Redo marks a studio document pending publication");
var oversized=new StudioClient(new ResponseHandler(_=>new(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(new byte[13*1024*1024])})){Session=valid};try{await oversized.Download(row);throw new Exception("Oversized download accepted");}catch(IOException ex){Check(ex.Message.Contains("límite"),"Remote response size is rejected before decoding an oversized editable");}
// OTA failures must never leave a file ready to install.
var apkBytes=new byte[]{1,2,3,4};var apkHash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(apkBytes)).ToLowerInvariant();
var release=new AndroidRelease(Guid.NewGuid().ToString(),"stable","0.1.5",6,AndroidUpdatePolicy.Package,apkBytes.Length,apkHash,AndroidUpdatePolicy.Certificate,29,"Prueba",DateTimeOffset.UtcNow.ToUnixTimeSeconds());
foreach(var invalidRelease in new[]{release with{Package="wrong.package"},release with{CertificateSha256=new string('a',64)},release with{Size=AndroidUpdatePolicy.MaximumBytes+1},release with{Id="../escape"},release with{Version="1\r\nheader"}}){try{AndroidUpdatePolicy.Validate(invalidRelease,36);throw new Exception("Invalid OTA manifest accepted");}catch(IOException){checks++;}}
Check(true,"OTA policy rejects package, certificate, size, path and version manipulation");
try{AndroidUpdatePolicy.Validate(release,28);throw new Exception("Unsupported Android accepted");}catch(IOException){checks++;Console.WriteLine("PASS OTA rejects unsupported Android");}
try{AndroidUpdatePolicy.Validate(release,36,7);throw new Exception("Downgrade accepted");}catch(IOException){checks++;Console.WriteLine("PASS OTA rejects catalog replay below high-water version");}
var updateAccount=new StudioClient(){Session=valid};
HttpResponseMessage ApkResponse(byte[] data){var r=new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(data)};r.Content.Headers.ContentType=new("application/vnd.android.package-archive");return r;}
using(var updates=new AndroidUpdateClient(updateAccount,new ResponseHandler(_=>ApkResponse(apkBytes)))){var file=await updates.Download(release,Path.Combine(root,"updates"));Check(File.ReadAllBytes(file).SequenceEqual(apkBytes),"OTA accepts only the exact bytes in the manifest");}
foreach(var responseBytes in new[]{new byte[]{4,3,2,1},new byte[]{1,2},new byte[]{1,2,3,4,5}}){var destination=Path.Combine(root,Guid.NewGuid().ToString());using var updates=new AndroidUpdateClient(updateAccount,new ResponseHandler(_=>ApkResponse(responseBytes)));try{await updates.Download(release,destination);throw new Exception("Corrupt OTA accepted");}catch(IOException){Check(!Directory.EnumerateFiles(destination).Any(),"OTA corruption/truncation/size mismatch leaves no installable or partial APK");}}
using(var updates=new AndroidUpdateClient(updateAccount,new ResponseHandler(_=>new(System.Net.HttpStatusCode.Redirect){Headers={Location=new Uri("https://other.example/apk")}}))){try{await updates.Download(release,Path.Combine(root,"redirect"));throw new Exception("OTA redirect accepted");}catch(StudioApiException){checks++;Console.WriteLine("PASS OTA does not accept redirects to another origin");}}
using(var updates=new AndroidUpdateClient(updateAccount,new ResponseHandler(_=>new(System.Net.HttpStatusCode.Unauthorized)))){try{await updates.Latest();throw new Exception("OTA unauthorized accepted");}catch(StudioApiException ex){Check(ex.Status==401&&updateAccount.Session==null,"OTA expired authorization clears the old session without touching documents");}}
using(var updates=new AndroidUpdateClient(new StudioClient(){Session=valid},new ResponseHandler(_=>new(System.Net.HttpStatusCode.OK){Content=new StringContent(new string('x',40000))}))){try{await updates.Latest();throw new Exception("Oversized OTA catalog accepted");}catch(IOException){checks++;Console.WriteLine("PASS OTA caps manifest bytes before parsing");}}

using(var cancelled=new CancellationTokenSource()){var destination=Path.Combine(root,"cancelled-update");cancelled.Cancel();using var updates=new AndroidUpdateClient(new StudioClient(){Session=valid},new ResponseHandler(_=>ApkResponse(apkBytes)));try{await updates.Download(release,destination,ct:cancelled.Token);throw new Exception("Cancelled OTA accepted");}catch(OperationCanceledException){Check(!Directory.EnumerateFiles(destination).Any(),"OTA cancellation leaves no partial or installable APK");}}
// Deterministic autosave timing and confirmation races.
var clock=DateTimeOffset.Parse("2026-11-06T12:00:00Z");var policy=new DriveSaveState();policy.Observe("A",clock);
Check(!policy.Due(clock.AddSeconds(4))&&policy.Due(clock.AddSeconds(5)),"Drive autosave waits five idle seconds");
for(var sec=1;sec<=29;sec++)policy.Observe("typing-"+sec,clock.AddSeconds(sec));
Check(policy.Due(clock.AddSeconds(30)),"Continuous typing cannot postpone Drive indefinitely beyond thirty seconds");
policy.Begin();var sent=policy.Current;policy.MarkChanged(clock.AddSeconds(31));policy.Confirm(sent,clock.AddSeconds(32));policy.End();
Check(policy.Pending&&policy.ConfirmedAt!=null,"Late Drive confirmation never clears edits made during upload");
policy.Failed("offline",clock.AddSeconds(32));Check(!policy.Due(clock.AddSeconds(34))&&policy.Due(clock.AddSeconds(37)),"Failed Drive save remains pending and retries after backoff");
Check(policy.Due(clock.AddSeconds(33),true),"Closing the script bypasses the debounce and retry delay");policy.Begin();Check(!policy.Due(clock.AddSeconds(60),true),"An in-flight Drive upload is never started twice");policy.End();policy.Confirm(policy.Current,clock.AddSeconds(38));Check(!policy.Pending&&policy.Label.Contains("Guardado en Drive"),"Only a matching server confirmation exposes the saved status");
var signatureA=DriveSaveState.Content(replacement);replacement.Revision++;replacement.UpdatedAt=DateTimeOffset.UtcNow;Check(signatureA==DriveSaveState.Content(replacement),"Drive content identity ignores local save bookkeeping");
var cross=SharedScript.Elements(replacement);File.WriteAllText(Path.Combine(root,"shared-cross.json"),JsonSerializer.Serialize(new{document=replacement,values=cross,fingerprint=SharedScript.Fingerprint(cross)},ProjectCodec.Options));
using(var receiptLive=new LiveSession(Path.Combine(root,"receipt.live.json"))){await receiptLive.Accept(JsonSerializer.SerializeToElement(new{type="drive",drive=new{hash=new string('a',64),fingerprint=SharedScript.Fingerprint(cross),at=clock.ToUnixTimeSeconds()}}),replacement,false);Check(receiptLive.DriveReceipt?.At==clock.ToUnixTimeSeconds()&&!receiptLive.Status.Contains("Drive por publicar"),"Shared Drive receipt is handled without inventing a pending status");}
var yesterday=new DriveSaveState();yesterday.Observe("saved",clock);yesterday.Confirm("saved",clock.AddDays(-1));Check(yesterday.Describe(clock).Contains(clock.AddDays(-1).LocalDateTime.ToString("dd/MM/yyyy")),"Saved status includes the date for a previous-day Drive receipt");yesterday.MarkChanged(clock);Check(yesterday.Describe(clock).Contains(clock.AddDays(-1).LocalDateTime.ToString("dd/MM/yyyy")),"Pending status never presents yesterday's receipt as today's save");
var accessProject=Guid.NewGuid();bool accessOffline=true,accessRevoked=false;
var accessClient=new StudioClient(new ResponseHandler(request=>{if(accessOffline)throw new HttpRequestException("technical offline fixture");return new(System.Net.HttpStatusCode.OK){Content=new StringContent(request.RequestUri!.AbsolutePath.EndsWith("/me")?JsonSerializer.Serialize(new StudioProfile("qa","Test","editor",null,null,["Edit"])):JsonSerializer.Serialize(accessRevoked?Array.Empty<InfinityScript.Client.StudioProject>():[new InfinityScript.Client.StudioProject(accessProject.ToString(),"Technical fixture","editor")]))};})){Session=valid};
try{await StudioAccessSnapshot.Load(accessClient);throw new Exception("Offline refresh unexpectedly succeeded");}catch(HttpRequestException){Check(accessClient.Session==valid,"Offline access refresh retains the valid session for a later retry");}accessOffline=false;var restoredAccess=await StudioAccessSnapshot.Load(accessClient);Check(restoredAccess.CanEdit(accessProject)&&!restoredAccess.CanEdit(Guid.NewGuid()),"Recovered connectivity refreshes verified project permissions without another login");accessRevoked=true;Check(!(await StudioAccessSnapshot.Load(accessClient)).CanEdit(accessProject),"A fresh permission snapshot removes revoked project editing instead of reusing cached grants");
StudioClient? switchedAccess=null;switchedAccess=new(new ResponseHandler(request=>{if(request.RequestUri!.AbsolutePath.EndsWith("/me"))return new(System.Net.HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new StudioProfile("qa","Test","editor",null,null,[])))};switchedAccess!.Session=newer;return new(System.Net.HttpStatusCode.OK){Content=new StringContent("[]")};})){Session=valid};try{await StudioAccessSnapshot.Load(switchedAccess);throw new Exception("Stale permissions applied to another account");}catch(OperationCanceledException){Check(switchedAccess.Session==newer,"Account switch during a permission refresh cannot apply the previous account's access");}
// A fast typing base must survive an unrelated remote edit, then persist on capture.
var fastDoc=ProjectCodec.Clone(replacement);fastDoc.Scenes[0].Blocks.Add(new(){Text="Remote base"});
var fastPath=Path.Combine(root,"fast-capture.live.json");
using(var fast=new LiveSession(fastPath)){
 var before=SharedScript.Elements(fastDoc);var initial=before.ToDictionary(e=>e.Key,e=>new{value=e.Value,revision=5});
 await fast.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=initial,history=Array.Empty<object>()}),fastDoc,false);
 fastDoc.Scenes[0].Blocks[0].Text="Local typing preserved";fast.CaptureBlock(fastDoc.Scenes[0].Blocks[0]);
 var remoteDoc=ProjectCodec.Clone(replacement);remoteDoc.Scenes[0].Blocks.Add(new(){Id=fastDoc.Scenes[0].Blocks[^1].Id,Text="Remote update preserved"});
 var remoteElements=SharedScript.Elements(remoteDoc).ToDictionary(e=>e.Key,e=>new{value=e.Value,revision=6});
 var merged=await fast.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=remoteElements,history=Array.Empty<object>()}),fastDoc,false);
 Check(merged!=null&&merged.Scenes[0].Blocks[0].Text=="Local typing preserved"&&merged.Scenes[0].Blocks[^1].Text=="Remote update preserved"&&fast.Pending&&!fast.Conflict,"Fast block capture preserves typing when another block changes remotely");
}
using(var resumed=new LiveSession(fastPath))Check(resumed.Pending,"Fast typing bases persist when the shared state is captured for recovery");
// La vía de interfaz procesa cada mensaje fuera del hilo que edita y conserva lo que se teclea mientras tanto.
foreach(var scenario in new[]{"otro bloque","mismo bloque","bloque nuevo","confirmacion","guion cerrado"}){
 var bgDoc=DocumentWorkspace.New("Segundo plano",[]);bgDoc.Scenes[0].Blocks=[new(){Kind=BlockKind.Action,Text="uno"},new(){Kind=BlockKind.Action,Text="dos"}];
 var bgPath=Path.Combine(root,"fondo-"+scenario.Replace(' ','-')+".live.json");using var bg=new LiveSession(bgPath);
 // Como el servidor cuando el texto llegó por otro cliente: mismo contenido con otro formato.
 Dictionary<string,(string Value,int Revision)> server=SharedScript.Elements(bgDoc).ToDictionary(e=>e.Key,e=>(JsonSerializer.Serialize(JsonDocument.Parse(e.Value).RootElement),5));
 JsonElement Message(string type,object? opId=null)=>JsonSerializer.SerializeToElement(new{type,opId,status="accepted",values=server.ToDictionary(p=>p.Key,p=>new{value=p.Value.Value,revision=p.Value.Revision}),history=Array.Empty<object>()});
 ScriptProject? applied=null;var open=true;ScriptProject? Read()=>open?bgDoc:null;
 void Apply(ScriptProject p){applied=p;bgDoc=p;}
 async Task During(Task work,ManualResetEventSlim started,ManualResetEventSlim go,Action edit){started.Wait();edit();go.Set();await work;}
 async Task Receive(JsonElement msg,Action edit){var started=new ManualResetEventSlim();var go=new ManualResetEventSlim();bg.Working=()=>{started.Set();go.Wait();};await During(bg.AcceptInBackground(msg,Read,false,Apply),started,go,edit);bg.Working=null;}
 int Base(string key){using var state=JsonDocument.Parse(File.ReadAllText(bgPath));return state.RootElement.GetProperty("operation").GetProperty("changes").EnumerateArray().Single(x=>x.GetProperty("key").GetString()==key).GetProperty("base").GetInt32();}
 async Task Send(){try{await bg.FlushInBackground(Read);}catch(InvalidOperationException){}}
 void Type(string text){bgDoc.Scenes[0].Blocks[0].Text=text;bg.CaptureBlock(bgDoc.Scenes[0].Blocks[0]);}
 void Remote(int block,string text){var item=ProjectCodec.Clone(bgDoc).Scenes[0].Blocks[block];item.Text=text;var id="block:"+item.Id;server[id]=(JsonSerializer.Serialize(item,ProjectCodec.Options),server[id].Revision+1);}
 var typedKey="block:"+bgDoc.Scenes[0].Blocks[0].Id;
 await bg.AcceptInBackground(Message("snapshot"),Read,false,Apply);
 Check(bg.Ready&&applied==null&&!bg.Pending,"Fondo · "+scenario+": el mismo contenido con otro formato no cambia el guion");
 if(scenario=="otro bloque"){
  Remote(1,"dos remoto");await Receive(Message("snapshot"),()=>Type("uno local"));
  Check(applied!=null&&bgDoc.Scenes[0].Blocks[0].Text=="uno local"&&bgDoc.Scenes[0].Blocks[1].Text=="dos remoto"&&bg.Pending&&!bg.Conflict,"Fondo · lo tecleado y el cambio ajeno conviven");
  await Send();Check(Base(typedKey)==5,"Fondo · el bloque tecleado sale con su revisión vigente");
 }
 if(scenario=="mismo bloque"){
  Remote(0,"uno remoto");await Receive(Message("snapshot"),()=>Type("uno local"));
  Check(bgDoc.Scenes[0].Blocks[0].Text=="uno local"&&bg.Pending,"Fondo · no se pierde lo tecleado sobre un bloque que otro cambió");
  await Send();Check(Base(typedKey)==5&&server[typedKey].Revision==6,"Fondo · el cambio simultáneo sale con la base antigua y el servidor lo trata como conflicto");
 }
 if(scenario=="bloque nuevo"){
  Remote(1,"dos remoto");await Receive(Message("snapshot"),()=>{bgDoc.Scenes[0].Blocks.Add(new(){Kind=BlockKind.Action,Text="tres"});bg.Capture(bgDoc);});
  Check(bgDoc.Scenes[0].Blocks.Select(x=>x.Text).SequenceEqual(["uno","dos remoto","tres"])&&bg.Pending,"Fondo · un bloque añadido durante el mensaje se conserva junto al cambio ajeno");
  await Send();Check(Base("layout")==5&&Base("block:"+bgDoc.Scenes[0].Blocks[2].Id)==0,"Fondo · la estructura nueva sale con la base correcta");
 }
 if(scenario=="confirmacion"){
  Type("uno a");await Send();using var state=JsonDocument.Parse(File.ReadAllText(bgPath));var op=state.RootElement.GetProperty("operation").GetProperty("opId").GetString();
  server[typedKey]=(JsonSerializer.Serialize(bgDoc.Scenes[0].Blocks[0],ProjectCodec.Options),6);
  await Receive(Message("ack",op),()=>Type("uno ab"));
  Check(bgDoc.Scenes[0].Blocks[0].Text=="uno ab"&&bg.Pending&&!bg.InFlight&&!bg.Conflict,"Fondo · seguir tecleando durante la confirmación no la pierde");
  await Send();Check(Base(typedKey)==6,"Fondo · tras la confirmación propia se parte de la revisión nueva");
 }
 if(scenario=="guion cerrado"){
  Remote(1,"dos remoto");await Receive(Message("snapshot"),()=>open=false);
  Check(applied==null,"Fondo · un mensaje no se aplica si se cambió de guion");
 }
}
{
 var asyncRoot=Path.Combine(root,"abrir-async");var asyncSpace=new DocumentWorkspace(asyncRoot);var one=DocumentWorkspace.New("Uno",[]);var two=DocumentWorkspace.New("Dos",[]);
 await asyncSpace.OpenAsync(one);var opening=asyncSpace.OpenAsync(two);await opening;
 Check(asyncSpace.Document!.Title=="Dos"&&!asyncSpace.Dirty&&asyncSpace.Read(one.Id)!.Title=="Uno"&&asyncSpace.Read(two.Id)!.Title=="Dos","Abrir en segundo plano deja ambos guiones en disco");
 asyncSpace.Change(p=>p.Title="Dos editado");await asyncSpace.OpenAsync(ProjectCodec.Clone(asyncSpace.Document!));
 Check(asyncSpace.Read(two.Id)!.Title=="Dos editado","Reabrir el mismo guion conserva su edición");
 var remoteCopy=ProjectCodec.Clone(asyncSpace.Document!);remoteCopy.Title="Remoto";asyncSpace.AcceptRemote(remoteCopy);
 Check(asyncSpace.Dirty&&await asyncSpace.SaveAsync()&&asyncSpace.Read(two.Id)!.Title=="Remoto"&&!asyncSpace.Undo(),"El cambio remoto se guarda después y no queda en deshacer");
}
var large=DocumentWorkspace.New("Performance fixture",cast);large.Scenes=Enumerable.Range(0,30).Select(i=>new Scene{Heading=$"INT. QA {i}",Blocks=Enumerable.Range(0,50).Select(j=>new ScriptBlock{Text=new string('x',220)}).ToList()}).ToList();
ProjectStore.Save(Path.Combine(root,"performance-1500.cgs.json"),large);
var lifecycle = new DocumentWorkspace(Path.Combine(root,"lifecycle"));
lifecycle.Open(large);
var initialText = large.Scenes[0].Blocks[0].Text;
var initialRevision = large.Revision;
lifecycle.Checkpoint();
var typed = string.Concat(Enumerable.Range(0,100).Select(i=>(char)('a'+i%26)));
foreach(var letter in typed)
    lifecycle.Change(doc=>doc.Scenes[0].Blocks[0].Text+=letter,false);
lifecycle.Flush(); // Window.Stopped
var suspended = lifecycle.Read(large.Id)!;
Check(suspended.Revision==initialRevision+100 && suspended.Scenes[0].Blocks[0].Text==initialText+typed,
    "Background flush persists 100 keystrokes in order");
Check(large.Scenes[0].Blocks[0].Text==initialText,"Opening isolates the caller's document");
lifecycle.Change(doc=>doc.Scenes[0].Blocks[0].Text+="!",false);
var other = DocumentWorkspace.New("Otro ensayo",cast);
lifecycle.Open(other);
Check(lifecycle.Read(large.Id)!.Scenes[0].Blocks[0].Text==initialText+typed+"!" && !lifecycle.Undo(),
    "Switch flushes the final change and isolates undo history");
lifecycle.Change(doc=>doc.Scenes[0].Blocks[0].Text="Último cambio");
lifecycle.Flush(); // Retire
lifecycle.Flush();
Check(new DocumentWorkspace(Path.Combine(root,"lifecycle")).Read(other.Id)!.Scenes[0].Blocks[0].Text=="Último cambio",
    "Close and repeated flush retain the last edit on reopen");

// Deferred save: isolated snapshot, ordered writes and a Flush that always wins.
var deferredRoot = Path.Combine(root,"deferred");
var deferred = new DocumentWorkspace(deferredRoot);
var rich = DocumentWorkspace.New("Guardado diferido",cast);
rich.Identity = new(){Category=ScriptCategory.Episode,Season=1,Episode="01"};
rich.ImportWarnings=["aviso"];
rich.Scenes[0].Blocks[0].SourceLines=[new("Action","línea · ó …")];
rich.Characters[0].ProfileFields["Rasgo"]="uno";
rich.Characters[0].AdditionalFields=new(){["extra"]=JsonSerializer.SerializeToElement("valor")};
deferred.Open(rich);
string OnDisk()=>ProjectStore.Read(deferred.PathFor(rich.Id)).Scenes[0].Blocks[0].Text;
void Write(string text)=>deferred.Change(doc=>doc.Scenes[0].Blocks[0].Text=text,false);

// Cada referencia mutable del modelo debe estar contemplada por la copia.
var mutable=new[]{typeof(ScriptProject),typeof(Scene),typeof(ScriptBlock),typeof(Character),typeof(DocumentIdentity)}
    .SelectMany(t=>t.GetProperties().Where(x=>x.CanWrite&&!x.PropertyType.IsValueType&&x.PropertyType!=typeof(string)).Select(x=>t.Name+"."+x.Name)).Order().ToArray();
Check(mutable.SequenceEqual(new[]{"Character.AdditionalFields","Character.ProfileFields","Scene.Blocks","ScriptBlock.SourceLines","ScriptProject.Characters","ScriptProject.Identity","ScriptProject.ImportWarnings","ScriptProject.Scenes"}),
    "Deferred snapshot covers every mutable reference of the script model");

using var reached = new ManualResetEventSlim();
using var resume = new ManualResetEventSlim();
void Hold(){reached.Set();resume.Wait();}
void Arm(bool writing){reached.Reset();resume.Reset();if(writing)deferred.DuringWrite=Hold;else deferred.BeforeWrite=Hold;}
void Go(){deferred.BeforeWrite=null;deferred.DuringWrite=null;resume.Set();}

Write("primero");
var original = ProjectCodec.Encode(deferred.Document!);
Arm(true);
var first = deferred.SaveAsync();
reached.Wait();
var live0=deferred.Document!;
live0.Identity!.Episode="02";live0.ImportWarnings.Add("otro");live0.Scenes[0].Blocks[0].SourceLines!.Clear();
live0.Characters[0].ProfileFields["Rasgo"]="dos";live0.Characters[0].AdditionalFields!.Clear();live0.Scenes[0].Blocks.Add(new(){Text="después"});
Go();await first;
Check(ProjectCodec.Encode(ProjectStore.Read(deferred.PathFor(rich.Id)))==original,"Deferred save writes the exact state at the moment it was requested");
deferred.Change(doc=>{doc.Identity!.Episode="01";doc.Scenes[0].Blocks.RemoveAt(1);},false);
Check(await deferred.SaveAsync()&&!deferred.Dirty&&deferred.Status=="Guardado en este dispositivo","Deferred save reports saved when nothing changed meanwhile");
Check(!await deferred.SaveAsync(),"A clean document is not written again");

Write("A");Arm(true);
var saveA = deferred.SaveAsync();reached.Wait();
Write("B");var saveB = deferred.SaveAsync();
Write("C");
Check(!saveA.IsCompleted&&!saveB.IsCompleted,"Typing continues while a deferred write is in progress");
Go();await saveA;await saveB;
Check(OnDisk()=="B"&&deferred.Dirty&&deferred.Status=="Cambios en este dispositivo","Deferred writes stay ordered and later changes remain pending");
await deferred.SaveAsync();
Check(OnDisk()=="C"&&!deferred.Dirty,"The next deferred save persists the newest change");

Write("vieja");Arm(false);
var staleSave = deferred.SaveAsync();reached.Wait();
Write("nueva");deferred.Flush();
var flushed = OnDisk();
Go();await staleSave;
Check(flushed=="nueva"&&OnDisk()=="nueva"&&!deferred.Dirty,"Flush supersedes a queued deferred write, which never overwrites it");

Write("en curso");Arm(true);
var running = deferred.SaveAsync();reached.Wait();
Write("última");
var flushing = Task.Run(deferred.Flush);
var waited = !flushing.Wait(100);
Go();await flushing;await running;
Check(waited&&OnDisk()=="última"&&!deferred.Dirty,"Flush waits for the write in progress and leaves the newest version on disk");

// Una interfaz bloqueada en Flush no puede ser necesaria para terminar la escritura.
Write("sin bloqueo");
var previousContext = SynchronizationContext.Current;
SynchronizationContext.SetSynchronizationContext(new SynchronizationContext());
var unpumped = deferred.SaveAsync();
SynchronizationContext.SetSynchronizationContext(previousContext);
deferred.Flush();
Check(OnDisk()=="sin bloqueo","Flush does not depend on the continuation of a pending save");
await unpumped;

var diskPath = deferred.PathFor(rich.Id);
var kept = File.ReadAllBytes(diskPath);File.Delete(diskPath);Directory.CreateDirectory(diskPath);
Write("con disco roto");
Exception? diskError=null;
try{await deferred.SaveAsync();}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){diskError=ex;}
Check(diskError!=null&&deferred.Dirty&&deferred.Status=="Cambios en este dispositivo","A failed deferred write is reported and keeps the changes pending");
Directory.Delete(diskPath);File.WriteAllBytes(diskPath,kept);deferred.Flush();
Check(OnDisk()=="con disco roto"&&!deferred.Dirty&&!Directory.EnumerateFiles(deferredRoot,"*.tmp").Any(),"Retrying after a disk error saves the retained changes");

deferred.Checkpoint();deferred.Change(doc=>doc.Scenes[0].Blocks[0].Text="antes de deshacer",false);
Arm(false);var beforeUndo = deferred.SaveAsync();reached.Wait();
Check(deferred.Undo(),"Undo is available with a pending save");
Go();await beforeUndo;
Check(OnDisk()=="con disco roto"&&!deferred.Dirty,"Undo with a pending save keeps the undone version on disk");
Arm(false);Check(deferred.Redo(),"Redo restores the undone text");Write("tras rehacer");
var beforeRemote = deferred.SaveAsync();reached.Wait();
var incomingDoc = ProjectCodec.Clone(deferred.Document!);incomingDoc.Scenes[0].Blocks[0].Text="remota";
deferred.ReplaceRemote(incomingDoc);
Go();await beforeRemote;
Check(OnDisk()=="remota"&&!deferred.Dirty&&!deferred.Undo(),"A remote replacement is not overwritten by a pending save");

Write("antes de cambiar");Arm(false);
var beforeSwitch = deferred.SaveAsync();reached.Wait();
Write("último antes de cambiar");
var nextDoc = DocumentWorkspace.New("Siguiente",cast);
deferred.Open(nextDoc);
Go();await beforeSwitch;
Check(OnDisk()=="último antes de cambiar"&&deferred.Document!.Id==nextDoc.Id&&!deferred.Dirty,"Switching scripts persists the previous one with a pending save");
deferred.Change(doc=>doc.Scenes[0].Blocks[0].Text="penúltimo",false);Arm(false);
var beforeClose = deferred.SaveAsync();reached.Wait();
deferred.Change(doc=>doc.Scenes[0].Blocks[0].Text="cierre",false);
deferred.Flush(); // Window.Stopped / Retire
Go();await beforeClose;
Check(new DocumentWorkspace(deferredRoot).Read(nextDoc.Id)!.Scenes[0].Blocks[0].Text=="cierre","Closing with a pending save keeps the last change after reopening");

// Deshacer conserva los mismos pasos que antes: sin duplicados y sin perder ninguno.
deferred.Open(DocumentWorkspace.New("Pasos",cast));
string Now()=>deferred.Document!.Scenes[0].Blocks[0].Text;
deferred.Checkpoint();deferred.Checkpoint();
deferred.Change(doc=>doc.Scenes[0].Blocks[0].Text="uno");
deferred.Checkpoint();
deferred.Change(doc=>doc.Scenes[0].Blocks[0].Text="dos");
try{deferred.Change(doc=>throw new IOException("edición rechazada"));}catch(IOException){}
deferred.Checkpoint();
var steps=new List<string>();while(deferred.Undo())steps.Add(Now());
Check(steps.SequenceEqual(new[]{"dos","uno",""}),"Undo keeps one step per distinct state, also after a rejected edit");

async Task<(long Bytes,long Milliseconds)> MeasureCapture(bool whole){using var session=new LiveSession(Path.Combine(root,whole?"slow.live.json":"fast.live.json"));await session.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=SharedScript.Elements(large).ToDictionary(e=>e.Key,e=>new{value=e.Value,revision=1}),history=Array.Empty<object>()}),large,false);var allocated=GC.GetAllocatedBytesForCurrentThread();var watch=System.Diagnostics.Stopwatch.StartNew();for(var i=0;i<20;i++){large.Scenes[0].Blocks[0].Text="Typing "+i;if(whole)session.Capture(large);else session.CaptureBlock(large.Scenes[0].Blocks[0]);}return(GC.GetAllocatedBytesForCurrentThread()-allocated,watch.ElapsedMilliseconds);}
var fullCapture=await MeasureCapture(true);var blockCapture=await MeasureCapture(false);
Check(blockCapture.Bytes<fullCapture.Bytes/4,"Typing capture allocates less than one quarter of the full-document path on a 1500-block fixture");
Console.WriteLine($"PERFORMANCE 20 edits / 1500 blocks: full={fullCapture.Milliseconds}ms,{fullCapture.Bytes}B; block={blockCapture.Milliseconds}ms,{blockCapture.Bytes}B (host benchmark, not phone latency)");

// Stage 1: a durable receipt is tied to authored content, not a local timestamp.
var checkpointFile=Path.Combine(root,"confirmed.drive.json");var checkpointDoc=ProjectCodec.Clone(replacement);var cpState=new DriveSaveState();cpState.Observe(DriveSaveState.Content(checkpointDoc),clock);
var cpReceipt=new DriveSaveReceipt(new string('a',64),SharedScript.Fingerprint(SharedScript.Elements(checkpointDoc)),clock.ToUnixTimeSeconds());
DriveCheckpointStore.Confirm(checkpointFile,checkpointDoc,cpState,cpState.Current,cpReceipt);
checkpointDoc.Revision+=10;checkpointDoc.UpdatedAt=DateTimeOffset.UtcNow;var restartedState=new DriveSaveState();restartedState.Observe(DriveSaveState.Content(checkpointDoc),clock);
Check(DriveCheckpointStore.Restore(checkpointFile,checkpointDoc,restartedState)&&!restartedState.Pending&&restartedState.ConfirmedAt==clock,"Verified Drive receipt survives restart and local revision bookkeeping");
checkpointDoc.Scenes[0].Blocks[0].Text+=" new local change";var changedState=new DriveSaveState();changedState.Observe(DriveSaveState.Content(checkpointDoc),clock);
Check(!DriveCheckpointStore.Restore(checkpointFile,checkpointDoc,changedState)&&changedState.Pending,"An old receipt cannot confirm new offline edits");
try{DriveCheckpointStore.Confirm(checkpointFile,checkpointDoc,changedState,changedState.Current,cpReceipt with{Hash="invalid"});throw new Exception("Invalid receipt accepted");}catch(InvalidDataException){Check(changedState.Pending,"Invalid receipt cannot show saved in Drive");}
File.WriteAllText(checkpointFile,"{bad");Check(!DriveCheckpointStore.Restore(checkpointFile,checkpointDoc,changedState)&&Directory.GetFiles(root,"confirmed.drive.json.damaged-*").Length==1,"Damaged receipt is quarantined while the local document remains recoverable");
Check(SaveStatusPresentation.Describe(true,true,true,false,changedState).Contains("Local: guardando")&&SaveStatusPresentation.Describe(false,true,false,false,changedState).Contains("Estudio: confirmado")&&SaveStatusPresentation.Describe(false,false,false,false,changedState).Contains("sin conexión"),"Local, shared and Drive states are independently visible");
var reviewLocal=ProjectCodec.Clone(replacement);var reviewRemote=ProjectCodec.Clone(reviewLocal);reviewLocal.Scenes[0].Blocks[0].Text="Local proposal";reviewRemote.Scenes[0].Blocks[0].Text="Shared proposal";
var reviewValues=SharedScript.Elements(reviewRemote);var comparison=SyncReview.Create(reviewLocal,reviewValues);
Check(comparison.Differences.Count==1&&comparison.Differences[0].Local.Contains("Local proposal")&&comparison.Differences[0].Shared.Contains("Shared proposal"),"Conflict comparison shows both versions of the changed block");
Check(comparison.IsCurrent(reviewLocal,reviewValues),"Comparison pins the local and shared revisions");reviewLocal.Scenes[0].Blocks[0].Parenthetical="changed while reviewing";Check(!comparison.IsCurrent(reviewLocal,reviewValues),"Changed local content invalidates a conflict decision");reviewLocal.Scenes[0].Blocks[0].Parenthetical=replacement.Scenes[0].Blocks[0].Parenthetical;
var changedRemote=new Dictionary<string,string>(reviewValues);changedRemote["metadata"]=JsonSerializer.Serialize(new{Title="Another edit",reviewRemote.Authors,reviewRemote.Season,reviewRemote.Episode,reviewRemote.SceneNumberOffset});Check(!comparison.IsCurrent(reviewLocal,changedRemote),"A newer shared edit invalidates an open comparison");
foreach(var outcome in new[]{"forbidden","invalid","conflict"}){
 var op=Guid.NewGuid();var key="block:"+reviewLocal.Scenes[0].Blocks[0].Id;var file=Path.Combine(root,"outcome-"+outcome+".json");var rv=reviewValues.ToDictionary(e=>e.Key,e=>new{value=e.Value,revision=6});
 File.WriteAllText(file,JsonSerializer.Serialize(new{known=rv,bases=new Dictionary<string,int>{{key,5}},operation=new{type="edit",opId=op,changes=new[]{new{key,@base=5,value=SharedScript.Elements(reviewLocal)[key]}}},comments=new{}}));
 using var session=new LiveSession(file);await session.Accept(JsonSerializer.SerializeToElement(new{type="ack",opId=op,status=outcome,values=rv,history=Array.Empty<object>()}),reviewLocal,true);
 Check(session.Conflict==(outcome=="conflict")&&(outcome=="conflict"||session.Rejection!=null)&&session.Pending,"Only an explicit concurrency conflict is classified as conflict: "+outcome);
 var pinned=session.Review(reviewLocal);session.RetryLocal(reviewLocal,pinned);Check(!session.Conflict&&session.Rejection==null&&session.Pending&&!session.InFlight,"Reviewed local retry keeps changes but clears rejected operation: "+outcome);
 var final=await session.TakeRemote(reviewLocal,session.Review(reviewLocal));Check(final.Scenes[0].Blocks[0].Text=="Shared proposal"&&!session.Pending&&!session.Conflict,"Taking reviewed shared state preserves source identity and clears only resolved pending edits: "+outcome);
}
var receiptRace=new DriveSaveState();receiptRace.Observe("sent",clock);receiptRace.MarkChanged(clock.AddSeconds(1));DriveCheckpointStore.Confirm(checkpointFile,replacement,receiptRace,"sent",cpReceipt);Check(receiptRace.Pending,"Persisting a Drive receipt cannot clear typing made during publication");
var oversizedDoc=ProjectCodec.Clone(replacement);
oversizedDoc.Scenes[0].Blocks=Enumerable.Range(0,6).Select(_=>new ScriptBlock{Kind=BlockKind.Note,Text=new string('x',900_000)}).ToList();
var oversizedPath=Path.Combine(root,"oversized.cgs.json");
ProjectStore.Save(oversizedPath,oversizedDoc);
File.WriteAllText(oversizedPath+".pending","local");
PendingDriveQueue.Track(oversizedPath,oversizedDoc,"author");
var sends=0;
var sizeClient=new StudioClient(new ResponseHandler(_=>{sends++;throw new Exception("Oversized file reached HTTP");})){Session=client.Session};
await new PendingDriveQueue().RunOne([oversizedPath],_=>false,"author",async (path,job)=>{
 await sizeClient.Publish(ProjectStore.Read(path),null);return true;
},DateTimeOffset.UtcNow.AddMinutes(5));
var persistedSize=PendingDriveQueue.Read(oversizedPath);
Check(sends==0&&persistedSize?.Status.Contains("5",StringComparison.Ordinal)==true&&persistedSize.Status.Contains("CGS")&&File.Exists(oversizedPath+".pending")&&ProjectStore.Read(oversizedPath).Scenes[0].Blocks.Count==6,
 "Oversized native publication survives reopening with its actionable queue error and never sends the files");
await SharedContractTests.Run(root,Check);
await WorkflowTests.Run(root,Check);
await PendingDriveTests.Run(root,Check);
SyncInventoryTests.Run(root,Check);
await UsageTests.Run(Check);
await SceneReviewTests.Run(Check);
ChoiceTests.Run(Check);
ThemeTests.Run(Check);
SeasonSearchTests.Run(Check);
await DriveConflictTests.Run(Check,root);
await SelectiveResolutionTests.Run(root,Check);
await SharedCastTests.Run(root,Check);
await WindowsSignInTests.Run(Check);
Console.WriteLine($"{checks} checks passed; temporary fixtures: {root}");

sealed class FixtureHandler(byte[] bytes):HttpMessageHandler
{
 public bool Conflict,MultipartVerified;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){if(request.Method==HttpMethod.Get)return new(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(bytes)};if(request.Method==HttpMethod.Post){var form=(MultipartFormDataContent)request.Content!;var parts=new Dictionary<string,byte[]>();foreach(var part in form)parts[part.Headers.ContentDisposition!.Name!.Trim('"')]=await part.ReadAsByteArrayAsync(ct);using var zip=new ZipArchive(new MemoryStream(parts["word"]));MultipartVerified=zip.GetEntry("word/document.xml")!=null&&ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(parts["cgs"])).Identity!=null&&System.Text.Encoding.UTF8.GetString(parts["baseHash"])=="fixture-base";return new(Conflict?System.Net.HttpStatusCode.Conflict:System.Net.HttpStatusCode.OK){Content=new StringContent("{}")};}throw new NotSupportedException();}
}

sealed class ResponseHandler(Func<HttpRequestMessage,HttpResponseMessage> respond):HttpMessageHandler {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>Task.FromResult(respond(request));}
