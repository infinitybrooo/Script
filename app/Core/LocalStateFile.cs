using System.Text;
using System.Text.Json;
namespace CheatGuys.Script.Core;

// Sidecars contain recovery/version state. Replace atomically; keep damaged input.
public static class LocalStateFile
{
 public static void Write<T>(string path,T value)
 {
  var full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);var temp=full+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var writer=new StreamWriter(stream,new UTF8Encoding(false))){writer.Write(JsonSerializer.Serialize(value));writer.Flush();stream.Flush(true);}File.Move(temp,full,true);}
  finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static void Quarantine(string path){try{if(File.Exists(path))File.Move(path,path+".damaged-"+Guid.NewGuid().ToString("N"));}catch(IOException){}catch(UnauthorizedAccessException){}}
 public static T? Read<T>(string path,int limit=12*1024*1024)
 {
  if(!File.Exists(path))return default;
  try{if(new FileInfo(path).Length>limit)throw new InvalidDataException("Estado demasiado grande.");return JsonSerializer.Deserialize<T>(File.ReadAllText(path));}
  catch(Exception ex)when(ex is JsonException or InvalidDataException){Quarantine(path);return default;}
 }
}
