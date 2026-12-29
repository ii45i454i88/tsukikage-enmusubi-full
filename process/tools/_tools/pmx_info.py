# -*- coding: utf-8 -*-
import struct, sys, os, json

class R:
    def __init__(self, b):
        self.b = b; self.p = 0
    def u8(self):
        v = self.b[self.p]; self.p += 1; return v
    def i8(self):
        v = struct.unpack_from('<b', self.b, self.p)[0]; self.p += 1; return v
    def u16(self):
        v = struct.unpack_from('<H', self.b, self.p)[0]; self.p += 2; return v
    def i16(self):
        v = struct.unpack_from('<h', self.b, self.p)[0]; self.p += 2; return v
    def i32(self):
        v = struct.unpack_from('<i', self.b, self.p)[0]; self.p += 4; return v
    def u32(self):
        v = struct.unpack_from('<I', self.b, self.p)[0]; self.p += 4; return v
    def f(self):
        v = struct.unpack_from('<f', self.b, self.p)[0]; self.p += 4; return v
    def vec(self, n):
        v = struct.unpack_from('<' + 'f'*n, self.b, self.p); self.p += 4*n; return v
    def text(self, enc):
        n = self.i32()
        if n <= 0: return ''
        raw = self.b[self.p:self.p+n]; self.p += n
        return raw.decode('utf-16-le' if enc == 0 else 'utf-8', 'replace')
    def idx(self, size):
        if size == 1:
            v = self.u8(); return -1 if v == 0xFF else v
        if size == 2:
            v = self.u16(); return -1 if v == 0xFFFF else v
        v = self.i32(); return v
    def vertex_index(self, size):
        if size == 1:
            v = self.u8(); return -1 if v == 0xFF else v
        if size == 2:
            v = self.u16(); return -1 if v == 0xFFFF else v
        v = self.i32(); return v

