using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;
using CheatGuys.Script.Core;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using MDocument = MigraDoc.DocumentObjectModel.Document;
using MParagraph = MigraDoc.DocumentObjectModel.Paragraph;
using WParagraph = System.Windows.Documents.Paragraph;
using WStyle = System.Windows.FontWeights;
using Character = CheatGuys.Script.Core.Character;
using Section = MigraDoc.DocumentObjectModel.Section;

namespace CheatGuys.Script;

public static class ScriptExport
{
    private static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace P="http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace C="http://schemas.openxmlformats.org/package/2006/content-types";

    private static void Publish(string path,Action<string> generate)
    {
        var full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var staging=Path.Combine(Path.GetDirectoryName(full)!,"."+Guid.NewGuid().ToString("N")+Path.GetExtension(full));
        try { generate(staging);if(File.Exists(full))File.Replace(staging,full,null);else File.Move(staging,full); }
        finally {if(File.Exists(staging))File.Delete(staging);}
    }
    public static void Docx(ScriptProject project,IEnumerable<Character> characters,string path)
    {
        var lines=ScriptText.Lines(project,characters);
        Publish(path,temporary=>
        {
            using var archive=ZipFile.Open(temporary,ZipArchiveMode.Create);
            void Xml(string name,XElement xml)
            {using var writer=new StreamWriter(archive.CreateEntry(name).Open(),new UTF8Encoding(false));writer.Write(new XDocument(new XDeclaration("1.0","utf-8","yes"),xml));}
            XElement Rel(string id,string type,string target)=>new(P+"Relationship",new XAttribute("Id",id),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/"+type),new XAttribute("Target",target));
            Xml("[Content_Types].xml",new XElement(C+"Types",
                new XElement(C+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(C+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),
                new[]{("/word/document.xml","application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"),("/word/styles.xml","application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"),("/word/footer.xml","application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml")}.Select(x=>new XElement(C+"Override",new XAttribute("PartName",x.Item1),new XAttribute("ContentType",x.Item2)))));
            Xml("_rels/.rels",new XElement(P+"Relationships",Rel("rId1","officeDocument","word/document.xml")));
            Xml("word/_rels/document.xml.rels",new XElement(P+"Relationships",Rel("styles","styles","styles.xml"),Rel("footer","footer","footer.xml")));
            XElement Paragraph(string style,string text)
            {
                var runs=new List<XElement>();
                var parts=text.Replace("\r\n","\n").Replace('\r','\n').Split('\n');
                for(var i=0;i<parts.Length;i++)
                {if(i>0)runs.Add(new XElement(W+"r",new XElement(W+"br")));runs.Add(new XElement(W+"r",new XElement(W+"t",new XAttribute(XNamespace.Xml+"space","preserve"),parts[i])));}
                return new XElement(W+"p",new XElement(W+"pPr",new XElement(W+"pStyle",new XAttribute(W+"val",style))),runs);
            }
            XElement Section(bool body)=>new(W+"sectPr",
                body?new XElement(W+"footerReference",new XAttribute(W+"type","default"),new XAttribute(R+"id","footer")):null,
                new XElement(W+"type",new XAttribute(W+"val","nextPage")),
                new XElement(W+"pgSz",new XAttribute(W+"w",12240),new XAttribute(W+"h",15840)),
                new XElement(W+"pgMar",new XAttribute(W+"top",1440),new XAttribute(W+"right",1440),new XAttribute(W+"bottom",1440),new XAttribute(W+"left",2160),new XAttribute(W+"header",720),new XAttribute(W+"footer",720)),
                body?new XElement(W+"pgNumType",new XAttribute(W+"start",1)):null);
            var body=new XElement(W+"body",
                Paragraph("Cover",project.Identity==null?"CHEATGUYS!":"INFINITY BROTHERS STUDIOS"),Paragraph("Cover",project.Title),Paragraph("CoverInfo",ScriptText.DocumentLabel(project)),
                Paragraph("CoverInfo",project.Authors),Paragraph("CoverInfo","Infinity Brothers Studios"),Paragraph("CoverInfo",project.Status),
                Paragraph("CoverInfo",$"Revisión {project.Revision} · {project.UpdatedAt:yyyy-MM-dd}"));
            body.Add(new XElement(W+"p",new XElement(W+"pPr",Section(false))));
            foreach(var line in lines)body.Add(Paragraph(line.Style,line.Text));
            body.Add(Section(true));
            Xml("word/document.xml",new XElement(W+"document",new XAttribute(XNamespace.Xmlns+"w",W),new XAttribute(XNamespace.Xmlns+"r",R),body));
            XElement Style(string id,int left=0,int right=0,bool bold=false,bool keep=false,int size=24,string align="left")=>new(W+"style",new XAttribute(W+"type","paragraph"),new XAttribute(W+"styleId",id),new XElement(W+"name",new XAttribute(W+"val",id)),new XElement(W+"basedOn",new XAttribute(W+"val","Normal")),new XElement(W+"pPr",new XElement(W+"ind",new XAttribute(W+"left",left),new XAttribute(W+"right",right)),new XElement(W+"jc",new XAttribute(W+"val",align)),new XElement(W+"spacing",new XAttribute(W+"after",id is "Action" or "Dialogue"?120:0),new XAttribute(W+"line",240),new XAttribute(W+"lineRule","auto")),keep?new XElement(W+"keepNext"):null),new XElement(W+"rPr",new XElement(W+"sz",new XAttribute(W+"val",size)),bold?new XElement(W+"b"):null));
            Xml("word/styles.xml",new XElement(W+"styles",new XAttribute(XNamespace.Xmlns+"w",W),
                new XElement(W+"docDefaults",new XElement(W+"rPrDefault",new XElement(W+"rPr",new XElement(W+"rFonts",new XAttribute(W+"ascii","Courier New"),new XAttribute(W+"hAnsi","Courier New")),new XElement(W+"sz",new XAttribute(W+"val",24))))),
                new XElement(W+"style",new XAttribute(W+"type","paragraph"),new XAttribute(W+"default",1),new XAttribute(W+"styleId","Normal"),new XElement(W+"name",new XAttribute(W+"val","Normal"))),
                Style("Scene",bold:true,keep:true),Style("Action"),Style("Transition",align:"right"),Style("Character",left:2880,right:1440,keep:true),Style("Parenthetical",left:2160,right:2160,keep:true),Style("Dialogue",left:1440,right:2160),Style("ScreenHeader",bold:true,keep:true),Style("VisibleLabel",bold:true,keep:true),Style("VisibleText",left:720),Style("ScreenEnd"),Style("Cover",size:36,align:"center"),Style("CoverInfo",align:"center")));
            Xml("word/footer.xml",new XElement(W+"ftr",new XElement(W+"p",new XElement(W+"pPr",new XElement(W+"jc",new XAttribute(W+"val","right"))),new XElement(W+"fldSimple",new XAttribute(W+"instr","PAGE"),new XElement(W+"r",new XElement(W+"t","1"))))));
        });
    }

    public static void Pdf(ScriptProject project,IEnumerable<Character> characters,string path)
    {
        Publish(path,temporary=>
        {
            var document=new MDocument();document.Info.Title=project.Title;document.Info.Author=project.Authors;
            var normal=document.Styles[StyleNames.Normal]!;normal.Font.Name="Courier New";normal.Font.Size=12;normal.ParagraphFormat.LineSpacingRule=LineSpacingRule.Single;
            void Setup(Section section)
            {section.PageSetup.PageFormat=PageFormat.Letter;section.PageSetup.LeftMargin=Unit.FromInch(1.5);section.PageSetup.RightMargin=Unit.FromInch(1);section.PageSetup.TopMargin=Unit.FromInch(1);section.PageSetup.BottomMargin=Unit.FromInch(1);}
            var cover=document.AddSection();Setup(cover);cover.PageSetup.SectionStart=BreakType.BreakNextPage;
            void Cover(string text,double size=12){var p=cover.AddParagraph(text);p.Format.Alignment=ParagraphAlignment.Center;p.Format.SpaceAfter=Unit.FromPoint(18);p.Format.Font.Size=size;}
            Cover(project.Identity==null?"CHEATGUYS!":"INFINITY BROTHERS STUDIOS",18);Cover(project.Title,18);Cover(ScriptText.DocumentLabel(project));Cover(project.Authors);Cover("Infinity Brothers Studios");Cover(project.Status);Cover($"Revisión {project.Revision}");
            var body=document.AddSection();Setup(body);body.PageSetup.StartingNumber=1;
            var footer=body.Footers.Primary.AddParagraph();footer.Format.Alignment=ParagraphAlignment.Right;footer.Format.Font.Size=10;footer.AddPageField();
            foreach(var line in ScriptText.Lines(project,characters))
            {
                var p=body.AddParagraph();p.AddText(line.Text.Replace("\r\n","\n").Replace('\r','\n'));
                p.Format.SpaceAfter=Unit.FromPoint(line.Style is "Action" or "Dialogue"?6:0);
                p.Format.KeepWithNext=line.Style is "Scene" or "Character" or "Parenthetical" or "ScreenHeader" or "VisibleLabel";
                p.Format.Font.Bold=line.Style is "Scene" or "ScreenHeader" or "VisibleLabel";
                if(line.Style=="Transition")p.Format.Alignment=ParagraphAlignment.Right;
                if(line.Style=="Dialogue"){p.Format.LeftIndent=Unit.FromInch(1);p.Format.RightIndent=Unit.FromInch(1.5);}
                if(line.Style=="Character"){p.Format.LeftIndent=Unit.FromInch(2);p.Format.RightIndent=Unit.FromInch(1);}
                if(line.Style=="Parenthetical"){p.Format.LeftIndent=Unit.FromInch(1.5);p.Format.RightIndent=Unit.FromInch(1.5);}
                if(line.Style=="VisibleText")p.Format.LeftIndent=Unit.FromInch(.5);
            }
            var renderer=new PdfDocumentRenderer {Document=document};renderer.RenderDocument();renderer.PdfDocument.Save(temporary);
        });
    }
    public static FlowDocument Flow(ScriptProject project,IEnumerable<Character> characters)
    {
        var doc=new FlowDocument {Foreground=Brushes.Black,Background=Brushes.White,PageWidth=816,PageHeight=1056,PagePadding=new Thickness(144,96,96,96),ColumnWidth=10000,FontFamily=new FontFamily("Courier New"),FontSize=16};
        doc.Blocks.Add(new WParagraph(new Run(project.Title)){FontSize=24,FontWeight=FontWeights.Bold});
        foreach(var line in ScriptText.Lines(project,characters))
        {
            var p=new WParagraph(new Run(line.Text)){Margin=new Thickness(0,0,0,8)};
            if(line.Style=="Transition")p.TextAlignment=TextAlignment.Right;
            if(line.Style=="Dialogue")p.Margin=new Thickness(96,0,144,8);
            if(line.Style=="Character")p.Margin=new Thickness(192,0,96,0);
            if(line.Style=="Parenthetical")p.Margin=new Thickness(144,0,144,0);
            if(line.Style is "Scene" or "ScreenHeader" or "VisibleLabel")p.FontWeight=FontWeights.Bold;
            p.KeepWithNext=line.Style is "Scene" or "Character" or "Parenthetical" or "ScreenHeader" or "VisibleLabel";
            doc.Blocks.Add(p);
        }
        return doc;
    }
    public static void Markdown(ScriptProject project,IEnumerable<Character> characters,string path)
        =>Publish(path,temp=>File.WriteAllText(temp,MarkdownExport.Write(project,characters),new UTF8Encoding(false)));
    public static void Csv(ScriptProject p,IEnumerable<Character> characters,string path)
    {
        string Cell(string text)=>"\""+(text.Length>0&&"=+-@\t\r".Contains(text[0])?"'":"")+text.Replace("\"","\"\"")+"\"";
        var sb=new StringBuilder("Guion,Revision,Personaje,ParlamentosHablados,Palabras,EscenasConVoz,PensamientosAudibles,Cantos,Mensajes\r\n");
        foreach(var row in ScriptStatistics.Calculate(p,characters))
            sb.AppendLine(string.Join(",",new[]{Cell(p.Title),p.Revision.ToString(CultureInfo.InvariantCulture),Cell(row.Name),row.Spoken.ToString(),row.Words.ToString(),row.Scenes.ToString(),row.Thoughts.ToString(),row.Songs.ToString(),row.Written.ToString()}));
        Publish(path,temp=>File.WriteAllText(temp,sb.ToString(),new UTF8Encoding(true)));
    }
}
