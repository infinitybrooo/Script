namespace CheatGuys.Script.Core;

public static class DrivePublicationSize
{
    public const long MaxFileBytes = 5L * 1024 * 1024;

    public static void Check(long editableBytes, long wordBytes)
    {
        if (editableBytes <= MaxFileBytes && wordBytes <= MaxFileBytes) return;
        var files = new List<string>();
        if (editableBytes > MaxFileBytes) files.Add($"editable CGS ({editableBytes:N0} bytes)");
        if (wordBytes > MaxFileBytes) files.Add($"Word ({wordBytes:N0} bytes)");
        throw new IOException($"Pendiente de publicar. {string.Join(" y ", files)} {(files.Count == 1 ? "supera" : "superan")} el límite de {MaxFileBytes:N0} bytes por archivo. La copia local se conserva. Reduce el tamaño de las referencias o del contenido y vuelve a guardar.");
    }
}
