using System.Text;
using System.Text.RegularExpressions;

namespace CheatGuys.Script.Core;

internal static class FountainReader
{
    static readonly Regex heading=new(@"^(?:INT\.?/EXT|INT|EXT|EST|I/E)\.?\s",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex emphasis=new(@"(\\.)|\*\*\*([^*\n]+)\*\*\*|\*\*([^*\n]+)\*\*|\*([^*\n]+)\*|_([^_\n]+)_",RegexOptions.NonBacktracking);
    internal static bool Heading(string line)=>heading.IsMatch(line);
    internal static bool Name(string line)
    {
        var baseName=line.Split('(',2)[0];
        return baseName.Any(char.IsLetter) && baseName==baseName.ToUpperInvariant();
    }
    static string Clean(string value)=>emphasis.Replace(value,m=>{
        if(m.Groups[1].Success)return @"\*_[]/!@#~.>(^<".Contains(m.Value[1])?m.Value[1..]:m.Value;
        for(int i=2;i<m.Groups.Count;i++)if(m.Groups[i].Success)return m.Groups[i].Value;
        return m.Value;
    });

    static int Cover(string[] lines,ScreenplayImport import)
    {
        int i=0;
        var other=new List<string>();
        while(i<lines.Length)
        {
            var line=lines[i];
            var colon=line.IndexOf(':');
            if(colon is <1 or >80 || !char.IsLetter(line[0]) || Heading(line) || line.EndsWith("TO:",StringComparison.Ordinal))break;
            var key=line[..colon].Trim();
            var value=new StringBuilder(line[(colon+1)..].Trim());
            i++;
            while(i<lines.Length && lines[i].Length>0 && char.IsWhiteSpace(lines[i][0]) && lines[i].Trim().Length>0)
                value.Append('\n').Append(lines[i++].Trim());
            var field=Clean(value.ToString().Trim());
            switch(key.ToUpperInvariant())
            {
                case "TITLE": if(field.Length>0)import.Project.Title=field; break;
                case "AUTHOR": case "AUTHORS":
                    import.Project.Authors=(import.Project.Authors+"\n"+field).Trim(); break;
                default: other.Add(key+": "+field);break;
            }
        }
        if(other.Count>0)import.Project.ImportWarnings.Add("Otros datos de portada: "+string.Join(" · ",other));
        return i;
    }

    // Separa notas antes de clasificar el texto. Un marcador sin cierre permanece literal.
    static IEnumerable<(string Text,bool Note)> Parts(string text,ScreenplayImport import)
    {
        int start=0;
        bool brackets=true,comment=true;
        for(int i=0;i+1<text.Length;i++)
        {
            if(text[i]=='\\'){i++;continue;}
            bool note=brackets && text[i]=='[' && text[i+1]=='[';
            if(!note && !(comment && text[i]=='/' && text[i+1]=='*'))continue;
            var end=text.IndexOf(note?"]]":"*/",i+2,StringComparison.Ordinal);
            if(end<0){if(note)brackets=false;else comment=false;continue;}
            if(i>start)yield return (text[start..i],false);
            yield return (text[(i+2)..end].Trim(),true);
            if(!note)import.Warn("Comentarios ocultos convertidos en notas");
            start=end+2;
            i=end+1;
        }
        if(start<text.Length)yield return (text[start..],false);
    }

    internal static void Read(string text,ScreenplayImport import)
    {
        if(text.Length>ScreenplayAdapters.Limit || text.Contains('\0'))throw new InvalidDataException("Texto Fountain demasiado grande o no válido.");
        var lines=text.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
        int i=Cover(lines,import);
        var action=new List<string>();
        void Flush()
        {
            if(action.Count>0)import.Add(BlockKind.Action,string.Join("\n",action));
            action.Clear();
        }
        bool blank=true;
        var notes=new Queue<(int Row,string Text)>();
        var body=new StringBuilder();
        int row=0;
        foreach(var part in Parts(string.Join("\n",lines,i,lines.Length-i),import))
        {
            if(part.Note)
            {
                notes.Enqueue((row,part.Text));
                continue;
            }
            var fragment=part.Text.AsSpan();
            if(body.Length>0 && body[^1]==' ' && fragment.StartsWith(" "))fragment=fragment[1..];
            row+=fragment.Count('\n');
            body.Append(fragment);
        }
        var rows=body.ToString().Split('\n');
        void EmitNotes(int through)
        {
            while(notes.TryPeek(out var note) && note.Row<=through)
            {
                Flush();
                import.Add(BlockKind.Note,notes.Dequeue().Text);
            }
        }
        for(int j=0;j<rows.Length;j++)
        {
            var line=rows[j].Trim();
            if(line==""){Flush();EmitNotes(j);blank=true;continue;}
            var next=j+1<rows.Length && !string.IsNullOrWhiteSpace(rows[j+1]);
            if(line.StartsWith('!'))action.Add(Clean(line[1..]));
            else if(Heading(line) || line.StartsWith('.') && !line.StartsWith(".."))
            {
                Flush();
                if(line.StartsWith('.'))line=line[1..].TrimStart();
                string? number=null;
                var pos=line.LastIndexOf(" #",StringComparison.Ordinal);
                if(line.EndsWith('#') && pos>=0 && pos+2<line.Length)
                {
                    number=line[(pos+2)..^1];
                    line=line[..pos];
                }
                import.Scene(Clean(line),number);
            }
            else if(line.StartsWith("===") && line.All(c=>c=='='))Flush();
            else if(line[0] is '=' or '#'){Flush();import.Add(BlockKind.Note,Clean(line.TrimStart('#','=').Trim()));}
            else if(line.StartsWith('>') && line.EndsWith('<')){Flush();import.Add(BlockKind.Action,Clean(line[1..^1].Trim()));}
            else if(line.StartsWith('>') || !line.StartsWith('@') && line.EndsWith("TO:",StringComparison.Ordinal))
            {Flush();import.Add(BlockKind.Transition,Clean(line.StartsWith('>')?line[1..].Trim():line));}
            else if(line.StartsWith('~')){Flush();import.Add(BlockKind.Action,Clean(line[1..]));}
            else if(next && (line.StartsWith('@') || blank && !line.StartsWith("..") && Name(Clean(line))))
            {
                Flush();
                if(line.EndsWith('^') && !line.EndsWith(@"\^")){import.Warn(ScreenplayImport.Dual);line=line[..^1].TrimEnd();}
                var cue=Clean(line.StartsWith('@')?line[1..].Trim():line);
                var parent=new List<string>();
                bool hasSpeech=false;
                bool singing=false;
                var spoken=new List<string>();
                void Speak()
                {
                    if(spoken.Count==0)return;
                    import.Dialogue(cue,string.Join("\n",spoken),string.Join("\n",parent),singing);
                    hasSpeech=true;
                    spoken.Clear();
                    parent.Clear();
                }
                while(j+1<rows.Length && (rows[j+1]=="  " || !string.IsNullOrWhiteSpace(rows[j+1])))
                {
                    var raw=rows[++j];
                    var phrase=raw.Trim();
                    if(phrase.StartsWith('(') && phrase.EndsWith(')'))
                    {
                        Speak();
                        parent.Add(Clean(phrase[1..^1]).Trim());
                        continue;
                    }
                    var song=raw.StartsWith('~');
                    if(song!=singing && phrase!=""){Speak();singing=song;}
                    spoken.Add(raw=="  "?"":Clean(song?raw[1..]:raw));
                }
                Speak();
                if(!hasSpeech)import.Add(BlockKind.Action,cue);
                foreach(var aside in parent)import.Add(BlockKind.Action,"("+aside+")");
            }
            else action.Add(Clean(line.StartsWith('@')?line[1..]:line));
            EmitNotes(j);
            blank=false;
        }
        Flush();
    }
}
