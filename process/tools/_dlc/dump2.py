import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['ch05','sui06','shio06','omake01','ch99','ch99n']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    print('\n===',cid,d['title'])
    for i,l in enumerate(d['lines']):
        if l.get('label') or l.get('choice') or l.get('end') or l.get('goto'):
            print(i,json.dumps(l,ensure_ascii=False)[:300])
