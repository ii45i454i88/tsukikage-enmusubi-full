# -*- coding: utf-8 -*-
"""本地 mock：阿里云百炼 Qwen-Audio-Realtime WebSocket 协议（验证 qwen-realtime 集成，仅本机测试用）
  GET /api-ws/v1/realtime?model=<model>   Authorization: Bearer qwen-ws-key
  流程：session.created → session.update → session.updated → conversation.item.create → response.create
        → response.audio.delta ×4（base64 24kHz mono s16le PCM）→ response.audio_transcript.done → response.done
运行（需 aiohttp，使用随包 EdgeVoice 的嵌入式 python）：python.exe mock_qwen_ws.py [port]
日志：D:\\galagame\\_art\\mock_qwen_ws.log
"""
import asyncio, base64, json, math, os, struct, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.join(HERE, "pydeps"), r"D:\galagame\VoiceTool\EdgeRuntime\pydeps"):
    if os.path.isdir(p) and p not in sys.path:
        sys.path.insert(0, p)
from aiohttp import web, WSMsgType

LOG = os.path.join(HERE, "mock_qwen_ws.log")
PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8793
SR = 24000
TOKEN = "qwen-ws-key"


def make_pcm(sec, base=440.0):
    total = int(sec * SR)
    out = bytearray()
    for i in range(total):
        t = i / float(SR)
        env = min(1.0, t * 12.0) * min(1.0, (sec - t) * 10.0)
        v = math.sin(2 * math.pi * base * t) * 0.30 + math.sin(2 * math.pi * base * 1.5 * t) * 0.08
        out += struct.pack("<h", int(max(-1.0, min(1.0, v * env)) * 32767))
    return bytes(out)


def _log(obj):
    try:
        with open(LOG, "a", encoding="utf-8") as f:
            f.write(json.dumps(obj, ensure_ascii=False) + "\n")
    except Exception:
        pass


def _mkws_route():
    async def handler(request):
        auth = request.headers.get("Authorization") or ""
        model = request.query.get("model") or ""
        if auth != "Bearer " + TOKEN:
            _log({"t": time.strftime("%H:%M:%S"), "event": "handshake-401", "auth_prefix": auth[:18], "model": model})
            return web.Response(status=401, text="Invalid API-key provided.")
        if model == "bad-model":
            return web.Response(status=404, text="Model not found")
        ws = web.WebSocketResponse(max_msg_size=0)
        await ws.prepare(request)
        session = {}
        last_text = ""
        _log({"t": time.strftime("%H:%M:%S"), "event": "open", "model": model})
        await ws.send_json({"type": "session.created", "session": {"id": "sess_mock", "model": model, "voice": "longanqian_v3.1", "modalities": ["audio", "text"]}})
        async for msg in ws:
            if msg.type != WSMsgType.TEXT:
                continue
            try:
                ev = json.loads(msg.data)
            except Exception:
                continue
            t = ev.get("type")
            if t == "session.update":
                s = ev.get("session") or {}
                session.update(s)
                if s.get("voice") == "bad-voice":
                    await ws.send_json({"type": "error", "error": {"type": "invalid_request_error", "message": "invalid voice: bad-voice (mock)"}})
                    continue
                sess = {"id": "sess_mock", "model": model}
                sess.update(session)
                await ws.send_json({"type": "session.updated", "session": sess})
            elif t == "conversation.item.create":
                try:
                    last_text = ev["item"]["content"][0]["text"]
                except Exception:
                    last_text = ""
                _log({"t": time.strftime("%H:%M:%S"), "event": "item", "model": model, "voice": session.get("voice"), "rate": session.get("speech_rate"), "instructions": (session.get("instructions") or "")[:160], "prompt": last_text[:260], "prompt_len": len(last_text)})
            elif t == "response.create":
                line = last_text.split("\n", 1)[1] if "\n" in last_text else last_text
                if "FAIL" in line:
                    await ws.send_json({"type": "error", "error": {"type": "server_error", "message": "mock failure requested"}})
                    continue
                sec = max(0.9, min(4.0, 0.5 + 0.06 * len(line)))
                pcm = make_pcm(sec)
                n = len(pcm)
                parts = [pcm[i * n // 4:(i + 1) * n // 4] for i in range(4)]
                for p in parts:
                    await ws.send_json({"type": "response.audio.delta", "delta": base64.b64encode(p).decode("ascii")})
                    await asyncio.sleep(0.02)
                await ws.send_json({"type": "response.audio_transcript.delta", "delta": line})
                await ws.send_json({"type": "response.audio_transcript.done", "transcript": line})
                await ws.send_json({"type": "response.done", "response": {"id": "resp_mock", "status": "completed", "output": [], "usage": {"input_tokens": 60 + len(last_text) // 4, "output_tokens": int(sec * 12), "output_tokens_details": {"audio_tokens": int(sec * 12)}}}})
                _log({"t": time.strftime("%H:%M:%S"), "event": "response", "model": model, "voice": session.get("voice"), "rate": session.get("speech_rate"), "line": line, "audio_sec": round(sec, 2), "pcm_bytes": len(pcm)})
        return ws
    return handler


async def main():
    if os.path.exists(LOG):
        os.remove(LOG)
    app = web.Application()
    app.router.add_get("/api-ws/v1/realtime", _mkws_route())
    app.router.add_get("/", lambda r: web.json_response({"ok": True, "service": "mock-qwen-realtime-ws"}))
    runner = web.AppRunner(app)
    await runner.setup()
    site = web.TCPSite(runner, "127.0.0.1", PORT)
    await site.start()
    print("mock qwen realtime ws listening on ws://127.0.0.1:%d/api-ws/v1/realtime" % PORT, flush=True)
    await asyncio.Event().wait()


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass