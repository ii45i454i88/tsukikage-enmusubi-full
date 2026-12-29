# -*- coding: utf-8 -*-
"""本地 mock：OpenAI 兼容云端 TTS 接口（仅用于验证《月影缘结》云端 API 语音链路）
  POST /v1/audio/speech  {model, input, voice, response_format, speed, instructions?}
  · 任何路径都可（记录到日志），默认监听 127.0.0.1:8791
  · 带完整 CORS 头（含 OPTIONS 预检），方便浏览器端测试
  · voice 为 bad-voice 或 input 含 FAIL401 时返回 HTTP 401 JSON 错误
  · response_format=wav → 生成 24kHz 单声道正弦提示音 WAV；response_format=mp3 → 返回真实 MP3（edge-tts 缓存的 xiaoxiao1.mp3）
  · 请求明细追加到 D:\\galagame\\_art\\mock_cloud_tts.log（每行一个 JSON）
"""
import json, math, os, struct, sys, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

HERE = os.path.dirname(os.path.abspath(__file__))
LOG = os.path.join(HERE, "mock_cloud_tts.log")
MP3_SAMPLE = os.path.join(HERE, "ettest", "xiaoxiao1.mp3")
PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8791


def make_wav(text, voice):
    n = max(0.7, min(4.0, 0.45 + len(text) * 0.07))
    sr = 24000
    total = int(n * sr)
    base = 392.0 + (sum(ord(c) for c in (voice or "")) % 7) * 28.0
    frames = bytearray()
    for i in range(total):
        t = i / float(sr)
        env = min(1.0, t * 12.0) * min(1.0, (n - t) * 10.0)
        vib = 1.0 + 0.06 * math.sin(2 * math.pi * 5.0 * t)
        v = math.sin(2 * math.pi * base * vib * t) * 0.32 + math.sin(2 * math.pi * base * 1.5 * t) * 0.10
        s = int(max(-1.0, min(1.0, v * env)) * 32767)
        frames += struct.pack("<h", s)
    hdr = b"RIFF" + struct.pack("<I", 36 + len(frames)) + b"WAVEfmt " + struct.pack("<IHHIIHH", 16, 1, 1, sr, sr * 2, 2, 16) + b"data" + struct.pack("<I", len(frames))
    return bytes(hdr + bytes(frames))


class H(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *a):
        pass

    def _cors(self):
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "POST, GET, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Authorization, Content-Type, Accept")
        self.send_header("Access-Control-Max-Age", "600")

    def _log(self, obj):
        try:
            with open(LOG, "a", encoding="utf-8") as f:
                f.write(json.dumps(obj, ensure_ascii=False) + "\n")
        except Exception:
            pass

    def do_OPTIONS(self):
        self.send_response(204)
        self._cors()
        self.send_header("Content-Length", "0")
        self.end_headers()

    def do_GET(self):
        body = json.dumps({"ok": True, "service": "mock-cloud-tts", "path": self.path}).encode()
        self.send_response(200)
        self._cors()
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        ln = int(self.headers.get("Content-Length") or 0)
        raw = self.rfile.read(ln) if ln > 0 else b""
        try:
            req = json.loads(raw.decode("utf-8") or "{}")
        except Exception:
            req = {}
        auth = self.headers.get("Authorization") or ""
        rec = {
            "t": time.strftime("%H:%M:%S"), "path": self.path, "auth": (auth[:16] + "…") if auth else "",
            "hasAuth": bool(auth), "model": req.get("model"), "voice": req.get("voice"),
            "format": req.get("response_format"), "speed": req.get("speed"), "instructions": req.get("instructions", ""),
            "input": req.get("input", ""),
        }
        self._log(rec)
        text = str(req.get("input") or "")
        voice = str(req.get("voice") or "")
        if "FAIL401" in text or voice == "bad-voice":
            body = json.dumps({"error": {"message": "Incorrect API key provided (mock 401)", "type": "invalid_request_error", "code": "invalid_api_key"}}, ensure_ascii=False).encode("utf-8")
            self.send_response(401)
            self._cors()
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
            return
        fmt = str(req.get("response_format") or "mp3").lower()
        if fmt == "mp3" and os.path.exists(MP3_SAMPLE):
            data = open(MP3_SAMPLE, "rb").read()
            ctype = "audio/mpeg"
        else:
            data = make_wav(text, voice)
            ctype = "audio/wav"
        self.send_response(200)
        self._cors()
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)


if __name__ == "__main__":
    if os.path.exists(LOG):
        os.remove(LOG)
    srv = ThreadingHTTPServer(("127.0.0.1", PORT), H)
    print("mock cloud tts listening on http://127.0.0.1:%d  (POST /v1/audio/speech)" % PORT, flush=True)
    srv.serve_forever()