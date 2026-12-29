# -*- coding: utf-8 -*-
import os, sys, zipfile, shutil

def fix_name(info):
    name = info.filename
    if info.flag_bits & 0x800:
        return name
    try:
        raw = name.encode('cp437')
    except UnicodeEncodeError:
        return name
    for enc in ('gbk', 'gb18030', 'shift_jis', 'utf-8'):
        try:
            return raw.decode(enc)
        except UnicodeDecodeError:
            continue
    return name

def extract(zip_path, out_dir):
    if os.path.isdir(out_dir):
        shutil.rmtree(out_dir)
    os.makedirs(out_dir, exist_ok=True)
    root = os.path.abspath(out_dir)
    n = 0
    with zipfile.ZipFile(zip_path) as z:
        for info in z.infolist():
            name = fix_name(info).replace('\\', '/')
            if name.endswith('/'):
                continue
            # strip a single redundant top folder if the archive wraps everything
            target = os.path.abspath(os.path.join(out_dir, *name.split('/')))
            if not target.startswith(root):
                print('SKIP', name); continue
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with z.open(info) as src, open(target, 'wb') as dst:
                shutil.copyfileobj(src, dst)
            n += 1
            if n <= 8:
                print('  ', name.encode('utf-8').decode('utf-8'))
    print('EXTRACTED', n, '->', out_dir)

if __name__ == '__main__':
    extract(sys.argv[1], sys.argv[2])
