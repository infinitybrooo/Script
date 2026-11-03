using System.Security.Cryptography;

namespace CheatGuys.Script.Core;
public sealed class ExternalProjectChangeException():IOException("El archivo cambió fuera del programa. Resuelve el cambio antes de guardar sobre él.");
public static class LinkedProject
{
    public static string? Fingerprint(string path)=>File.Exists(path)?Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))):null;
    public static string Save(string path,ScriptProject project,string? expected)
    {
        if(!string.Equals(Fingerprint(path),expected,StringComparison.Ordinal))throw new ExternalProjectChangeException();
        ProjectStore.Save(path,project);return Fingerprint(path)!;
    }
    public static (ScriptProject Project,string Hash) Read(string path)
    {
        if(new FileInfo(path).Length>50*1024*1024)throw new InvalidDataException("Proyecto demasiado grande.");
        var bytes=File.ReadAllBytes(path);if(bytes.Length>50*1024*1024)throw new InvalidDataException("Proyecto demasiado grande.");
        return (ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF')),Convert.ToHexString(SHA256.HashData(bytes)));
    }
}
public static class SourceExport
{
    public static void ValidateDestination(string source,string destination)
    {
        if(Path.GetFullPath(source).Equals(Path.GetFullPath(destination),StringComparison.OrdinalIgnoreCase)||!destination.EndsWith(".cgs.json",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Elige un archivo .cgs.json distinto de la fuente original.");
    }
}
