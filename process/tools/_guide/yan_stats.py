# -*- coding: utf-8 -*-
import json, os
STORY = r'D:\galagame\Game\Assets\Resources\Story'
out = r'D:\galagame\_guide\yan_stats.txt'
ids=['yan00','yan01','yan02','yan02b','yan03','yan04','yan04b','yan05']
lines=[]
for cid in ids:
    d=json.load(open(os.path.join(STORY,cid+'.json'),encoding='utf-8'))
    auto_s=auto_h=0
    for ln in d['lines']:
        if 'choice' in ln: continue
        if 'affSui' in ln: auto_s+=ln['affSui']
        if 'affShio' in ln: auto_h+=ln['affShio']
    # first choice option
    first=None
    for ln in d['lines']:
        if 'choice' in ln:
            first=ln['choice'][0]; break
    lines.append(f'{cid}: auto sui={auto_s} shio={auto_h}; first={first["text"]} sui={first.get("affSui",0)} shio={first.get("affShio",0)}')
lines.append('')
endings=json.load(open(os.path.join(STORY,'endings.json'),encoding='utf-8'))['endings']
for e in endings:
    if e['id'].startswith('yan') or e.get('category')=='yandere':
        lines.append(json.dumps(e,ensure_ascii=False,indent=2))
open(out,'w',encoding='utf-8').write('\n'.join(lines))
print('\n'.join(lines))
