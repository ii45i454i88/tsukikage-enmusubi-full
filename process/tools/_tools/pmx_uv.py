import struct, sys, os

def rd_str(f, enc):
    n = struct.unpack('<i', f.read(4))[0]
    if n <= 0:
        return ''
    return f.read(n).decode(enc, errors='replace')

def parse(path):
    with open(path, 'rb') as f:
        if f.read(4) != b'PMX ':
            return None
        struct.unpack('<f', f.read(4))[0]
        hsize = f.read(1)[0]
        hdr = f.read(hsize)
        enc = 'utf-16-le' if hdr[0] == 0 else 'utf-8'
        add_uv = hdr[1]
        vs, ts = hdr[2], hdr[3]
        bs = hdr[5]
        for _ in range(4):
            rd_str(f, enc)
        vcount = struct.unpack('<i', f.read(4))[0]
        uvs = []
        poss = []
        for i in range(vcount):
            p = struct.unpack('<3f', f.read(12))
            poss.append(p)
            f.seek(12, 1)
            u = struct.unpack('<2f', f.read(8))
            uvs.append(u)
            f.seek(add_uv * 16, 1)
            wt = f.read(1)[0]
            if wt == 0: f.seek(bs, 1)
            elif wt == 1: f.seek(bs * 2 + 4, 1)
            elif wt == 2: f.seek(bs * 4 + 16, 1)
            elif wt == 3: f.seek(bs * 2 + 4 + 36, 1)
            elif wt == 4: f.seek(bs * 4 + 16, 1)
            else: raise Exception('weight %d at %d' % (wt, i))
            f.seek(4, 1)
        fcount = struct.unpack('<i', f.read(4))[0]
        faces = []
        for i in range(fcount):
            faces.append(int.from_bytes(f.read(vs), 'little'))
        tcount = struct.unpack('<i', f.read(4))[0]
        textures = [rd_str(f, enc) for _ in range(tcount)]
        mcount = struct.unpack('<i', f.read(4))[0]
        mats = []
        for i in range(mcount):
            mn = rd_str(f, enc); rd_str(f, enc)
            f.seek(16 + 12 + 4 + 12, 1)
            flag = f.read(1)[0]
            f.seek(16 + 4, 1)
            tex = int.from_bytes(f.read(ts), 'little', signed=(ts == 1))
            sph = int.from_bytes(f.read(ts), 'little', signed=(ts == 1))
            smode = f.read(1)[0]
            toon_flag = f.read(1)[0]
            if toon_flag == 0: f.read(ts)
            else: f.read(1)
            rd_str(f, enc)
            fc = struct.unpack('<i', f.read(4))[0]
            mats.append((mn, tex, sph, smode, flag, fc))
    return dict(verts=vcount, uvs=uvs, poss=poss, faces=faces, textures=textures, mats=mats)

p = sys.argv[1]
d = parse(p)
print('file', os.path.basename(p), 'verts', d['verts'])
cur = 0
for (mn, tex, sph, smode, flag, fc) in d['mats']:
    step = max(3, (fc // 600) // 3 * 3)
    su = sv = 0.0
    n = 0
    pmin = [1e9] * 3
    pmax = [-1e9] * 3
    for k in range(0, max(0, fc - 2), step):
        vi = d['faces'][cur + k]
        if 0 <= vi < len(d['uvs']):
            su += d['uvs'][vi][0]
            sv += d['uvs'][vi][1]
            pp = d['poss'][vi]
            for a in range(3):
                if pp[a] < pmin[a]: pmin[a] = pp[a]
                if pp[a] > pmax[a]: pmax[a] = pp[a]
            n += 1
    cur += fc
    if n:
        print('  %-18s tex=%-2d uv=(%.3f, %.3f) pos=(%.2f..%.2f, %.2f..%.2f, %.2f..%.2f) %s' % (
            mn[:18], tex, su / n, sv / n,
            pmin[0], pmax[0], pmin[1], pmax[1], pmin[2], pmax[2],
            d['textures'][tex] if 0 <= tex < len(d['textures']) else '-'))
