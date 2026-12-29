import json,os,glob
S=r'D:\galagame\Game\Assets\Resources\Story'
d=json.load(open(os.path.join(S,'ch05.json'),encoding='utf-8'))
for i in range(200,246):
    print(i,json.dumps(d['lines'][i],ensure_ascii=False)[:260])
print('\n--- refs to ch99 / omake / sui01 / shio01 ---')
for p in glob.glob(os.path.join(S,'*.json')):
    txt=open(p,encoding='utf-8').read()
    for key in ['ch99','omake01','sui01','shio01','next']:
        if key in txt:
            print(os.path.basename(p),key,txt.count(key))
