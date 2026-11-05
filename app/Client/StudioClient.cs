using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace InfinityScript.Client;
public record MobileStart(string Id,string Url,int ExpiresIn);
public record StudioSession(string Session,long ExpiresAt,StudioUser User);
public record StudioUser(string Sub,string DisplayName,string Role);
public record StudioProfile(string Sub,string DisplayName,string Role,string? Picture_url,string? Job_title,List<string> Permissions);
public record StudioProject(string Id,string Name,string? Effective_role=null);
public record RemoteDocument(string Project_id,string Document_id,string Hash,string Title,int Season,string? Episode=null,string? Category=null);
public sealed class StudioApiException(int status,string message):IOException(message){public int Status{get;}=status;}
public sealed class StudioClient
{
 public static readonly Uri Endpoint=new("https://infinity-script-api-staging.ramonhern11.workers.dev/");
 readonly HttpClient http;static readonly JsonSerializerOptions Json=new(){PropertyNameCaseInsensitive=true};
 public StudioSession? Session {get;set;}
 public StudioClient(HttpMessageHandler? handler=null){http=handler==null?new():new(handler);http.BaseAddress=Endpoint;http.Timeout=TimeSpan.FromSeconds(120);}
 public static string Proof()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
 public static string Hash(string text)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
 async Task<HttpResponseMessage> Send(HttpRequestMessage request,CancellationToken ct,bool auth=true){using(request){if(auth){if(Session==null||Session.ExpiresAt<=DateTimeOffset.UtcNow.ToUnixTimeSeconds())throw new IOException("Inicia sesión de nuevo. Tus borradores se conservan.");request.Headers.Authorization=new("Bearer",Session.Session);}var response=await http.SendAsync(request,ct);if(!response.IsSuccessStatusCode){var status=(int)response.StatusCode;response.Dispose();throw new StudioApiException(status,status==409?"Conflicto: hay una versión más reciente. Se conserva tu copia; no se sobrescribió Drive.":status==403?"Tu cuenta no tiene permiso para esta operación.":status==401?"La sesión caducó. Vuelve a iniciar con Google.":$"No se completó la operación ({status}). Se conserva tu copia local.");}return response;}}
 async Task<T> JsonRequest<T>(HttpMethod method,string path,object? body=null,CancellationToken ct=default,bool auth=true){using var r=await Send(new(method,path){Content=body==null?null:JsonContent.Create(body)},ct,auth);return (await r.Content.ReadFromJsonAsync<T>(Json,ct))!;}
 public Task<MobileStart> Start(string proof,CancellationToken ct)=>JsonRequest<MobileStart>(HttpMethod.Post,"v1/mobile/start",new{proofHash=Hash(proof),returnToApp=true},ct,false);
 public async Task<StudioSession?> Poll(string id,string proof,CancellationToken ct){using var r=await Send(new(HttpMethod.Post,"v1/mobile/poll"){Content=JsonContent.Create(new{id,proof,retainResult=true})},ct,false);if((int)r.StatusCode==202)return null;return await r.Content.ReadFromJsonAsync<StudioSession>(Json,ct);}
 public Task<JsonElement> CompleteLogin(string id,string proof,CancellationToken ct)=>JsonRequest<JsonElement>(HttpMethod.Post,"v1/mobile/ack",new{id,proof},ct,false);
 public Task<StudioProfile> UpdateJobTitle(string jobTitle)=>JsonRequest<StudioProfile>(HttpMethod.Patch,"v1/me/profile",new{jobTitle});
 public Task<StudioProfile> Profile()=>JsonRequest<StudioProfile>(HttpMethod.Get,"v1/me");
 public Task<List<StudioProject>> Projects()=>JsonRequest<List<StudioProject>>(HttpMethod.Get,"v1/projects");
 public Task<List<RemoteDocument>> Documents(string project)=>JsonRequest<List<RemoteDocument>>(HttpMethod.Get,$"v1/projects/{project}/documents");
 public async Task<ScriptProject> Download(RemoteDocument row){using var r=await Send(new(HttpMethod.Get,$"v1/projects/{row.Project_id}/documents/{row.Document_id}/cgs"),default);var bytes=await r.Content.ReadAsByteArrayAsync();if(bytes.Length>12*1024*1024||Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()!=row.Hash)throw new IOException("La descarga no superó la verificación de integridad.");var doc=ProjectCodec.Decode(Encoding.UTF8.GetString(bytes));if(doc.Id.ToString()!=row.Document_id||doc.Identity?.ProjectId?.ToString()!=row.Project_id)throw new IOException("Identidad remota incorrecta.");return doc;}
 public async Task<RemoteDocument> Publish(ScriptProject document,string? baseHash){var id=document.Id;var project=document.Identity?.ProjectId??throw new IOException("Asocia el guion a un proyecto del estudio primero.");var cgs=Encoding.UTF8.GetBytes(ProjectCodec.Encode(document));var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");try{DocxWriter.Docx(document,document.Characters,temp);using var form=new MultipartFormDataContent();form.Add(new StringContent(JsonSerializer.Serialize(new{document.Id,document.Identity,document.Season,document.Title,Scenes=new[]{new{}}})),"metadata");form.Add(new ByteArrayContent(cgs),"cgs",id+".cgs.json");form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(temp)),"word",id+".docx");form.Add(new StringContent(baseHash??""),"baseHash");using var r=await Send(new(HttpMethod.Post,$"v1/projects/{project}/documents/{id}"){Content=form},default);return (await r.Content.ReadFromJsonAsync<RemoteDocument>(Json))!;}finally{if(File.Exists(temp))File.Delete(temp);}}
 public async Task Logout(){try{await JsonRequest<JsonElement>(HttpMethod.Post,"v1/logout",new{});}finally{Session=null;}}
}
