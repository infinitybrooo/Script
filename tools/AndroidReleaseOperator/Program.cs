using CheatGuys.Script;
using System.IO;
using System.Text.Json;
if(args.Length!=3||args[0] is not ("publish" or "verify" or "images"))throw new ArgumentException("publish <manifest.json> <result.json> | verify <new-download-folder> <result.json>");
try{var result=args[0]=="images"?await ProjectMediaOperations.SyncExisting():args[0]=="publish"?await AndroidReleaseOperations.Publish(args[1]):await AndroidReleaseOperations.Verify(args[1]);await File.WriteAllTextAsync(args[2],JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("Operación completada. Resultado sin credenciales guardado.");}
catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.ExitCode=1;}
