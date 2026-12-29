# -*- coding: utf-8 -*-
"""测试嵌入式 Python 的云端 API 路径：启动 mock + edge_tts_server.py，发 3 个请求（wav 成功 / mp3 成功 / 401 失败）。"""
import base64, json, os, subprocess, sys, time, wave

ART = r"D:\galagame\_art"
RT = r"D:\galagame\VoiceTool\EdgeRuntime"
OUT = os.path.join(ART, "cloudtest")
os.makedirs(OUT, exist_ok=True)
mock = subprocess.Popen([sys.executable, os.path.join(ART, "mock_cloud_tts.py"), "8791"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
time.sleep(0.8)
srv = subprocess.Popen([os.path.join(RT, "python", "python.exe"), os.path.join(RT, "edge_tts_server.py")],
                       stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, cwd=RT)
env = dict(os.environ); env["PYTHONUTF8"] = "1"
reqs = [
    {"id": 1, "engine": "cloud", "text": "你好，我是小穗。", "url": "http://127.0.0.1:8791/v1", "key": "sk-test-123", "model": "tts-1", "voice": "nova", "format": "wav", "speed": 1.04, "instructions": "", "out": os.path.join(OUT, "c1.wav")},
    {"id": 2, "engine": "cloud", "text": "今天的海风很温柔。", "url": "http://127.0.0.1:8791", "key": "sk-test-123", "model": "gpt-4o-mini-tts", "voice": "shimmer", "format": "mp3", "speed": 1.0, "instructions": "用温柔、柔和的语气朗读", "out": os.path.join(OUT, "c2.wav")},
    {"id": 3, "engine": "cloud", "text": "触发错误 FAIL401", "url": "http://127.0.0.1:8791/v1", "key": "sk-bad", "model": "tts-1", "voice": "bad-voice", "format": "wav", "speed": 1.0, "instructions": "", "out": os.path.join(OUT, "c3.wav")},
]
for r in reqs:
    srv.stdin.write((json.dumps(r, ensure_ascii=False) + "\n").encode("utf-8")); srv.stdin.flush()
srv.stdin.write(b'{"cmd":"quit"}\n'); srv.stdin.flush()
out, err = srv.communicate(timeout=40)
print("--- stdout ---"); print(out.decode("utf-8", "replace"))
print("--- stderr ---"); print(err.decode("utf-8", "replace")[:800])
for n in ("c1.wav", "c2.wav", "c3.wav"):
    p = os.path.join(OUT, n)
    if os.path.exists(p):
        try:
            w = wave.open(p); print(n, "wav", w.getframerate(), w.getnchannels(), w.getsampwidth(), round(w.getnframes() / w.getframerate(), 2), "s", os.path.getsize(p), "B"); w.close()
        except Exception as e:
            print(n, "exists but bad wav", e)
    else:
        print(n, "NOT created")
logp = os.path.join(ART, "mock_cloud_tts.log")
print("--- mock log ---")
if os.path.exists(logp):
    for line in open(logp, encoding="utf-8"):
        print(line.strip()[:220])
mock.terminate()