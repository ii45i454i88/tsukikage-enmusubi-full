# -*- coding: utf-8 -*-
import json, os, re
STORY = r'D:\galagame\Game\Assets\Resources\Story'
ids = [l.strip() for l in open(os.path.join(STORY,'index.txt'), encoding='utf-8') if l.strip()]
out=[]
for cid in ids:
    p=os.path.join(STORY,cid+'.json')
    d=json.load(open(p,encoding='utf-8'))
    title=d.get('title','')
    choices=0; endings=0
    for ln in d['lines']:
        if ln.get('choice'): choices+=1
        if ln.get('end'): endings+=1
    out.append(f'{cid}\t{title}\tlines={len(d["lines"])}\tchoices={choices}\tend={endings}')
open(r'D:\galagame\_guide\chapters.tsv','w',encoding='utf-8').write('\n'.join(out))
print('\n'.join(out))
