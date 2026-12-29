# -*- coding: utf-8 -*-
"""Qwen-Audio-Realtime (qwen-audio-3.1-realtime-flash) API Key 连通性 & 文本→语音 测试。
用法（嵌入式 python + pydeps 里的 aiohttp）:
  $env:QWEN_API_KEY='sk-...'
  python qwen_realtime_probe.py [--synth]
"""
import asyncio, base64, json, os, sys, time, wave, struct

sys.path.insert(0, r"D:\galagame\Build_Win_430\EdgeVoice\pydeps")
import aiohttp

KEY = os.environ.get("QWEN_API_KEY", "").strip()
MODEL = "qwen-audio-3.1-realtime-flash"
UA = "TsukikageCloudTTS/4.3.0 (probe)"
ENDPOINTS = [
    ("北京 dashscope.aliyuncs.com", f"wss://dashscope.aliyuncs.com/api-ws/v1/realtime?model={MODEL}"),
    ("新加坡 dashscope-intl.aliyuncs.com", f"wss://dashscope-intl.aliyuncs.com/api-ws/v1/realtime?model={MODEL}"),
    ("新加坡 maas.qwencloudapi.com", f"wss://ap-southeast-1.maas.qwencloudapi.com/api-ws/v1/realtime?model={MODEL}"),
]
OUT_DIR = r"D:\galagame\_art\qwen_test"
os.makedirs(OUT_DIR, exist_ok=True)


async def recv_json(ws, timeout):
    msg = await asyncio.wait_for(ws.receive(), timeout)
    if msg.type == aiohttp.WSMsgType.TEXT:
        return json.loads(msg.data)
    if msg.type == aiohttp.WSMsgType.BINARY:
        return {"type": "_binary", "len": len(msg.data)}
    return {"type": "_" + msg.type.name, "data": str(msg.data)[:200]}


async def probe(session, name, url):
    t0 = time.time()
    try:
        ws = await session.ws_connect(url, headers={"Authorization": f"Bearer {KEY}", "User-Agent": UA}, timeout=15, autoping=True)
    except aiohttp.WSServerHandshakeError as e:
        body = ""
        try:
            body = (await e.text())[:400].replace("\n", " ")
        except Exception:
            pass
        print(f"[HANDSHAKE-FAIL] {name}: HTTP {e.status} {e.message} | {body}")
        return False
    except Exception as e:
        print(f"[CONN-ERROR] {name}: {type(e).__name__}: {e}")
        return False
    print(f"[OPEN] {name} in {(time.time()-t0)*1000:.0f} ms")
    try:
        ev = await recv_json(ws, 10)
        t = ev.get("type")
        if t == "session.created":
            s = ev.get("session", {})
            print(f"  session.created: model={s.get('model')} voice={s.get('voice')} modalities={s.get('modalities')} id={s.get('id')}")
        else:
            print("  first event:", json.dumps(ev, ensure_ascii=False)[:500])
    except Exception as e:
        print("  no session.created:", type(e).__name__, e)
    try:
        await ws.close()
    except Exception:
        pass
    return True


