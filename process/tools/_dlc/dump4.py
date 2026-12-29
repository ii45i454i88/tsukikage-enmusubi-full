import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['dlc05','dlc06','dlc07','dlc08','dlc_route_yuri_fork','dlc_route_sui','dlc_route_shio','dlc_route_yuri_good','dlc_route_yuri_bad','dlc_route_leave','dlc_route_alone','dlc_route_true']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    print('\n===',cid,d['title'],len(d['lines']))
    for i,l in enumerate(d['lines']):
        if l.get('choice'):
            print(' CHOICE@',i)
            for o in l['choice']:
                print('  -',o.get('text'),'| req=',o.get('require'),'| goto=',o.get('gotoLabel'))
        if l.get('end'): print(' END',l['end'],'@',i)
        if l.get('label') and ('final' in l['label'] or 'end' in l['label']): print(' LBL',l['label'],'req=',l.get('require'))
