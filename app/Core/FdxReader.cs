using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace CheatGuys.Script.Core;

internal static class FdxReader
{
    static string Text(XElement element)=>string.Concat(element.Elements().Where(x=>x.Name.LocalName=="Text")
        .SelectMany(x=>x.Nodes().OfType<XText>()).Select(x=>x.Value)).ReplaceLineEndings("\n");

    static void Cover(XElement page,ScreenplayImport import)
    {
        bool authorNext=false;
        string? possibleTitle=null;
        int preceding=0;
        var authors=new List<string>();
        foreach(var para in page.Descendants().Where(x=>x.Name.LocalName=="Paragraph"))
        {
            var value=Text(para).Trim();
            if(value=="")continue;
            var type=((string?)para.Attribute("Type"))?.ToUpperInvariant();
            var key=value.Split(':',2)[0].Trim().ToUpperInvariant();
            if(key is "BY" or "WRITTEN BY" or "ESCRITO POR" or "GUION DE" && !value.Contains(':'))
            {
                if(preceding==1 && possibleTitle!=null)import.Project.Title=possibleTitle;
                authorNext=true;
                continue;
            }
            if(++preceding==1 && type is null or "GENERAL" or "ACTION")possibleTitle=value;
            if(value.Contains(':') && key is "TITLE" or "TÍTULO" or "AUTHOR" or "AUTHORS" or "AUTOR" or "AUTORES")
            {
                type=key is "TITLE" or "TÍTULO"?"TITLE":"AUTHOR";
                value=value[(value.IndexOf(':')+1)..].Trim();
            }
            if(type is "TITLE" or "SCRIPT TITLE" or "SHOW/EP. TITLE" && value!="")import.Project.Title=value;
            else if(authorNext || type is "AUTHOR" or "AUTHORS" or "WRITER")authors.Add(value);
            authorNext=false;
        }
        import.Project.Authors=string.Join("\n",authors);
    }

    internal static void Read(string path,ScreenplayImport import)
    {
        var settings=new XmlReaderSettings{
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=ScreenplayAdapters.Limit};
        XElement? root;
        try
        {
            using var reader=XmlReader.Create(path,settings);
            root=XDocument.Load(reader,LoadOptions.PreserveWhitespace).Root;
        }
        catch(XmlException)
        {
            // XML declara UTF-8 por defecto. Solo reintentar si los bytes contradicen esa codificación.
            var bytes=File.ReadAllBytes(path);
            if(bytes.Contains((byte)0) || System.Text.Unicode.Utf8.IsValid(bytes))throw;
            using var input=new StringReader(CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(bytes));
            using var reader=XmlReader.Create(input,settings);
            root=XDocument.Load(reader,LoadOptions.PreserveWhitespace).Root;
        }
        if(root?.Name.LocalName!="FinalDraft")throw new InvalidDataException("No es un documento Final Draft XML.");
        if(root.Elements().FirstOrDefault(x=>x.Name.LocalName=="TitlePage") is {} page)Cover(page,import);
        var content=root.Elements().FirstOrDefault(x=>x.Name.LocalName=="Content")??throw new InvalidDataException("FDX sin contenido de guion.");
        string cue="",parent="";
        bool used=false;
        void FinishCue()
        {
            if(!used && cue!="")import.Add(BlockKind.Action,cue);
            if(parent!="")import.Add(BlockKind.Action,"("+parent+")");
            cue=parent="";
            used=false;
        }
        void Visit(XElement para,int depth)
        {
            if(depth>100)throw new InvalidDataException("El FDX contiene demasiados niveles anidados.");
            var tag=para.Name.LocalName;
            if(tag=="ScriptNote")
            {
                var note=string.Join("\n",para.DescendantsAndSelf().Where(x=>x.Name.LocalName is "Paragraph" or "ScriptNote").Select(Text).Where(t=>t!=""));
                import.Add(BlockKind.Note,note.Length==0?para.Value.Trim():note);
                return;
            }
            if(tag=="DualDialogue"){FinishCue();import.Warn(ScreenplayImport.Dual);}
            if(tag=="Paragraph")
            {
                var value=Text(para);
                var type=((string?)para.Attribute("Type")??"").Trim();
                if(type=="Scene Heading" || value.Length>0)
                {
                    if(type is not ("Parenthetical" or "Dialogue" or "Singing" or "Lyrics"))FinishCue();
                    switch(type)
                    {
                        case "Scene Heading": import.Scene(value,(string?)para.Attribute("Number"));break;
                        case "Character": cue=value.Trim();break;
                        case "Parenthetical":
                            var aside=value.Trim();
                            if(aside.StartsWith('(') && aside.EndsWith(')'))aside=aside[1..^1];
                            parent=(parent+"\n"+aside).Trim();break;
                        case "Dialogue": case "Singing": case "Lyrics":
                            if(cue==""){FinishCue();import.Add(BlockKind.Action,value);}
                            else {import.Dialogue(cue,value,parent,type!="Dialogue");parent="";used=true;}
                            break;
                        case "Transition": import.Add(BlockKind.Transition,value);break;
                        case "Shot": import.Add(BlockKind.Camera,value);break;
                        case "New Act": import.Add(BlockKind.SequenceStart,value);break;
                        case "End of Act": import.Add(BlockKind.SequenceEnd,value);break;
                        case "Action": case "General": case "Cast List": case "Show/Ep. Title":
                            import.Add(BlockKind.Action,value);break;
                        case "ScriptNote": case "Script Note": import.Add(BlockKind.Note,value);break;
                        default:
                            import.Add(BlockKind.Imported,value,$"Revisa el tipo de párrafo FDX «{type}».");
                            import.Warn("Párrafos FDX de tipo desconocido conservados como importados");
                            break;
                    }
                }
            }
            foreach(var child in para.Elements())Visit(child,depth+1);
            if(tag=="DualDialogue")FinishCue();
        }
        Visit(content,0);
        FinishCue();
    }
}
