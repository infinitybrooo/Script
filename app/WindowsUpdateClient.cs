using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed partial class StudioAccount
{
 internal Uri WindowsUpdateEndpoint=>_http.BaseAddress??Endpoint;
 internal async Task<HttpResponseMessage> WindowsUpdateGet(HttpClient transport,string path,CancellationToken token)
 {
  var used=await Session()??throw new StudioSessionExpiredException();using var request=new HttpRequestMessage(HttpMethod.Get,path);request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",used.Session);
  var response=await transport.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
  if(!response.IsSuccessStatusCode){var status=response.StatusCode;response.Dispose();if(status==HttpStatusCode.Unauthorized){if(ReferenceEquals(used,_session)){_session=null;await _store.DeleteAsync<StudioSession>("session");}throw new StudioSessionExpiredException();}throw new IOException(status is HttpStatusCode.NotFound or HttpStatusCode.Conflict?"La actualización ya no está disponible. Comprueba las versiones de nuevo.":"No se pudo descargar la actualización del estudio.");}return response;
 }
}
internal sealed class WindowsUpdateClient : IDisposable
{
 readonly StudioAccount account;readonly HttpClient http;readonly SemaphoreSlim downloads=new(1);readonly string checkpoint;
 static readonly JsonSerializerOptions Json=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
 record Highest(int Code);
 internal WindowsUpdateClient(StudioAccount account,HttpMessageHandler? handler=null,string? checkpoint=null){this.account=account;http=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=account.WindowsUpdateEndpoint,Timeout=TimeSpan.FromMinutes(10)};this.checkpoint=checkpoint??Path.Combine(WindowsUpdatePolicy.UpdateRoot,"highest-stable.json");}
 internal async Task<WindowsReleaseCatalog?> Latest(CancellationToken token=default)
 {
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(25));using var response=await account.WindowsUpdateGet(http,"v1/windows/releases/latest?channel=stable",timeout.Token);
  using var stream=await response.Content.ReadAsStreamAsync(timeout.Token);using var memory=new MemoryStream();var buffer=new byte[8192];int n;while((n=await stream.ReadAsync(buffer,timeout.Token))>0){if(memory.Length+n>32768)throw new IOException("El catálogo de actualización es demasiado grande.");memory.Write(buffer,0,n);}
  using var json=JsonDocument.Parse(memory.ToArray());var value=json.RootElement.GetProperty("release");if(value.ValueKind==JsonValueKind.Null)return null;
  var catalog=value.Deserialize<WindowsReleaseCatalog>(Json)??throw new IOException("El catálogo no es válido.");WindowsUpdatePolicy.ReleaseFolder(catalog.Id);var manifest=WindowsUpdatePolicy.Verify(catalog.Envelope,channel:"stable");var highest=LocalStateFile.Read<Highest>(checkpoint)?.Code??0;if(manifest.VersionCode<highest)throw new IOException("El catálogo retrocedió a una versión anterior. No se ejecutará.");LocalStateFile.Write(checkpoint,new Highest(manifest.VersionCode));return catalog;
 }
 internal async Task<string> Download(WindowsReleaseCatalog release,int currentCode,IProgress<double>? progress=null,CancellationToken token=default)
 {
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromMinutes(10));token=timeout.Token;
  var manifest=WindowsUpdatePolicy.Verify(release.Envelope,currentCode,"stable");var target=WindowsUpdatePolicy.Installer(release.Id,manifest);await downloads.WaitAsync(token);
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(target)!);if(File.Exists(target)){try{await WindowsUpdatePolicy.VerifyFile(target,manifest,token);return target;}catch(IOException){File.Delete(target);}}
   var part=target+"."+Guid.NewGuid().ToString("N")+".part";
   try{using var response=await account.WindowsUpdateGet(http,$"v1/windows/releases/{release.Id}/installer",token);if(response.Content.Headers.ContentType?.MediaType!="application/octet-stream"||response.Content.Headers.ContentLength is long declared&&declared!=manifest.Size)throw new IOException("La descarga no corresponde al instalador esperado.");
    await using(var input=await response.Content.ReadAsStreamAsync(token))await using(var output=new FileStream(part,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){var buffer=new byte[65536];long total=0;int n;while((n=await input.ReadAsync(buffer,token))>0){total+=n;if(total>manifest.Size)throw new IOException("La descarga supera el tamaño firmado.");await output.WriteAsync(buffer.AsMemory(0,n),token);progress?.Report((double)total/manifest.Size);}}
    await WindowsUpdatePolicy.VerifyFile(part,manifest,token);File.Move(part,target,true);return target;
   }finally{if(File.Exists(part))File.Delete(part);}
  }finally{downloads.Release();}
 }
 public void Dispose()=>http.Dispose();
}
