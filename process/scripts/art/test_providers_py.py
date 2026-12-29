# -*- coding: utf-8 -*-
"""V4.3.1 多服务商运行时端到端测试：mock_providers + mock_qwen_ws + EdgeRuntime/edge_tts_server.py
用法（系统 python 即可）: python test_providers_py.py
"""
import json, os, subprocess, sys, time, wave, shutil

HERE = os.path.dirname(os.path.abspath(__file__))
RT = r"D:\galagame\VoiceTool\EdgeRuntime"
PY = os.path.join(RT, "python", "python.exe")
SRV = os.path.join(RT, "edge_tts_server.py")
OUT = os.path.join(HERE, "provtest_out")
LOG_HTTP = os.path.join(HERE, "mock_providers.log")
LOG_WS = os.path.join(HERE, "mock_qwen_ws.log")
PORT_HTTP = 8792
PORT_WS = 8793

if os.path.isdir(OUT):
    shutil.rmtree(OUT)
os.makedirs(OUT, exist_ok=True)

procs = []
try:
    p_http = subprocess.Popen([sys.executable, os.path.join(HERE, "mock_providers.py"), str(PORT_HTTP)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8")
    procs.append(p_http)
    p_ws = subprocess.Popen([PY, os.path.join(HERE, "mock_qwen_ws.py"), str(PORT_WS)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8")
    procs.append(p_ws)
    time.sleep(2.5)

    rt = subprocess.Popen([PY, SRV], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding="utf-8", bufsize=1)
    procs.append(rt)
    ready = json.loads(rt.stdout.readline())
    print("READY:", ready)
    assert ready.get("ready") is True and set(ready.get("providers") or []) == {"openai", "azure", "qwen-tts", "qwen-realtime", "volcengine"}, ready

    rid = [0]

    def call(req, timeout=70):
        rid[0] += 1
        req = dict(req, id=rid[0])
        rt.stdin.write(json.dumps(req, ensure_ascii=False) + "\n")
        rt.stdin.flush()
        t0 = time.time()
        line = rt.stdout.readline()
        if not line:
            raise RuntimeError("runtime closed: " + (rt.stderr.read() or "")[:500])
        resp = json.loads(line)
        resp["_wall_ms"] = int((time.time() - t0) * 1000)
        return resp

    def check_wav(path, label):
        assert os.path.exists(path), "missing wav " + path
        w = wave.open(path, "rb")
        n, sr, ch, sw = w.getnframes(), w.getframerate(), w.getnchannels(), w.getsampwidth()
        w.close()
        dur = n / float(sr)
        ok = (sr == 24000 and ch == 1 and sw == 2 and dur > 0.5)
        print("   wav[%s]: %d bytes, %dHz ch=%d sw=%d dur=%.2fs -> %s" % (label, os.path.getsize(path), sr, ch, sw, dur, "OK" if ok else "BAD"))
        assert ok
        return dur

    results = []

    def run_ok(name, req, expect_provider):
        out = os.path.join(OUT, name + ".wav")
        r = call(dict(req, text=req.get("text", "海风轻轻吹过，夜色温柔地落了下来。"), out=out))
        print("[%s] resp: %s" % (name, json.dumps({k: v for k, v in r.items() if k != "out"}, ensure_ascii=False)))
        assert r.get("ok") is True, r
        assert r.get("engine") == "cloud" and r.get("provider") == expect_provider, r
        check_wav(out, name)
        results.append((name, r))
        return r

    # 1) openai 兼容（wav）
    run_ok("openai_wav", {"engine": "cloud", "provider": "openai", "url": f"http://127.0.0.1:{PORT_HTTP}/openai/v1", "key": "sk-test", "model": "tts-1", "voice": "nova", "format": "wav", "speed": 1.0, "who": "旁白"}, "openai")
    # 1b) openai 兼容（mp3 → miniaudio 解码）
    run_ok("openai_mp3", {"engine": "cloud", "provider": "openai", "url": f"http://127.0.0.1:{PORT_HTTP}/openai/v1", "key": "sk-test", "model": "gpt-4o-mini-tts", "voice": "alloy", "format": "mp3", "speed": 0.96, "instructions": "请用温柔、略带思念的语气朗读，富有感情。", "who": "悠"}, "openai")
    # 1c) 缺省 provider 兼容旧版请求
    run_ok("openai_legacy", {"engine": "cloud", "url": f"http://127.0.0.1:{PORT_HTTP}/openai/v1", "key": "sk-test", "model": "tts-1", "voice": "nova", "format": "wav"}, "openai")

    # 2) azure openai
    run_ok("azure_wav", {"engine": "cloud", "provider": "azure", "url": f"http://127.0.0.1:{PORT_HTTP}/azure", "key": "azure-key", "model": "tts", "voice": "zh-CN-XiaoyiNeural", "format": "wav", "speed": 1.06, "instructions": "请用轻快、开心、带笑意的语气朗读，富有感情。", "who": "小穗"}, "azure")
    # azure 传完整 URL
    run_ok("azure_fullurl", {"engine": "cloud", "provider": "azure", "url": f"http://127.0.0.1:{PORT_HTTP}/azure/openai/deployments/tts/audio/speech?api-version=2024-10-21", "key": "azure-key", "model": "tts", "voice": "zh-CN-XiaoxiaoNeural", "format": "wav", "speed": 1.0}, "azure")

    # 3) 阿里云百炼 Qwen-TTS（原生 HTTP，非流式 URL 下载）
    run_ok("qwen_tts", {"engine": "cloud", "provider": "qwen-tts", "url": f"http://127.0.0.1:{PORT_HTTP}/qwen", "key": "qwen-key", "model": "qwen3-tts-flash", "voice": "Cherry", "format": "wav", "speed": 1.0, "who": "小穗", "text": "哥哥，今天的晚饭交给我吧！"}, "qwen-tts")

    # 4) 阿里云百炼 Qwen-Audio-Realtime（WebSocket）
    r_rt = run_ok("qwen_realtime", {"engine": "cloud", "provider": "qwen-realtime", "url": f"ws://127.0.0.1:{PORT_WS}/api-ws/v1/realtime", "key": "qwen-ws-key", "model": "qwen-audio-3.1-realtime-flash", "voice": "longanqian_v3.1", "speed": 1.08, "instructions": "请用轻快、开心、带笑意的语气朗读，富有感情。", "who": "小穗", "text": "哥哥，今天的晚饭交给我吧！"}, "qwen-realtime")

    # 5) 火山引擎豆包语音（base64 mp3）
    run_ok("volcengine", {"engine": "cloud", "provider": "volcengine", "url": f"http://127.0.0.1:{PORT_HTTP}/volc/api/v1/tts", "key": "volc-token", "appId": "volc-app", "model": "volcano_tts", "voice": "zh_female_shuangkuaisisi_moon_bigtts", "format": "mp3", "speed": 1.0, "who": "小汐", "text": "那个……谢谢你今天陪我看星星。"}, "volcengine")

    # 6) 失败路径
    def run_err(name, req, must_contain):
        out = os.path.join(OUT, name + ".wav")
        r = call(dict(req, text=req.get("text", "FAIL401 测试"), out=out))
        print("[%s] resp: %s" % (name, json.dumps(r, ensure_ascii=False)))
        assert r.get("ok") is False, r
        err = r.get("error") or ""
        for m in must_contain:
            assert m.lower() in err.lower(), (name, m, err)
        assert not os.path.exists(out), "should not leave output wav: " + out
        results.append((name, r))

    run_err("err_openai401", {"engine": "cloud", "provider": "openai", "url": f"http://127.0.0.1:{PORT_HTTP}/openai/v1", "key": "sk-test", "model": "tts-1", "voice": "nova", "format": "wav"}, ["HTTP 401", "mock 401"])
    run_err("err_azure_key", {"engine": "cloud", "provider": "azure", "url": f"http://127.0.0.1:{PORT_HTTP}/azure", "key": "wrong", "model": "tts", "voice": "zh-CN-XiaoyiNeural", "format": "wav"}, ["HTTP 401", "mock azure"])
    run_err("err_azure_dep", {"engine": "cloud", "provider": "azure", "url": f"http://127.0.0.1:{PORT_HTTP}/azure", "key": "azure-key", "model": "bad", "voice": "zh-CN-XiaoyiNeural", "format": "wav"}, ["HTTP 404"])
    run_err("err_qwen_key", {"engine": "cloud", "provider": "qwen-tts", "url": f"http://127.0.0.1:{PORT_HTTP}/qwen", "key": "wrong", "model": "qwen3-tts-flash", "voice": "Cherry", "text": "你好"}, ["HTTP 401", "Invalid API-key"])
    run_err("err_rt_401", {"engine": "cloud", "provider": "qwen-realtime", "url": f"ws://127.0.0.1:{PORT_WS}/api-ws/v1/realtime", "key": "wrong", "model": "qwen-audio-3.1-realtime-flash", "voice": "longanqian_v3.1", "text": "你好"}, ["握手失败", "401"])
    run_err("err_rt_voice", {"engine": "cloud", "provider": "qwen-realtime", "url": f"ws://127.0.0.1:{PORT_WS}/api-ws/v1/realtime", "key": "qwen-ws-key", "model": "qwen-audio-3.1-realtime-flash", "voice": "bad-voice", "text": "你好"}, ["invalid voice"])
    run_err("err_rt_server", {"engine": "cloud", "provider": "qwen-realtime", "url": f"ws://127.0.0.1:{PORT_WS}/api-ws/v1/realtime", "key": "qwen-ws-key", "model": "qwen-audio-3.1-realtime-flash", "voice": "longanqian_v3.1", "text": "FAIL 测试"}, ["mock failure requested"])
    run_err("err_volc", {"engine": "cloud", "provider": "volcengine", "url": f"http://127.0.0.1:{PORT_HTTP}/volc/api/v1/tts", "key": "volc-token", "appId": "wrong", "model": "volcano_tts", "voice": "zh_female_cancan_mars_bigtts", "text": "你好"}, ["code=3001"])
    run_err("err_volc_text", {"engine": "cloud", "provider": "volcengine", "url": f"http://127.0.0.1:{PORT_HTTP}/volc/api/v1/tts", "key": "volc-token", "appId": "volc-app", "model": "volcano_tts", "voice": "zh_female_cancan_mars_bigtts", "text": "FAIL 测试"}, ["code=3011"])
    run_err("err_missing_volc_appid", {"engine": "cloud", "provider": "volcengine", "url": f"http://127.0.0.1:{PORT_HTTP}/volc/api/v1/tts", "key": "volc-token", "model": "volcano_tts", "voice": "v", "text": "你好"}, ["appId"])

    # 7) 校验 mock 日志
    http_log = [json.loads(l) for l in open(LOG_HTTP, encoding="utf-8").read().splitlines() if l.strip()]
    ws_log = [json.loads(l) for l in open(LOG_WS, encoding="utf-8").read().splitlines() if l.strip()]
    az = [r for r in http_log if r.get("provider") == "azure" and r.get("deployment") == "tts"]
    print("MOCK_HTTP: total=%d providers=%s" % (len(http_log), sorted(set(r.get("provider", "?") for r in http_log))))
    assert az and az[0].get("apiKey") == "azure-key" and az[0].get("hasModel") is False and az[0].get("apiVersion") == "2024-10-21", az[:1]
    gpt = [r for r in http_log if r.get("provider") == "openai" and r.get("model") == "gpt-4o-mini-tts"][0]
    assert "温柔" in gpt.get("instructions", ""), gpt
    tts1 = [r for r in http_log if r.get("provider") == "openai" and r.get("model") == "tts-1"][0]
    assert tts1.get("instructions", "") == "", tts1
    q = [r for r in http_log if r.get("provider") == "qwen-tts" and "哥哥" in r.get("input", "")][-1]
    assert q.get("voice") == "Cherry" and q.get("lang") == "Chinese" and "哥哥" in q.get("input", ""), q
    vq = [r for r in http_log if r.get("provider") == "volcengine" and "星星" in r.get("text", "")][-1]
    assert vq.get("appid") == "volc-app" and vq.get("token") == "volc-token" and vq.get("encoding") == "mp3" and vq.get("op") == "query", vq
    ws_resp = [r for r in ws_log if r.get("event") == "response"][-1]
    ws_item = [r for r in ws_log if r.get("event") == "item" and "哥哥" in r.get("prompt", "")][-1]
    print("MOCK_WS: item=%s" % json.dumps(ws_item, ensure_ascii=False)[:300])
    assert ws_resp.get("voice") == "longanqian_v3.1" and abs(float(ws_resp.get("rate")) - 1.08) < 1e-6, ws_resp
    assert "小穗" in ws_item.get("instructions", "") and "开心" in ws_item.get("instructions", ""), ws_item
    assert "哥哥，今天的晚饭交给我吧！" in ws_item.get("prompt", "") and ws_item.get("prompt", "").endswith("哥哥，今天的晚饭交给我吧！"), ws_item
    print("MOCK_WS: response=%s" % json.dumps(ws_resp, ensure_ascii=False))

    # 8) ping
    rp = call({"cmd": "ping"})
    assert rp.get("ok") and rp.get("pong"), rp
    print("\nALL PASS:", len([r for r in results if r[1].get("ok")]), "ok,", len([r for r in results if not r[1].get("ok")]), "error-cases")
    rt.stdin.write(json.dumps({"cmd": "quit"}) + "\n"); rt.stdin.flush()
    rt.wait(timeout=5)
finally:
    for p in procs:
        try:
            p.terminate()
        except Exception:
            pass
    time.sleep(0.4)
    for p in procs:
        try:
            if p.poll() is None:
                p.kill()
        except Exception:
            pass