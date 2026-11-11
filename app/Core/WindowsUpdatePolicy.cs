using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace CheatGuys.Script.Core;

public sealed record SignedWindowsRelease(string Payload,string Signature);
public sealed record WindowsReleaseManifest(int Schema,string Package,string Channel,string Version,int VersionCode,string Architecture,long Size,string Sha256,string ArtifactId,string Notes,long IssuedAt,int MinUpdaterVersion);
public sealed record WindowsReleaseCatalog(string Id,SignedWindowsRelease Envelope);
public sealed record WindowsInstallRequest(SignedWindowsRelease Envelope,int ParentPid,long ParentStartedAt,bool Restart);
public static class WindowsUpdatePolicy
{
 public const string Package="studio.infinitybrothers.script.windows";
 public const long MaximumBytes=200*1024*1024;
 public static string UpdateRoot=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","Updates","Windows");
 public static string InstallRoot=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","CheatGuysScript");
 static readonly JsonSerializerOptions Json=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase,MaxDepth=16};
 public static int Code(string version){if(!System.Text.RegularExpressions.Regex.IsMatch(version,@"^\d{1,3}\.\d{1,3}\.\d{1,3}$"))throw new InvalidDataException("Versión de Windows inválida.");var p=version.Split('.').Select(int.Parse).ToArray();return checked(p[0]*1000000+p[1]*1000+p[2]);}
 public static WindowsReleaseManifest Verify(SignedWindowsRelease envelope,int minimumCode=0,string? channel=null)
 {
  if(envelope?.Payload==null||envelope.Signature==null||envelope.Payload.Length>16000||envelope.Signature.Length>1024)throw new InvalidDataException("Manifiesto de actualización inválido.");
  try{using var rsa=RSA.Create();rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(WindowsUpdateKey.Spki),out _);if(!rsa.VerifyData(Encoding.UTF8.GetBytes(envelope.Payload),Convert.FromBase64String(envelope.Signature),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new InvalidDataException("La firma de la actualización no es válida.");
   var m=JsonSerializer.Deserialize<WindowsReleaseManifest>(new UTF8Encoding(false,true).GetString(Convert.FromBase64String(envelope.Payload)),Json)??throw new InvalidDataException("Manifiesto vacío.");
   if(m.Schema!=1||m.Package!=Package||m.Architecture!="x64"||m.Channel is not ("stable" or "beta")||channel!=null&&m.Channel!=channel||m.VersionCode!=Code(m.Version)||m.VersionCode<=minimumCode||m.Size<1||m.Size>MaximumBytes||m.Sha256?.Length!=64||!m.Sha256.All(c=>c is >= 'a' and <= 'f' or >= '0' and <= '9')||m.ArtifactId!=$"windows/sha256/{m.Sha256}.exe"||m.Notes==null||m.Notes.Length>4000||m.IssuedAt<1||m.IssuedAt>DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds()||m.MinUpdaterVersion is <1 or >1)throw new InvalidDataException("La actualización no es compatible o su versión ya está instalada.");return m;
  }catch(Exception ex)when(ex is CryptographicException or FormatException or JsonException or DecoderFallbackException or ArgumentException or NullReferenceException){throw new InvalidDataException("No se pudo verificar la actualización de Windows.",ex);}
 }
 public static string ReleaseFolder(string id){if(!Guid.TryParseExact(id,"D",out _))throw new InvalidDataException("Identificador de actualización inválido.");return Path.Combine(UpdateRoot,id);}
 public static string Installer(string id,WindowsReleaseManifest manifest)=>Path.Combine(ReleaseFolder(id),manifest.Sha256+".exe");
 public static async Task VerifyFile(string path,WindowsReleaseManifest manifest,CancellationToken token=default){var info=new FileInfo(path);if(!info.Exists||info.Length!=manifest.Size)throw new InvalidDataException("El instalador no tiene el tamaño esperado.");await using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536,true);var hash=Convert.ToHexString(await SHA256.HashDataAsync(stream,token)).ToLowerInvariant();if(hash!=manifest.Sha256)throw new InvalidDataException("El instalador no superó la verificación de integridad.");}
 public static int InstalledCode(){var file=FileVersionInfo.GetVersionInfo(Path.Combine(InstallRoot,"CheatGuys.Script.exe"));return Code($"{file.FileMajorPart}.{file.FileMinorPart}.{file.FileBuildPart}");}
 public static (WindowsInstallRequest Request,WindowsReleaseManifest Manifest,string Installer) ReadRequest(string requestPath)
 {
  var full=Path.GetFullPath(requestPath);var folder=Path.GetDirectoryName(full)!;var id=Path.GetFileName(folder);if(!full.Equals(Path.Combine(ReleaseFolder(id),"request.json"),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Destino de actualización inválido.");
  if(new FileInfo(full).Length>32768)throw new InvalidDataException("Solicitud demasiado grande.");var request=JsonSerializer.Deserialize<WindowsInstallRequest>(File.ReadAllText(full),new JsonSerializerOptions(Json){PropertyNameCaseInsensitive=true})??throw new InvalidDataException("Solicitud vacía.");if(request.ParentPid<1||request.ParentStartedAt<1)throw new InvalidDataException("Proceso de origen inválido.");var manifest=Verify(request.Envelope,InstalledCode());return(request,manifest,Installer(id,manifest));
 }
}
