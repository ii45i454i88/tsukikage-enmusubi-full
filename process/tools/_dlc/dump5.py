import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
def chap(cid):
    return json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
ids=['ch00','ch01','ch01b','ch02','ch02b','ch03','ch03b','ch04','ch04b','ch05','sui01','sui02','sui03','sui04','sui05','sui06','shio01','shio02','shio03','shio04','shio05','shio06']
for cid in ids:
    d=chap(cid); auto_s=auto_h=0; ch_s=ch_h=0; best_s=best_h=0
    for l in d['lines']:
        if l.get('choice'):
            ms=max((o.get('affSui',0) for o in l['choice']),default=0)
            mh=max((o.get('affShio',0) for o in l['choice']),default=0)
            best_s+=ms; best_h+=mh
            ch_s+=sum(1 for o in l['choice'] if o.get('affSui',0)>0); ch_h+=sum(1 for o in l['choice'] if o.get('affShio',0)>0)
        else:
            auto_s+=l.get('affSui',0) or 0; auto_h+=l.get('affShio',0) or 0
    print('%-8s auto sui=%3d shio=%3d | best choice sui=%3d shio=%3d | nodes=%d/%d'%(cid,auto_s,auto_h,best_s,best_h,ch_s,ch_h))
