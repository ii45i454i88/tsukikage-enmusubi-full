import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['dlc00','dlc01','dlc02','dlc03','dlc04','dlc05','dlc06','dlc07']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    ms=mh=0
    for l in d['lines']:
        if l.get('choice'):
            ms+=max(o.get('affSui',0) for o in l['choice'])
            mh+=max(o.get('affShio',0) for o in l['choice'])
    print(cid,'max sui',ms,'max shio',mh)
