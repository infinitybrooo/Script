using System.Diagnostics;
using System.Text.Json;
namespace CheatGuys.Script.Core;
public static class WindowsUpdateRunner
{
 public static async Task Run(string requestPath)
 {
  var (request,manifest,installer)=WindowsUpdatePolicy.ReadRequest(requestPath);var folder=Path.GetDirectoryName(Path.GetFullPath(requestPath))!;var canceled=Path.Combine(folder,"cancel");
  Directory.CreateDirectory(WindowsUpdatePolicy.UpdateRoot);using var lease=new FileStream(Path.Combine(WindowsUpdatePolicy.UpdateRoot,"install.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
  using var pinned=new FileStream(installer,FileMode.Open,FileAccess.Read,FileShare.Read);await WindowsUpdatePolicy.VerifyFile(installer,manifest);
  var deadline=DateTimeOffset.UtcNow.AddMinutes(5);
  try{
   using var parent=Process.GetProcessById(request.ParentPid);
   if(parent.StartTime.ToUniversalTime().Ticks!=request.ParentStartedAt||!string.Equals(parent.MainModule?.FileName,Path.Combine(WindowsUpdatePolicy.InstallRoot,"CheatGuys.Script.exe"),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("El proceso de origen ya no coincide con el editor.");
   while(!parent.HasExited){if(File.Exists(canceled))throw new OperationCanceledException();if(DateTimeOffset.UtcNow>=deadline)throw new IOException("El editor no terminó de cerrar. No se instaló la actualización.");await Task.Delay(300);}
  }catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){/* The original process has already exited. */}
  if(File.Exists(canceled))throw new OperationCanceledException();
  foreach(var process in Process.GetProcessesByName("CheatGuys.Script"))using(process){try{if(string.Equals(process.MainModule?.FileName,Path.Combine(WindowsUpdatePolicy.InstallRoot,"CheatGuys.Script.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException("Hay otra ventana del editor abierta. Ciérrala normalmente antes de actualizar.");}catch(System.ComponentModel.Win32Exception){throw new IOException("No se pudo comprobar otra instancia del editor. No se forzó su cierre.");}}
  var disk=new DriveInfo(Path.GetPathRoot(folder)!);if(disk.AvailableFreeSpace<500*1024*1024L+manifest.Size)throw new IOException("Se necesita más espacio libre para conservar un respaldo del programa.");
  var backup=Path.Combine(folder,"previous");CopyTree(WindowsUpdatePolicy.InstallRoot,backup);
  var info=new ProcessStartInfo(installer){UseShellExecute=false,WorkingDirectory=folder};foreach(var arg in new[]{"/VERYSILENT","/SUPPRESSMSGBOXES","/NORESTART","/CURRENTUSER","/SP-","/NOCLOSEAPPLICATIONS","/NORESTARTAPPLICATIONS","/DIR="+WindowsUpdatePolicy.InstallRoot})info.ArgumentList.Add(arg);
  bool started=false;
  try{using var setup=Process.Start(info)??throw new IOException("No se pudo iniciar el instalador.");started=true;await setup.WaitForExitAsync();if(setup.ExitCode is not (0 or 3010)||WindowsUpdatePolicy.InstalledCode()!=manifest.VersionCode)throw new IOException("La instalación no confirmó la versión esperada. Se restaurarán los archivos respaldados.");
   File.WriteAllText(Path.Combine(folder,"result.json"),JsonSerializer.Serialize(new{result="PASS",version=manifest.Version,at=DateTimeOffset.UtcNow}));
  }catch{if(started)CopyTree(backup,WindowsUpdatePolicy.InstallRoot);throw;}
  if(request.Restart)Process.Start(new ProcessStartInfo(Path.Combine(WindowsUpdatePolicy.InstallRoot,"CheatGuys.Script.exe")){UseShellExecute=false,WorkingDirectory=WindowsUpdatePolicy.InstallRoot});
 }
 static void CopyTree(string source,string target)
 {
  Directory.CreateDirectory(target);foreach(var file in Directory.EnumerateFiles(source,"*",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint})){var relative=Path.GetRelativePath(source,file);if(relative.StartsWith("..",StringComparison.Ordinal))throw new InvalidDataException("Ruta de respaldo no válida.");var destination=Path.Combine(target,relative);Directory.CreateDirectory(Path.GetDirectoryName(destination)!);File.Copy(file,destination,true);}
 }
}
