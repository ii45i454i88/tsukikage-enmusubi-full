# -*- coding: utf-8 -*-
import json, io, os
ROOT = r"D:\galagame\Game\Assets\Resources\Story"

def load(n):
    return json.load(io.open(os.path.join(ROOT, n + '.json'), encoding='utf-8'))

def save(n, d):
    json.dump(d, io.open(os.path.join(ROOT, n + '.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)

for i in range(1, 7):
    cid = 'sui%02d' % i
    d = load(cid)
    first = d['lines'][0]
    if not first.get('affSui'):
        first['affSui'] = 4
    save(cid, d)
    print(cid, 'affSui', first.get('affSui'))

for i in range(1, 7):
    cid = 'shio%02d' % i
    d = load(cid)
    first = d['lines'][0]
    if not first.get('affShio'):
        first['affShio'] = 4
    save(cid, d)
    print(cid, 'affShio', first.get('affShio'))

d = load('ch05')
for ln in d['lines']:
    for c in (ln.get('choice') or []):
        if c.get('gotoLabel') == 'omake01_start':
            c['require'] = 'sui>=15&&shio>=15'
            print('omake require ->', c['require'])
save('ch05', d)
print('done')
