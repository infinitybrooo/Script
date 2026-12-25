using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace InfinityScript.Client;
public record RemoteElement(string Value,int Revision);
public sealed class LiveSession : IDisposable
{
 bool disposed;readonly ClientWebSocket socket=new();readonly SemaphoreSlim sends=new(1);readonly CancellationTokenSource stop=new();readonly string file;readonly Uri endpoint;
 static readonly JsonSerializerOptions Json=new(){PropertyNameCaseInsensitive=true};
 Dictionary<string,RemoteElement> savedKnown=[],known=[];Dictionary<string,int> bases=[];Dictionary<string,string> originals=[];Dictionary<string,JsonElement> comments=[];JsonElement? operation;
 // Mark of the cast the last time this document matched the official one; absent in states saved by older builds.
 /// <summary>True while the document in memory is not yet stored on this device.</summary>
 public Func<bool>? Unsaved;
 // The stored mark never runs ahead of the stored document, or an old copy would look like an edit.
 string? castSaved;string? castSeen;const string castKey=SharedScript.CharactersKey;bool EditsCast=>Workflow?.Capabilities.Edit!=false;
 /// <summary>Only an oversized cast waits to be sent.</summary>
 public bool CastBlocked {get;private set;}
 public string? CastNotice {get;private set;}
 string? workflowRole;string workflowSub="";string? proposalOwner;bool proposalCaptured;long? proposalWorkflowVersion;
 public WorkflowSnapshot? Workflow {get;private set;}
 public long? WorkflowVersion=>Workflow?.Version;
 void PinWorkflow(){if(proposalCaptured)return;proposalCaptured=true;proposalWorkflowVersion=WorkflowVersion;proposalOwner=workflowSub;}
 public void ConfigureWorkflow(WorkflowSnapshot? snapshot,string? role,string sub){workflowRole=role;workflowSub=sub;if(snapshot!=null)Workflow=snapshot;if(proposalOwner!=null&&proposalOwner!=sub&&(proposalCaptured||Pending)){proposalWorkflowVersion=null;Rejection="Esta propuesta se guardó con otra cuenta. Conserva su texto y compara las versiones antes de enviarla.";}}
 void ReceiveWorkflow(JsonElement message,bool unsynced){if(!message.TryGetProperty("workflow",out _))return;var next=WorkflowSnapshot.FromMessage(message,workflowRole,workflowSub,Workflow?.Hash);if(proposalCaptured&&(Pending||unsynced)&&proposalWorkflowVersion!=next.Version){Rejection=WorkflowMessages.Describe("workflow_changed");Status=Rejection;}Workflow=next;Persist();}
 public bool Ready {get;private set;}public bool Conflict {get;private set;}public string? Rejection {get=>rejection??PermissionDenial;private set{rejection=value;PermissionDenial=null;}}
 string? PermissionDenial;string? rejection;public bool Pending=>operation!=null||bases.Count>0;public bool InFlight=>operation!=null;
 public DriveSaveReceipt? DriveReceipt {get;private set;}
 public string Status {get;private set;}="Conectando…";public List<JsonElement> History {get;private set;}=[];public string Presence {get;private set;}="";
 public Func<Task<ScriptProject>>? Bootstrap;public Action? AuthenticationLost;public Action<JsonElement>? Message;public Action<string>? Disconnected;
 public LiveSession(string file, Uri? localEndpoint = null) : this(file, localEndpoint ?? StudioClient.Endpoint,
  localEndpoint != null) {}
 internal LiveSession(string file, StudioClient client) : this(file, client.ServiceEndpoint, false) {}
 LiveSession(string file, Uri selectedEndpoint, bool requireLoopback){
  if(requireLoopback&&(!selectedEndpoint.IsLoopback||selectedEndpoint.Scheme!="http"||selectedEndpoint.AbsolutePath!="/"||selectedEndpoint.UserInfo.Length>0||selectedEndpoint.Query.Length>0||selectedEndpoint.Fragment.Length>0))
   throw new ArgumentException("El destino de ensayo debe ser HTTP loopback.");
  endpoint=selectedEndpoint;this.file=file;if(File.Exists(file))try{if(new FileInfo(file).Length>32*1024*1024)throw new InvalidDataException("Estado colaborativo demasiado grande.");using var data=JsonDocument.Parse(File.ReadAllText(file));if(data.RootElement.TryGetProperty("conflict",out var conflict))Conflict=conflict.GetBoolean();if(data.RootElement.TryGetProperty("originals",out var original))originals=original.Deserialize<Dictionary<string,string>>()??[];bases=data.RootElement.GetProperty("bases").Deserialize<Dictionary<string,int>>()??[];savedKnown=known=data.RootElement.TryGetProperty("known",out var priorRoom)?priorRoom.Deserialize<Dictionary<string,RemoteElement>>(Json)??[]:[];if(data.RootElement.TryGetProperty("castSeen",out var seenCast)&&seenCast.ValueKind==JsonValueKind.String)castSaved=castSeen=seenCast.GetString();if(data.RootElement.TryGetProperty("comments",out var storedComments))comments=storedComments.Deserialize<Dictionary<string,JsonElement>>()??[];if(data.RootElement.TryGetProperty("operation",out var op)&&op.ValueKind==JsonValueKind.Object)operation=op.Clone();if(data.RootElement.TryGetProperty("proposalOwner",out var owner)&&owner.ValueKind==JsonValueKind.String)proposalOwner=owner.GetString();if(data.RootElement.TryGetProperty("proposalCaptured",out var pc))proposalCaptured=pc.GetBoolean();if(data.RootElement.TryGetProperty("proposalWorkflowVersion",out var pv)&&pv.ValueKind==JsonValueKind.Number)proposalWorkflowVersion=pv.GetInt64();if((operation!=null||bases.Count>0)&&!proposalCaptured){proposalCaptured=true;if(operation is {} previous&&previous.TryGetProperty("workflowVersion",out var version)&&version.ValueKind==JsonValueKind.Number)proposalWorkflowVersion=version.GetInt64();}}catch(Exception ex)when(ex is JsonException or InvalidOperationException or KeyNotFoundException or InvalidDataException){LocalStateFile.Quarantine(file);Status="Se conservó un estado dañado; revisa la copia local antes de reconectar.";}}
 public async Task Connect(StudioSession session,ScriptProject doc,CancellationToken token=default){if(!SessionSafety.IsCurrent(session.Session,session.ExpiresAt))throw new StudioApiException(401,"Tu sesión terminó. Entra de nuevo para conectar el guion.");socket.Options.SetRequestHeader("Authorization","Bearer "+session.Session);socket.Options.CollectHttpResponseDetails=true;var uri=new Uri(endpoint.ToString().Replace("https://","wss://").Replace("http://","ws://")+$"v1/projects/{doc.Identity!.ProjectId}/documents/{doc.Id}/live");using var attempt=CancellationTokenSource.CreateLinkedTokenSource(stop.Token,token);try{await socket.ConnectAsync(uri,attempt.Token);}catch(WebSocketException)when(socket.HttpStatusCode==System.Net.HttpStatusCode.Unauthorized){throw new StudioApiException(401,"Tu sesión terminó. Entra de nuevo para conectar el guion.");}catch(WebSocketException)when(socket.HttpStatusCode==System.Net.HttpStatusCode.Forbidden){throw new StudioApiException(403,"Tu cuenta no tiene permiso para conectar este guion.");}connected=Environment.TickCount64;_ = Receive();}
 // Conectada y a la espera del primer estado: no hace falta abrir otra conexión.
 long connected;public bool Waiting=>!Ready&&connected>0&&Environment.TickCount64-connected<20000;
 async Task Receive(){try{var buffer=new byte[32768];while(!stop.IsCancellationRequested){using var output=new MemoryStream();WebSocketReceiveResult result;do{result=await socket.ReceiveAsync(buffer,stop.Token);if(result.MessageType==WebSocketMessageType.Close){if(result.CloseStatus==WebSocketCloseStatus.PolicyViolation)AuthenticationLost?.Invoke();throw new IOException("Colaboración desconectada");}output.Write(buffer,0,result.Count);if(output.Length>6*1024*1024)throw new IOException("Respuesta colaborativa demasiado grande");}while(!result.EndOfMessage);using var data=JsonDocument.Parse(output.ToArray());Message?.Invoke(data.RootElement.Clone());}}catch(Exception ex)when(ex is IOException or WebSocketException or OperationCanceledException or JsonException or InvalidOperationException or ObjectDisposedException){Ready=false;connected=0;if(!stop.IsCancellationRequested)Disconnected?.Invoke("Sin conexión · copia local conservada");}}
 public async Task Send(object value){await sends.WaitAsync(stop.Token);try{await socket.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)),WebSocketMessageType.Text,true,stop.Token);}finally{sends.Release();}}
 // Recuerda los pares ya comparados: cada mensaje repite casi todo el capítulo y solo el texto distinto se vuelve a interpretar.
 readonly System.Collections.Concurrent.ConcurrentDictionary<string,(string Left,string Right)> alike=new();
 bool Same(string key,string? left,string? right){if(left==right)return true;if(left==null||right==null)return false;if(alike.TryGetValue(key,out var pair)&&pair.Left==left&&pair.Right==right)return true;if(!SharedScript.Same(key,left,right))return false;alike[key]=(left,right);return true;}
 public Dictionary<string,string> WireElements(ScriptProject doc)=>SharedScript.Wire(doc,RemoteValues(),Same);
 // La disposición decide qué escenas y bloques existen: si coincide junto con cada elemento local, el guion es el mismo.
 bool Matches(Dictionary<string,string> remote,IEnumerable<KeyValuePair<string,string>> local)=>local.All(p=>remote.TryGetValue(p.Key,out var value)&&Same(p.Key,value,p.Value));
 public string Fingerprint(ScriptProject doc)=>SharedScript.Fingerprint(WireElements(doc));
 public void Capture(ScriptProject doc){if(busy){lateAll=true;return;}Bases(doc);}
 void Bases(ScriptProject doc){if(!Ready){if(Workflow!=null){PinWorkflow();Persist();}return;}foreach(var e in SharedScript.Elements(doc,known))if((!known.TryGetValue(e.Key,out var prior)||!Same(e.Key,prior.Value,e.Value))&&(e.Key!=castKey||SharedScript.ProposesCast(prior!.Value,e.Value,castSeen,EditsCast))){PinWorkflow();bases.TryAdd(e.Key,prior?.Revision??0);if(prior!=null)originals.TryAdd(e.Key,prior.Value);}Persist();}
 // Typing captures its concurrency base immediately without serializing the whole
 // episode or writing the collaboration cache on every keystroke. Flush/Accept
 // still capture and persist the complete state before sending or merging it.
 public void CaptureBlock(ScriptBlock block){if(busy){late.Add(block.Id);return;}if(!Ready){if(Workflow!=null){PinWorkflow();Persist();}return;}var key="block:"+block.Id;var value=JsonSerializer.Serialize(block,ProjectCodec.Options);if(!known.TryGetValue(key,out var prior)||!Same(key,prior.Value,value)){PinWorkflow();bases.TryAdd(key,prior?.Revision??0);if(prior!=null)originals.TryAdd(key,prior.Value);}}
 // Access may change while a snapshot is being applied. Keep the draft, block delivery.
 void CheckEditAccess(){
  if(PermissionDenial!=null&&EditsCast){PermissionDenial=null;if(!Conflict)Status=Summary();}
  if(Pending&&Workflow is {Capabilities.Edit:false}&&!Conflict){
   Status=Rejection??(PermissionDenial=WorkflowMessages.Describe("workflow_edit_forbidden"));
  }
 }
 public async Task Flush(ScriptProject doc){CastBlocked=false;Bases(doc);CheckEditAccess();if(!Ready||Conflict||Rejection!=null)return;if(Workflow?.Capabilities.Comment!=false)foreach(var c in comments.Values)await Send(c);if(Workflow is {Capabilities.Edit:false})return;if(operation!=null){await Send(operation.Value);return;}var current=WireElements(doc);var changes=SharedScript.BatchKeys(bases.Keys.Where(k=>current.ContainsKey(k)&&SharedScript.Sendable(k,current[k]))).Select(key=>new{key,@base=bases[key],value=current[key]}).ToArray();var oversized=bases.ContainsKey(castKey)&&current.TryGetValue(castKey,out var cast)&&!SharedScript.Sendable(castKey,cast);CastNotice=oversized?SharedScript.CharactersTooLarge:null;if(changes.Length==0){CastBlocked=oversized;if(oversized)Status=SharedScript.CharactersTooLarge;return;}operation=JsonSerializer.SerializeToElement(new{type="edit",structureVersion=1,opId=Guid.NewGuid(),workflowVersion=proposalCaptured?proposalWorkflowVersion:WorkflowVersion,changes});Persist();await Send(operation.Value);}
 public async Task<ScriptProject?> Accept(JsonElement msg,ScriptProject doc,bool unsynced){var type=msg.GetProperty("type").GetString();ReceiveWorkflow(msg,unsynced);if(type=="workflow"){CheckEditAccess();return null;}if(msg.TryGetProperty("drive",out var receipt)&&receipt.ValueKind==JsonValueKind.Object)DriveReceipt=receipt.Deserialize<DriveSaveReceipt>(Json);if(type=="drive")return null;if(type=="presence"){Presence=string.Join(" · ",msg.GetProperty("members").EnumerateArray().Select(p=>p.GetProperty("name").GetString()).Distinct());return null;}if(!msg.TryGetProperty("values",out var v))return null;var remote=v.Deserialize<Dictionary<string,RemoteElement>>(Json)??[];if(remote.Count==0){if(type=="ack"&&msg.TryGetProperty("error",out var initError)&&WorkflowMessages.IsWorkflow(initError.GetString())){Rejection=WorkflowMessages.Describe(initError.GetString());Status=Rejection;Persist();return null;}if(type=="ack"){Status=msg.TryGetProperty("status",out var reason)&&reason.GetString()=="forbidden"?"Tu rol no permite iniciar el documento compartido. Pide a un editor que lo abra primero.":"El servidor rechazó la estructura del guion. Reconecta o actualiza la aplicación; tu copia local se conserva.";return null;}if(Workflow is {Capabilities.Edit:false}){CheckEditAccess();if(unsynced)Status=Rejection??(PermissionDenial=WorkflowMessages.Describe("workflow_edit_forbidden"));return null;}var initial=doc;if(Workflow?.Managed==true){if(unsynced&&!proposalCaptured){proposalCaptured=true;proposalWorkflowVersion=null;}initial=Bootstrap!=null?await Bootstrap():throw new IOException("La sala necesita la revisión oficial antes de comparar; tu copia local se conserva.");if(initial.Id!=doc.Id||initial.Identity?.ProjectId!=doc.Identity?.ProjectId)throw new IOException("La revisión inicial pertenece a otro capítulo.");}Persist();await Send(new{type="init",opId=Guid.NewGuid(),workflowVersion=WorkflowVersion,values=SharedScript.Elements(initial)});return null;}
 if(type=="ack"&&msg.TryGetProperty("opId",out var commentId)&&comments.ContainsKey(commentId.GetString()??"")){if(msg.GetProperty("status").GetString() is "accepted" or "duplicate")comments.Remove(commentId.GetString()!);else Status="Comentario pendiente: revisa tus permisos";}if(!Ready&&unsynced&&!proposalCaptured){proposalCaptured=true;proposalWorkflowVersion=null;if(Workflow?.Managed==true){Rejection=WorkflowMessages.Describe("workflow_changed");Status=Rejection;}}Bases(doc);
 var shared=remote.TryGetValue(castKey,out var room)&&SharedScript.ValidCast(room.Value);var local=shared?SharedScript.Elements(doc,remote):SharedScript.Elements(doc);
 // A document still equal to the room it last saw matched it, even if that was never recorded.
 if(known.TryGetValue(castKey,out var before)&&SharedScript.ValidCast(before.Value)&&SharedScript.CastText(doc) is var held&&Same(castKey,before.Value,held))castSeen=SharedScript.CastMark(held);
 var matches=shared&&Same(castKey,room!.Value,local[castKey]);if(matches)castSeen=SharedScript.CastMark(local[castKey]);
 if(!shared||!EditsCast||matches){bases.Remove(castKey);originals.Remove(castKey);}
 // Without a base the cast is decided on every message, so edits made offline are noticed too.
 SharedScript.CastChoice? cast=shared&&!bases.ContainsKey(castKey)?SharedScript.DecideCast(doc,room!.Value,castSeen,EditsCast,unsynced):null;
 if(room==null&&operation is {} stale&&SharedScript.DropsWithCast(stale,k=>remote.GetValueOrDefault(k)?.Revision??0))operation=null;
 // Clear a stale conflict only when every active local element already matches the server.
 if((operation==null||Conflict)&&Matches(remote.ToDictionary(p=>p.Key,p=>p.Value.Value),local.Where(p=>p.Key!=castKey||cast!=SharedScript.CastChoice.TakeRoom))){bases.Clear();operation=null;Conflict=false;proposalCaptured=false;proposalWorkflowVersion=null;if(Rejection?.Contains("etapa")==true||Rejection?.Contains("capítulo")==true)Rejection=null;}
 var merged=remote.ToDictionary(p=>p.Key,p=>p.Value.Value);
 if((Ready&&type=="snapshot"&&bases.ContainsKey("layout"))||!Ready&&(unsynced||Pending)){
  foreach(var (key,basis) in SharedScript.OfflineBases(local,merged,bases,key=>remote[key].Revision,key=>known.GetValueOrDefault(key)?.Value,operation:operation,
     conflict:()=>{Conflict=true;Status="Conflicto · ambas versiones se conservan";},layoutOnly:Ready)){
   bases[key]=basis.Revision;if(basis.Original!=null)originals[key]=basis.Original;
  }
 }
 if(type=="ack"&&operation!=null&&msg.GetProperty("opId").GetString()==operation.Value.GetProperty("opId").GetString()){var status=msg.GetProperty("status").GetString();if(status is "accepted" or "duplicate"){foreach(var c in operation.Value.GetProperty("changes").EnumerateArray()){var key=c.GetProperty("key").GetString()!;if(Same(key,local.GetValueOrDefault(key),c.GetProperty("value").GetString())||key==castKey&&!shared)bases.Remove(key);else{var sent=c.GetProperty("value").GetString()!;var kept=remote.TryGetValue(key,out var actual)&&Same(key,actual.Value,sent);
  // Someone changed it after this send was accepted: the later local edit must not overwrite that unseen.
  bases[key]=kept?remote[key].Revision:0;originals[key]=kept?remote[key].Value:sent;}}operation=null;
     if(status=="duplicate"&&SharedScript.MissingPendingNode(local,merged,bases.Keys)){
         bases["layout"]=0;Conflict=true;Status="Conflicto · ambas versiones se conservan";
     }
 }else if(SyncOutcome.IsConflict(status)){Conflict=true;Status="Conflicto · ambas versiones se conservan";}else{Rejection=msg.TryGetProperty("error",out var workflowError)&&WorkflowMessages.IsWorkflow(workflowError.GetString())?WorkflowMessages.Describe(workflowError.GetString()):SyncOutcome.Rejection(status);Status=Rejection;}}
 if(cast is SharedScript.CastChoice.Send){PinWorkflow();bases[castKey]=room!.Revision;originals[castKey]=room.Value;}else if(cast==SharedScript.CastChoice.Ask){PinWorkflow();bases[castKey]=0;}
 // Without a shared cast, the official one is the document's own while everything is saved in Drive.
 if(room==null&&!unsynced&&!Pending)castSeen=SharedScript.CastMark(SharedScript.CastText(doc));
 if(operation==null)foreach(var key in bases.Keys.Where(k=>k!=castKey&&!local.ContainsKey(k)).ToArray())bases.Remove(key);
 if(bases.Count==0&&operation==null){proposalCaptured=false;proposalWorkflowVersion=null;}foreach(var key in bases.Keys)if(local.TryGetValue(key,out var value))merged[key]=value;if(!shared)merged.Remove(castKey);
 foreach(var key in originals.Keys.Where(k=>!bases.ContainsKey(k)).ToArray())originals.Remove(key);known=remote;Ready=true;History=msg.GetProperty("history").EnumerateArray().Select(j=>j.Clone()).ToList();if(room!=null&&!shared)CastNotice=SharedScript.CharactersInvalid;else if(CastNotice==SharedScript.CharactersInvalid)CastNotice=null;CheckEditAccess();if(!Conflict&&Rejection==null)Status=Summary();
 var unchanged=Matches(merged,local);
 // The caller saves an applied document after Accept returns. Keep the disk baseline until then.
 Persist(unchanged);
 if(unchanged)return null;
 try{var applied=SharedScript.Apply(doc,merged);return ProjectEquivalence.SameContent(doc,applied)?null:applied;}catch(InvalidDataException){Conflict=true;Status="Conflicto de estructura · conserva tu copia y revisa";return null;}
 }
 string Summary()=>CastNotice??(Pending?"Colaboración · cambios pendientes":"Colaboración · confirmada");
 // Call once the document, with what arrived from the room, is safely stored.
 public void Settle(ScriptProject doc){
  if(known.TryGetValue(castKey,out var room)&&SharedScript.ValidCast(room.Value)){
   var mine=SharedScript.CastText(doc);if(Same(castKey,room.Value,mine))castSeen=SharedScript.CastMark(mine);
  }
  if(savedKnown!=known||castSaved!=castSeen)Persist();
 }
 // Desde una interfaz: el trabajo pesado va fuera de su hilo, sobre una copia del guion. Lo que se edite entretanto
 // se incorpora al terminar con la versión que el autor tenía delante, para no pisar un cambio ajeno sin avisar.
 // Se llama siempre desde el hilo que edita y de una en una. «read» devuelve null si el guion ya no es el mismo.
 /// <summary>Cambia con cada intercambio: sirve para no repetir comprobaciones.</summary>
 public int Exchanges {get;private set;}
 bool busy,lateAll;internal Action? Working;readonly HashSet<Guid> late=[];
 public Task AcceptInBackground(JsonElement msg,Func<ScriptProject?> read,bool unsynced,Action<ScriptProject> apply)=>Background(read,copy=>Accept(msg,copy,unsynced),apply);
 public Task CaptureInBackground(Func<ScriptProject?> read)=>Background(read,copy=>{Bases(copy);return Task.FromResult<ScriptProject?>(null);},null);
 public Task FlushInBackground(Func<ScriptProject?> read)=>Background(read,async copy=>{await Flush(copy);return null;},null);
 async Task Background(Func<ScriptProject?> read,Func<ScriptProject,Task<ScriptProject?>> work,Action<ScriptProject>? apply)
 {
  if(busy)throw new InvalidOperationException("La colaboración ya está trabajando.");
  if(read() is not {} current)return;
  var before=ProjectSnapshot.Of(current);var seen=known;busy=true;lateAll=false;late.Clear();
  try{
   var result=await Task.Run(()=>{Working?.Invoke();return work(before);});
   // Una edición que no es de un solo bloque obliga a comparar otra vez el guion entero.
   while(lateAll&&Ready){
    lateAll=false;late.Clear();if((current=read())==null)return;
    var copy=ProjectSnapshot.Of(current);
    result=await Task.Run(()=>{
     var shared=known.TryGetValue(castKey,out var room)&&SharedScript.ValidCast(room.Value);
     var was=shared?SharedScript.Elements(before,known):SharedScript.Elements(before);var now=shared?SharedScript.Elements(copy,known):SharedScript.Elements(copy);
     foreach(var p in now)if(p.Key!=castKey||EditsCast)Rebase(p.Key,was.GetValueOrDefault(p.Key),p.Value,seen);
     Persist(false);
     var merged=known.ToDictionary(p=>p.Key,p=>p.Value.Value);foreach(var key in bases.Keys)if(now.TryGetValue(key,out var value))merged[key]=value;if(!shared)merged.Remove(castKey);
     if(apply==null||Conflict||Matches(merged,now))return null;
     try{return SharedScript.Apply(copy,merged);}catch(InvalidDataException){Conflict=true;Status="Conflicto de estructura · conserva tu copia y revisa";return null;}
    });
   }
   if((current=read())==null)return;
   if(late.Count>0){
    var was=Blocks(before,late);var now=Blocks(current,late);var into=result==null?null:Blocks(result,late);
    foreach(var (id,block) in now){
     if(Ready)Rebase("block:"+id,was.TryGetValue(id,out var old)?JsonSerializer.Serialize(old.List[old.Index],ProjectCodec.Options):null,JsonSerializer.Serialize(block.List[block.Index],ProjectCodec.Options),seen);
     if(into!=null){
      if(into.TryGetValue(id,out var target))target.List[target.Index]=block.List[block.Index];
      else{bases.TryAdd("layout",0);result=null;}
     }
    }
   }
   if(late.Count>0&&Ready)Persist(result==null);
   CheckEditAccess();
   if(result!=null)apply?.Invoke(result);
   if(Ready&&!Conflict&&Rejection==null)Status=Summary();
  }finally{busy=false;Exchanges++;}
 }
 static Dictionary<Guid,(List<ScriptBlock> List,int Index)> Blocks(ScriptProject doc,HashSet<Guid> ids){var found=new Dictionary<Guid,(List<ScriptBlock>,int)>();foreach(var scene in doc.Scenes)for(var i=0;i<scene.Blocks.Count;i++)if(ids.Contains(scene.Blocks[i].Id))found[scene.Blocks[i].Id]=(scene.Blocks,i);return found;}
 void Rebase(string key,string? was,string now,Dictionary<string,RemoteElement> seen)
 {
  var prior=known.GetValueOrDefault(key);if(Same(key,prior?.Value,now)||bases.ContainsKey(key))return;
  // El autor no lo tocó: la diferencia es del servidor y ya llega con el resultado.
  if(was==now)return;
  PinWorkflow();
  // Si antes de editar ya coincidía con el servidor, la base es la vigente; si no, la que se veía.
  var basis=was!=null&&Same(key,prior?.Value,was)?prior:key==castKey?null:seen.GetValueOrDefault(key);
  bases[key]=basis?.Revision??0;if(basis!=null)originals.TryAdd(key,basis.Value);
 }
 public async Task Comment(string target,string kind,string text){if(Workflow is {Capabilities.Comment:false})throw new IOException(WorkflowMessages.Describe("workflow_comment_forbidden"));var op=JsonSerializer.SerializeToElement(new{type="comment",opId=Guid.NewGuid(),workflowVersion=WorkflowVersion,target,kind,text});comments[op.GetProperty("opId").GetString()!]=op;Persist();if(Ready)await Send(op);}
 public Dictionary<string,string> RemoteValues()=>known.ToDictionary(p=>p.Key,p=>p.Value.Value);
 public SyncReview Review(ScriptProject local)=>SyncReview.Create(local,RemoteValues(),originals);
 public void RetryLocal(ScriptProject local,SyncReview review){if(Workflow is {Capabilities.Edit:false})throw new IOException(WorkflowMessages.Describe("workflow_edit_forbidden"));if(!review.IsCurrent(local,RemoteValues()))throw new IOException("Las versiones cambiaron. Abre de nuevo la comparación.");proposalCaptured=true;proposalWorkflowVersion=WorkflowVersion;proposalOwner=workflowSub;foreach(var key in bases.Keys.ToArray())bases[key]=known.GetValueOrDefault(key)?.Revision??0;operation=null;Conflict=false;Rejection=null;Persist();Status="Propuesta local pendiente de confirmación";}
 public async Task<ScriptProject> TakeRemote(ScriptProject local,SyncReview? review=null){if(review!=null&&!review.IsCurrent(local,RemoteValues()))throw new IOException("Las versiones cambiaron. Abre de nuevo la comparación.");var result=SharedScript.Apply(local,RemoteValues());bases.Clear();originals.Clear();operation=null;Conflict=false;Rejection=null;proposalCaptured=false;proposalWorkflowVersion=null;Persist();await Task.CompletedTask;return result;}
 public ScriptProject Resolve(ScriptProject local,SyncReview review,IReadOnlyDictionary<string,bool> choices){if(Workflow is {Capabilities.Edit:false})throw new IOException(WorkflowMessages.Describe("workflow_edit_forbidden"));proposalCaptured=true;proposalWorkflowVersion=WorkflowVersion;proposalOwner=workflowSub;var remote=RemoteValues();var result=SelectiveResolution.Build(local,remote,review,choices);bases.Clear();originals.Clear();operation=null;Conflict=false;Rejection=null;var shared=remote.TryGetValue(castKey,out var room)&&SharedScript.ValidCast(room);if(shared&&Same(castKey,room,SharedScript.CastText(result)))castSeen=SharedScript.CastMark(room!);foreach(var pair in SharedScript.Elements(result,remote))if((pair.Key!=castKey||shared)&&!Same(pair.Key,pair.Value,remote.GetValueOrDefault(pair.Key))){bases[pair.Key]=known.GetValueOrDefault(pair.Key)?.Revision??0;if(remote.TryGetValue(pair.Key,out var before))originals[pair.Key]=before;}Persist();Status="Resolución pendiente de confirmación";return result;}
 void Persist(bool remember=true){if(Unsaved?.Invoke()!=true){castSaved=castSeen;if(remember)savedKnown=known;}LocalStateFile.Write(file,new{known=savedKnown,bases,operation,conflict=Conflict,comments,originals,castSeen=castSaved,proposalCaptured,proposalWorkflowVersion,proposalOwner});}
 public void Dispose(){if(disposed)return;disposed=true;stop.Cancel();socket.Abort();socket.Dispose();stop.Dispose();}
}
