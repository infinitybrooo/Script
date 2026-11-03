using System.Diagnostics;
using System.IO;
using System.Text;
namespace CheatGuys.Script;
internal sealed class SourceConversion:IDisposable
{
    static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CheatGuysScript","ViewerCache");
    public string Folder {get;}=Path.Combine(Root,Guid.NewGuid().ToString("N"));
    public SourceConversion()=>Directory.CreateDirectory(Folder);
    public static string? LibreOffice=>new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"LibreOffice","program","soffice.com"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"LibreOffice","program","soffice.com")}.FirstOrDefault(File.Exists);
    public async Task<string> ConvertAsync(string source,string extension,CancellationToken token)
    {
        var tool=LibreOffice??throw new IOException("El visor de formatos Word necesita LibreOffice instalado. TXT y MD pueden leerse sin él.");
        var input=Path.Combine(Folder,"input"+Path.GetExtension(source));if(!File.Exists(input))File.Copy(source,input);
        var output=Path.Combine(Folder,"output-"+extension);Directory.CreateDirectory(output);
        var profile=Path.Combine(Folder,"profile");Directory.CreateDirectory(Path.Combine(profile,"user"));
        File.WriteAllText(Path.Combine(profile,"user","registrymodifications.xcu"),"<?xml version=\"1.0\"?><oor:items xmlns:oor=\"http://openoffice.org/2001/registry\"><item oor:path=\"/org.openoffice.Office.Common/Security/Scripting\"><prop oor:name=\"MacroSecurityLevel\" oor:op=\"fuse\"><value>3</value></prop></item><item oor:path=\"/org.openoffice.Office.Writer/Content/Update\"><prop oor:name=\"Link\" oor:op=\"fuse\"><value>2</value></prop></item></oor:items>",Encoding.UTF8);
        var info=new ProcessStartInfo(tool){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        var format=extension switch {"pdf"=>"pdf:writer_pdf_Export","docx"=>"docx:Office Open XML Text","doc"=>"doc:MS Word 97","dot"=>"dot:MS Word 97 Vorlage","docm"=>"docm:MS Word 2007 XML VBA","dotx"=>"dotx:Office Open XML Text Template","dotm"=>"dotm:MS Word 2007 XML Template",_=>extension};
        foreach(var arg in new[]{"-env:UserInstallation="+new Uri(profile+Path.DirectorySeparatorChar).AbsoluteUri,"--headless","--nologo","--nodefault","--norestore","--convert-to",format,"--outdir",output,input})info.ArgumentList.Add(arg);
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(90));
        using var process=Process.Start(info)??throw new IOException("No se pudo iniciar el lector de Word.");
        var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
        try{await process.WaitForExitAsync(timeout.Token);}catch{if(!process.HasExited)process.Kill(true);throw;}
        await Task.WhenAll(stdout,stderr);
        var result=Path.Combine(output,"input."+extension);if(process.ExitCode!=0||!File.Exists(result)||new FileInfo(result).Length==0)throw new IOException("No se pudo representar este documento. Puede estar protegido, dañado o usar un formato no compatible.");return result;
    }
    public void Dispose()
    {
        var full=Path.GetFullPath(Folder);if(!full.StartsWith(Path.GetFullPath(Root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return;
        try{Directory.Delete(full,true);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
