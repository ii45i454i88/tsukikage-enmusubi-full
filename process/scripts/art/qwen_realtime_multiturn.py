# -*- coding: utf-8 -*-
"""Qwen-Audio-Realtime 多轮短句（游戏台词风格）延迟/情感测试。"""
import asyncio, base64, json, os, sys, time, wave

sys.path.insert(0, r"D:\galagame\Build_Win_430\EdgeVoice\pydeps")
import aiohttp

KEY = os.environ.get("QWEN_API_KEY", "").strip()
MODEL = "qwen-audio-3.1-realtime-flash"
URL = f"wss://dashscope.aliyuncs.com/api-ws/v1/realtime?model={MODEL}"
OUT_DIR = r"D:\galagame\_art\qwen_test"
os.makedirs(OUT_DIR, exist_ok=True)

LINES = [
    ("01_happy", "请用开心、轻快、带笑意的语气，把下面这句台词原样念出来：哥哥，今天的晚饭交给我吧！"),
    ("02_gentle", "请用温柔、略带思念的语气，把下面这句台词原样念出来：没关系的……我一直都在。"),
    ("03_shy", "请用害羞、轻声细语的语气，把下面这句台词原样念出来：那个……谢谢你今天陪我看星星。"),
]


async def recv_json(ws, timeout):
    msg = await asyncio.wait_for(ws.receive(), timeout)
    if msg.type == aiohttp.WSMsgType.TEXT:
        return json.loads(msg.data)
    return {"type": "_" + msg.type.name}


async def main():
    if not KEY:
        print("NO KEY"); return 2
    async with aiohttp.ClientSession() as session:
        ws = await session.ws_connect(URL, headers={"Authorization": f"Bearer {KEY}", "User-Agent": "TsukikageCloudTTS/4.3.0 (probe)"}, timeout=aiohttp.ClientWSTimeout(ws_close=10), autoping=True, max_msg_size=0)
        first = await recv_json(ws, 10)
        print("first:", first.get("type"))
        t0 = time.time()
        await ws.send_json({"type": "session.update", "session": {
            "modalities": ["text", "audio"], "voice": "longanqian_v3.1",
            "instructions": "你是一位中文剧情声优。用户会指定情绪并给出一句台词，请严格按照指定情绪，用自然、富有感情的语气把台词原样念出来，只输出要朗读的台词本身，不要添加任何解释或回答。",
            "speech_rate": 1.05, "output_audio": {"language": "zh"}, "turn_detection": None}})
        while True:
            ev = await recv_json(ws, 20)
            if ev.get("type") == "session.updated":
                s = ev.get("session", {})
                print(f"session.updated voice={s.get('voice')} rate={s.get('speech_rate')} ({time.time()-t0:.2f}s)")
                break
            if ev.get("type") == "error":
                print("ERR", json.dumps(ev, ensure_ascii=False)[:400]); return 1
        for name, line in LINES:
            t1 = time.time()
            await ws.send_json({"type": "conversation.item.create", "item": {"type": "message", "role": "user", "content": [{"type": "input_text", "text": line}]}})
            await ws.send_json({"type": "response.create", "response": {"modalities": ["audio", "text"]}})
            pcm = bytearray(); tr = []; first_ms = None; done = None
            while True:
                ev = await recv_json(ws, 45)
                t = ev.get("type")
                if t == "response.audio.delta":
                    if first_ms is None: first_ms = (time.time() - t1) * 1000
                    pcm.extend(base64.b64decode(ev.get("delta", "")))
                elif t in ("response.audio_transcript.delta", "response.text.delta"):
                    tr.append(ev.get("delta", ""))
                elif t == "response.done":
                    done = ev.get("response", {}); break
                elif t == "error":
                    print("ERR", json.dumps(ev.get("error"), ensure_ascii=False)[:500]); break
            total = time.time() - t1
            dur = len(pcm) / 2 / 24000.0
            wav = os.path.join(OUT_DIR, f"qwen_line_{name}.wav")
            if len(pcm) > 1000:
                with wave.open(wav, "wb") as w:
                    w.setnchannels(1); w.setsampwidth(2); w.setframerate(24000); w.writeframes(bytes(pcm))
            usage = (done or {}).get("usage", {})
            print(f"[{name}] first_audio={first_ms:.0f}ms total={total:.2f}s audio={dur:.2f}s status={(done or {}).get('status')} in_tok={usage.get('input_tokens')} out_audio_tok={(usage.get('output_tokens_details') or {}).get('audio_tokens')}")
            print("   transcript:", "".join(tr).strip()[:120], "| wav:", os.path.getsize(wav) if os.path.exists(wav) else 0)
        await ws.close()
    return 0


if __name__ == "__main__":
    sys.exit(asyncio.run(main()))