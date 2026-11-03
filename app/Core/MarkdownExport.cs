using System.Text;
using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;
public static class MarkdownExport
{
    static string Inline(string text)=>text.Replace("\\","\\\\").Replace("`","\\`").Replace("*","\\*").Replace("_","\\_").Replace("[","\\[").Replace("<","&lt;").Replace(">","&gt;").Replace("#","\\#").Replace("\r"," ").Replace("\n"," ");
    public static string Write(ScriptProject project,IEnumerable<Character> characters)
    {
        var catalog=characters.ToList();var lines=ScriptText.Lines(project,catalog);
        var longest=lines.SelectMany(l=>Regex.Matches(l.Text,"`+").Select(m=>m.Length)).DefaultIfEmpty(0).Max();
        var fence=new string('`',Math.Max(3,longest+1));
        var sb=new StringBuilder();
        sb.AppendLine("# "+Inline(project.Title)).AppendLine();
        sb.AppendLine($"- Serie: CheatGuys!\n- Temporada: {project.Season}\n- Episodio: {Inline(project.Episode)}\n- Autores: {Inline(project.Authors)}\n- Estado: {Inline(project.Status)}\n- Revisión: {project.Revision}\n- ID de proyecto: {project.Id}");
        if(project.SourceFileName is not null)sb.AppendLine("- Word de origen: "+Inline(project.SourceFileName));
        if(project.SourceSha256 is not null)sb.AppendLine("- SHA-256 del Word importado: "+Inline(project.SourceSha256));
        sb.AppendLine().AppendLine("Este archivo es una exportación de trabajo. Conserva el estado de aprobación indicado; no convierte un borrador en canon. Las notas editoriales privadas están excluidas.").AppendLine();
        sb.AppendLine("## Participación").AppendLine();
        foreach(var stat in ScriptStatistics.Calculate(project,catalog))sb.AppendLine($"- {Inline(stat.Name)}: {stat.Spoken} intervenciones habladas; {stat.Thoughts} pensamientos audibles; {stat.Songs} cantos; {stat.Written} mensajes.");
        sb.AppendLine().AppendLine("## Guion").AppendLine();
        var open=false;
        foreach(var line in lines)
        {
            if(line.Style=="Scene")
            {
                if(open)sb.AppendLine(fence).AppendLine();
                sb.AppendLine("### "+Inline(line.Text)).AppendLine().AppendLine(fence+"text");open=true;
            }
            else sb.AppendLine(line.Text);
        }
        if(open)sb.AppendLine(fence);
        sb.AppendLine().AppendLine("## Referencias de personajes presentes").AppendLine();
        var used=project.Scenes.SelectMany(s=>s.Blocks).Where(b=>b.CharacterId!=null).Select(b=>b.CharacterId).ToHashSet();
        foreach(var c in catalog.Where(c=>used.Contains(c.Id)))
        {
            sb.AppendLine("### "+Inline(string.IsNullOrWhiteSpace(c.FullName)?c.Name:c.FullName)).AppendLine();
            sb.AppendLine("Nombre de diálogo: "+Inline(c.Name));
            sb.AppendLine("Regla documentada T1: "+(string.IsNullOrWhiteSpace(c.VoiceT1)?"Sin regla específica incorporada.":Inline(c.VoiceT1)));
            foreach(var key in new[]{"voice","personality","acting","motivation","vulnerability","limits","humor"})
                if(c.ProfileFields.TryGetValue(key,out var value))sb.AppendLine("Criterio de trabajo · "+Inline(CharacterDossier.Field(c,key,project.Season).Title)+": "+Inline(value));
            if(Uri.TryCreate(c.SourceUrl,UriKind.Absolute,out var uri)&&uri.Scheme=="https")sb.AppendLine("Fuente: "+uri.AbsoluteUri);
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
