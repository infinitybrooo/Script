using System.IO;
using System.Text.Json;
using CheatGuys.Script;
if(args.Length!=3||args[0] is not ("sign" or "publish" or "verify"))throw new ArgumentException("sign <unsigned.json> <signed.json> | publish <signed.json> <result.json> | verify <folder> <result.json>");
try{if(args[0]=="sign")await WindowsReleaseOperations.Sign(args[1],args[2]);else{var result=args[0]=="publish"?await WindowsReleaseOperations.Publish(args[1]):await WindowsReleaseOperations.Verify(args[1]);await File.WriteAllTextAsync(args[2],JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));}Console.WriteLine("Operación completada sin exponer credenciales.");}catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.ExitCode=1;}
