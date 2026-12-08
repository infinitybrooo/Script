using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public static class WindowsReleaseOperations
{
 public static async Task Sign(string input,string output)
 {
  var key=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","WindowsSigning","updates-key.dpapi");if(!File.Exists(key))throw new IOException("Falta la identidad de firma original de Windows. No se generará otra automáticamente.");
  var clear=ProtectedData.Unprotect(await File.ReadAllBytesAsync(key),Encoding.UTF8.GetBytes("InfinityScript.WindowsUpdate.Signing.v1"),DataProtectionScope.CurrentUser);
  try{using var rsa=RSA.Create();rsa.ImportPkcs8PrivateKey(clear,out _);if(Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo())!=WindowsUpdateKey.Spki)throw new IOException("La identidad de firma no coincide con la clave pública del editor.");using var json=JsonDocument.Parse(await File.ReadAllTextAsync(input));var payload=Convert.ToBase64String(Encoding.UTF8.GetBytes(json.RootElement.GetRawText()));var envelope=new SignedWindowsRelease(payload,Convert.ToBase64String(rsa.SignData(Encoding.UTF8.GetBytes(payload),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1)));WindowsUpdatePolicy.Verify(envelope);await File.WriteAllTextAsync(output,JsonSerializer.Serialize(envelope,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));}finally{CryptographicOperations.ZeroMemory(clear);}
 }
 public static async Task<JsonElement> Publish(string file)=>await new StudioAccount().PublishWindowsRelease(file);
 public static async Task<JsonElement> Revoke(string id)=>await new StudioAccount().RevokeWindowsRelease(Guid.Parse(id));
 public static async Task<JsonElement> Verify(string directory)
 {
  using var client=new WindowsUpdateClient(new StudioAccount(),checkpoint:Path.Combine(directory,"catalog.json"));var catalog=await client.Latest()??throw new IOException("No hay versión Windows publicada.");var manifest=WindowsUpdatePolicy.Verify(catalog.Envelope);var file=await client.Download(catalog,0);Directory.CreateDirectory(directory);var target=Path.Combine(directory,"verified-"+catalog.Id+".exe");File.Copy(file,target,true);return JsonSerializer.SerializeToElement(new{result="PASS",releaseId=catalog.Id,version=manifest.Version,size=manifest.Size,sha256=manifest.Sha256,file=target});
 }
}
internal sealed partial class StudioAccount
{
 internal async Task<JsonElement> RevokeWindowsRelease(Guid id){using var token=new CancellationTokenSource(TimeSpan.FromMinutes(2));if((await Current(token.Token))?.Role!="administrator")throw new IOException("Se necesita una sesión de administrador vigente para retirar la actualización.");return await Request<JsonElement>(HttpMethod.Post,$"v1/admin/windows/releases/{id}/revoke",new{},token.Token);}
 internal async Task<JsonElement> PublishWindowsRelease(string file){using var token=new CancellationTokenSource(TimeSpan.FromMinutes(2));if((await Current(token.Token))?.Role!="administrator")throw new IOException("Se necesita una sesión de administrador vigente para publicar la actualización.");var envelope=JsonSerializer.Deserialize<SignedWindowsRelease>(await File.ReadAllTextAsync(file),new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase})??throw new IOException("Falta el manifiesto firmado.");WindowsUpdatePolicy.Verify(envelope);return await Request<JsonElement>(HttpMethod.Post,"v1/admin/windows/releases",envelope,token.Token);}
}
