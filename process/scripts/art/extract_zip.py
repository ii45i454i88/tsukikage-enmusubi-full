import zipfile, os, shutil
src = r"D:\galagame\_newmodels\挽昼\德蕾琪娜皮肤.zip"
dst = r"D:\galagame\_newmodels\clean\德蕾琪娜皮肤"
if os.path.isdir(dst):
    shutil.rmtree(dst)
os.makedirs(dst, exist_ok=True)
with zipfile.ZipFile(src) as z:
    for info in z.infolist():
        name = info.filename
        # normalize path, skip dirs
        path = os.path.join(dst, *name.split('/'))
        if info.is_dir():
            os.makedirs(path, exist_ok=True)
        else:
            os.makedirs(os.path.dirname(path), exist_ok=True)
            with z.open(info) as f, open(path, 'wb') as o:
                shutil.copyfileobj(f, o)
print("OK")
for dp,_,fs in os.walk(dst):
    for f in fs:
        print(os.path.join(dp,f))
