import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
e=json.load(open(os.path.join(S,'endings.json'),encoding='utf-8'))
for x in e:
    print(json.dumps(x,ensure_ascii=False))
print('---ROUTE ENDS---')
for cid in ['dlc_route_sui','dlc_route_shio','dlc_route_yuri_good','dlc_route_yuri_bad','dlc_route_leave','dlc_route_alone','dlc_route_true','dlc_route_yuri_fork']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    for l in d['lines']:
        if l.get('end') or l.get('gotoLabel'):
            print(cid,'end=',l.get('end'),'goto=',l.get('gotoLabel'),'label=',l.get('label'))
