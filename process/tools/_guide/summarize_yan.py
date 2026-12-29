# -*- coding: utf-8 -*-
import json, os, glob
STORY = r'D:\galagame\Game\Assets\Resources\Story'
out = r'D:\galagame\_guide\yan_route.txt'
lines=[]
for cid in ['yan00','yan01','yan02','yan02b','yan03','yan04','yan04b','yan05','yan06_help','yan06_cage','yan06_lost']:
    p=os.path.join(STORY,cid+'.json')
    d=json.load(open(p,encoding='utf-8'))
    lines.append(f'===== {cid} | {d.get("title","")} | lines={len(d["lines"])} =====')
    start=None
    for i,ln in enumerate(d['lines']):
        if 'label' in ln and not start: start=ln['label']
        if ln.get('choice'):
            lines.append(f'  CHOICE@{i} who={ln.get("who","")} text={ln.get("text","")}')
            for o in ln['choice']:
                extras=[]
                if 'affSui' in o: extras.append(f'sui{o["affSui"]:+d}')
                if 'affShio' in o: extras.append(f'shio{o["affShio"]:+d}')
                if o.get('flag'): extras.append('flag='+o['flag'])
                if o.get('if'): extras.append('if='+str(o['if']))
                lines.append(f'    - {o.get("text","")} -> {o.get("gotoLabel") or o.get("goto")} [{", ".join(extras)}]')
        if ln.get('end'):
            lines.append(f'  END@{i} {ln["end"]}')
        if ln.get('gotoLabel') and i>len(d['lines'])-12:
            lines.append(f'  GOTO@{i} {ln["gotoLabel"]}')
    lines.append(f'  START={start}')
    # last meaningful line
    lines.append('')
open(out,'w',encoding='utf-8').write('\n'.join(lines))
print('\n'.join(lines))
