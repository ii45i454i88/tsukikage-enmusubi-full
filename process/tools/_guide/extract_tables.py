# -*- coding: utf-8 -*-
import os
from docx import Document
from docx.table import Table
from docx.text.paragraph import Paragraph

src = r'D:\unity\月影缘结-v3.1.3攻略.docx'
out = r'D:\galagame\_guide\old_tables.txt'
doc = Document(src)

# iterate body in order
body = doc.element.body
out_lines=[]
pi=0; ti=0
for child in body.iterchildren():
    tag = child.tag.split('}')[-1]
    if tag == 'p':
        p = Paragraph(child, doc)
        pi += 1
        if p.text.strip():
            out_lines.append(f'P{pi} [{p.style.name}] {p.text.strip()}')
    elif tag == 'tbl':
        t = Table(child, doc)
        ti += 1
        out_lines.append(f'=== TABLE {ti} rows={len(t.rows)} cols={len(t.columns)} ===')
        for r in t.rows:
            cells=[]
            for c in r.cells:
                cells.append(c.text.replace('\n',' / ').strip())
            out_lines.append(' | '.join(cells))
        out_lines.append('=== END TABLE ===')

open(out,'w',encoding='utf-8').write('\n'.join(out_lines))
print('tables',ti,'paragraphs',pi,'chars',sum(len(x) for x in out_lines))
