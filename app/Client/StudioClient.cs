using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace InfinityScript.Client;
public record StudioDriveConnection(string Email,string Scope,long Connected_at);
public record StudioDriveStatus(bool Configured,bool Connected,StudioDriveConnection? Connection,string? Error,string? ExpectedAccount,bool ReauthorizationRequired,bool Retryable);
public record StudioDriveAuthorization(string Url);
public record ProjectPicture(string? Image,long Version,bool Pending=false);
public record MobileStart(string Id,string Url,int ExpiresIn);
public record StudioSession(string Session,long ExpiresAt,StudioUser User);
public record StudioUser(string Sub,string DisplayName,string Role);
public record StudioProfile(string Sub,string DisplayName,string Role,string? Picture_url,string? Job_title,List<string> Permissions);
public record StudioProject(string Id,string Name,string? Effective_role=null,string? Cover_image_base64=null,long Cover_revision=0,List<CheatGuys.Script.Core.ProjectCharacterImage>? Character_images=null,string? Drive_folder_id=null,string Storage_state="unconfigured");
public record RemoteDocument(string Project_id,string Document_id,string Hash,string Title,int Season,string? Episode=null,string? Category=null,long Updated_at=0,string? Cgs_id=null,string? Word_id=null);
public sealed class StudioApiException(int status,string message,string? code=null):IOException(message){public int Status{get;}=status;public string? Code{get;}=code;}
public sealed partial class StudioClient
{
 public static readonly Uri Endpoint=new("https://infinity-script-api-staging.ramonhern11.workers.dev/");
 readonly HttpClient http;static readonly JsonSerializerOptions Json=new(){PropertyNameCaseInsensitive=true};
 public StudioSession? Session {get;set;}
 public bool HasSession=>Session!=null&&SessionSafety.IsCurrent(Session.Session,Session.ExpiresAt);
 public Action? SessionInvalidated;
 public void Invalidate(StudioSession? expected=null){if(expected!=null&&!ReferenceEquals(expected,Session))return;var hadSession=Session!=null;Session=null;if(hadSession)SessionInvalidated?.Invoke();}
 internal Uri ServiceEndpoint=>http.BaseAddress!;
 public LiveSession OpenLiveSession(string statePath) => new(statePath, this);
 public StudioClient(HttpMessageHandler? handler = null, Uri? localEndpoint = null
#if INFINITY_MAINTENANCE_QA
  , Uri? qaEndpoint = null
#endif
 ){
  if(localEndpoint!=null&&(!localEndpoint.IsLoopback||localEndpoint.Scheme!="http"||localEndpoint.AbsolutePath!="/"||localEndpoint.UserInfo.Length>0||localEndpoint.Query.Length>0||localEndpoint.Fragment.Length>0))
   throw new ArgumentException("El destino de ensayo debe ser HTTP loopback.");
  http=handler==null?new(new HttpClientHandler{AllowAutoRedirect=false}):new(handler);
  http.BaseAddress=localEndpoint??Endpoint;
#if INFINITY_MAINTENANCE_QA
  if (qaEndpoint != null) http.BaseAddress=qaEndpoint;
#endif
  http.Timeout=TimeSpan.FromSeconds(120);
 }
 public Task<ProjectPicture> CharacterImage(string project,string character)=>JsonRequest<ProjectPicture>(HttpMethod.Get,$"v1/projects/{project}/characters/{Uri.EscapeDataString(character)}/image");
 public Task<ProjectPicture> SaveCharacterImage(string project,string character,string? image,long version)=>JsonRequest<ProjectPicture>(HttpMethod.Put,$"v1/projects/{project}/characters/{Uri.EscapeDataString(character)}/image",new{image,version});
 public static string Proof()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
 public static string Hash(string text)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
 async Task<HttpResponseMessage> Send(HttpRequestMessage request,CancellationToken ct,bool auth=true,string? expectedSub=null){using(request){var used=Session;if(auth){
  if(expectedSub!=null&&used?.User.Sub!=expectedSub)throw new DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor");
  if(used==null||!SessionSafety.IsCurrent(used.Session,used.ExpiresAt)){Invalidate(used);throw new StudioApiException(401,"Tu sesión terminó. Entra de nuevo; el borrador local está conservado.");}request.Headers.Authorization=new("Bearer",used.Session);}var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);if(!response.IsSuccessStatusCode){var status=(int)response.StatusCode;string? code=null;try{if(response.Content.Headers.ContentLength is null or <=32768){await using var errorStream=await response.Content.ReadAsStreamAsync(ct);var errorBytes=new byte[32769];var size=0;while(size<errorBytes.Length){var n=await errorStream.ReadAsync(errorBytes.AsMemory(size),ct);if(n==0)break;size+=n;}if(size>32768)throw new JsonException();using var error=JsonDocument.Parse(errorBytes.AsMemory(0,size));if(error.RootElement.TryGetProperty("error",out var field))code=field.GetString();}}catch(JsonException){}response.Dispose();if(auth&&status==401)Invalidate(used);throw new StudioApiException(status,WorkflowMessages.IsWorkflow(code)?WorkflowMessages.Describe(code):code is "drive_reauthorization_required" or "drive_not_connected"?"La conexión del Drive del estudio debe renovarse por un administrador. Tu cuenta sigue iniciada y tu copia local está conservada.":code=="drive_temporarily_unavailable"?"Drive no está disponible temporalmente. Se conservará tu copia para reintentar.":status==409?"Hay una revisión más reciente. Tu copia está conservada; revisa el conflicto antes de publicar.":status==403?"Tu cuenta no tiene permiso para esta operación.":status==401?"Tu sesión terminó. Entra de nuevo; el borrador local está conservado.":$"No se completó la operación ({status}). Tu copia local está conservada.",code);}return response;}}
 async Task<T> JsonRequest<T>(HttpMethod method,string path,object? body=null,CancellationToken ct=default,bool auth=true){using var r=await Send(new(method,path){Content=body==null?null:JsonContent.Create(body)},ct,auth);return (await r.Content.ReadFromJsonAsync<T>(Json,ct))!;}
 public Task<MobileStart> Start(string proof,CancellationToken ct)=>JsonRequest<MobileStart>(HttpMethod.Post,"v1/mobile/start",new{proofHash=Hash(proof),returnToApp=true},ct,false);
 public async Task<StudioSession?> Poll(string id,string proof,CancellationToken ct){using var r=await Send(new(HttpMethod.Post,"v1/mobile/poll"){Content=JsonContent.Create(new{id,proof,retainResult=true})},ct,false);if((int)r.StatusCode==202)return null;return await r.Content.ReadFromJsonAsync<StudioSession>(Json,ct);}
 public Task<JsonElement> CompleteLogin(string id,string proof,CancellationToken ct)=>JsonRequest<JsonElement>(HttpMethod.Post,"v1/mobile/ack",new{id,proof},ct,false);
 public Task<StudioProfile> UpdateJobTitle(string jobTitle)=>JsonRequest<StudioProfile>(HttpMethod.Patch,"v1/me/profile",new{jobTitle});
 public async Task<StudioProfile> Profile(CancellationToken ct=default){var p=await JsonRequest<StudioProfile>(HttpMethod.Get,"v1/me",ct:ct);return SessionSafety.GooglePicture(p.Picture_url)?p:p with{Picture_url=null};}
 public Task<StudioDriveStatus> DriveStatus()=>JsonRequest<StudioDriveStatus>(HttpMethod.Get,"v1/admin/drive/status");
 public Task<StudioDriveAuthorization> AuthorizeStudioDrive(bool legacyRead)=>JsonRequest<StudioDriveAuthorization>(HttpMethod.Post,"v1/admin/drive/authorize",new{legacyRead,returnToApp=true});
 public Task<List<StudioProject>> Projects(CancellationToken ct=default)=>JsonRequest<List<StudioProject>>(HttpMethod.Get,"v1/projects",ct:ct);
 public Task<ProjectCharacterPage> ListProjectCharacters(Guid project,string? after,CancellationToken ct=default)=>
  JsonRequest<ProjectCharacterPage>(HttpMethod.Get,$"v1/projects/{project}/catalog/characters?status=all"+(after==null?"":"&after="+Uri.EscapeDataString(after)),ct:ct);
 public Task<ProjectCharacter> ReadProjectCharacter(Guid project,string character,CancellationToken ct=default)=>
  JsonRequest<ProjectCharacter>(HttpMethod.Get,$"v1/projects/{project}/catalog/characters?id="+Uri.EscapeDataString(character),ct:ct);
 public Task<ProjectCharacter> WriteProjectCharacter(Guid project,ProjectCharacterDraft draft,CancellationToken ct=default)=>
  JsonRequest<ProjectCharacter>(HttpMethod.Put,$"v1/projects/{project}/catalog/characters",
   new{expectedRevision=draft.ExpectedRevision,profile=JsonSerializer.SerializeToElement(draft.Profile,ProjectCodec.Options)},ct);
 public Task<List<RemoteDocument>> Documents(string project,CancellationToken ct=default)=>JsonRequest<List<RemoteDocument>>(HttpMethod.Get,$"v1/projects/{project}/documents",ct:ct);
 // Refresh a stale library reference only; never retry an edit or relax hash verification.
 public async Task<(ScriptProject Document,RemoteDocument Row)> DownloadCurrent(RemoteDocument row){
  for(var attempt=0;;attempt++)try{return (await Download(row),row);}
  catch(StudioApiException ex)when(attempt<2&&ex.Status==409&&ex.Code=="document_conflict"){
   row=(await Documents(row.Project_id)).SingleOrDefault(d=>d.Document_id==row.Document_id)??throw new IOException("El capítulo ya no está disponible en el proyecto.");
  }
 }
 public async Task<ScriptProject> Download(RemoteDocument row,CancellationToken ct=default){if(!Guid.TryParse(row.Project_id,out _)||!Guid.TryParse(row.Document_id,out _)||row.Hash.Length!=64)throw new IOException("Referencia remota inválida.");using var r=await Send(new(HttpMethod.Get,$"v1/projects/{row.Project_id}/documents/{row.Document_id}/cgs?hash={Uri.EscapeDataString(row.Hash)}"),ct);if(r.Content.Headers.ContentLength>12*1024*1024)throw new IOException("El editable remoto supera el límite de descarga.");using var stream=await r.Content.ReadAsStreamAsync(ct);using var output=new MemoryStream();var buffer=new byte[32768];int count;while((count=await stream.ReadAsync(buffer,ct))>0){if(output.Length+count>12*1024*1024)throw new IOException("El editable remoto supera el límite de descarga.");output.Write(buffer,0,count);}var bytes=output.ToArray();if(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()!=row.Hash)throw new IOException("La descarga no superó la verificación de integridad.");var doc=ProjectCodec.Decode(Encoding.UTF8.GetString(bytes));if(doc.Id.ToString()!=row.Document_id||doc.Identity?.ProjectId?.ToString()!=row.Project_id)throw new IOException("Identidad remota incorrecta.");return doc;}
 public async Task<byte[]> DownloadWord(RemoteDocument row,CancellationToken ct=default)
 {
  if(!Guid.TryParse(row.Project_id,out _)||!Guid.TryParse(row.Document_id,out _)||row.Hash.Length!=64)throw new IOException("Referencia remota inválida.");
  using var response=await Send(new(HttpMethod.Get,$"v1/projects/{row.Project_id}/documents/{row.Document_id}/word?hash={Uri.EscapeDataString(row.Hash)}"),ct);
  using var stream=await response.Content.ReadAsStreamAsync(ct);
  using var output=new MemoryStream();var buffer=new byte[32768];
  int count;while((count=await stream.ReadAsync(buffer,ct))>0){
   if(output.Length+count>5*1024*1024)throw new IOException("El Word remoto supera el límite de descarga.");
   output.Write(buffer,0,count);
  }
  return output.ToArray();
 }
 public async Task<RemoteDocument> Publish(ScriptProject document,string? baseHash,string? sharedFingerprint=null,CancellationToken ct=default,long? workflowVersion=null,IReadOnlyList<Character>? cast=null,string? expectedSub=null){document=ProjectCodec.Clone(document);if(baseHash==null&&workflowVersion==null)workflowVersion=1;var id=document.Id;var project=document.Identity?.ProjectId??throw new IOException("Asocia el guion a un proyecto del estudio primero.");var cgs=Encoding.UTF8.GetBytes(ProjectCodec.Encode(document));var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");try{await Task.Run(()=>DocxWriter.Docx(document,cast??document.Characters,temp),ct);DrivePublicationSize.Check(cgs.LongLength, new FileInfo(temp).Length);
 using var form=new MultipartFormDataContent();form.Add(new StringContent(JsonSerializer.Serialize(new{document.Id,document.Identity,document.Season,document.Title,sharedFingerprint,Scenes=new[]{new{}}})),"metadata");form.Add(new ByteArrayContent(cgs),"cgs",id+".cgs.json");form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(temp,ct)),"word",id+".docx");form.Add(new StringContent(baseHash??""),"baseHash");using var request=new HttpRequestMessage(HttpMethod.Post,$"v1/projects/{project}/documents/{id}"){Content=form};if(workflowVersion.HasValue)request.Headers.Add("X-Workflow-Version",workflowVersion.Value.ToString());using var r=await Send(request,ct,expectedSub:expectedSub);return (await r.Content.ReadFromJsonAsync<RemoteDocument>(Json))!;}finally{if(File.Exists(temp))File.Delete(temp);}}
 public async Task Logout(CancellationToken ct=default){var used=Session;try{if(HasSession)await JsonRequest<JsonElement>(HttpMethod.Post,"v1/logout",new{},ct);}finally{Invalidate(used);}}
}
