import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
idx=[l.strip() for l in open(os.path.join(S,'index.txt'),encoding='utf-8') if l.strip()]
out=[]
for cid in idx:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    if not any(l.get('choice') for l in d['lines']): continue
    out.append('## %s %s'%(cid,d['title']))
    for l in d['lines']:
        if l.get('choice'):
            out.append('  Q: '+l.get('q','') if l.get('q') else '  Q:')
            for o in l['choice']:
                out.append('   - %s | S%+d H%+d | %s'%(o['text'],o.get('affSui',0),o.get('affShio',0),(o.get('require') or '')))
print('\n'.join(out))
