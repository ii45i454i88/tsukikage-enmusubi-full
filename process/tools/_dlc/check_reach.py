import json,os,itertools
S=r'D:\galagame\Game\Assets\Resources\Story'
def nodes(cid):
    d=json.load(open(os.path.join(S,cid+'.json'),encoding='utf-8'))
    return [l['choice'] for l in d['lines'] if l.get('choice')]
pre_nodes=[]
for cid in ['ch01','ch01b','ch02b','ch03b','ch04b']:
    pre_nodes.append(nodes(cid)[0])
# ch05 separate: use route selections sui/shio only
out={}
for who,route_extra,route_auto,final in [('sui',6,27,{'go':10,'stay':6,'self':0}),('shio',6,24,{'confess':10,'slow':4,'silent':0})]:
    vals=[]
    for combo in itertools.product(*pre_nodes):
        base=sum(o.get('affSui',0) for o in combo) if who=='sui' else sum(o.get('affShio',0) for o in combo)
        if who=='shio': base+=2
        start=base+route_extra+route_auto
        for k,v in final.items():
            vals.append((start+v,k,start))
    true=sum(1 for v,_,_ in vals if v>=65)
    good=sum(1 for v,_,_ in vals if 35<=v<65)
    bad=sum(1 for v,_,_ in vals if v<35)
    out[who]=(min(vals)[0],max(vals)[0],true,good,bad,sorted(set(v for v,_,_ in vals)))
for k,v in out.items():
    print(k,'min/max',v[0],v[1],'true/good/bad',v[2],v[3],v[4])
    print('  values',v[5][:10],'...',v[5][-5:])
# omake condition: before ch05, need both >=15
best=[]
for combo in itertools.product(*pre_nodes):
    s=sum(o.get('affSui',0) for o in combo); h=sum(o.get('affShio',0) for o in combo)+2
    if s>=15 and h>=15: best.append((s,h,combo))
print('omake combos',len(best),'sample',best[:1])