def load(path):
    b = open(path, 'rb').read()
    r = R(b)
    magic = b[:4].decode('latin1')
    if magic != 'PMX ':
        raise ValueError('not pmx: ' + magic)
    r.p = 4
    version = r.f()
    gcount = r.u8()
    g = [r.u8() for _ in range(gcount)]
    enc, add_uv, vsize, tsize, msize, bsize, mosize, rbsize = g[0], g[1], g[2], g[3], g[4], g[5], g[6], g[7]
    name = r.text(enc); name_en = r.text(enc); comment = r.text(enc); comment_en = r.text(enc)

    vcount = r.i32()
    ys = []
    for _ in range(vcount):
        p = r.vec(3)
        ys.append(p[1])
        r.vec(3)  # normal
        r.vec(2 + add_uv)  # uv + extra
        wtype = r.u8()
        if wtype == 0:
            r.idx(bsize)
        elif wtype == 1:
            r.idx(bsize); r.idx(bsize); r.f()
        elif wtype == 2:
            for _ in range(4):
                r.idx(bsize)
            r.vec(4)
        elif wtype == 3:
            r.idx(bsize); r.idx(bsize); r.f(); r.vec(9)
        else:
            raise ValueError('weight type %d' % wtype)
        r.f()  # edge scale

    fcount = r.i32()
    r.p += fcount * (1 if vsize == 1 else 2 if vsize == 2 else 4)

    tcount = r.i32()
    textures = [r.text(enc) for _ in range(tcount)]

    mcount = r.i32()
    materials = []
    for _ in range(mcount):
        mn = r.text(enc); men = r.text(enc)
        r.vec(4); r.vec(3); r.f(); r.vec(3)
        flags = r.u8()
        r.vec(4); r.f()
        tex = r.idx(tsize); sph = r.idx(tsize); sphmode = r.u8()
        toonflag = r.u8()
        toon = r.idx(tsize) if toonflag == 0 else r.u8()
        memo = r.text(enc)
        scount = r.i32()
        materials.append(dict(name=mn, tex=tex, sph=sph, sphmode=sphmode, toonflag=toonflag, toon=toon, faces=scount, flags=flags))

    bcount = r.i32()
    bones = []
    for _ in range(bcount):
        bn = r.text(enc); ben = r.text(enc)
        pos = r.vec(3)
        parent = r.idx(bsize)
        layer = r.i32()
        bflags = r.u16()
        if bflags & 0x0001:
            tail = ('idx', r.idx(bsize))
        else:
            tail = r.vec(3)
        if bflags & 0x0100 or bflags & 0x0200:
            r.idx(bsize); r.f()
        if bflags & 0x0400:
            r.vec(3)
        if bflags & 0x0800:
            r.vec(3); r.vec(3)
        if bflags & 0x2000:
            r.idx(bsize); r.i32()
        if bflags & 0x0020:
            r.idx(bsize); r.i32(); r.f()
            links = r.i32()
            for _ in range(links):
                r.idx(bsize)
                if r.u8() == 1:
                    r.vec(3); r.vec(3)
        bones.append(dict(name=bn, en=ben, pos=pos, parent=parent))

    mcount2 = r.i32()
    if os.environ.get('PMXDEBUG'):
        print('DBG morph section at', r.p, 'count', mcount2, 'bones_end')
    morphs = []
    for _ in range(mcount2):
        mn = r.text(enc); men = r.text(enc)
        panel = r.u8(); mtype = r.u8(); off = r.i32()
        started = r.p
        for _ in range(off):
            if mtype == 0:
                r.idx(mosize); r.f()
            elif mtype == 1:
                r.vertex_index(vsize); r.vec(3)
            elif mtype == 2:
                r.idx(bsize); r.vec(3)
            elif mtype == 3 or mtype == 4 or mtype == 5 or mtype == 6 or mtype == 7:
                r.vertex_index(vsize); r.vec(4)
            elif mtype == 8:
                r.idx(msize); r.u8()
                r.vec(4); r.vec(3); r.f(); r.vec(3); r.vec(4); r.f(); r.vec(4); r.vec(4); r.vec(4)
            elif mtype == 9:
                r.idx(mosize); r.vec(4)
            elif mtype == 10:
                r.idx(rbsize); r.u8(); r.vec(3); r.vec(3)
            else:
                raise ValueError('morph type %d' % mtype)
        morphs.append(dict(name=mn, type=mtype, count=off))
    return dict(version=version, encoding='UTF-16LE' if enc == 0 else 'UTF-8', name=name, name_en=name_en,
                vertices=vcount, faces=fcount, textures=textures, materials=materials, bones=bones,
                morphs=morphs, height=(max(ys)-min(ys) if ys else 0), ymin=(min(ys) if ys else 0), ymax=(max(ys) if ys else 0))

def summary(path):
    try:
        d = load(path)
    except Exception as e:
        print('ERR', os.path.basename(path), e); return
    print('=' * 60)
    print('FILE', path)
    print('  version', round(d['version'], 2), 'encoding', d['encoding'])
    print('  name', d['name'], '/', d['name_en'])
    print('  vertices', d['vertices'], 'faces', d['faces'], 'materials', len(d['materials']), 'bones', len(d['bones']), 'morphs', len(d['morphs']))
    print('  height %.3f (min %.3f max %.3f)' % (d['height'], d['ymin'], d['ymax']))
    print('  textures', len(d['textures']))
    missing = [t for t in d['textures'] if t and not os.path.isfile(os.path.join(os.path.dirname(path), t.replace('\\', '/')))]
    print('  MISSING_TEXTURES', len(missing), missing[:8])
    print('  bone sample', [b['name'] for b in d['bones'][:6]], '...')
    print('  morph sample', [(m['name'], m['type']) for m in d['morphs'][:10]])
    print('  mat sample', [(m['name'], m['tex'], m['sph'], m['sphmode']) for m in d['materials'][:5]])

if __name__ == '__main__':
    for p in sys.argv[1:]:
        summary(p)
