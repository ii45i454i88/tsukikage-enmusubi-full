# -*- coding: utf-8 -*-
import sys, os
from docx import Document
from docx.table import Table
from docx.text.paragraph import Paragraph

src = r'D:\unity\月影缘结-v3.1.3攻略.docx'
out = r'D:\galagame\_guide\old_guide.txt'
os.makedirs(os.path.dirname(out), exist_ok=True)
doc = Document(src)
print('paragraphs', len(doc.paragraphs), 'tables', len(doc.tables), 'sections', len(doc.sections), 'inline_shapes', len(doc.inline_shapes))
lines=[]
for i,p in enumerate(doc.paragraphs):
    txt=p.text.strip()
    if not txt: continue
    lines.append(f'[{i}] <{p.style.name}> {txt}')
# append table content in document order is complex; list tables separately
open(out,'w',encoding='utf-8').write('\n'.join(lines))
print('text chars', sum(len(p.text) for p in doc.paragraphs))
print('headings:')
for i,p in enumerate(doc.paragraphs):
    if p.style.name.startswith('Heading') or p.style.name in ('Title','Subtitle'):
        print(i, p.style.name, p.text[:80])
