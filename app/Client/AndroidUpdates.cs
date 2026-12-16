using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace InfinityScript.Client;

public sealed record AndroidRelease(string Id,string Channel,string Version,int VersionCode,string Package,long Size,string Sha256,string CertificateSha256,int MinSdk,string Notes,long PublishedAt);
public static class AndroidUpdatePolicy
{
 public const string Package="studio.infinitybrothers.script";
 public const string Certificate="5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218";
 public const long MaximumBytes=160*1024*1024;
 public static void Validate(AndroidRelease r,int sdk,int highestSeen=0)
 {
  if(!Guid.TryParseExact(r.Id,"D",out _)||r.Channel is not ("stable" or "beta")||r.Package!=Package||r.CertificateSha256!=Certificate||r.Size is <1 or >MaximumBytes||r.Sha256==null||!Regex.IsMatch(r.Sha256,"^[a-f0-9]{64}$")||r.Version==null||!Regex.IsMatch(r.Version,@"^\d{1,3}\.\d{1,3}\.\d{1,3}$")||r.VersionCode<1||r.VersionCode>2100000000||r.MinSdk<29||r.MinSdk>100||r.Notes==null||r.Notes.Length>4000||r.PublishedAt<=0)throw new IOException("La versión recibida no es una actualización válida del estudio.");
  if(r.MinSdk>sdk)throw new IOException("Esta versión requiere una versión de Android más reciente.");
  if(r.VersionCode<highestSeen)throw new IOException("El catálogo recibió una versión anterior a la ya comprobada. No se descargará.");
 }
 public static async Task VerifyFile(string path,AndroidRelease release,CancellationToken ct=default)
 {
  if(new FileInfo(path).Length!=release.Size)throw new IOException("La descarga está incompleta. Vuelve a descargarla.");
  await using var stream=File.OpenRead(path);var digest=await SHA256.HashDataAsync(stream,ct);
  if(!CryptographicOperations.FixedTimeEquals(digest,Convert.FromHexString(release.Sha256)))throw new IOException("La APK no superó la verificación SHA-256. No se utilizará.");
 }
}
// A dedicated client keeps long APK transfers separate from screenplay requests.
public sealed class AndroidUpdateClient:IDisposable
{
 readonly StudioClient account;readonly HttpClient http;
 public AndroidUpdateClient(StudioClient account,HttpMessageHandler? handler=null){this.account=account;http=handler==null?new(new HttpClientHandler{AllowAutoRedirect=false}):new(handler);http.BaseAddress=account.ServiceEndpoint;http.Timeout=TimeSpan.FromMinutes(10);}
 async Task<HttpResponseMessage> Send(string path,CancellationToken ct)
 {
  var used=account.Session;if(!account.HasSession){account.Invalidate(used);throw new StudioApiException(401,"Inicia sesión para consultar las actualizaciones privadas.");}
  using var request=new HttpRequestMessage(HttpMethod.Get,path);request.Headers.Authorization=new("Bearer",used!.Session);
  var r=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
  if(!r.IsSuccessStatusCode){var status=(int)r.StatusCode;r.Dispose();if(status==401)account.Invalidate(used);throw new StudioApiException(status,status==401?"Tu sesión terminó. Entra de nuevo desde Mi cuenta.":status is 404 or 409?"Esta versión ya no está disponible. Comprueba el catálogo de nuevo.":"No se pudo consultar la actualización. Tus guiones siguen guardados.");}return r;
 }
 public async Task<AndroidRelease?> Latest(CancellationToken ct=default)
 {
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(25));using var response=await Send("v1/android/releases/latest?channel=stable",timeout.Token);
  using var stream=await response.Content.ReadAsStreamAsync(timeout.Token);using var data=new MemoryStream();var buffer=new byte[8192];int n;
  while((n=await stream.ReadAsync(buffer,timeout.Token))>0){if(data.Length+n>32768)throw new IOException("El catálogo de versiones supera el límite permitido.");data.Write(buffer,0,n);}
  using var json=JsonDocument.Parse(data.ToArray());if(!json.RootElement.TryGetProperty("release",out var value))throw new IOException("El catálogo de versiones no es válido.");
  return value.ValueKind==JsonValueKind.Null?null:value.Deserialize<AndroidRelease>(new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new IOException("La versión no es válida.");
 }
 public async Task<string> Download(AndroidRelease release,string directory,IProgress<double>? progress=null,CancellationToken ct=default)
 {
  AndroidUpdatePolicy.Validate(release,100);Directory.CreateDirectory(directory);var target=Path.Combine(directory,release.Id+".apk");
  if(File.Exists(target)){try{await AndroidUpdatePolicy.VerifyFile(target,release,ct);return target;}catch(IOException){File.Delete(target);}}
  var part=target+"."+Guid.NewGuid().ToString("N")+".part";
  try{
   using var response=await Send($"v1/android/releases/{release.Id}/apk",ct);
   if(response.Content.Headers.ContentLength is long length&&length!=release.Size)throw new IOException("El tamaño anunciado de la APK no coincide.");
   var media=response.Content.Headers.ContentType?.MediaType;if(media is not ("application/vnd.android.package-archive" or "application/octet-stream"))throw new IOException("El servidor no entregó una APK.");
   await using(var input=await response.Content.ReadAsStreamAsync(ct))await using(var output=new FileStream(part,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
    var buffer=new byte[65536];long total=0;int n;while((n=await input.ReadAsync(buffer,ct))>0){total+=n;if(total>release.Size)throw new IOException("La descarga supera el tamaño autorizado.");await output.WriteAsync(buffer.AsMemory(0,n),ct);progress?.Report((double)total/release.Size);}await output.FlushAsync(ct);
   }
   await AndroidUpdatePolicy.VerifyFile(part,release,ct);File.Move(part,target);return target;
  }finally{if(File.Exists(part))File.Delete(part);}
 }
 public void Dispose()=>http.Dispose();
}
