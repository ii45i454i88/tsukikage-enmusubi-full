import zipfile, os, shutil, glob
root = r"D:\galagame\_newmodels\挽昼"
src = [p for p in glob.glob(os.path.join(root,'*.zip')) if os.path.getsize(p)==14128032][0]
dst = r"D:\galagame\_newmodels\clean\德蕾琪娜"
if os.path.isdir(dst): shutil.rmtree(dst)
os.makedirs(dst, exist_ok=True)
with zipfile.ZipFile(src) as z:
    for info in z.infolist():
        name=info.filename
        path=os.path.join(dst,*name.split('/'))
        if info.is_dir(): os.makedirs(path, exist_ok=True)
        else:
            os.makedirs(os.path.dirname(path), exist_ok=True)
            with z.open(info) as f, open(path,'wb') as o: shutil.copyfileobj(f,o)
print('SRC',src)
for dp,_,fs in os.walk(dst):
    for f in fs:
        if f.lower().endswith('.pmx'): print(os.path.join(dp,f), os.path.getsize(os.path.join(dp,f)))
