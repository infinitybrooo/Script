using System.Text;
using System.Xml.Linq;

namespace CheatGuys.Script.Core;

public static class ScreenplayExport
{
    static string Cue(ScriptBlock block,string name)
    {
        var cue=DialoguePresentation.DisplayCue(block,name);
        var mode=DialoguePresentation.Effective(block);
        if(mode!=VoiceMode.Spoken && DialoguePresentation.FromCue(cue)!=mode)
            cue+=" ("+ScriptText.ModeLabel(mode)+")";
        return cue;
    }

    static IEnumerable<string> Action(ScriptProject project,ScriptBlock b,string person)
    {
        switch(b.Kind)
        {
            case BlockKind.Hud:
                yield return b.VisualHeader??(project.Season==3?"HUD DE AKANE - SOBREIMPRESIÓN SUBJETIVA":"HUD DE AKANE — SOBREIMPRESIÓN");
                yield return b.Cue;
                yield return b.VisualLabel??"TEXTO VISIBLE:";
                yield return b.Text;
                yield return b.VisualEnd??"FIN DEL HUD";
                break;
            case BlockKind.Subjective:
                yield return b.VisualHeader??"SUBJETIVA DE "+person;
                yield return b.Cue;
                yield return b.VisualLabel??"";
                yield return b.Text;
                yield return b.VisualEnd??"REGRESO A LA ESCENA";
                break;
            case BlockKind.Screen: case BlockKind.ObjectText:
                yield return b.VisualHeader??(b.Kind==BlockKind.Screen?"INSERTO DE PANTALLA — ":"INSERTO DE OBJETO — ")+
                    (string.IsNullOrWhiteSpace(b.Cue)?"[SOPORTE POR DEFINIR]":b.Cue);
                yield return b.VisualLabel??"TEXTO VISIBLE:";
                yield return b.Text;
                yield return b.VisualEnd??"FIN DEL INSERTO";
                break;
            case BlockKind.Sound: yield return "SONIDO: "+b.Text;break;
            default: yield return b.Text;break;
        }
    }

    record Paragraph(string Type,string Text,string? Number=null);
    static IEnumerable<Paragraph> Paragraphs(ScriptProject project,IEnumerable<Character> cast)
    {
        var names=new Dictionary<string,string>();
        foreach(var c in cast.Concat(project.Characters))names.TryAdd(c.Id,c.Name);
        for(int i=0;i<project.Scenes.Count;i++)
        {
            var scene=project.Scenes[i];
            var parts=ScriptText.Heading(project,i).Split((char[]?)null,2,StringSplitOptions.RemoveEmptyEntries);
            var heading=parts.Length==2?parts[1].TrimStart('·',' '):"";
            var number=parts[0];
            if(heading.StartsWith(number+" ",StringComparison.Ordinal))heading=heading[number.Length..].TrimStart('·',' ');
            if(heading.EndsWith(" #"+number+"#",StringComparison.Ordinal))heading=heading[..^(number.Length+3)];
            yield return new("Scene Heading",heading,number);
            foreach(var b in scene.Blocks)
            {
                if(b.Kind==BlockKind.Note)continue;
                var person=names.GetValueOrDefault(b.CharacterId??"","[PERSONAJE SIN ASIGNAR]");
                if(b.Kind==BlockKind.Dialogue)
                {
                    yield return new("Character",Cue(b,person));
                    if(!string.IsNullOrWhiteSpace(b.Parenthetical))yield return new("Parenthetical","("+b.Parenthetical.Trim().Trim('(',')')+")");
                    yield return new("Dialogue",b.Text);
                }
                else if(b.Kind==BlockKind.Transition)yield return new("Transition",b.Text);
                else
                {
                    var text=string.Join("\n",Action(project,b,person).Where(s=>s.Length>0));
                    if(text.Length>0)yield return new("Action",text);
                }
            }
        }
    }

