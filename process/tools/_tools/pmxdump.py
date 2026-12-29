import struct, sys, os, glob, json

def rd_str(f, enc):
    n = struct.unpack('<i', f.read(4))[0]
    if n <= 0:
        return ''
    return f.read(n).decode(enc, errors='replace')

def parse(path):
    f = open(path, 'rb')
    if f.read(4) != b'PMX ':
        return {'error': 'not pmx'}
    ver = struct.unpack('<f', f.read(4))[0]
    hsize = f.read(1)[0]
    hdr = f.read(hsize)
    enc = 'utf-16-le' if hdr[0] == 0 else 'utf-8'
    add_uv = hdr[1]
    vs, ts, ms, bs, mos, rs = hdr[2], hdr[3], hdr[4], hdr[5], hdr[6], hdr[7]
    name = rd_str(f, enc); rd_str(f, enc); rd_str(f, enc); rd_str(f, enc)

    vcount = struct.unpack('<i', f.read(4))[0]
    for i in range(vcount):
        f.seek(32 + add_uv * 16, 1)
        wt = f.read(1)[0]
        if wt == 0: f.seek(bs, 1)
        elif wt == 1: f.seek(bs * 2 + 4, 1)
        elif wt == 2: f.seek(bs * 4 + 16, 1)
        elif wt == 3: f.seek(bs * 2 + 4 + 36, 1)
        elif wt == 4: f.seek(bs * 4 + 16, 1)
        else: return {'error': 'weight %d at %d' % (wt, i), 'parsed': i}
        f.seek(4, 1)

    fcount = struct.unpack('<i', f.read(4))[0]
    f.seek(fcount * vs, 1)

    tcount = struct.unpack('<i', f.read(4))[0]
    textures = [rd_str(f, enc) for _ in range(tcount)]

    mcount = struct.unpack('<i', f.read(4))[0]
    mats = []
    for i in range(mcount):
        mn = rd_str(f, enc); rd_str(f, enc)
        f.seek(16 + 12 + 4 + 12, 1)      # diffuse, specular, shininess, ambient
        flag = f.read(1)[0]
        f.seek(16 + 4, 1)                 # edge color, edge size
        tex = struct.unpack('<i', f.read(ts))[0] if ts == 4 else int.from_bytes(f.read(ts), 'little', signed=(ts == 1))
        sph = struct.unpack('<i', f.read(ts))[0] if ts == 4 else int.from_bytes(f.read(ts), 'little', signed=(ts == 1))
        smode = f.read(1)[0]
        toon_flag = f.read(1)[0]
        if toon_flag == 0:
            f.read(ts)
            toon = -1
        else:
            toon = f.read(1)[0]
        memo = rd_str(f, enc)
        fc = struct.unpack('<i', f.read(4))[0]
        mats.append({'name': mn, 'tex': tex, 'sph': sph, 'sphMode': smode, 'toon': toon, 'flag': flag, 'faces': fc})

    bcount = struct.unpack('<i', f.read(4))[0]
    bones = []
    for i in range(bcount):
        bn = rd_str(f, enc); rd_str(f, enc)
        f.seek(12, 1)
        parent = int.from_bytes(f.read(bs), 'little', signed=(bs == 1))
        f.seek(4, 1)
        flags = struct.unpack('<H', f.read(2))[0]
        f.seek(12, 1)
        if flags & 0x0001: f.read(bs)
        if flags & 0x0100 or flags & 0x0200:
            f.read(bs); f.seek(4, 1)
        if flags & 0x0400: f.seek(12, 1)
        if flags & 0x0800: f.seek(24, 1)
        if flags & 0x2000: f.seek(4, 1)
        if flags & 0x0020:
            f.read(bs); f.seek(4, 1); f.seek(4, 1)
            lc = struct.unpack('<i', f.read(4))[0]
            for _ in range(lc):
                f.read(bs)
                if f.read(1)[0] == 1: f.seek(24, 1)
        bones.append({'name': bn, 'parent': parent, 'flags': flags})

    mocount = struct.unpack('<i', f.read(4))[0]
    morphs = []
    for i in range(mocount):
        try:
            mn = rd_str(f, enc); rd_str(f, enc)
            panel = f.read(1)[0]
            mt = f.read(1)[0]
            offc = struct.unpack('<i', f.read(4))[0]
            if mt == 0: f.read(offc * mos)
            elif mt == 1: f.seek(offc * (vs + 16), 1)
            elif mt == 2: f.seek(offc * 16, 1)
            elif mt in (3, 4, 5, 6, 7): f.seek(offc * 4, 1)
            elif mt == 8: f.seek(offc * 117, 1)
            elif mt == 9: f.seek(offc * (mos + 4 + 64 + 16), 1)
            elif mt == 10: f.seek(offc * 29, 1)
            morphs.append({'name': mn, 'panel': panel, 'type': mt, 'count': offc})
        except Exception as e:
            break

    # 简单统计材质/贴图
    return {'name': name, 'version': ver, 'verts': vcount, 'faces': fcount, 'textures': textures,
            'materials': mats, 'bones': bones, 'morphs': morphs, 'morphTotal': mocount, 'size': os.path.getsize(path)}

paths = []
for root in sys.argv[1:]:
    paths += glob.glob(os.path.join(root, '**', '*.pmx'), recursive=True)
out = []
for p in sorted(paths):
    try:
        d = parse(p)
    except Exception as e:
        print('ERR', p, repr(e)); continue
    if 'error' in d:
        print('ERR', p, d); continue
    print('====', os.path.basename(p), d['size'])
    print('  name=%s verts=%d faces=%d mats=%d tex=%d bones=%d morphs=%d/%d' % (
        d['name'], d['verts'], d['faces'], len(d['materials']), len(d['textures']), len(d['bones']), len(d['morphs']), d['morphTotal']))
    names = [m['name'] for m in d['morphs']]
    print('  morphs:', '|'.join(names[:60]))
    eye_bones = [b['name'] for b in d['bones'] if any(k in b['name'] for k in ('目', '眼', 'まぶた', '瞳', 'eye', 'Eye'))]
    print('  eyebones:', '|'.join(eye_bones[:20]))
    out.append({'file': p, 'name': d['name'], 'verts': d['verts'], 'bones': len(d['bones']),
                'mats': len(d['materials']), 'tex': d['textures'], 'morphs': names})

with open(r'D:\galagame\_tools\pmx_report.json', 'w', encoding='utf-8') as fp:
    json.dump(out, fp, ensure_ascii=False, indent=1)