async def synthesize(session, name, url):
    print(f"\n=== SYNTH TEST on {name} ===")
    ws = await session.ws_connect(url, headers={"Authorization": f"Bearer {KEY}", "User-Agent": UA}, timeout=20, autoping=True, max_msg_size=0)
    t0 = time.time()
    first = await recv_json(ws, 10)
    print("first:", first.get("type"))
    if first.get("type") == "error":
        print("  error:", json.dumps(first.get("error"), ensure_ascii=False)[:400])
        await ws.close()
        return
    # 1) 首次 session.update：文本+音频输出，push-to-talk（turn_detection=null），指定 3.1 默认音色，中文输出
    await ws.send_json({
        "type": "session.update",
        "session": {
            "modalities": ["text", "audio"],
            "voice": "longanqian_v3.1",
            "instructions": "你是一位温柔的中文声优。用户说什么你就用自然、有感情的中文语气把内容念出来，只输出要朗读的内容本身，不要添加任何解释、开场白或回答。",
            "speech_rate": 1.0,
            "output_audio": {"language": "zh"},
            "turn_detection": None,
        },
    })
    # 等到 session.updated（或 error）
    while True:
        ev = await recv_json(ws, 20)
        t = ev.get("type")
        if t == "session.updated":
            s = ev.get("session", {})
            print(f"  session.updated: voice={s.get('voice')} modalities={s.get('modalities')} speech_rate={s.get('speech_rate')} turn_detection={s.get('turn_detection')} ({time.time()-t0:.2f}s)")
            break
        if t == "error":
            print("  session.update error:", json.dumps(ev.get("error"), ensure_ascii=False)[:600])
            await ws.close()
            return
        print("  (event)", t)
    # 2) 注入用户文本 + 触发推理
    text = "海风轻轻吹过，夜色温柔地落了下来。……你来了。今天的夜色，和那天一样温柔。"
    t1 = time.time()
    await ws.send_json({"type": "conversation.item.create", "item": {"type": "message", "role": "user", "content": [{"type": "input_text", "text": f"请把下面这句话用温柔、略带思念的语气念出来：{text}"}]}})
    await ws.send_json({"type": "response.create", "response": {"modalities": ["audio", "text"]}})
    pcm = bytearray()
    transcripts = []
    first_audio_ms = None
    done = None
    while True:
        ev = await recv_json(ws, 45)
        t = ev.get("type")
        if t == "response.audio.delta":
            if first_audio_ms is None:
                first_audio_ms = (time.time() - t1) * 1000
            pcm.extend(base64.b64decode(ev.get("delta", "")))
        elif t == "response.audio_transcript.delta" or t == "response.text.delta":
            transcripts.append(ev.get("delta", ""))
        elif t == "response.audio_transcript.done":
            pass
        elif t == "response.output_item.done":
            item = ev.get("item", {})
            if item.get("type") == "message":
                for c in item.get("content", []) or []:
                    if c.get("transcript"):
                        transcripts.append("\n[transcript] " + c.get("transcript"))
        elif t == "response.done":
            done = ev.get("response", {})
            break
        elif t == "error":
            print("  ERROR event:", json.dumps(ev.get("error"), ensure_ascii=False)[:600])
            break
    total = time.time() - t1
    audio_sec = len(pcm) / 2 / 24000.0
    print(f"  audio pcm bytes={len(pcm)} -> {audio_sec:.2f}s @24kHz mono 16bit; first-audio={('%.0f ms' % first_audio_ms) if first_audio_ms else 'n/a'}; total={total:.2f}s")
    print("  transcript:", "".join(transcripts).strip()[:300])
    if done:
        print("  response status:", done.get("status"), "usage:", json.dumps(done.get("usage"), ensure_ascii=False)[:400])
        # 打印输出项结构摘要
        for it in done.get("output", []) or []:
            ctypes = [c.get("type") for c in (it.get("content") or [])]
            print("   out item:", it.get("type"), it.get("role"), ctypes)
    if len(pcm) > 1000:
        wav_path = os.path.join(OUT_DIR, "qwen_realtime_31_flash_test.wav")
        with wave.open(wav_path, "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(24000)
            w.writeframes(bytes(pcm))
        print("  saved:", wav_path, os.path.getsize(wav_path), "bytes")
        # 音量粗检
        import array
        a = array.array("h"); a.frombytes(bytes(pcm[: len(pcm) // 2 * 2]))
        peak = max(abs(x) for x in a[::37]) if a else 0
        print("  peak amplitude sample:", peak)
    try:
        await ws.close()
    except Exception:
        pass


async def main():
    if not KEY:
        print("NO KEY"); return 2
    print("key format:", KEY[:6] + "…" + KEY[-4:], "len=", len(KEY))
    async with aiohttp.ClientSession() as session:
        ok = []
        for name, url in ENDPOINTS:
            if await probe(session, name, url):
                ok.append((name, url))
        print("\nreachable endpoints:", [n for n, _ in ok])
        if ok and "--synth" in sys.argv:
            await synthesize(session, ok[0][0], ok[0][1])
    return 0


if __name__ == "__main__":
    sys.exit(asyncio.run(main()))