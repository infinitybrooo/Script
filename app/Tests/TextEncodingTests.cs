using System.Text.RegularExpressions;

static class TextEncodingTests
{
    // Patrones con escapes para que este archivo no se detecte a sí mismo.
    static readonly Regex Damaged = new("\u00C3[\u0080-\u00BF]|\u00C2[\u00A0-\u00BF]|\u00E2\u20AC|\uFFFD", RegexOptions.Compiled);
    static readonly string[] Extensions = [".cs",".xaml",".csproj",".props",".ts",".js",".cjs",".html",".css",".json",".iss",".svg",".resx"];
    static readonly string[] Skipped = ["bin","obj","node_modules","sources",".git",".tools","artifacts","outputs","downloads","dist"];

    public static void Run(Action<bool,string> check)
    {
        var root = AppContext.BaseDirectory;
        while (root != null && !File.Exists(Path.Combine(root,"app","CheatGuys.Script.csproj"))) root = Path.GetDirectoryName(root);
        check(root != null, "Codificación: se localiza la raíz del repositorio");
        if (root == null) return;
        var found = new List<string>();
        foreach (var area in new[]{"app","backend/src","backend/assets","installer.iss"})
        {
            var full = Path.Combine(root, area);
            var files = File.Exists(full) ? [full] : Directory.Exists(full) ? Walk(full) : [];
            foreach (var file in files)
            {
                var number = 0;
                foreach (var line in File.ReadAllText(file).Split('\n'))
                {
                    number++;
                    if (Damaged.IsMatch(line)) found.Add($"{Path.GetRelativePath(root,file).Replace('\\','/')}:{number}");
                }
            }
        }
        check(found.Count == 0, "Codificación: sin doble codificación ni U+FFFD en fuentes de app, backend e instalador"
            + (found.Count == 0 ? "" : " -> " + string.Join(", ", found)));
    }

    static IEnumerable<string> Walk(string folder)
    {
        foreach (var file in Directory.EnumerateFiles(folder))
            if (Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) yield return file;
        foreach (var child in Directory.EnumerateDirectories(folder))
            if (!Skipped.Contains(Path.GetFileName(child), StringComparer.OrdinalIgnoreCase))
                foreach (var file in Walk(child)) yield return file;
    }
}
