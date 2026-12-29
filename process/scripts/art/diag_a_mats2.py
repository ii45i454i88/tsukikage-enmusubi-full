# -*- coding: utf-8 -*-
import sys, os, json
sys.path.insert(0, r'D:\galagame\_art\render')
import numpy as np
from pmx import PMXReader

PMX = r'D:\galagame\_models\v42\a\2003.pmx'
TEXDIR = r'D:\galagame\_models\v42\a'

m = PMXReader(PMX)
print('verts=%d faces=%d mats=%d tex=%d' % (m.vcount, len(m.faces), len(m.materials), len(m.textures)))
print('faces shape', m.faces.shape)
print('uv u[%.3f,%.3f] v[%.3f,%.3f]' % (m.uvs[:,0].min(), m.uvs[:,0].max(), m.uvs[:,1].min(), m.uvs[:,1].max()))
print()
print('idx name | tex | faces | bbox(min..max) | center')
start = 0
for i, mat in enumerate(m.materials):
    sc = mat['surface_count'] // 3
    vids = m.faces[start:start+sc].reshape(-1)
    start += sc
    if len(vids) == 0:
        print('%2d %s EMPTY' % (i, mat['name_jp']))
        continue
    p = m.positions[vids]
    mn, mx = p.min(axis=0), p.max(axis=0)
    c = (mn + mx) * 0.5
    tname = m.textures[mat['texture']] if 0 <= mat['texture'] < len(m.textures) else '-'
    print('%2d %-10s | %-46s | %5d | (%6.2f %6.2f %6.2f)..(%6.2f %6.2f %6.2f) | (%6.2f %6.2f %6.2f) | a=%.2f ds=%d sph=%d' % (
        i, mat['name_jp'], tname, sc // 3,
        mn[0], mn[1], mn[2], mx[0], mx[1], mx[2],
        c[0], c[1], c[2], mat['diffuse'][3], (mat['flags'] >> 0) & 1, mat['env'] >= 0))
print()
print('--- textures ---')
for i, t in enumerate(m.textures):
    print(i, t)
