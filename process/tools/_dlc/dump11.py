import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
idx=[l.strip() for l in open(os.path.join(S,'index.txt'),encoding='utf-8') if l.strip()]
for c in idx:
    d=json.load(open(os.path.join(S,c+'.json'),encoding='utf-8'))
    print(c,'|',d['title'],'|',len(d['lines']))
