import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['ch00','ch01','ch02','ch03','ch04','ch05']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    print('##',cid)
    for i,l in enumerate(d['lines']):
        if l.get('affSui') or l.get('affShio'):
            print(i, l.get('affSui',0), l.get('affShio',0), (l.get('text') or '')[:30])
