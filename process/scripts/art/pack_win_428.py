# -*- coding: utf-8 -*-
"""把 V4.2.8 Windows 构建目录打包成 zip（无顶层目录），并输出 sha256。
用法: python pack_win_428.py
"""
import os, sys, zipfile, hashlib, shutil

SRC = r"D:\galagame\Build_Win_428"
STAGE = r"D:\galagame\_stage_v428\Windows"
ZIP = r"D:\unity\月影缘结-V4.2.8\月影缘结-V4.2.8-Windows.zip"
README_SRC = r"D:\galagame\_stage_v428\Windows使用说明.txt"

if not os.path.exists(os.path.join(SRC, "月影缘结.exe")):
    print("missing build:", SRC); sys.exit(1)
if os.path.exists(STAGE): shutil.rmtree(STAGE)
shutil.copytree(SRC, STAGE)
# 保证兜底朗读器随包
helper = r"D:\galagame\VoiceTool\TsukiVoice\TsukiVoice.exe"
if not os.path.exists(os.path.join(STAGE, "TsukiVoice.exe")):
    shutil.copyfile(helper, os.path.join(STAGE, "TsukiVoice.exe"))
if os.path.exists(README_SRC):
    shutil.copyfile(README_SRC, os.path.join(STAGE, "使用说明.txt"))

os.makedirs(os.path.dirname(ZIP), exist_ok=True)
if os.path.exists(ZIP): os.remove(ZIP)
n = 0; raw = 0
with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for root, dirs, files in os.walk(STAGE):
        dirs.sort(); files.sort()
        for f in files:
            fp = os.path.join(root, f)
            arc = os.path.relpath(fp, STAGE).replace("\\", "/")
            z.write(fp, arc)
            n += 1; raw += os.path.getsize(fp)
size = os.path.getsize(ZIP)
h = hashlib.sha256(open(ZIP, "rb").read()).hexdigest()
print("win zip files=%d raw=%.1fMB zip=%.1fMB" % (n, raw / 1048576.0, size / 1048576.0))
print("sha256", h)