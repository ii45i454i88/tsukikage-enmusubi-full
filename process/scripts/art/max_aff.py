# -*- coding: utf-8 -*-
import json, io, os, sys
ROOT = r"D:\galagame\Game\Assets\Resources\Story"
names = [x.strip() for x in io.open(os.path.join(ROOT, 'index.txt'), encoding='utf-8') if x.strip()]
ch = {}
order = []
for n in names:
    d = json.load(io.open(os.path.join(ROOT, n + '.json'), encoding='utf-8'))
    ch[d['id']] = d
    order.append(d['id'])
labels = {}
for cid in order:
    for i, l in enumerate(ch[cid]['lines']):
        if l.get('label'):
            labels[l['label']] = (cid, i)

def cond(e, sui, shio, flags):
    if not e:
        return True
    for part in e.split('&&'):
        part = part.strip()
        neg = False
        if part.startswith('!'):
            neg = True
            part = part[1:].strip()
        if part.startswith('flag:'):
            ok = part[5:] in flags
        elif part.startswith('sui'):
            ok = eval_cmp(part[3:], sui)
        elif part.startswith('shio'):
            ok = eval_cmp(part[4:], shio)
        else:
            ok = False
        if neg:
            ok = not ok
        if not ok:
            return False
    return True

def eval_cmp(r, v):
    for op in ('>=', '<=', '==', '>', '<'):
        if r.startswith(op):
            try:
                n = int(r[len(op):])
            except:
                return False
            return {'>=': v >= n, '<=': v <= n, '==': v == n, '>': v > n, '<': v < n}[op]
    return False

best_at = {}
sys.setrecursionlimit(100000)

def run(cid, i, sui, shio, flags, depth):
    if depth > 4000:
        return
    lines = ch[cid]['lines']
    while i < len(lines):
        l = lines[i]
        if l.get('flag'):
            flags = flags | {l['flag']}
        if l.get('affSui'):
            sui = max(0, min(100, sui + l['affSui']))
        if l.get('affShio'):
            shio = max(0, min(100, shio + l['affShio']))
        if not cond(l.get('require'), sui, shio, flags):
            i += 1
            continue
        if l.get('end'):
            old = best_at.get(l['end'], (-1, -1))
            best_at[l['end']] = (max(old[0], sui), max(old[1], shio))
            return
        if l.get('choice'):
            for c in l['choice']:
                if not cond(c.get('require'), sui, shio, flags):
                    continue
                s2 = max(0, min(100, sui + c.get('affSui', 0)))
                h2 = max(0, min(100, shio + c.get('affShio', 0)))
                f2 = flags | ({c['flag']} if c.get('flag') else set())
                if c.get('gotoLabel') in labels:
                    tc, ti = labels[c['gotoLabel']]
                    run(tc, ti, s2, h2, f2, depth + 1)
                else:
                    run(cid, i + 1, s2, h2, f2, depth + 1)
            return
        g = l.get('gotoLabel')
        if g:
            if g in labels:
                tc, ti = labels[g]
                run(tc, ti, sui, shio, flags, depth + 1)
            return
        i += 1
    k = order.index(cid)
    if k + 1 < len(order):
        run(order[k + 1], 0, sui, shio, flags, depth + 1)

run('ch00', 0, 0, 0, set(), 0)
print('best per ending (max sui, max shio):')
for k in sorted(best_at):
    print(' ', k, best_at[k])
print('global max sui', max(v[0] for v in best_at.values()), 'max shio', max(v[1] for v in best_at.values()))
