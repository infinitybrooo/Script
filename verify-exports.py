import csv
import json
import re
import sys
import zipfile
from pathlib import Path
from xml.etree import ElementTree as ET
from pypdf import PdfReader

root = Path(sys.argv[1])
source = json.loads((root / 'pilot-source.json').read_text(encoding='utf-8'))
lines = source['originalText'].splitlines()
norm = lambda s: re.sub(r'\s+', '', s)
with zipfile.ZipFile(root / 'real-scene/fixture.docx') as archive:
    document = ET.fromstring(archive.read('word/document.xml'))
    word_text = ''.join(document.itertext())
    ns = {'w': 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
    for section in document.findall('.//w:sectPr', ns):
        size = section.find('w:pgSz', ns)
        assert size.attrib['{' + ns['w'] + '}w'] == '12240'
        assert size.attrib['{' + ns['w'] + '}h'] == '15840'
        margins = section.find('w:pgMar', ns)
        assert margins.attrib['{' + ns['w'] + '}left'] == '2160'
        assert margins.attrib['{' + ns['w'] + '}right'] == '1440'
pdf = PdfReader(root / 'real-scene/fixture.pdf')
assert len(pdf.pages) == 2
pdf_body = ''.join(page.extract_text() or '' for page in pdf.pages[1:])
for text in lines[1:]:
    assert norm(text) in norm(word_text), ('Missing DOCX content', text)
    assert norm(text) in norm(pdf_body), ('Missing PDF content', text)
assert all(float(p.mediabox.width) == 612 and float(p.mediabox.height) == 792 for p in pdf.pages)
with (root / 'real-scene/fixture.csv').open(encoding='utf-8-sig', newline='') as stream:
    stats = list(csv.DictReader(stream))
assert len(stats) == 1 and stats[0]['Personaje'] == 'AKANE' and stats[0]['ParlamentosHablados'] == '1'
fixture = PdfReader(root / 'fixture.pdf')
assert 'Esta nota no debe aparecer' not in ''.join(p.extract_text() or '' for p in fixture.pages)
result = {
    'real_source': source['sourceUrl'], 'scope': 'T1 E01 escena 01',
    'original_lines_preserved_in_docx_and_pdf': len(lines) - 1,
    'pdf_pages_including_cover': len(pdf.pages), 'letter_size_verified': True,
    'docx_section_margins_verified': True, 'spoken_akane': 1,
    'notes_excluded_from_clean_export': True,
    'limitations': ['PDF Unicode font fallback not certified', 'Word/PDF pagination equivalence on long scripts pending']
}
(root / 'export-checks.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps(result, ensure_ascii=False, indent=2))
