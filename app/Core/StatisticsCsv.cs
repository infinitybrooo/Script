using System.Globalization;
using System.Text;

namespace CheatGuys.Script.Core;

public static class StatisticsCsv
{
    public static byte[] Write(ScriptProject project, IEnumerable<Character> cast)
    {
        string[] header = ["Guion", "Revision", "Personaje", "ParlamentosHablados", "Palabras",
            "EscenasConVoz", "PensamientosAudibles", "Cantos", "Mensajes"];
        var title = Cell(project.Title);
        var revision = project.Revision.ToString(CultureInfo.InvariantCulture);
        return WriteRows(header, ScriptStatistics.Calculate(project, cast).Select(row => new[] {
            title, revision, Cell(row.Name), row.Spoken.ToString(), row.Words.ToString(),
            row.Scenes.ToString(), row.Thoughts.ToString(), row.Songs.ToString(), row.Written.ToString()
        }));
    }

    public static string Cell(string value) =>
        "\"" + (value.Length > 0 && "=+-@\t\r".Contains(value[0]) ? "'" : "") + value.Replace("\"", "\"\"") + "\"";

    // Recibe encabezados fijos, cifras sin comillas y campos de texto ya protegidos con Cell.
    public static byte[] WriteRows(string[] header, IEnumerable<string[]> rows)
    {
        var csv = new StringBuilder("\uFEFF").AppendJoin(',', header).Append("\r\n");
        foreach (var row in rows) csv.AppendJoin(',', row).Append("\r\n");
        return Encoding.UTF8.GetBytes(csv.ToString());
    }
}
