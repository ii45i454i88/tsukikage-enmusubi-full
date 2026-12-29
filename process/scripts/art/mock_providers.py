# -*- coding: utf-8 -*-
"""本地 mock：模拟 5 家云端语音服务商（验证《月影缘结》V4.3.1 多服务商链路，仅本机测试用）
  openai     POST /openai/v1/audio/speech                                   Bearer 任意
  azure      POST /azure/openai/deployments/<dep>/audio/speech?api-version  api-key: azure-key
  qwen-tts   POST /qwen/api/v1/services/aigc/multimodal-generation/generation  Bearer qwen-key
             非流式→JSON(音频 URL)；X-DashScope-SSE: enable → text/event-stream（chunk: output.audio.data=base64 PCM）
  volcengine POST /volc/api/v1/tts                                          Authorization: Bearer;volc-token, app.appid=volc-app
  GET  /files/qwen_result.wav
默认端口 8792；日志 D:\\galagame\\_art\\mock_providers.log
"""
import json, math, os, struct, sys, time, base64, uuid, re
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs

HERE = os.path.dirname(os.path.abspath(__file__))
LOG = os.path.join(HERE, "mock_providers.log")
MP3_SAMPLE = os.path.join(HERE, "ettest", "xiaoxiao1.mp3")
PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8792
SR = 24000


def pcm_sine(sec=1.2, base=392.0):
    total = int(sec * SR)
    out = bytearray()
    for i in range(total):
        t = i / float(SR)
        env = min(1.0, t * 12.0) * min(1.0, (sec - t) * 10.0)
        v = math.sin(2 * math.pi * base * t) * 0.32 + math.sin(2 * math.pi * base * 1.5 * t) * 0.10
        out += struct.pack("<h", int(max(-1.0, min(1.0, v * env)) * 32767))
    return bytes(out)


def wav_from_pcm(pcm):
    hdr = b"RIFF" + struct.pack("<I", 36 + len(pcm)) + b"WAVEfmt " + struct.pack("<IHHIIHH", 16, 1, 1, SR, SR * 2, 2, 16) + b"data" + struct.pack("<I", len(pcm))
    return hdr + pcm


WAV_CACHE = None


def sine_wav(text="", voice=""):
    global WAV_CACHE
    if WAV_CACHE is None:
        WAV_CACHE = wav_from_pcm(pcm_sine(1.3, 392.0))
    return WAV_CACHE


