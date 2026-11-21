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
    internal required DocumentSession Session;internal LabSocket? Socket;internal Dictionary<string,SharedElement> Known=[];internal Dictionary<string,int> Bases=[];internal Dictionary<string,string> Originals=[];internal JsonElement? Pending;internal List<JsonElement> History=[];internal string Status="Sin conectar",Presence="";internal bool Ready,Conflict;internal string? Rejection;internal Guid ConnectionId;internal DriveSaveReceipt? DriveReceipt;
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
    Dictionary<string,string> LiveWireElements(LiveDocument l,ScriptProject doc)=>SharedScript.Elements(doc,l.Known.ContainsKey("characters")).ToDictionary(p=>p.Key,p=>l.Known.TryGetValue(p.Key,out var prior)&&SyncReview.Equal(prior.Value,p.Value)?prior.Value:p.Value);
    void PersistLive(LiveDocument l){if(l.Session.Path.Length==0)return;var path=l.Session.Path+".live.json";LocalStateFile.Write(path,new{l.Bases,l.Pending,l.Originals});}
    void CaptureLiveChanges(DocumentSession session){if(_receivingLive||!_live.TryGetValue(session.Project.Id,out var l)||!l.Ready)return;foreach(var e in SharedScript.Elements(session.Project,l.Known.ContainsKey("characters")))if(!l.Known.TryGetValue(e.Key,out var k)||!SyncReview.Equal(e.Value,k.Value)){l.Bases.TryAdd(e.Key,k?.Revision??0);if(k!=null)l.Originals.TryAdd(e.Key,k.Value);}PersistLive(l);}
    readonly SemaphoreSlim connectingNative=new(1,1);
    async Task ConnectNativeScript(DocumentSession? target=null){await connectingNative.WaitAsync();try{await ConnectNativeScriptCore(target);}finally{connectingNative.Release();}}
    async Task ConnectNativeScriptCore(DocumentSession? target=null)
    {
        var session=target??_session;if(_live.TryGetValue(session.Project.Id,out var connected)&&connected.Ready&&connected.Socket?.Connected==true&&!connected.Conflict)return;if(session.Project.Identity?.ProjectId is not Guid project)throw new IOException("Incorpora el guion a un proyecto sincronizado primero.");if(!SaveSession(session))throw new IOException("Guarda primero la copia local.");
        if(!_live.TryGetValue(session.Project.Id,out var l)){l=new(){Session=session};_live[session.Project.Id]=l;var saved=session.Path+".live.json";if(File.Exists(saved)){using var data=JsonDocument.Parse(File.ReadAllText(saved));if(data.RootElement.TryGetProperty("Originals",out var originals))l.Originals=originals.Deserialize<Dictionary<string,string>>()??[];l.Bases=data.RootElement.GetProperty("Bases").Deserialize<Dictionary<string,int>>()??[];if(data.RootElement.TryGetProperty("Pending",out var p)&&p.ValueKind==JsonValueKind.Object)l.Pending=p.Clone();}}
        l.Socket?.Dispose();l.Ready=false;l.Status="Conectando este guion…";var instance=l;var connectionId=Guid.NewGuid();l.ConnectionId=connectionId;var queued=new List<JsonElement>();var attached=false;l.Socket=await NativeAccount.OpenScript(project,session.Project.Id,j=>Dispatcher.InvokeAsync(()=>{if(instance.ConnectionId!=connectionId)return;if(!attached)queued.Add(j);else ReceiveNative(instance,j);}),s=>Dispatcher.InvokeAsync(()=>{if(instance.ConnectionId!=connectionId)return;instance.Status=s;RefreshLivePanel();}));attached=true;foreach(var message in queued)ReceiveNative(l,message);l.Status=l.Ready?"Colaboración · conexión recuperada":"Conectado · esperando revisión";RefreshLivePanel();
    }
    async Task FlushLive(LiveDocument l){if(l.Socket==null||!l.Ready||l.Pending!=null||l.Conflict||l.Rejection!=null)return;CaptureLiveChanges(l.Session);var current=LiveWireElements(l,l.Session.Project);var changes=SharedScript.BatchKeys(l.Bases.Keys.Where(current.ContainsKey)).Select(key=>new {key,@base=l.Bases[key],value=current[key]}).ToArray();if(changes.Length==0)return;l.Pending=JsonSerializer.SerializeToElement(new {type="edit",opId=Guid.NewGuid(),structureVersion=1,changes});PersistLive(l);try{await l.Socket.Send(l.Pending.Value);l.Status="Confirmando cambios…";}catch{l.Status="Sin conexión · cambios locales conservados";}RefreshLivePanel();}
    async void ReceiveNative(LiveDocument l,JsonElement msg)
    {
        try{var type=msg.GetProperty("type").GetString();if(msg.TryGetProperty("drive",out var receipt)&&receipt.ValueKind==JsonValueKind.Object)l.DriveReceipt=receipt.Deserialize<DriveSaveReceipt>(LiveJson);if(type=="drive"){RefreshDriveIndicator(l.Session);RefreshLivePanel();return;}if(type=="presence"){l.Presence=string.Join(" · ",msg.GetProperty("members").EnumerateArray().Select(m=>m.GetProperty("name").GetString()).Distinct());RefreshLivePanel();return;}
            if(!msg.TryGetProperty("values",out var values))return;var remote=values.Deserialize<Dictionary<string,SharedElement>>(LiveJson)??[];
            if(remote.Count==0&&type=="ack"){l.Status=msg.TryGetProperty("status",out var reason)&&reason.GetString()=="forbidden"?"Tu rol no permite iniciar el documento compartido":"El servidor rechazó la estructura. Tu copia local está conservada; actualiza y reconecta.";RefreshLivePanel();return;}
            if(remote.Count==0){await l.Socket!.Send(new {type="init",opId=Guid.NewGuid(),values=SharedScript.Elements(l.Session.Project)});return;}
            if(type=="ack"&&msg.TryGetProperty("opId",out var commentId)&&_pendingComments.Remove(commentId.GetString()??"",out var comment)){if(msg.GetProperty("status").GetString() is "accepted" or "duplicate"){if(_commentText?.Text==comment)_commentText.Clear();}else{_commentDraft=comment;l.Status="Comentario no confirmado · revisa tus permisos";}}
            var local=SharedScript.Elements(l.Session.Project,l.Known.ContainsKey("characters"));
            if((l.Pending==null||l.Conflict)&&local.All(p=>remote.TryGetValue(p.Key,out var r)&&SyncReview.Equal(p.Value,r.Value))){l.Bases.Clear();l.Pending=null;l.Conflict=false;l.Rejection=null;}
            if(type=="ack"&&msg.GetProperty("status").GetString() is string status){var same=l.Pending is JsonElement p&&msg.GetProperty("opId").GetString()==p.GetProperty("opId").GetString();if(same&&status is "accepted" or "duplicate"){foreach(var c in l.Pending!.Value.GetProperty("changes").EnumerateArray()){var key=c.GetProperty("key").GetString()!;if(SyncReview.Equal(local.GetValueOrDefault(key),c.GetProperty("value").GetString()))l.Bases.Remove(key);else{l.Bases[key]=remote[key].Revision;l.Originals[key]=remote[key].Value;}}l.Pending=null;}else if(same&&SyncOutcome.IsConflict(status)){l.Conflict=true;l.Status="Conflicto · conserva tu versión y revisa el panel";}else if(same){l.Rejection=SyncOutcome.Rejection(status);l.Status=l.Rejection;}}
            if(!l.Ready&&l.Bases.Count==0&&File.Exists(l.Session.Path+".pending"))foreach(var entry in local)if(!remote.TryGetValue(entry.Key,out var r)||!SyncReview.Equal(r.Value,entry.Value))l.Bases[entry.Key]=0;
            var merged=remote.ToDictionary(p=>p.Key,p=>p.Value.Value);foreach(var key in l.Bases.Keys)if(local.TryGetValue(key,out var v))merged[key]=v;
            var changed=merged.Count!=local.Count||merged.Any(p=>!SyncReview.Equal(local.GetValueOrDefault(p.Key),p.Value));
            foreach(var key in l.Originals.Keys.Where(k=>!l.Bases.ContainsKey(k)).ToArray())l.Originals.Remove(key);l.Known=remote;l.History=msg.GetProperty("history").EnumerateArray().Select(j=>j.Clone()).ToList();var first=!l.Ready;l.Ready=true;
            if(changed){var doc=SharedScript.Apply(l.Session.Project,merged);_receivingLive=true;l.Session.Project=doc;l.Session.Dirty=true;MarkDriveChanged(l.Session);l.Session.Undo.Clear();l.Session.Redo.Clear();SaveSession(l.Session);if(l.Session==_session)RenderAll();_receivingLive=false;}
            if(!l.Conflict&&l.Rejection==null)l.Status=l.Bases.Count==0?"Colaboración · cambios confirmados":"Colaboración · borrador local pendiente";PersistLive(l);RefreshLivePanel();if(first&&l.Pending!=null)await l.Socket!.Send(l.Pending.Value);
        }catch(Exception ex){_receivingLive=false;l.Conflict=true;l.Status="Se conservó la copia local: "+ex.Message;RefreshLivePanel();}
    }
    bool EnsureLiveConfirmed(DocumentSession session)
    {
        if(!_live.TryGetValue(session.Project.Id,out var l))return true;CaptureLiveChanges(session);if(l.Bases.Count==0&&l.Pending==null)return true;
        if(l.Socket==null||l.Conflict){Error("Hay cambios colaborativos sin confirmar. Abre tu perfil → Guion y revisa las versiones antes de cerrar.");return false;}
        return SourceProgressWindow.Run(this,async token=>{await FlushLive(l);for(var i=0;i<200;i++){if(l.Conflict)return false;if(l.Pending==null&&l.Bases.Count==0)return true;if(l.Pending==null)await FlushLive(l);await Task.Delay(50,token);}return false;},"Confirmando los cambios del guion compartido…\nLa copia local se conserva.");
    }
    void BackupLive(LiveDocument l){var folder=Path.Combine(Catalog.Root,"CollaborationBackups",l.Session.Project.Id.ToString());Directory.CreateDirectory(folder);ProjectStore.Save(Path.Combine(folder,DateTime.UtcNow.Ticks+".cgs.json"),l.Session.Project);}
}
