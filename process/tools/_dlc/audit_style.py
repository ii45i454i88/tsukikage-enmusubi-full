import json,os,re,collections
S=r"D:\galagame\Game\Assets\Resources\Story"
ids=[l.strip() for l in open(os.path.join(S,"index.txt"),encoding="utf-8") if l.strip()]
cnt=collections.Counter(); samples=collections.defaultdict(list)
for cid in ids:
    if not cid.startswith("dlc"): continue
    for i,l in enumerate(json.load(open(os.path.join(S,cid+".json"),encoding="utf-8"))["lines"]):
        t=l.get("text") or ""
        if not t: continue
        if re.search(r'[」）】]\S', t) and not re.search(r'[」）】][，。！？、：；…—\s]', t):
            cnt["quote_no_space"]+=1; 
            if len(samples["quote_no_space"])<8: samples["quote_no_space"].append((cid,i,t[:50]))
        # repeated clause of >=6 chars twice
        for m in re.finditer(r'([^\s，。！？「」]{6,12})[，。].*?\1', t):
            cnt["clause_repeat"]+=1
            if len(samples["clause_repeat"])<8: samples["clause_repeat"].append((cid,i,t[:50]))
            break
        if not re.search(r'[。！？…」）】]$', t):
            cnt["no_end_punct"]+=1
            if len(samples["no_end_punct"])<8: samples["no_end_punct"].append((cid,i,t[:50]))
print(cnt)
for k,v in samples.items():
    print("==",k)
    for s in v: print(s)
