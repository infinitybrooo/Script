using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed record SharedElement(string Value,int Revision);
internal sealed class LiveDocument
{
    internal bool ProposalCaptured;internal long? ProposalWorkflowVersion;internal string? ProposalOwner;internal required DocumentSession Session;internal LabSocket? Socket;internal Dictionary<string,SharedElement> Known=[];internal Dictionary<string,int> Bases=[];internal Dictionary<string,string> Originals=[];internal JsonElement? Pending;internal List<JsonElement> History=[];internal string Status="Sin conectar",Presence="";internal bool Ready,Conflict;internal string? Rejection {get=>rejection??PermissionDenial;set{rejection=value;PermissionDenial=null;}}
 internal string? PermissionDenial;string? rejection;internal Guid ConnectionId;internal DriveSaveReceipt? DriveReceipt;
    // Mark of the cast the last time this document matched the official one; absent in states saved by older builds.
    internal string? CastSeen;
    internal Dictionary<string,string> Marks=[];
    internal Dictionary<string,SharedElement>? MarkedRoom;
    internal (string Path,string State,Dictionary<string,string> Marks,long Size,DateTime Modified)? Written;
    // The stored mark never runs ahead of the stored document, or an old copy would look like an edit.
    internal string? CastSaved;internal bool CastBlocked;
    internal bool EditsCast=>Session.Workflow?.Capabilities.Edit!=false;
    // The cast is compared on every send cycle; the last pair found equal is not parsed again.
    (string Room,string Local)? alikeCast;
    internal bool Same(string key,string room,string local){if(key!=SharedScript.CharactersKey)return SharedScript.Same(key,room,local);if(alikeCast==(room,local))return true;if(!SharedScript.Same(key,room,local))return false;alikeCast=(room,local);return true;}
}
internal sealed partial class StudioAccount
{
    internal Task<StudioIdentity> UpdateJob(string title)=>Request<StudioIdentity>(System.Net.Http.HttpMethod.Patch,"v1/me/profile",new {jobTitle=title},CancellationToken.None);
    internal async Task<LabSocket> OpenScript(Guid project,Guid document,Action<JsonElement> message,Action<string> status){var session=await Session()??throw new IOException("Inicia sesión con Google.");var socket=new LabSocket {Message=message,Status=status,MaxMessageBytes=6*1024*1024};try{await socket.Connect(new Uri(_http.BaseAddress!.ToString().Replace("https://","wss://").Replace("http://","ws://")+$"v1/projects/{project}/documents/{document}/live"),session.Session);return socket;}catch(StudioSessionExpiredException){socket.Dispose();if(ReferenceEquals(_session,session)){_session=null;await _store.DeleteAsync<StudioSession>("session");}throw;}catch{socket.Dispose();throw;}}
}
public partial class MainWindow
{
    StudioAccount? _nativeAccountOverride;StudioAccount NativeAccount=>_nativeAccountOverride??_identityAccount;
    readonly Dictionary<Guid,LiveDocument> _live=[];readonly DispatcherTimer _liveTimer=new(){Interval=TimeSpan.FromMilliseconds(800)};bool _receivingLive,_flushingLive;
    static readonly JsonSerializerOptions LiveJson=new(){PropertyNameCaseInsensitive=true};
    void InitializeNativeCollaboration(){_liveTimer.Tick+=async(_,_)=>{if(_flushingLive)return;_flushingLive=true;try{foreach(var l in _live.Values.ToList())await FlushLive(l);}finally{_flushingLive=false;}};_liveTimer.Start();Closed+=(_,_)=>{_liveTimer.Stop();foreach(var l in _live.Values){PersistLive(l);l.Socket?.Dispose();}};}
    Dictionary<string,string> LiveWireElements(LiveDocument l,ScriptProject doc)=>SharedScript.Wire(doc,l.Known.ToDictionary(p=>p.Key,p=>p.Value.Value),l.Same);
    void PersistLive(LiveDocument l)
    {
        if(l.Session.Path.Length==0)return;
        if(!l.Session.Dirty){
            l.CastSaved=l.CastSeen;
            // Known is replaced on receipt. Hash once per saved room, never per keystroke.
            if(l.Known.Count!=0&&l.MarkedRoom!=l.Known){
                l.Marks=l.Known.Where(p=>p.Key!=SharedScript.CharactersKey).ToDictionary(p=>p.Key,p=>
                    l.MarkedRoom?.GetValueOrDefault(p.Key)?.Value==p.Value.Value&&l.Marks.TryGetValue(p.Key,out var mark)
                        ?mark:SharedScript.ElementMark(p.Value.Value));
                l.MarkedRoom=l.Known;
            }
        }
        var path=l.Session.Path+".live.json";
        var state=JsonSerializer.Serialize(new{l.Bases,l.Pending,l.Conflict,l.Originals,CastSeen=l.CastSaved,l.ProposalCaptured,l.ProposalWorkflowVersion,l.ProposalOwner});
        // Typing another character in the same block does not change recovery state.
        var disk=new FileInfo(path);
        if(disk.Exists&&l.Written==(path,state,l.Marks,disk.Length,disk.LastWriteTimeUtc))return;
        LocalStateFile.Write(path,new{l.Bases,l.Pending,l.Conflict,l.Originals,CastSeen=l.CastSaved,l.ProposalCaptured,l.ProposalWorkflowVersion,l.ProposalOwner,l.Marks});
        disk.Refresh();
        l.Written=(path,state,l.Marks,disk.Length,disk.LastWriteTimeUtc);
    }
    void CaptureLiveChanges(DocumentSession session,bool cast=true){if(_receivingLive||session.Project.Identity?.ProjectId==null)return;var l=NativeLink(session);if(!l.Ready){PinWorkflowProposal(l);PersistLive(l);return;}foreach(var e in cast?SharedScript.Elements(session.Project,l.Known):SharedScript.Elements(session.Project))if((!l.Known.TryGetValue(e.Key,out var k)||!l.Same(e.Key,k.Value,e.Value))&&(e.Key!=SharedScript.CharactersKey||SharedScript.ProposesCast(k!.Value,e.Value,l.CastSeen,l.EditsCast))){PinWorkflowProposal(l);l.Bases.TryAdd(e.Key,k?.Revision??0);if(k!=null)l.Originals.TryAdd(e.Key,k.Value);}PersistLive(l);}
    LiveDocument NativeLink(DocumentSession session){if(_live.TryGetValue(session.Project.Id,out var existing))return existing;var l=new LiveDocument{Session=session};
        try{var saved=session.Path+".live.json";if(File.Exists(saved)){if(new FileInfo(saved).Length>32*1024*1024)throw new InvalidDataException("Estado colaborativo demasiado grande.");using var data=JsonDocument.Parse(File.ReadAllText(saved));if(data.RootElement.TryGetProperty("Conflict",out var conflict))l.Conflict=conflict.GetBoolean();if(data.RootElement.TryGetProperty("Marks",out var marks))l.Marks=marks.Deserialize<Dictionary<string,string>>()??[];if(data.RootElement.TryGetProperty("Originals",out var originals))l.Originals=originals.Deserialize<Dictionary<string,string>>()??[];if(data.RootElement.TryGetProperty("CastSeen",out var seenCast)&&seenCast.ValueKind==JsonValueKind.String)l.CastSaved=l.CastSeen=seenCast.GetString();l.Bases=data.RootElement.GetProperty("Bases").Deserialize<Dictionary<string,int>>()??[];if(data.RootElement.TryGetProperty("Pending",out var p)&&p.ValueKind==JsonValueKind.Object)l.Pending=p.Clone();if(data.RootElement.TryGetProperty("ProposalOwner",out var owner)&&owner.ValueKind==JsonValueKind.String)l.ProposalOwner=owner.GetString();if(data.RootElement.TryGetProperty("ProposalCaptured",out var captured))l.ProposalCaptured=captured.GetBoolean();if(data.RootElement.TryGetProperty("ProposalWorkflowVersion",out var version)&&version.ValueKind==JsonValueKind.Number)l.ProposalWorkflowVersion=version.GetInt64();if((l.Pending!=null||l.Bases.Count>0)&&!l.ProposalCaptured){l.ProposalCaptured=true;if(l.Pending is {} prior&&prior.TryGetProperty("workflowVersion",out var v)&&v.ValueKind==JsonValueKind.Number)l.ProposalWorkflowVersion=v.GetInt64();}}}catch(Exception ex)when(ex is JsonException or InvalidDataException or KeyNotFoundException or InvalidOperationException){LocalStateFile.Quarantine(session.Path+".live.json");l.Rejection="Se conservó un estado de recuperación dañado; compara la copia local antes de enviarla.";}
        _live[session.Project.Id]=l;return l;}
    readonly SemaphoreSlim connectingNative=new(1,1);
    async Task ConnectNativeScript(DocumentSession? target=null){await connectingNative.WaitAsync();try{await ConnectNativeScriptCore(target);}finally{connectingNative.Release();}}
    async Task ConnectNativeScriptCore(DocumentSession? target=null)
    {
        var session=target??_session;if(_live.TryGetValue(session.Project.Id,out var connected)&&connected.Ready&&connected.Socket?.Connected==true&&!connected.Conflict)return;if(session.Project.Identity?.ProjectId is not Guid project)throw new IOException("Incorpora el guion a un proyecto sincronizado primero.");if(!SaveSession(session))throw new IOException("Guarda primero la copia local.");await RefreshWorkflow(session);
        var l=NativeLink(session);if(l.ProposalOwner!=null&&l.ProposalOwner!=_profile?.Sub&&(l.ProposalCaptured||l.Pending!=null||l.Bases.Count>0)){l.ProposalWorkflowVersion=null;l.Rejection="Esta propuesta se guardó con otra cuenta. Conserva su texto y revisa las versiones antes de enviarla.";}
        l.Socket?.Dispose();l.Ready=false;l.Status="Conectando este guion…";var instance=l;var connectionId=Guid.NewGuid();l.ConnectionId=connectionId;var queued=new List<JsonElement>();var attached=false;l.Socket=await NativeAccount.OpenScript(project,session.Project.Id,j=>Dispatcher.InvokeAsync(()=>{if(instance.ConnectionId!=connectionId)return;if(!attached)queued.Add(j);else ReceiveNative(instance,j);}),s=>Dispatcher.InvokeAsync(()=>{if(instance.ConnectionId!=connectionId)return;if(instance.Rejection==null&&!instance.Conflict)instance.Status=s;RefreshLivePanel();}));attached=true;foreach(var message in queued)ReceiveNative(l,message);if(l.Rejection==null&&!l.Conflict)l.Status=l.Ready?"Colaboración · conexión recuperada":"Conectado · esperando revisión";RefreshLivePanel();
    }
    bool CheckLiveEditAccess(LiveDocument l)
    {
        if(l.PermissionDenial!=null&&CanWriteDocument(l.Session)){
            l.PermissionDenial=null;
            l.Status="Colaboración · permiso recuperado";
            return true;
        }
        if((l.Pending!=null||l.Bases.Count>0)&&!CanWriteDocument(l.Session)&&!l.Conflict){
            l.Status=l.Rejection??(l.PermissionDenial=WorkflowMessages.Describe("workflow_edit_forbidden"));
        }
        return false;
    }
    async Task FlushLive(LiveDocument l){l.CastBlocked=false;if(l.Socket==null||!l.Ready||l.Pending!=null||l.Conflict||l.Rejection!=null||!CanWriteDocument(l.Session))return;CaptureLiveChanges(l.Session);if(l.Bases.Count==0)return;var current=LiveWireElements(l,l.Session.Project);var changes=SharedScript.BatchKeys(l.Bases.Keys.Where(k=>current.ContainsKey(k)&&SharedScript.Sendable(k,current[k]))).Select(key=>new {key,@base=l.Bases[key],value=current[key]}).ToArray();if(changes.Length==0){l.CastBlocked=l.Bases.ContainsKey(SharedScript.CharactersKey)&&current.TryGetValue(SharedScript.CharactersKey,out var cast)&&!SharedScript.Sendable(SharedScript.CharactersKey,cast);if(l.CastBlocked&&l.Status!=SharedScript.CharactersTooLarge){l.Status=SharedScript.CharactersTooLarge;RefreshLivePanel();}return;}l.Pending=JsonSerializer.SerializeToElement(new {type="edit",structureVersion=1,opId=Guid.NewGuid(),workflowVersion=l.ProposalCaptured?l.ProposalWorkflowVersion:l.Session.Workflow?.Version,changes});PersistLive(l);try{await l.Socket.Send(l.Pending.Value);l.Status="Confirmando cambios…";}catch{l.Status="Sin conexión · cambios locales conservados";}RefreshLivePanel();}
    async void ReceiveNative(LiveDocument l,JsonElement msg)
    {
        try{var type=msg.GetProperty("type").GetString();ReceiveWorkflowState(l,msg);if(type=="workflow"){if(CheckLiveEditAccess(l)&&l.Ready&&!l.Conflict&&l.Pending!=null)await l.Socket!.Send(l.Pending.Value);RefreshLivePanel();return;}if(msg.TryGetProperty("drive",out var receipt)&&receipt.ValueKind==JsonValueKind.Object)l.DriveReceipt=receipt.Deserialize<DriveSaveReceipt>(LiveJson);if(type=="drive"){RefreshDriveIndicator(l.Session);RefreshLivePanel();return;}if(type=="presence"){l.Presence=string.Join(" · ",msg.GetProperty("members").EnumerateArray().Select(m=>m.GetProperty("name").GetString()).Distinct());RefreshLivePanel();return;}
            if(!msg.TryGetProperty("values",out var values))return;var remote=values.Deserialize<Dictionary<string,SharedElement>>(LiveJson)??[];
            if(remote.Count==0&&type=="ack"&&msg.TryGetProperty("error",out var initError)&&WorkflowMessages.IsWorkflow(initError.GetString())){l.Rejection=WorkflowMessages.Describe(initError.GetString());l.Status=l.Rejection;RefreshLivePanel();return;}if(remote.Count==0&&type=="ack"){l.Status=msg.TryGetProperty("status",out var reason)&&reason.GetString()=="forbidden"?"Tu rol no permite iniciar el documento compartido":"El servidor rechazó la estructura. Tu copia local está conservada; actualiza y reconecta.";RefreshLivePanel();return;}
            if(remote.Count==0&&!CanWriteDocument(l.Session)){
                CheckLiveEditAccess(l);
                if(l.Session.Dirty||File.Exists(l.Session.Path+".pending"))l.Status=l.Rejection??(l.PermissionDenial=WorkflowMessages.Describe("workflow_edit_forbidden"));
                RefreshLivePanel();return;
            }
            if(remote.Count==0){var initial=l.Session.Project;if(l.Session.Workflow?.Managed==true){if(File.Exists(l.Session.Path+".pending")&&!l.ProposalCaptured){l.ProposalCaptured=true;l.ProposalWorkflowVersion=null;}initial=await NativeAccount.CurrentScript(l.Session.Project.Identity!.ProjectId!.Value,l.Session.Project.Id);}PersistLive(l);await l.Socket!.Send(new {type="init",opId=Guid.NewGuid(),workflowVersion=l.Session.Workflow?.Version,values=SharedScript.Elements(initial)});return;}
            if(type=="ack"&&msg.TryGetProperty("opId",out var commentId)&&_pendingComments.Remove(commentId.GetString()??"",out var comment)){if(msg.GetProperty("status").GetString() is "accepted" or "duplicate"){if(_commentText?.Text==comment)_commentText.Clear();}else{_commentDraft=comment;l.Status="Comentario no confirmado · revisa tus permisos";}}
            const string castKey=SharedScript.CharactersKey;var shared=remote.TryGetValue(castKey,out var room)&&SharedScript.ValidCast(room.Value);var local=shared?SharedScript.Elements(l.Session.Project,remote):SharedScript.Elements(l.Session.Project);
            // A document still equal to the room it last saw matched it, even if that was never recorded.
            if(l.Known.TryGetValue(castKey,out var before)&&SharedScript.ValidCast(before.Value)&&SharedScript.CastText(l.Session.Project) is var held&&l.Same(castKey,before.Value,held))l.CastSeen=SharedScript.CastMark(held);
            var matches=shared&&l.Same(castKey,room!.Value,local[castKey]);if(matches)l.CastSeen=SharedScript.CastMark(local[castKey]);
            if(!shared||!l.EditsCast||matches){l.Bases.Remove(castKey);l.Originals.Remove(castKey);}
            // Without a base the cast is decided on every message, so edits made offline are noticed too.
            var unsent=File.Exists(l.Session.Path+".pending")||l.Session.Dirty||DriveState(l.Session).Pending;
            SharedScript.CastChoice? cast=shared&&!l.Bases.ContainsKey(castKey)?SharedScript.DecideCast(l.Session.Project,room!.Value,l.CastSeen,l.EditsCast,unsent):null;
            if(room==null&&l.Pending is {} stale&&SharedScript.DropsWithCast(stale,k=>remote.GetValueOrDefault(k)?.Revision??0))l.Pending=null;
            if((l.Pending==null||l.Conflict)&&local.All(p=>p.Key==castKey&&cast==SharedScript.CastChoice.TakeRoom||remote.TryGetValue(p.Key,out var r)&&SharedScript.Same(p.Key,p.Value,r.Value))){l.Bases.Clear();l.Pending=null;l.Conflict=false;l.Rejection=null;l.ProposalCaptured=false;l.ProposalWorkflowVersion=null;}
            var merged=remote.ToDictionary(p=>p.Key,p=>p.Value.Value);
            // An unconfirmed Drive copy is not an unsent edit: every newly opened document starts that way.
            if((l.Ready&&type=="snapshot"&&l.Bases.ContainsKey("layout"))||!l.Ready&&(l.Session.Dirty||File.Exists(l.Session.Path+".pending")||l.Pending!=null||l.Bases.Count>0)){
                foreach(var (key,basis) in SharedScript.OfflineBases(local,merged,l.Bases,key=>remote[key].Revision,key=>l.Known.GetValueOrDefault(key)?.Value,l.Marks,l.Pending,
                conflict:()=>{l.Conflict=true;l.Status="Conflicto · ambas versiones se conservan";},layoutOnly:l.Ready)){
                    l.Bases[key]=basis.Revision;
                    if(basis.Original!=null)l.Originals[key]=basis.Original;
                }
            }
            if(type=="ack"&&msg.GetProperty("status").GetString() is string status){var same=l.Pending is JsonElement p&&msg.GetProperty("opId").GetString()==p.GetProperty("opId").GetString();if(same&&status is "accepted" or "duplicate"){foreach(var c in l.Pending!.Value.GetProperty("changes").EnumerateArray()){var key=c.GetProperty("key").GetString()!;if(SharedScript.Same(key,local.GetValueOrDefault(key),c.GetProperty("value").GetString())||key==castKey&&!shared)l.Bases.Remove(key);else{var sent=c.GetProperty("value").GetString()!;var kept=remote.TryGetValue(key,out var actual)&&SharedScript.Same(key,actual.Value,sent);
                // Someone changed it after this send was accepted: the later local edit must not overwrite that unseen.
                l.Bases[key]=kept?remote[key].Revision:0;l.Originals[key]=kept?remote[key].Value:sent;}}l.Pending=null;
                if(status=="duplicate"&&SharedScript.MissingPendingNode(local,merged,l.Bases.Keys)){
                    l.Bases["layout"]=0;l.Conflict=true;l.Status="Conflicto · ambas versiones se conservan";
                }
            }else if(same&&SyncOutcome.IsConflict(status)){l.Conflict=true;l.Status="Conflicto · conserva tu versión y revisa el panel";}else if(same){l.Rejection=msg.TryGetProperty("error",out var workflowError)&&WorkflowMessages.IsWorkflow(workflowError.GetString())?WorkflowMessages.Describe(workflowError.GetString()):SyncOutcome.Rejection(status);l.Status=l.Rejection;}}
            if(!l.Ready&&File.Exists(l.Session.Path+".pending")&&!l.ProposalCaptured){l.ProposalCaptured=true;l.ProposalWorkflowVersion=null;if(l.Session.Workflow?.Managed==true){l.Rejection=WorkflowMessages.Describe("workflow_changed");l.Status=l.Rejection;}}
            if(cast==SharedScript.CastChoice.Send){PinWorkflowProposal(l);l.Bases[castKey]=room!.Revision;l.Originals[castKey]=room.Value;}else if(cast==SharedScript.CastChoice.Ask){PinWorkflowProposal(l);l.Bases[castKey]=0;}
            // Without a shared cast, the official one is the document's own while everything is saved in Drive.
            if(room==null&&!unsent&&l.Bases.Count==0&&l.Pending==null)l.CastSeen=SharedScript.CastMark(SharedScript.CastText(l.Session.Project));
            if(l.Pending==null)foreach(var key in l.Bases.Keys.Where(k=>k!=castKey&&!local.ContainsKey(k)).ToArray())l.Bases.Remove(key);
            if(l.Bases.Count==0&&l.Pending==null){l.ProposalCaptured=false;l.ProposalWorkflowVersion=null;}foreach(var key in l.Bases.Keys)if(local.TryGetValue(key,out var v))merged[key]=v;if(!shared)merged.Remove(castKey);
            // Rooms keep retired blocks, so only what the document holds decides whether it must be rebuilt.
            var changed=local.Any(p=>!merged.TryGetValue(p.Key,out var value)||!SharedScript.Same(p.Key,p.Value,value));
            foreach(var key in l.Originals.Keys.Where(k=>!l.Bases.ContainsKey(k)).ToArray())l.Originals.Remove(key);l.Known=remote;l.History=msg.GetProperty("history").EnumerateArray().Select(j=>j.Clone()).ToList();var first=!l.Ready;l.Ready=true;
            if(changed){var previous=l.Session.Project;var doc=SharedScript.Apply(l.Session.Project,merged);_receivingLive=true;l.Session.Project=doc;var (scene,gone)=SameScene(previous,l.Session.SceneIndex,doc);l.Session.SceneIndex=scene;l.Session.Dirty=true;MarkDriveChanged(l.Session);l.Session.Undo.Clear();l.Session.Redo.Clear();if(SaveSession(l.Session)&&shared&&l.Same(castKey,room!.Value,SharedScript.CastText(doc)))l.CastSeen=SharedScript.CastMark(room.Value);if(l.Session==_session){var writing=Writing;RenderAll();if(gone&&writing)LeaveEditor();}_receivingLive=false;}
            var recovered=CheckLiveEditAccess(l);
            if(!l.Conflict&&l.Rejection==null)l.Status=room!=null&&!shared?SharedScript.CharactersInvalid:l.Bases.Count==0?"Colaboración · cambios confirmados":"Colaboración · borrador local pendiente";PersistLive(l);RefreshLivePanel();if((first||recovered)&&!l.Conflict&&l.Pending!=null&&l.Rejection==null&&CanWriteDocument(l.Session))await l.Socket!.Send(l.Pending.Value);
        }catch(Exception ex){_receivingLive=false;l.Conflict=true;l.Status="Se conservó la copia local: "+ex.Message;RefreshLivePanel();}
    }
    bool EnsureLiveConfirmed(DocumentSession session)
    {
        if(!_live.TryGetValue(session.Project.Id,out var l))return true;CaptureLiveChanges(session);if(l.Bases.Count==0&&l.Pending==null)return true;
        if(l.Socket==null||l.Conflict){Error("Hay cambios colaborativos sin confirmar. Abre tu perfil → Guion y revisa las versiones antes de cerrar.");return false;}
        return SourceProgressWindow.Run(this,async token=>{await FlushLive(l);for(var i=0;i<200;i++){if(l.Conflict)return false;if(l.Pending==null&&(l.Bases.Count==0||l.CastBlocked))return true;if(l.Pending==null)await FlushLive(l);await Task.Delay(50,token);}return false;},"Confirmando los cambios del guion compartido…\nLa copia local se conserva.");
    }
    void BackupLive(LiveDocument l){var folder=Path.Combine(Catalog.Root,"CollaborationBackups",l.Session.Project.Id.ToString());Directory.CreateDirectory(folder);ProjectStore.Save(Path.Combine(folder,DateTime.UtcNow.Ticks+".cgs.json"),l.Session.Project);}
}