class H(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *a):
        pass

    def _cors(self):
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "POST, GET, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Authorization, Content-Type, Accept, api-key, X-DashScope-SSE, X-Requested-With")
        self.send_header("Access-Control-Max-Age", "600")

    def _log(self, obj):
        try:
            with open(LOG, "a", encoding="utf-8") as f:
                f.write(json.dumps(obj, ensure_ascii=False) + "\n")
        except Exception:
            pass

    def _send(self, code, body, ctype="application/json; charset=utf-8"):
        self.send_response(code)
        self._cors()
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def _json(self, code, obj):
        self._send(code, json.dumps(obj, ensure_ascii=False).encode("utf-8"))

    def do_OPTIONS(self):
        self.send_response(204)
        self._cors()
        self.send_header("Content-Length", "0")
        self.end_headers()

    def do_GET(self):
        u = urlparse(self.path)
        if u.path == "/files/qwen_result.wav":
            self._log({"t": time.strftime("%H:%M:%S"), "provider": "qwen-file", "path": u.path})
            self._send(200, sine_wav(), "audio/wav")
            return
        self._json(200, {"ok": True, "service": "mock-providers", "path": self.path})

    def do_POST(self):
        u = urlparse(self.path)
        ln = int(self.headers.get("Content-Length") or 0)
        raw = self.rfile.read(ln) if ln > 0 else b""
        try:
            req = json.loads(raw.decode("utf-8") or "{}")
        except Exception:
            req = {}
        auth = self.headers.get("Authorization") or ""
        base = {"t": time.strftime("%H:%M:%S"), "path": u.path, "auth": (auth[:20] + "…") if auth else ""}

        # ---------------- openai 兼容
        if u.path == "/openai/v1/audio/speech":
            rec = dict(base, provider="openai", model=req.get("model"), voice=req.get("voice"), fmt=req.get("response_format"), speed=req.get("speed"), instructions=req.get("instructions", ""), input=req.get("input", ""))
            self._log(rec)
            if "FAIL401" in str(req.get("input") or "") or req.get("voice") == "bad-voice":
                self._json(401, {"error": {"message": "Incorrect API key provided (mock 401)", "type": "invalid_request_error", "code": "invalid_api_key"}})
                return
            if str(req.get("response_format") or "mp3").lower() == "mp3" and os.path.exists(MP3_SAMPLE):
                self._send(200, open(MP3_SAMPLE, "rb").read(), "audio/mpeg")
            else:
                self._send(200, sine_wav(), "audio/wav")
            return

        # ---------------- azure openai
        m = re.match(r"^/azure/openai/deployments/([^/]+)/audio/speech$", u.path)
        if m:
            dep = m.group(1)
            q = parse_qs(u.query)
            rec = dict(base, provider="azure", deployment=dep, apiVersion=(q.get("api-version") or [""])[0], apiKey=self.headers.get("api-key", ""), voice=req.get("voice"), fmt=req.get("response_format"), speed=req.get("speed"), instructions=req.get("instructions", ""), input=req.get("input", ""), hasModel="model" in req)
            self._log(rec)
            if self.headers.get("api-key") != "azure-key":
                self._json(401, {"error": {"message": "Access denied due to invalid subscription key (mock azure)", "code": "401"}})
                return
            if dep == "bad":
                self._json(404, {"error": {"message": "DeploymentNotFound (mock azure)", "code": "404"}})
                return
            if str(req.get("response_format") or "mp3").lower() == "wav":
                self._send(200, sine_wav(), "audio/wav")
            elif os.path.exists(MP3_SAMPLE):
                self._send(200, open(MP3_SAMPLE, "rb").read(), "audio/mpeg")
            else:
                self._send(200, sine_wav(), "audio/wav")
            return

        # ---------------- 阿里云百炼 Qwen-TTS（原生 HTTP）
        if u.path == "/qwen/api/v1/services/aigc/multimodal-generation/generation":
            inp = req.get("input") or {}
            rec = dict(base, provider="qwen-tts", model=req.get("model"), voice=inp.get("voice"), lang=inp.get("language_type"), input=inp.get("text", ""), sse=(self.headers.get("X-DashScope-SSE", "") or ""))
            self._log(rec)
            if auth != "Bearer qwen-key":
                self._json(401, {"code": "InvalidApiKey", "message": "Invalid API-key provided.", "request_id": str(uuid.uuid4())})
                return
            if "FAIL" in str(inp.get("text") or ""):
                self._json(400, {"code": "InvalidParameter", "message": "Invalid input text (mock)", "request_id": str(uuid.uuid4())})
                return
            if "sse" in rec["sse"].lower() or "enable" in rec["sse"].lower():
                pcm = pcm_sine(1.4, 440.0)
                n = len(pcm); parts = [pcm[i * n // 4:(i + 1) * n // 4] for i in range(4)]
                self.send_response(200)
                self._cors()
                self.send_header("Content-Type", "text/event-stream; charset=utf-8")
                self.send_header("Cache-Control", "no-cache")
                self.send_header("Connection", "close")
                self.end_headers()
                for i, p in enumerate(parts):
                    chunk = {"status_code": 200, "request_id": str(uuid.uuid4()), "output": {"finish_reason": "null", "audio": {"data": base64.b64encode(p).decode("ascii"), "url": "", "id": "audio_mock", "expires_at": 0}}, "usage": {"characters": len(inp.get("text", ""))}}
                    self.wfile.write(("data: " + json.dumps(chunk, ensure_ascii=False) + "\n\n").encode("utf-8"))
                    self.wfile.flush()
                    time.sleep(0.05)
                last = {"status_code": 200, "request_id": str(uuid.uuid4()), "output": {"finish_reason": "stop", "audio": {"data": "", "url": "http://127.0.0.1:%d/files/qwen_result.wav" % PORT, "id": "audio_mock", "expires_at": 0}}, "usage": {"characters": len(inp.get("text", ""))}}
                self.wfile.write(("data: " + json.dumps(last, ensure_ascii=False) + "\n\n").encode("utf-8"))
                self.wfile.flush()
                self.close_connection = True
                return
            body = {"status_code": 200, "request_id": str(uuid.uuid4()), "code": "", "message": "", "output": {"text": None, "finish_reason": "stop", "choices": None, "audio": {"data": "", "url": "http://127.0.0.1:%d/files/qwen_result.wav" % PORT, "id": "audio_mock", "expires_at": int(time.time()) + 86400}}, "usage": {"input_tokens": 0, "output_tokens": 0, "characters": len(inp.get("text", ""))}}
            self._json(200, body)
            return

        # ---------------- 火山引擎豆包语音
        if u.path == "/volc/api/v1/tts":
            app = req.get("app") or {}; au = req.get("audio") or {}; rq = req.get("request") or {}
            rec = dict(base, provider="volcengine", appid=app.get("appid"), token=app.get("token"), cluster=app.get("cluster"), voice=au.get("voice_type"), encoding=au.get("encoding"), speed=au.get("speed_ratio"), text=rq.get("text", ""), op=rq.get("operation"), reqid=rq.get("reqid"))
            self._log(rec)
            if not auth.startswith("Bearer;") or auth[7:] != "volc-token" or app.get("appid") != "volc-app":
                self._json(200, {"reqid": rq.get("reqid"), "code": 3001, "message": "authenticate request: load grant: requested grant not found (mock)"})
                return
            if "FAIL" in str(rq.get("text") or ""):
                self._json(200, {"reqid": rq.get("reqid"), "code": 3011, "message": "illegal input text! (mock)"})
                return
            data = open(MP3_SAMPLE, "rb").read() if os.path.exists(MP3_SAMPLE) else wav_from_pcm(pcm_sine(1.2))
            self._json(200, {"reqid": rq.get("reqid"), "code": 3000, "operation": "query", "message": "Success", "sequence": -1, "data": base64.b64encode(data).decode("ascii"), "addition": {"duration": "1200"}})
            return

        self._log(dict(base, unknown=True))
        self._json(404, {"error": {"message": "unknown mock path " + u.path}})


if __name__ == "__main__":
    if os.path.exists(LOG):
        os.remove(LOG)
    srv = ThreadingHTTPServer(("127.0.0.1", PORT), H)
    print("mock providers listening on http://127.0.0.1:%d" % PORT, flush=True)
    srv.serve_forever()