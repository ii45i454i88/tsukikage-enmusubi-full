import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['sui06','shio06']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    for i,l in enumerate(d['lines']):
        if l.get('label') or l.get('end') or l.get('require'):
            print(cid,i,{k:l.get(k) for k in ('label','require','end','gotoLabel')})
