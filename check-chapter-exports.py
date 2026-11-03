"""Independent text and geometry checks for the exported full chapter."""
import json, re, sys, zipfile, xml.etree.ElementTree as ET
from pathlib import Path
from pypdf import PdfReader
import pdfplumber

root = Path(sys.argv[1])
ns = {'w': 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
def paragraphs(path):
    with zipfile.ZipFile(path) as z:
        doc = ET.fromstring(z.read('word/document.xml'))
    return [
        ''.join((n.text or '') if n.tag == '{'+ns['w']+'}t' else '\n' if n.tag in ('{'+ns['w']+'}br','{'+ns['w']+'}cr') else '\t' if n.tag == '{'+ns['w']+'}tab' else '' for n in p.iter())
        for p in doc.find('w:body', ns).findall('w:p', ns)]
original = paragraphs(root.parent/'CheatStart-original.docx')
exported = paragraphs(root/'CheatStart-export.docx')
start = next(i for i,p in enumerate(original) if re.match(r'^\d+\.\d+\s+',p))
other = next(i for i,p in enumerate(exported) if re.match(r'^\d+\.\d+\s+',p))
assert original[start:] == exported[other:], 'DOCX lost or reordered paragraphs'
pdf = root/'CheatStart-export.pdf'
reader=PdfReader(pdf)
assert len(reader.pages)==82
assert all((float(p.mediabox.width),float(p.mediabox.height))==(612,792) for p in reader.pages)
outside=[]; empty=[]
with pdfplumber.open(pdf) as document:
    for i,page in enumerate(document.pages,1):
        if not page.chars: empty.append(i)
        for char in page.chars:
            if char['x0'] < -0.5 or char['x1'] > 612.5 or char['top'] < -0.5 or char['bottom'] > 792.5:
                outside.append((i,char['text']))
assert not outside and not empty, (outside,empty)
report={'DocxExactBodyParagraphs':len(original[start:]),'PdfPages':len(reader.pages),
        'PageSize':'Letter','CharactersOutsidePage':outside,'EmptyPages':empty,
        'VisualReview':'Separate sample PNGs; geometry checks are not a visual review of every page.'}
(root/'export-checks.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(report,ensure_ascii=False))
