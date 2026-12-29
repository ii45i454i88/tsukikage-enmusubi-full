# -*- coding: utf-8 -*-
"""把 V4.3.1 Windows 构建目录打包成 zip（无顶层目录），并输出 sha256。
用法: python pack_win_431.py
"""
import os, sys, zipfile, hashlib, shutil

SRC = r"D:\galagame\Build_Win_431"
STAGE = r"D:\galagame\_stage_v431\Windows"
ZIP = r"D:\unity\月影缘结-V4.3.1\月影缘结-V4.3.1-Windows.zip"
README_SRC = r"D:\galagame\_stage_v431\Windows使用说明.txt"
EDGE_SRC = r"D:\galagame\VoiceTool\EdgeRuntime"

if not os.path.exists(os.path.join(SRC, "月影缘结.exe")):
    print("missing build:", SRC); sys.exit(1)
if os.path.exists(STAGE): shutil.rmtree(STAGE)
shutil.copytree(SRC, STAGE, ignore=shutil.ignore_patterns("__pycache__", "*.pyc"))
# 保证兜底朗读器随包
helper = r"D:\galagame\VoiceTool\TsukiVoice\TsukiVoice.exe"
if not os.path.exists(os.path.join(STAGE, "TsukiVoice.exe")):
    shutil.copyfile(helper, os.path.join(STAGE, "TsukiVoice.exe"))
# 保证 edge-tts 运行时随包完整（嵌入式 python + pydeps + 服务脚本；脚本为 V4.3.1 五服务商版）
edge_dst = os.path.join(STAGE, "EdgeVoice")
need = [r"python\python.exe", r"python\python313._pth", r"edge_tts_server.py", r"pydeps\edge_tts\__init__.py"]
if not all(os.path.exists(os.path.join(edge_dst, n)) for n in need):
    if os.path.exists(edge_dst): shutil.rmtree(edge_dst)
    shutil.copytree(EDGE_SRC, edge_dst, ignore=shutil.ignore_patterns("__pycache__", "*.pyc"))
# 无论构建是否已复制，始终以最新 V4.3.1 运行时脚本覆盖，并校验含五服务商标记
shutil.copyfile(os.path.join(EDGE_SRC, "edge_tts_server.py"), os.path.join(edge_dst, "edge_tts_server.py"))
srv_txt = open(os.path.join(edge_dst, "edge_tts_server.py"), encoding="utf-8").read()
for mark in ("qwen-realtime", "qwen-tts", "volcengine", "\"azure\""):
    if mark not in srv_txt:
        print("runtime script missing mark:", mark); sys.exit(1)
if not os.path.exists(os.path.join(edge_dst, "python", "python.exe")):
    print("missing EdgeVoice runtime"); sys.exit(1)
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