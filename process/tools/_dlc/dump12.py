import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
for cid in ['sui01','sui02','sui03','sui04','sui05','sui06','sui07','shio01','shio02','shio03','shio04','shio05','shio06','shio07','omake01']:
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    tot_s=tot_h=0
    marks=[]
    for l in d['lines']:
        if l.get('affSui') or l.get('affShio'):
            tot_s+=l.get('affSui',0); tot_h+=l.get('affShio',0); marks.append((l.get('affSui',0),l.get('affShio',0)))
    print(cid,'sum',tot_s,tot_h,marks)
