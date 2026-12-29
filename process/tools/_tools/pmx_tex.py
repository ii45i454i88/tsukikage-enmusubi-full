import struct, sys, os, glob

def rd_str(f, enc):
    n = struct.unpack('<i', f.read(4))[0]
    if n <= 0:
        return ''
    return f.read(n).decode(enc, errors='replace')

def parse(path):
    with open(path, 'rb') as f:
        if f.read(4) != b'PMX ':
            return None
        ver = struct.unpack('<f', f.read(4))[0]
        hsize = f.read(1)[0]
        hdr = f.read(hsize)
        enc = 'utf-16-le' if hdr[0] == 0 else 'utf-8'
        add_uv = hdr[1]
        vs, ts, ms, bs = hdr[2], hdr[3], hdr[4], hdr[5]
        rd_str(f, enc); rd_str(f, enc); rd_str(f, enc); rd_str(f, enc)
        vcount = struct.unpack('<i', f.read(4))[0]
        for i in range(vcount):
            f.seek(32 + add_uv * 16, 1)
            wt = f.read(1)[0]
            if wt == 0: f.seek(bs, 1)
            elif wt == 1: f.seek(bs * 2 + 4, 1)
            elif wt == 2: f.seek(bs * 4 + 16, 1)
            elif wt == 3: f.seek(bs * 2 + 4 + 36, 1)
            elif wt == 4: f.seek(bs * 4 + 16, 1)
            else: raise Exception('weight %d at %d' % (wt, i))
            f.seek(4, 1)
        fcount = struct.unpack('<i', f.read(4))[0]
        f.seek(fcount * vs, 1)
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
    return dict(ver=ver, verts=vcount, textures=textures, mats=mats)

for root in sys.argv[1:]:
    for p in sorted(glob.glob(os.path.join(root, '**', '*.pmx'), recursive=True)):
        try:
            d = parse(p)
        except Exception as e:
            print('ERR', p, repr(e)); continue
        if not d: continue
        print('====', os.path.basename(p), 'verts=%d mats=%d' % (d['verts'], len(d['mats'])))
        print('  textures:', ' | '.join(d['textures']))
        for mn, tex, sph, smode, flag, fc in d['mats'][:30]:
            print('   mat=%-16s tex=%-3d sph=%-3d mode=%d flag=%d faces=%d' % (mn[:16], tex, sph, smode, flag, fc))
