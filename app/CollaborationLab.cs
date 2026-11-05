using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using System.Windows.Threading;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;
internal sealed class LabSocket:IDisposable
{
    readonly ClientWebSocket _socket=new();readonly CancellationTokenSource _stop=new();readonly SemaphoreSlim _send=new(1);internal Action<JsonElement>? Message;internal Action<string>? Status;
    internal async Task Connect(Uri uri,string bearer){_socket.Options.SetRequestHeader("Authorization","Bearer "+bearer);await _socket.ConnectAsync(uri,_stop.Token);_ = Receive();}
    async Task Receive(){try{var buffer=new byte[32768];while(!_stop.IsCancellationRequested){using var bytes=new MemoryStream();WebSocketReceiveResult read;do{read=await _socket.ReceiveAsync(buffer,_stop.Token);if(read.MessageType==WebSocketMessageType.Close){Status?.Invoke("Desconectado · conserva los cambios locales y reconecta");return;}bytes.Write(buffer,0,read.Count);if(bytes.Length>256000)throw new IOException("Respuesta demasiado grande");}while(!read.EndOfMessage);using var json=JsonDocument.Parse(bytes.ToArray());Message?.Invoke(json.RootElement.Clone());}}catch(Exception ex)when(ex is WebSocketException or OperationCanceledException or IOException){if(!_stop.IsCancellationRequested)Status?.Invoke("Conexión interrumpida · cambios locales conservados");}}
    internal async Task Send(object value){await _send.WaitAsync(_stop.Token);try{await _socket.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)),WebSocketMessageType.Text,true,_stop.Token);}finally{_send.Release();}}
    public void Dispose(){_stop.Cancel();_socket.Abort();_socket.Dispose();}
}
internal sealed partial class StudioAccount
{
    internal async Task<LabSocket> OpenLab(Guid room,Action<JsonElement> message,Action<string> status){var session=await Session()??throw new IOException("Inicia sesión con Google en Cuenta del estudio.");var socket=new LabSocket {Message=message,Status=status};try{await socket.Connect(new Uri(_http.BaseAddress!.ToString().Replace("https://","wss://").Replace("http://","ws://")+"v1/collaboration/lab/"+room),session.Session);return socket;}catch{socket.Dispose();throw;}}
}
internal sealed class CollaborationLabWindow:Window
{
    internal static readonly Guid Room=Guid.Parse("33333333-4444-4555-8666-777777777777");
    readonly Guid _room;readonly StudioAccount _account;LabSocket? _socket;readonly TextBlock _status=StudioUi.Text("Sin conexión",14,true),_presence=StudioUi.Text("Nadie conectado",14,true);readonly StackPanel _blocks=new();readonly Dictionary<string,TextBox> _editors=[];readonly Dictionary<string,int> _versions=[];readonly Dictionary<string,string> _remote=[];readonly Dictionary<string,string> _drafts=[];readonly Dictionary<string,JsonElement> _pending=[];readonly Dictionary<string,int> _draftBases=[];bool _loadedDrafts;readonly DispatcherTimer _timer=new(){Interval=TimeSpan.FromMilliseconds(800)};bool _rendering,_sending,_closed;string _draftFile="";
    sealed record DraftStore(Dictionary<string,string> Drafts,Dictionary<string,int> Bases,Dictionary<string,JsonElement> Pending);
    internal CollaborationLabWindow(StudioAccount account,Guid? room=null){_room=room??Room;_account=account;Title="Laboratorio de colaboración · ensayo aislado";Width=980;Height=740;WindowTheme.Apply(this);WindowStartupLocation=WindowStartupLocation.CenterOwner;        var body=new StackPanel {Margin=new Thickness(30)};Content=new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};StudioUi.Label(body,"Escribamos en la misma sala",28);StudioUi.Label(body,"PROTOTIPO · Solo texto de ensayo. No abre ni publica guiones de producción.",13,true);body.Children.Add(_status);body.Children.Add(_presence);var tools=new WrapPanel();body.Children.Add(tools);tools.Children.Add(StudioUi.Button("Conectar / reconectar",Symbol.Cloud24,async()=>await Connect(),true));tools.Children.Add(StudioUi.Button("Desconectar",Symbol.Dismiss24,()=>{_socket?.Dispose();_socket=null;_status.Text="Desconectado · borradores conservados";}));body.Children.Add(_blocks);StudioUi.Label(body,"Cada bloque confirma su propia revisión. Si otro autor modifica el mismo bloque, conserva tu borrador y decide qué versión continuar. No hay cursores remotos ni fusión CRDT en este prototipo.",13,true);
        _timer.Tick+=async(_,_)=>await Flush();Loaded+=async(_,_)=>await Connect();Closed+=(_,_)=>{_closed=true;Persist();_timer.Stop();_socket?.Dispose();};
    }
    internal bool Ready=>_editors.Count==2;
    internal string ConnectionStatus=>_status.Text;
    void Persist(){if(_draftFile.Length==0)return;Directory.CreateDirectory(Path.GetDirectoryName(_draftFile)!);var temp=_draftFile+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(new DraftStore(_drafts,_draftBases,_pending)));File.Move(temp,_draftFile,true);}
    async Task Connect(){try{Persist();var identity=await _account.Current(CancellationToken.None)??throw new IOException("Inicia sesión con Google.");if(!_loadedDrafts){_draftFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","CollaborationLab",identity.Sub+"-"+_room+".json");if(File.Exists(_draftFile)){var saved=JsonSerializer.Deserialize<DraftStore>(File.ReadAllText(_draftFile));if(saved!=null){foreach(var d in saved.Drafts)_drafts[d.Key]=d.Value;foreach(var d in saved.Bases)_draftBases[d.Key]=d.Value;foreach(var d in saved.Pending)_pending[d.Key]=d.Value;}}_loadedDrafts=true;}_socket?.Dispose();_socket=await _account.OpenLab(_room,j=>Dispatcher.InvokeAsync(()=>Apply(j)),s=>Dispatcher.InvokeAsync(()=>_status.Text=s));_status.Text="Conectado · esperando estado confirmado";foreach(var op in _pending.Values.ToList())await _socket.Send(op);_timer.Start();}catch(Exception ex){_status.Text="No se conectó: "+ex.Message;}}
    void Apply(JsonElement message){if(_closed)return;var type=message.GetProperty("type").GetString();if(type=="presence"){_presence.Text="En la sala: "+string.Join(" · ",message.GetProperty("members").EnumerateArray().Select(m=>m.GetProperty("name").GetString()).Distinct());return;}
        if(type=="ack"){var id=message.GetProperty("opId").GetString();var key=_pending.FirstOrDefault(p=>p.Value.GetProperty("opId").GetString()==id).Key;if(key!=null){var status=message.GetProperty("status").GetString();if(status is "accepted" or "duplicate"){var sent=_pending[key].GetProperty("text").GetString();if(_drafts.GetValueOrDefault(key)==sent){_drafts.Remove(key);_draftBases.Remove(key);}else{_draftBases[key]=message.GetProperty("state").GetProperty("blocks").EnumerateArray().Single(b=>b.GetProperty("id").GetString()==key).GetProperty("revision").GetInt32();}_pending.Remove(key);_status.Text="Cambio confirmado por el servidor";}else{_status.Text="Conflicto · tu texto está conservado; revisa las dos versiones";}}}
        if(!message.TryGetProperty("state",out var state))return;foreach(var b in state.GetProperty("blocks").EnumerateArray()){var key=b.GetProperty("id").GetString()!;_versions[key]=b.GetProperty("revision").GetInt32();_remote[key]=b.GetProperty("text").GetString()!;
            if(!_editors.TryGetValue(key,out var editor)){var card=new StackPanel();StudioUi.Label(card,b.GetProperty("kind").GetString()!,18);editor=new TextBox {AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=125,FontSize=17,Margin=new Thickness(0,8,0,10)};var box=editor;box.TextChanged+=(_,_)=>{if(_rendering)return;_draftBases.TryAdd(key,_versions[key]);_drafts[key]=box.Text;Persist();};_editors[key]=editor;card.Children.Add(editor);var actions=new WrapPanel();card.Children.Add(actions);actions.Children.Add(StudioUi.Button("Ver versión del servidor",Symbol.Document24,()=>MessageBox.Show(this,_remote[key],"Versión confirmada · "+key)));actions.Children.Add(StudioUi.Button("Continuar con el servidor",Symbol.Checkmark24,()=>{BackupDraft();_drafts.Remove(key);_draftBases.Remove(key);_pending.Remove(key);_rendering=true;box.Text=_remote[key];_rendering=false;Persist();}));actions.Children.Add(StudioUi.Button("Reenviar mi borrador",Symbol.ArrowClockwise24,()=>{BackupDraft();_pending.Remove(key);_draftBases[key]=_versions[key];Persist();_status.Text="Se reenviará con la revisión que estás viendo";}));_blocks.Children.Add(StudioUi.Card(card));}
            _rendering=true;editor.Text=_drafts.GetValueOrDefault(key,_remote[key]);_rendering=false;
        }Persist();if(type=="snapshot"&&!_pending.Any())_status.Text="Sala actualizada · revisión "+state.GetProperty("revision").GetInt32();
    }
    void BackupDraft(){Directory.CreateDirectory(Path.GetDirectoryName(_draftFile)!);File.WriteAllText(_draftFile+"."+DateTime.UtcNow.Ticks+".bak",JsonSerializer.Serialize(_drafts));}
    async Task Flush(){if(_closed||_sending||_socket==null)return;_sending=true;try{foreach(var d in _drafts.ToList()){if(_pending.ContainsKey(d.Key)||!_versions.ContainsKey(d.Key))continue;var op=JsonSerializer.SerializeToElement(new {type="edit",opId=Guid.NewGuid().ToString(),block=d.Key,@base=_draftBases.GetValueOrDefault(d.Key,_versions[d.Key]),text=d.Value});_pending[d.Key]=op;Persist();await _socket.Send(op);}}catch(Exception){_status.Text="Subida pendiente · borrador conservado · reconecta";}finally{_sending=false;}}
}
public partial class MainWindow
{
    internal void ShowCollaborationLab()=>new CollaborationLabWindow(new StudioAccount()){Owner=this}.Show();
}
