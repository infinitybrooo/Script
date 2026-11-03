from pathlib import Path
import re, html, json, zipfile, sys, xml.etree.ElementTree as E
root=Path(sys.argv[1]);feature=sys.argv[2] if len(sys.argv)>2 else 'final-features';w='{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
with zipfile.ZipFile(root/'CheatStart-original.docx') as z: doc=E.fromstring(z.read('word/document.xml'))
paragraphs=[''.join((n.text or '') if n.tag==w+'t' else '\n' if n.tag in (w+'br',w+'cr') else '\t' if n.tag==w+'tab' else '' for n in p.iter()) for p in doc.find(w+'body').findall(w+'p')]
start=next(i for i,p in enumerate(paragraphs) if re.match(r'^\d+\.\d+\s+',p))
lines=(root/feature/'CheatStart-IA.md').read_text(encoding='utf-8').splitlines()
recovered=[];inside=False;scenes=0
for line in lines:
    if re.match(r'^### \d+\.\d+',line):
        scenes+=1;recovered.append(html.unescape(re.sub(r'\\([\\`*_\[<#])',r'\1',line[4:])))
    elif re.fullmatch(r'`{3,}text',line): inside=True
    elif inside and re.fullmatch(r'`{3,}',line): inside=False
    elif inside: recovered.append(line)
assert '\n'.join(paragraphs[start:])=='\n'.join(recovered)
report={'MarkdownScenes':scenes,'OriginalBodyParagraphs':len(paragraphs[start:]),'FlattenedBodyTextMatchesOriginalIncludingLineBreaks':True}
(root/feature/'markdown-checks.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(report)
