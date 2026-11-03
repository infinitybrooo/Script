from pathlib import Path
p=Path('app/Core/DocxImporter.cs');s=p.read_text(encoding='utf-8-sig')
s=s.replace('throw new InvalidDataException("Esta importación todavía no admite tablas o imágenes. Conserva el original y utiliza un guion de texto.")','throw new ComplexWordDocumentException()')
s=s.replace('    static bool IsCue(SourceParagraph p)', '''    public static bool IsScene(string text)=>Regex.IsMatch(text,@"^(?:\\d+\\.\\d+\\s+)?(?:INT\\.|EXT\\.|INT\\./EXT\\.|I/E\\.)\\s",RegexOptions.IgnoreCase);
    static bool IsCue(SourceParagraph p)''',1)
s=s.replace('var firstScene=paragraphs.FindIndex(p=>Regex.IsMatch(p.Text,@"^\\d+\\.\\d+\\s+"));','var firstScene=paragraphs.FindIndex(p=>IsScene(p.Text));')
s=s.replace('var heading=Regex.Match(text,@"^(\\d+\\.\\d+)\\s+(.+)$",RegexOptions.Singleline);\n            if(heading.Success)\n            {scene=new Scene {Heading=heading.Groups[2].Value,SourceHeading=text};project.Scenes.Add(scene);continue;}','''var heading=Regex.Match(text,@"^(\\d+\\.\\d+)\\s+(.+)$",RegexOptions.Singleline);
            if(IsScene(text))
            {scene=new Scene {Heading=heading.Success?heading.Groups[2].Value:text,SourceHeading=text};project.Scenes.Add(scene);continue;}''')
s=s.replace('if(IsCue(paragraph))','if(IsCue(paragraph)||catalog.Any(c=>c.Name.Equals(Regex.Replace(text,@"\\s*\\([^)]*\\)\\s*$", "").Trim(),StringComparison.OrdinalIgnoreCase)))',1)
s=s.replace('if(i+1<paragraphs.Count&&IsDialogue(paragraphs[i+1]))','if(i+1<paragraphs.Count&&(IsDialogue(paragraphs[i+1])||(!IsCue(paragraph)&&!IsScene(paragraphs[i+1].Text)&&paragraphs[i+1].Left==0&&paragraphs[i+1].Text.Length>0)))',1)
s=s.replace('var actual=ScriptText.Lines(project,catalog.Concat(project.Characters)).Select(l=>l.Text).ToArray();','var sceneNumber=0;var actual=ScriptText.Lines(project,catalog.Concat(project.Characters)).Select(l=>l.Style=="Scene"?project.Scenes[sceneNumber++].SourceHeading!:l.Text).ToArray();',1)
p.write_text(s,encoding='utf-8')
