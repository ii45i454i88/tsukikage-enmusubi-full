# -*- coding: utf-8 -*-
import sys, os
sys.path.insert(0, r'D:\galagame\_art\render')
import numpy as np
from PIL import Image
from pmx import PMXReader

PMX = r'D:\galagame\_models\v42\a\2003.pmx'
ROOT = r'D:\galagame\Game\Assets\Resources\Models\heroine_a_tex'

m = PMXReader(PMX)
texcache = {}

def load(t):
    if t not in texcache:
        p = os.path.join(ROOT, t.replace('/', os.sep))
        try:
            im = Image.open(p).convert('RGBA')
            texcache[t] = (np.asarray(im).astype(np.float32), im.size)
        except Exception as e:
            texcache[t] = (None, str(e))
    return texcache[t]

def sample(arr, size, u, v):
    h, w = arr.shape[:2]
    x = int(np.clip(u, 0, 0.9999) * w)
    y = int(np.clip(1.0 - v, 0, 0.9999) * h)   # Unity: v up; PIL row 0 = top
    return arr[y, x]

# 材质面区间
bounds = []
start = 0
for mat in m.materials:
    sc = mat['surface_count'] // 3
    bounds.append((start, start + sc))
    start += sc

def tri_uv_centers(i):
    a, b = bounds[i]
    tris = m.faces[a:b]
    uv = m.uvs[tris]              # (n,3,2)
    vv = uv.copy()
    vv[:, :, 1] = vv[:, :, 1] + 1.0     # 负 v 修正
    return tris, vv

def report(i, split_x=False):
    mat = m.materials[i]
    name = mat['name_jp']
    tname = m.textures[mat['texture']] if 0 <= mat['texture'] < len(m.textures) else None
    tris, uvs = tri_uv_centers(i)
    print('=== [%d] %s  tex=%s' % (i, name, tname))
    print('    uv u[%.3f,%.3f] v[%.3f,%.3f]' % (uvs[:,:,0].min(), uvs[:,:,0].max(), uvs[:,:,1].min(), uvs[:,:,1].max()))
    if not tname:
        return
    arr, size = load(tname)
    if arr is None:
        print('    load fail', size)
        return
    cen = uvs.mean(axis=1)                     # (n,2)
    cols = np.array([sample(arr, size, u, v)[:3] for u, v in cen])
    print('    tex %dx%d  center avg rgb=(%.0f,%.0f,%.0f) alpha=%.0f' % (
        arr.shape[1], arr.shape[0], cols[:,0].mean(), cols[:,1].mean(), cols[:,2].mean(),
        np.array([sample(arr, size, u, v)[3] for u, v in cen]).mean()))
    if split_x:
        px = m.positions[tris].mean(axis=1)
        for tag, mask in (('left(x<0)', px[:,0] < -0.05), ('right(x>0)', px[:,0] > 0.05), ('mid', np.abs(px[:,0]) <= 0.05)):
            if mask.sum() == 0:
                continue
            print('      %-10s tris=%4d avg rgb=(%.0f,%.0f,%.0f)  uv u[%.3f,%.3f] v[%.3f,%.3f]' % (
                tag, mask.sum(), cols[mask,0].mean(), cols[mask,1].mean(), cols[mask,2].mean(),
                uvs[mask,:,0].min(), uvs[mask,:,0].max(), uvs[mask,:,1].min(), uvs[mask,:,1].max()))

for i in [8, 6, 0, 21, 23, 24, 25, 26, 22]:
    report(i, split_x=(i in (8, 0, 21)))
