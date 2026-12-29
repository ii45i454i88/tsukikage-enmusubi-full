import struct, sys, os, glob

def rd_str(f, enc):
    n = struct.unpack('<i', f.read(4))[0]
    if n <= 0:
        return ''
    return f.read(n).decode(enc, errors='replace')

def skip_vertices(f, bs, add_uv):
    vcount = struct.unpack('<i', f.read(4))[0]
    for i in range(vcount):
        f.seek(32 + add_uv * 16, 1)
        wt = f.read(1)[0]
        if wt == 0: f.seek(bs, 1)
        elif wt == 1: f.seek(bs * 2 + 4, 1)
        elif wt == 2: f.seek(bs * 4 + 16, 1)
        elif wt == 3: f.seek(bs * 2 + 4 + 36, 1)
        elif wt == 4: f.seek(bs * 4 + 16, 1)
        else: raise Exception('weight %d' % wt)
        f.seek(4, 1)
    return vcount

def parse(path):
    with open(path, 'rb') as f:
        if f.read(4) != b'PMX ': return None
        struct.unpack('<f', f.read(4))
        hsize = f.read(1)[0]
        hdr = f.read(hsize)
        enc = 'utf-16-le' if hdr[0] == 0 else 'utf-8'
        add_uv = hdr[1]
        vs, ts, ms, bs = hdr[2], hdr[3], hdr[4], hdr[5]
        for _ in range(4): rd_str(f, enc)
        vcount = skip_vertices(f, bs, add_uv)
        fcount = struct.unpack('<i', f.read(4))[0]
        f.seek(fcount * vs, 1)
        tcount = struct.unpack('<i', f.read(4))[0]
        for _ in range(tcount): rd_str(f, enc)
        mcount = struct.unpack('<i', f.read(4))[0]
        for _ in range(mcount):
            rd_str(f, enc); rd_str(f, enc)
            f.seek(16 + 12 + 4 + 12, 1)
            f.read(1)
            f.seek(16 + 4, 1)
            f.seek(ts, 1); f.seek(ts, 1)
            f.read(1)
            tf = f.read(1)[0]
            f.seek(ts if tf == 0 else 1, 1)
            rd_str(f, enc)
            f.seek(4, 1)
        bcount = struct.unpack('<i', f.read(4))[0]
        print('   [dbg] boneCount=%d at=%d size=%d' % (bcount, f.tell(), os.path.getsize(path)))
        bones = []
        for i in range(bcount):
            name = ''
            try:
                name = rd_str(f, enc); rd_str(f, enc)
                pos = struct.unpack('<3f', f.read(12))
                parent = int.from_bytes(f.read(bs), 'little', signed=True)
                f.seek(4, 1)
                flags = struct.unpack('<H', f.read(2))[0]
                if flags & 0x0001:  # tail is bone index
                    f.seek(bs, 1)
                else:  # tail is offset vector
                    f.seek(12, 1)
                if flags & 0x0100: f.seek(bs + 4, 1)
                if flags & 0x0200: f.seek(bs + 4, 1)
                if flags & 0x0400: f.seek(12, 1)
                if flags & 0x0800: f.seek(24, 1)
                if flags & 0x2000: f.seek(4, 1)
                if flags & 0x0020:  # IK
                    f.seek(bs, 1)
                    f.seek(4 + 4 + 4, 1)
                    link_count = struct.unpack('<i', f.read(4))[0]
                    for _ in range(link_count):
                        f.seek(bs, 1)
                        has_limit = f.read(1)[0]
                        if has_limit:
                            f.seek(24, 1)
            except Exception as e:
                print('   [dbg] fail at bone %d "%s" off=%d' % (i, name, f.tell()))
                raise
            bones.append((i, name, pos, parent, flags))
    return dict(verts=vcount, bones=bones, bs=bs)

for root in sys.argv[1:]:
    for p in sorted(glob.glob(os.path.join(root, '**', '*.pmx'), recursive=True)):
        try:
            d = parse(p)
        except Exception as e:
            print('ERR', p, repr(e)); continue
        if not d: continue
        print('====', os.path.basename(p), 'verts=%d bones=%d' % (d['verts'], len(d['bones'])))
        for i, name, pos, parent, flags in d['bones']:
            if any(k in name for k in ('目', 'eye', 'Eye')):
                print('  [%d] %-16s parent=%-4d pos=(%.2f,%.2f,%.2f) flags=0x%04X' % (i, name, parent, pos[0], pos[1], pos[2], flags))
