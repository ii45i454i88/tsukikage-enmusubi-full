import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['dlc00','dlc01','dlc02','dlc03','dlc04','dlc05','dlc06','dlc07','dlc08']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    base_s=sum(l.get('affSui',0) for l in d['lines']); base_h=sum(l.get('affShio',0) for l in d['lines'])
    nodes=[l['choice'] for l in d['lines'] if l.get('choice')]
    ms=mh=0; ns=nh=0
    for n in nodes:
        ms+=max(o.get('affSui',0) for o in n); mh+=max(o.get('affShio',0) for o in n)
        ns+=min(o.get('affSui',0) for o in n); nh+=min(o.get('affShio',0) for o in n)
    print(cid,'base',base_s,base_h,'max',base_s+ms,base_h+mh,'min',base_s+ns,base_h+nh,'nodes',len(nodes))
