import json,os,re,collections
S=r"D:\galagame\Game\Assets\Resources\Story"
ids=[l.strip() for l in open(os.path.join(S,"index.txt"),encoding="utf-8") if l.strip()]
tails=collections.Counter(); verbs=collections.Counter(); examples=[]
for cid in ids:
    if not cid.startswith("dlc"): continue
    for i,l in enumerate(json.load(open(os.path.join(S,cid+".json"),encoding="utf-8"))["lines"]):
        t=l.get("text") or ""
        m=re.match(r'^[「（].*?[」）](.+)$', t)
        if m:
            tail=m.group(1)
            # normalize noun by removing common verb phrase
            v=re.search(r'(在旁边轻轻响了一下|轻轻响了一下|轻轻晃了一下|晃了一下|亮了一下|暗了一下|响了一声|动了一下|停了一拍)$', tail)
            if v:
                verbs[v.group(1)]+=1
                tails[tail[:-len(v.group(1))]]+=1
            else:
                tails[tail]+=1
print("verb tails:",verbs)
print("distinct noun tails:",len(tails))
for k,n in tails.most_common(30): print(n,k[:40])
