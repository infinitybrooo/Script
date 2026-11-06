using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
namespace CheatGuys.Script;

// Operator bridge: normal authenticated account methods, never exports a session.
public static class AndroidReleaseOperations
{
 public static async Task<JsonElement> Publish(string manifestPath){using var manifest=JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));return await new StudioAccount().PublishAndroidRelease(manifest.RootElement);}
 public static async Task<JsonElement> Verify(string folder)=>await new StudioAccount().VerifyAndroidRelease(folder);
}
internal sealed partial class StudioAccount
{
 internal async Task<JsonElement> PublishAndroidRelease(JsonElement manifest)
 {
  using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(2));
  if((await Current(timeout.Token))?.Role!="administrator")throw new IOException("Se necesita una sesión de administrador vigente en este equipo.");
  var session=await Session()??throw new StudioSessionExpiredException();using var request=new HttpRequestMessage(HttpMethod.Post,"v1/admin/android/releases"){Content=JsonContent.Create(manifest)};request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",session.Session);
  using var response=await _http.SendAsync(request,timeout.Token);var result=await response.Content.ReadFromJsonAsync<JsonElement>(timeout.Token);
  if(!response.IsSuccessStatusCode){var code=result.TryGetProperty("error",out var error)?error.GetString():"unknown";if(code==null||!System.Text.RegularExpressions.Regex.IsMatch(code,"^[a-z_0-9]{1,80}$"))code="unknown";throw new IOException($"El servicio de versiones rechazó la operación ({(int)response.StatusCode}: {code}).");}return result;
 }
 internal async Task<JsonElement> VerifyAndroidRelease(string folder)
 {
  using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(10));
  var catalog=await Request<JsonElement>(HttpMethod.Get,"v1/android/releases/latest?channel=stable",null,timeout.Token);
  var release=catalog.GetProperty("release");if(release.ValueKind==JsonValueKind.Null)throw new IOException("No hay una versión publicada.");
  var id=release.GetProperty("id").GetString();if(!Guid.TryParse(id,out _))throw new IOException("Identidad de versión no válida.");
  var session=await Session()??throw new StudioSessionExpiredException();using var request=new HttpRequestMessage(HttpMethod.Get,"v1/android/releases/"+id+"/apk");request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",session.Session);
  using var response=await _http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token);response.EnsureSuccessStatusCode();
  Directory.CreateDirectory(folder);var target=Path.Combine(folder,id+".apk");var expected=release.GetProperty("size").GetInt64();if(expected<1||expected>160*1024*1024)throw new IOException("Tamaño de APK no permitido.");
  using var digest=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);long size=0;
  await using(var input=await response.Content.ReadAsStreamAsync(timeout.Token))await using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){var buffer=new byte[65536];int n;while((n=await input.ReadAsync(buffer,timeout.Token))>0){size+=n;if(size>expected)throw new IOException("La APK supera el tamaño publicado.");digest.AppendData(buffer,0,n);await output.WriteAsync(buffer.AsMemory(0,n),timeout.Token);}}
  var hash=Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant();if(size!=expected||hash!=release.GetProperty("sha256").GetString())throw new IOException("La descarga OTA no coincide con el artefacto publicado.");
  return JsonSerializer.SerializeToElement(new{result="PASS",releaseId=id,size,sha256=hash,file=target});
 }
}