    static string Escape(string value)=>value.Replace(@"\",@"\\").Replace("*",@"\*").Replace("_",@"\_")
        .Replace("[[",@"\[\[").Replace(@"/\*",@"\/\*");

    // Solo se marca con ! la acción que otro programa podría leer como encabezado, personaje o transición.
    static bool Forced(string line)=>line!=line.Trim() || line.Length==0 || ".>~=#@!([/".Contains(line[0]) ||
        FountainReader.Heading(line) || FountainReader.Name(line) || line.EndsWith("TO:",StringComparison.Ordinal);

    public static string Fountain(ScriptProject project, IEnumerable<Character> cast)
    {
        var result=new StringBuilder();
        void Field(string key,string value)
        {
            if(!string.IsNullOrWhiteSpace(value))result.Append(key).Append(": ").Append(Escape(value.ReplaceLineEndings("\n   "))).Append('\n');
        }
        Field("Title",project.Title);
        Field("Author",project.Authors);
        if(result.Length>0)result.Append('\n');
        foreach(var p in Paragraphs(project,cast))
        {
            var text=Escape(p.Text.ReplaceLineEndings("\n"));
            switch(p.Type)
            {
                case "Scene Heading":
                    if(!FountainReader.Heading(text))result.Append('.');
                    result.Append(text).Append(" #").Append(p.Number).Append("#\n\n");
                    break;
                case "Character":
                    if(!FountainReader.Name(text) || FountainReader.Heading(text) || !char.IsLetter(text[0]) || text.EndsWith("TO:",StringComparison.Ordinal))result.Append('@');
                    if(text.EndsWith('^'))text=text[..^1]+@"\^";
                    result.Append(text).Append('\n');
                    break;
                case "Parenthetical":result.Append(text.Replace("\n",")\n(")).Append('\n');break;
                case "Dialogue":
                    foreach(var line in text.Split('\n'))
                    {
                        if(line.StartsWith('~') || line.StartsWith('(') && line.EndsWith(')'))result.Append('\\');
                        result.Append(line==""?"  ":line).Append('\n');
                    }
                    result.Append('\n');
                    break;
                case "Transition":
                    if(text.EndsWith('<'))text=text[..^1]+@"\<";
                    result.Append("> ").Append(text).Append("\n\n");break;
                default:
                    foreach(var line in text.Split('\n'))result.Append(Forced(line)?"!":"").Append(line).Append('\n');
                    result.Append('\n');
                    break;
            }
        }
        return result.ToString();
    }

    static string XmlText(string value)
    {
        var clean=new StringBuilder(value.Length);
        foreach(var rune in value.EnumerateRunes())
            if(rune.Value is 9 or 10 or 13 or (>=32 and not 0xfffe and not 0xffff))clean.Append(rune);
        return clean.ToString();
    }

    public static string Fdx(ScriptProject project, IEnumerable<Character> cast)
    {
        XElement Element(Paragraph p)=>new("Paragraph",new XAttribute("Type",p.Type),
            p.Number==null?null:new XAttribute("Number",XmlText(p.Number)),new XElement("Text",XmlText(p.Text)));
        var cover=new XElement("Content");
        if(!string.IsNullOrWhiteSpace(project.Title))cover.Add(Element(new("Title",project.Title)));
        if(!string.IsNullOrWhiteSpace(project.Authors))cover.Add(Element(new("Author",project.Authors)));
        var root=new XElement("FinalDraft",new XAttribute("DocumentType","Script"),new XAttribute("Template","No"),new XAttribute("Version","1"),
            new XElement("Content",Paragraphs(project,cast).Select(Element)),new XElement("TitlePage",cover));
        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"+root.ToString(SaveOptions.DisableFormatting);
    }

    public static IReadOnlyList<string> Losses(ScriptProject project)
    {
        static string Label(BlockKind kind)=>kind switch{
            BlockKind.Hud=>"HUD",BlockKind.Subjective=>"Subjetivas",BlockKind.Screen=>"Pantallas",
            BlockKind.ObjectText=>"Textos de objetos",BlockKind.Sound=>"Sonidos",BlockKind.Imported=>"Recursos importados",
            BlockKind.SequenceStart=>"Inicios de secuencia",BlockKind.SequenceEnd=>"Finales de secuencia",
            BlockKind.Camera=>"Indicaciones de cámara",BlockKind.SecondaryHeading=>"Encabezados secundarios",
            BlockKind.Intercut=>"Intercalados",BlockKind.Montage=>"Montajes",BlockKind.Flashback=>"Recuerdos",
            BlockKind.ReturnToPresent=>"Regresos al presente",BlockKind.InsertShot=>"Insertos",_=>"Recursos"};
        return project.Scenes.SelectMany(s=>s.Blocks).GroupBy(b=>b.Kind)
            .Where(g=>g.Key is not (BlockKind.Dialogue or BlockKind.Action or BlockKind.Transition))
            .Select(g=>g.Key==BlockKind.Note?$"Notas excluidas ({g.Count()}).":$"{Label(g.Key)} como texto de acción ({g.Count()}).").ToList();
    }
}
