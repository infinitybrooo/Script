using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
var folder=Path.Combine(Path.GetTempPath(),"ibs-windows-updater-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);var count=0;
void Check(bool value,string label){if(!value)throw new Exception(label);count++;Console.WriteLine("PASS "+label);}
SignedWindowsRelease Sign(WindowsReleaseManifest manifest){var payload=Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(manifest,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase})));return new(payload,Convert.ToBase64String(WindowsUpdateKey.TestKey.SignData(Encoding.UTF8.GetBytes(payload),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1)));}
var data=new byte[]{1,2,3,4};var hash=Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();var m=new WindowsReleaseManifest(1,WindowsUpdatePolicy.Package,"stable","1.4.6",1004006,"x64",4,hash,$"windows/sha256/{hash}.exe","Fixture",DateTimeOffset.UtcNow.ToUnixTimeSeconds(),1);var signed=Sign(m);
Check(WindowsUpdatePolicy.Verify(signed,1004005,"stable")==m,"valid signed manifest binds package, version, size, digest and channel");
foreach(var modified in new[]{m with{Package="other"},m with{Version="1.4.6\r\ninject"},m with{VersionCode=1},m with{Architecture="arm64"},m with{Size=WindowsUpdatePolicy.MaximumBytes+1},m with{ArtifactId="../outside.exe"},m with{Channel="public"},m with{IssuedAt=DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds()},m with{MinUpdaterVersion=99}}){try{WindowsUpdatePolicy.Verify(Sign(modified));throw new Exception("Invalid manifest accepted");}catch(InvalidDataException){Check(true,"reject signed but incompatible/invalid manifest");}}
try{WindowsUpdatePolicy.Verify(signed with{Payload=Convert.ToBase64String(Encoding.UTF8.GetBytes("{}"))});throw new Exception("Altered payload accepted");}catch(InvalidDataException){Check(true,"reject altered signed payload");}
try{WindowsUpdatePolicy.Verify(signed with{Signature=Convert.ToBase64String(new byte[384])});throw new Exception("Invalid signature accepted");}catch(InvalidDataException){Check(true,"reject forged signature");}
foreach(var code in new[]{1004006,1004007})try{WindowsUpdatePolicy.Verify(signed,code);throw new Exception("Downgrade accepted");}catch(InvalidDataException){Check(true,"reject reinstall/downgrade in install flow");}
var file=Path.Combine(folder,"installer.exe");await File.WriteAllBytesAsync(file,data);await WindowsUpdatePolicy.VerifyFile(file,m);Check(true,"accept exact signed installer bytes");
foreach(var bytes in new[]{new byte[]{4,3,2,1},new byte[]{1,2},new byte[]{1,2,3,4,5}}){await File.WriteAllBytesAsync(file,bytes);try{await WindowsUpdatePolicy.VerifyFile(file,m);throw new Exception("Corrupt installer accepted");}catch(InvalidDataException){Check(true,"reject corrupt truncated and oversized installer");}}
foreach(var id in new[]{"../escape","wrong","00000000-0000-0000-0000-000000000000/../../x"})try{WindowsUpdatePolicy.ReleaseFolder(id);throw new Exception("Invalid path accepted");}catch(InvalidDataException){Check(true,"reject cache path traversal");}
try{WindowsUpdatePolicy.ReadRequest(Path.Combine(folder,"request.json"));throw new Exception("Outside request accepted");}catch(InvalidDataException){Check(true,"reject install requests outside the fixed update cache");}
Console.WriteLine($"RESULT: {count} updater policy checks passed; only temporary fixture files used.");
namespace CheatGuys.Script.Core {public static class WindowsUpdateKey {public static readonly RSA TestKey=RSA.Create(3072);public static string Spki=>Convert.ToBase64String(TestKey.ExportSubjectPublicKeyInfo());}}
