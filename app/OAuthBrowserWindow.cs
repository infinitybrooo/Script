using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
namespace CheatGuys.Script;

// Own a separate browser app window; never terminate a shared browser process.
internal sealed class OAuthBrowserWindow
{
 readonly HashSet<nint> previous=Windows();
 readonly string? browser;
 internal OAuthBrowserWindow(string url)
 {
  browser=new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Google/Chrome/Application/chrome.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Google/Chrome/Application/chrome.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Microsoft/Edge/Application/msedge.exe")}.Select(Path.GetFullPath).FirstOrDefault(File.Exists);
  if(browser==null){Process.Start(new ProcessStartInfo(url){UseShellExecute=true});return;}
  var start=new ProcessStartInfo(browser){UseShellExecute=false};start.ArgumentList.Add("--app="+url);Process.Start(start)?.Dispose();
 }
 internal async Task CloseVerified(string pageTitle)
 {
  if(browser==null)return;
  for(var attempt=0;attempt<15;attempt++){
   foreach(var window in Windows().Except(previous)){
    var caption=new StringBuilder(512);GetWindowText(window,caption,caption.Capacity);
    if(caption.ToString()!=pageTitle&&!caption.ToString().StartsWith(pageTitle+" - ",StringComparison.Ordinal))continue;
    try{GetWindowThreadProcessId(window,out var id);using var process=Process.GetProcessById((int)id);if(!string.Equals(process.MainModule?.FileName,browser,StringComparison.OrdinalIgnoreCase))continue;PostMessage(window,0x0010,0,0);return;}catch(System.ComponentModel.Win32Exception){}catch(ArgumentException){}
   }
   await Task.Delay(150);
  }
 }
 static HashSet<nint> Windows(){var result=new HashSet<nint>();EnumWindows((window,_)=>{result.Add(window);return true;},0);return result;}
 delegate bool WindowCallback(nint window,nint state);
 [DllImport("user32.dll")]static extern bool EnumWindows(WindowCallback callback,nint state);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(nint window,StringBuilder text,int count);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(nint window,out uint id);
 [DllImport("user32.dll")]static extern bool PostMessage(nint window,uint message,nint wParam,nint lParam);
}
