import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['ch01','ch01b','ch02b','ch03b','ch04b','ch05']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    base_s=sum(l.get('affSui',0) for l in d['lines']); base_h=sum(l.get('affShio',0) for l in d['lines'])
    nodes=[l['choice'] for l in d['lines'] if l.get('choice')]
    ms=sum(max(o.get('affSui',0) for o in n) for n in nodes); mh=sum(max(o.get('affShio',0) for o in n) for n in nodes)
    print(cid,'base',base_s,base_h,'max',base_s+ms,base_h+mh,'nodes',len(nodes))
