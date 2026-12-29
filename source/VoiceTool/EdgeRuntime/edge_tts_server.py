# -*- coding: utf-8 -*-
"""月影缘结 V4.3.1 · 本地常驻语音合成服务（Windows 版随包运行时）

用法：python.exe edge_tts_server.py
协议：stdin/stdout 每行一个 JSON（UTF-8）
  1) edge-tts 请求
     {"id":1,"text":"...","voice":"zh-CN-XiaoxiaoNeural","rate":"+0%","pitch":"+0Hz","volume":"+0%","out":"C:\\...\\x.wav"}
  2) 云端 API 请求（按 "provider" 分发；缺省 openai 兼容旧版）
     {"id":2,"engine":"cloud","provider":"openai|azure|qwen-tts|qwen-realtime|volcengine",
      "text":"...","voice":"...","who":"小穗","url":"...","key":"...","appId":"...","model":"...",
      "format":"mp3|wav","speed":1.0,"instructions":"","out":"C:\\...\\x.wav"}

  服务商说明（V4.3.1）：
   · openai       OpenAI 兼容 POST {url}/audio/speech（OpenAI / 硅基流动 / one-api / new-api / 302.AI …）
   · azure        Azure OpenAI POST {endpoint}/openai/deployments/{部署名}/audio/speech?api-version=2024-10-21（请求头 api-key）
   · qwen-tts     阿里云百炼 Qwen-TTS 原生 HTTP POST {url}/api/v1/services/aigc/multimodal-generation/generation
   · qwen-realtime 阿里云百炼 Qwen-Audio-Realtime WebSocket（wss://dashscope.aliyuncs.com/api-ws/v1/realtime?model=…）
   · volcengine   火山引擎豆包语音合成 HTTP POST https://openspeech.bytedance.com/api/v1/tts（Authorization: Bearer;{token} + AppID）

  响应  {"id":1,"ok":true,"out":"...","ms":1234,"sec":1.23,"engine":"cloud","provider":"qwen-realtime"}
        {"id":1,"ok":false,"error":"..."}
启动完成后输出一行 {"ready":true,"engine":"edge-tts 7.4.3","providers":[...],"pid":1234}
"""
import sys, os, json, asyncio, time, array, wave, traceback, ssl, urllib.request, urllib.error, urllib.parse, base64, uuid

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, os.path.join(HERE, "pydeps")):
    if p not in sys.path:
        sys.path.insert(0, p)

try:
    sys.stdin.reconfigure(encoding="utf-8", errors="replace")
    sys.stdout.reconfigure(encoding="utf-8", line_buffering=True)
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

import edge_tts
import miniaudio

SAMPLE_RATE = 24000
UA = "TsukiCloudTTS/4.3.1"
PROVIDERS = ("openai", "azure", "qwen-tts", "qwen-realtime", "volcengine")

SYS_INSTR = ("你是一位中文剧情声优，正在为视觉小说配音。用户会指定情绪并给出一句台词，"
             "请严格按照指定情绪，用自然、富有感情的语气把台词原样念出来，只输出要朗读的台词本身，"
             "不要添加任何解释、开场白或回答。")
ROLE_TONE = {
    "小穗": "当前角色：小穗，活泼开朗、带点俏皮的少女。",
    "悠": "当前角色：悠，温柔安静、略带思念的姐姐。",
    "小汐": "当前角色：小汐，天真烂漫、元气满满的小女孩。",
    "旁白": "当前身份：旁白，平静温柔地叙述故事。",
    "其他": "当前是配角台词，自然演绎即可。",
}


def emit(obj):
    sys.stdout.write(json.dumps(obj, ensure_ascii=False) + "\n")
    sys.stdout.flush()


def _write_wav_from_audio_file(in_path, out_wav):
    """用 miniaudio 把任意受支持的音频文件（mp3 / wav / flac）解码为 24kHz 单声道 16bit WAV。"""
    dec = miniaudio.decode_file(
        in_path,
        output_format=miniaudio.SampleFormat.SIGNED16,
        nchannels=1,
        sample_rate=SAMPLE_RATE,
    )
    pcm = array.array("h", dec.samples)
    if len(pcm) < 600:  # 少于 0.025 秒视为空音频
        raise RuntimeError("empty audio (%d samples)" % len(pcm))
    tmp = out_wav + ".tmp"
    w = wave.open(tmp, "wb")
    try:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SAMPLE_RATE)
        w.writeframes(pcm.tobytes())
    finally:
        w.close()
    os.replace(tmp, out_wav)
    return len(pcm) / float(SAMPLE_RATE)


def _write_wav_from_pcm16(pcm_bytes, out_wav):
    """把 24kHz 单声道 16bit 小端 PCM 写成 WAV。"""
    if len(pcm_bytes) % 2:
        pcm_bytes = pcm_bytes[:-1]
    if len(pcm_bytes) < 1200:
        raise RuntimeError("empty audio (%d bytes pcm)" % len(pcm_bytes))
    tmp = out_wav + ".tmp"
    w = wave.open(tmp, "wb")
    try:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SAMPLE_RATE)
        w.writeframes(pcm_bytes)
    finally:
        w.close()
    os.replace(tmp, out_wav)
    return len(pcm_bytes) / 2.0 / SAMPLE_RATE


def _write_audio_bytes(data, out_wav, ext_hint=""):
    """自动识别二进制音频：RIFF→wav、fLaC→flac、ID3/0xFFEx→mp3，其余按 24kHz PCM 包 WAV。"""
    if not data or len(data) < 200:
        raise RuntimeError("empty audio response (%d bytes)" % len(data or b""))
    head = data[:4]
    if head == b"RIFF":
        part = out_wav + ".part.wav"
        try:
            with open(part, "wb") as f:
                f.write(data)
            return _write_wav_from_audio_file(part, out_wav)
        finally:
            try:
                os.remove(part)
            except OSError:
                pass
    if head == b"fLaC":
        part = out_wav + ".part.flac"
    elif data[:3] == b"ID3" or (len(data) > 1 and data[0] == 0xFF and (data[1] & 0xE0) == 0xE0):
        part = out_wav + ".part.mp3"
    else:
        # 未知容器且提示不是 mp3/flac：按裸 PCM（24kHz s16le 单声道）处理
        if (ext_hint or "").lower() in ("mp3", "flac", "wav"):
            part = out_wav + ".part." + ext_hint.lower()
        else:
            return _write_wav_from_pcm16(data, out_wav)
    try:
        with open(part, "wb") as f:
            f.write(data)
        return _write_wav_from_audio_file(part, out_wav)
    finally:
        try:
            os.remove(part)
        except OSError:
            pass


def _http_post(url, body, headers, timeout=60):
    data = json.dumps(body, ensure_ascii=False).encode("utf-8")
    r = urllib.request.Request(url, data=data, headers=headers, method="POST")
    ctx = ssl.create_default_context()
    try:
        with urllib.request.urlopen(r, timeout=timeout, context=ctx) as resp:
            return resp.status, resp.headers.get("Content-Type", "") or "", resp.read()
    except urllib.error.HTTPError as he:
        detail = ""
        try:
            detail = he.read(800).decode("utf-8", "replace")
        except Exception:
            pass
        # 百炼/火山等返回 JSON 错误体时提取可读 message
        try:
            j = json.loads(detail)
            msg = j.get("message") or (j.get("error") or {}).get("message") or ""
            if msg:
                detail = msg
        except Exception:
            pass
        detail = " ".join(detail.split())[:260]
        raise RuntimeError("HTTP %s %s" % (he.code, detail))
    except urllib.error.URLError as ue:
        raise RuntimeError("network error: %s" % (str(ue.reason)[:200],))


def _http_get(url, timeout=40):
    r = urllib.request.Request(url, headers={"User-Agent": UA})
    ctx = ssl.create_default_context()
    try:
        with urllib.request.urlopen(r, timeout=timeout, context=ctx) as resp:
            return resp.read()
    except urllib.error.HTTPError as he:
        raise RuntimeError("download HTTP %s" % he.code)
    except urllib.error.URLError as ue:
        raise RuntimeError("download network error: %s" % (str(ue.reason)[:160],))


def _req_speed(req):
    try:
        speed = float(req.get("speed") or 1.0)
    except (TypeError, ValueError):
        speed = 1.0
    return speed


# ------------------------------------------------------------------ 云端 API · 端点规范化

def norm_provider(p):
    p = (p or "").strip().lower()
    return p if p in PROVIDERS else "openai"


def cloud_endpoint(base):
    """OpenAI 兼容：把用户填写的「接口地址」规范化为 /audio/speech 的完整地址。
    https://api.openai.com/v1            -> https://api.openai.com/v1/audio/speech
    https://x.com/v1/audio/speech        -> 原样
    https://x.com                        -> https://x.com/v1/audio/speech
    """
    b = (base or "").strip().rstrip("/")
    if not b:
        raise ValueError("missing cloud api url")
    low = b.lower()
    if low.endswith("/audio/speech"):
        return b
    if "/v1" in low:
        return b + "/audio/speech"
    return b + "/v1/audio/speech"


def azure_endpoint(base, deployment):
    b = (base or "").strip().rstrip("/")
    if not b:
        raise ValueError("missing azure endpoint")
    low = b.lower()
    if "/audio/speech" in low:
        if "api-version" in low:
            return b
        return b + ("&" if "?" in b else "?") + "api-version=2024-10-21"
    dep = urllib.parse.quote((deployment or "").strip())
    if not dep:
        raise ValueError("missing azure deployment (model)")
    return b + "/openai/deployments/" + dep + "/audio/speech?api-version=2024-10-21"


def qwen_tts_endpoint(base):
    b = (base or "https://dashscope.aliyuncs.com").strip().rstrip("/")
    low = b.lower()
    if low.endswith("/multimodal-generation/generation"):
        return b
    if low.endswith("/api/v1"):
        return b + "/services/aigc/multimodal-generation/generation"
    return b + "/api/v1/services/aigc/multimodal-generation/generation"


def qwen_realtime_url(base, model):
    b = (base or "wss://dashscope.aliyuncs.com/api-ws/v1/realtime").strip()
    if b.lower().startswith("https://"):
        b = "wss://" + b[8:]
    elif b.lower().startswith("http://"):
        b = "ws://" + b[7:]
    b = b.split("?", 1)[0].rstrip("/")
    if not b.lower().endswith("/realtime"):
        b = b + "/api-ws/v1/realtime"
    m = (model or "").strip()
    if not m:
        raise ValueError("missing qwen realtime model")
    return b + "?model=" + urllib.parse.quote(m)


def volc_endpoint(base):
    b = (base or "https://openspeech.bytedance.com/api/v1/tts").strip().rstrip("/")
    low = b.lower()
    if low.endswith("/api/v1/tts"):
        return b
    if low.endswith("/api/v1"):
        return b + "/tts"
    return b + "/api/v1/tts"


# ------------------------------------------------------------------ 云端 API · 各家实现

def _cloud_openai(req, out_wav):
    """OpenAI 兼容 /audio/speech（V4.3.0 原逻辑）。"""
    url = cloud_endpoint(req.get("url"))
    key = (req.get("key") or "").strip()
    model = (req.get("model") or "").strip()
    voice = (req.get("voice") or "").strip()
    text = req.get("text") or ""
    fmt = (req.get("format") or "mp3").strip().lower()
    if fmt not in ("mp3", "wav", "flac"):
        fmt = "mp3"
    if not model:
        raise ValueError("missing cloud model")
    if not voice:
        raise ValueError("missing cloud voice")
    speed = max(0.25, min(4.0, round(_req_speed(req), 2)))

    body = {"model": model, "input": text, "voice": voice, "response_format": fmt, "speed": speed}
    instr = (req.get("instructions") or "").strip()
    # OpenAI gpt-4o-mini-tts 等模型支持 instructions 情感提示；tts-1 等不支持则不发送，避免 400
    if instr and "gpt-4o" in model.lower():
        body["instructions"] = instr
    headers = {"Content-Type": "application/json", "Accept": "*/*", "User-Agent": UA}
    if key:
        headers["Authorization"] = "Bearer " + key
    _st, ctype, audio = _http_post(url, body, headers, timeout=45)
    return _write_audio_bytes(audio, out_wav, fmt if fmt != "wav" else "wav")


def _cloud_azure(req, out_wav):
    """Azure OpenAI TTS：POST {endpoint}/openai/deployments/{部署名}/audio/speech?api-version=2024-10-21，请求头 api-key。"""
    key = (req.get("key") or "").strip()
    deployment = (req.get("model") or "").strip()
    voice = (req.get("voice") or "").strip()
    text = req.get("text") or ""
    fmt = (req.get("format") or "mp3").strip().lower()
    if fmt not in ("mp3", "wav", "flac"):
        fmt = "mp3"
    if not key:
        raise ValueError("missing azure api key")
    if not deployment:
        raise ValueError("missing azure deployment (model)")
    if not voice:
        raise ValueError("missing cloud voice")
    url = azure_endpoint(req.get("url"), deployment)
    speed = max(0.25, min(4.0, round(_req_speed(req), 2)))
    body = {"input": text, "voice": voice, "response_format": fmt, "speed": speed}
    instr = (req.get("instructions") or "").strip()
    if instr and "gpt-4o" in deployment.lower():
        body["instructions"] = instr
    headers = {"Content-Type": "application/json", "Accept": "*/*", "User-Agent": UA, "api-key": key}
    _st, ctype, audio = _http_post(url, body, headers, timeout=45)
    return _write_audio_bytes(audio, out_wav, fmt)


def _cloud_qwen_tts(req, out_wav):
    """阿里云百炼 Qwen-TTS 原生 HTTP（非流式）：返回 output.audio.data(base64) 或 output.audio.url，后者下载解码。"""
    key = (req.get("key") or "").strip()
    model = (req.get("model") or "").strip()
    voice = (req.get("voice") or "").strip()
    text = req.get("text") or ""
    if not key:
        raise ValueError("missing dashscope api key")
    if not model:
        raise ValueError("missing qwen tts model")
    if not voice:
        raise ValueError("missing cloud voice")
    url = qwen_tts_endpoint(req.get("url"))
    body = {"model": model, "input": {"text": text, "voice": voice, "language_type": "Chinese"}}
    headers = {"Content-Type": "application/json", "Accept": "application/json", "User-Agent": UA, "Authorization": "Bearer " + key}
    _st, _ct, raw = _http_post(url, body, headers, timeout=60)
    try:
        j = json.loads(raw.decode("utf-8", "replace"))
    except Exception:
        raise RuntimeError("qwen-tts 返回非 JSON：%s" % raw[:160])
    if j.get("code"):
        raise RuntimeError("qwen-tts %s: %s" % (j.get("code"), (j.get("message") or "")[:200]))
    au = ((j.get("output") or {}).get("audio")) or {}
    data_b64 = au.get("data") or ""
    if data_b64:
        try:
            return _write_audio_bytes(base64.b64decode(data_b64), out_wav)
        except RuntimeError:
            raise
        except Exception as e:
            raise RuntimeError("qwen-tts base64 解码失败：%s" % e)
    url2 = au.get("url") or ""
    if url2:
        audio = _http_get(url2, timeout=40)
        return _write_audio_bytes(audio, out_wav)
    raise RuntimeError("qwen-tts 未返回音频（%s）" % ((j.get("message") or "empty audio")[:120],))


async def _ws_recv_json(ws, timeout):
    import aiohttp
    msg = await asyncio.wait_for(ws.receive(), timeout)
    if msg.type == aiohttp.WSMsgType.TEXT:
        try:
            return json.loads(msg.data)
        except Exception:
            return {"type": "_text", "data": str(msg.data)[:200]}
    if msg.type == aiohttp.WSMsgType.BINARY:
        return {"type": "_binary", "len": len(msg.data)}
    if msg.type in (aiohttp.WSMsgType.CLOSE, aiohttp.WSMsgType.CLOSED, aiohttp.WSMsgType.CLOSING):
        return {"type": "_closed"}
    return {"type": "_" + msg.type.name}


async def _qwen_realtime_async(req, out_wav):
    import aiohttp
    key = (req.get("key") or "").strip()
    model = (req.get("model") or "").strip()
    voice = (req.get("voice") or "").strip() or "longanqian_v3.1"
    text = req.get("text") or ""
    who = (req.get("who") or "").strip()
    instr = (req.get("instructions") or "").strip()
    if not key:
        raise ValueError("missing dashscope api key")
    if not model:
        raise ValueError("missing qwen realtime model")
    url = qwen_realtime_url(req.get("url"), model)
    rate = max(0.5, min(2.0, round(_req_speed(req), 2)))
    sys_instr = SYS_INSTR + (ROLE_TONE.get(who, ROLE_TONE["其他"]) if who else "")
    if instr:
        sys_instr += " 本轮情绪要求：" + instr
    prompt = (instr + " " if instr else "") + "请把下面这句台词原样念出来，只输出台词本身，不要添加任何解释、开场白或回答：\n" + text
    headers = {"Authorization": "Bearer " + key, "User-Agent": UA}
    timeout = aiohttp.ClientWSTimeout(ws_close=8)
    async with aiohttp.ClientSession() as session:
        try:
            ws = await session.ws_connect(url, headers=headers, timeout=timeout, autoping=True, max_msg_size=0)
        except aiohttp.WSServerHandshakeError as e:
            raise RuntimeError("WebSocket 握手失败 HTTP %s（检查 API Key / 地域 / 模型名）" % e.status)
        try:
            ev = await _ws_recv_json(ws, 12)
            t = ev.get("type")
            if t == "error":
                err = ev.get("error") or {}
                raise RuntimeError("qwen-realtime: %s" % (err.get("message") or "error")[:200])
            await ws.send_json({"type": "session.update", "session": {
                "modalities": ["text", "audio"], "voice": voice, "instructions": sys_instr,
                "speech_rate": rate, "output_audio": {"language": "zh"}, "turn_detection": None,
            }})
            deadline = time.time() + 20
            while True:
                ev = await _ws_recv_json(ws, max(1.0, deadline - time.time()))
                t = ev.get("type")
                if t == "session.updated":
                    break
                if t == "error":
                    err = ev.get("error") or {}
                    raise RuntimeError("qwen-realtime session: %s" % (err.get("message") or "error")[:200])
                if t == "_closed":
                    raise RuntimeError("qwen-realtime 连接在 session.updated 前被关闭")
                if time.time() > deadline:
                    raise RuntimeError("qwen-realtime 等待 session.updated 超时")
            await ws.send_json({"type": "conversation.item.create", "item": {
                "type": "message", "role": "user", "content": [{"type": "input_text", "text": prompt}],
            }})
            await ws.send_json({"type": "response.create", "response": {"modalities": ["audio", "text"]}})
            pcm = bytearray()
            first_ms = 0
            t_start = time.time()
            deadline = time.time() + 60
            while True:
                ev = await _ws_recv_json(ws, max(1.0, deadline - time.time()))
                t = ev.get("type")
                if t == "response.audio.delta":
                    d = ev.get("delta") or ""
                    if d:
                        if not pcm:
                            first_ms = int((time.time() - t_start) * 1000)
                        try:
                            pcm.extend(base64.b64decode(d))
                        except Exception:
                            pass
                elif t == "response.done":
                    break
                elif t == "error":
                    err = ev.get("error") or {}
                    raise RuntimeError("qwen-realtime: %s" % (err.get("message") or "error")[:200])
                elif t == "_closed":
                    raise RuntimeError("qwen-realtime 连接在 response.done 前被关闭")
                if time.time() > deadline:
                    raise RuntimeError("qwen-realtime 等待 response.done 超时（已收到 %d 字节音频）" % len(pcm))
            if len(pcm) < 1200:
                raise RuntimeError("qwen-realtime 返回的音频为空或过短（%d 字节）" % len(pcm))
            sec = _write_wav_from_pcm16(bytes(pcm), out_wav)
            return sec, {"first_ms": first_ms}
        finally:
            try:
                await ws.close()
            except Exception:
                pass


def _cloud_qwen_realtime(req, out_wav):
    sec, _meta = asyncio.run(_qwen_realtime_async(req, out_wav))
    return sec


def _cloud_volcengine(req, out_wav):
    """火山引擎豆包语音合成 HTTP（v1）：Authorization: Bearer;{token}，JSON 返回 base64 mp3。"""
    key = (req.get("key") or "").strip()           # Access Token
    appid = (req.get("appId") or "").strip()
    cluster = (req.get("model") or "").strip() or "volcano_tts"
    voice = (req.get("voice") or "").strip()
    text = req.get("text") or ""
    if not key:
        raise ValueError("missing volcengine access token (API Key)")
    if not appid:
        raise ValueError("missing volcengine appId")
    if not voice:
        raise ValueError("missing cloud voice")
    url = volc_endpoint(req.get("url"))
    speed = max(0.1, min(2.0, round(_req_speed(req), 2)))
    body = {
        "app": {"appid": appid, "token": key, "cluster": cluster},
        "user": {"uid": "tsukikage-gal"},
        "audio": {"voice_type": voice, "encoding": "mp3", "speed_ratio": speed},
        "request": {"reqid": str(uuid.uuid4()), "text": text, "operation": "query"},
    }
    headers = {"Content-Type": "application/json", "Accept": "*/*", "User-Agent": UA, "Authorization": "Bearer;" + key}
    _st, _ct, raw = _http_post(url, body, headers, timeout=60)
    try:
        j = json.loads(raw.decode("utf-8", "replace"))
    except Exception:
        raise RuntimeError("volcengine 返回非 JSON：%s" % raw[:160])
    code = j.get("code")
    if code != 3000:
        raise RuntimeError("volcengine code=%s %s" % (code, (j.get("message") or "")[:200]))
    data_b64 = j.get("data") or ""
    if not data_b64:
        raise RuntimeError("volcengine 返回空音频（%s）" % ((j.get("message") or "")[:120],))
    try:
        audio = base64.b64decode(data_b64)
    except Exception as e:
        raise RuntimeError("volcengine base64 解码失败：%s" % e)
    return _write_audio_bytes(audio, out_wav, "mp3")


CLOUD_IMPL = {
    "openai": _cloud_openai,
    "azure": _cloud_azure,
    "qwen-tts": _cloud_qwen_tts,
    "qwen-realtime": _cloud_qwen_realtime,
    "volcengine": _cloud_volcengine,
}


def _cloud_tts(req, out_wav, provider=None):
    """按服务商分发云端 TTS。provider 缺省时看 req['provider']，再缺省 openai（兼容 V4.3.0 请求）。"""
    p = norm_provider(provider or req.get("provider"))
    impl = CLOUD_IMPL.get(p, _cloud_openai)
    return impl(req, out_wav), p


async def _synth(text, voice, rate, pitch, volume, out_wav, mp3_path):
    comm = edge_tts.Communicate(
        text, voice,
        rate=rate or "+0%", pitch=pitch or "+0Hz", volume=volume or "+0%",
        connect_timeout=10, receive_timeout=25, max_retries=2, retry_delay=0.6,
    )
    await comm.save(mp3_path)
    try:
        return _write_wav_from_audio_file(mp3_path, out_wav)
    finally:
        try:
            os.remove(mp3_path)
        except OSError:
            pass


def handle(req):
    rid = req.get("id")
    t0 = time.time()
    try:
        text = (req.get("text") or "").strip()
        voice = (req.get("voice") or "").strip()
        out_wav = req.get("out") or ""
        if not text or not voice or not out_wav:
            raise ValueError("missing text/voice/out")
        if not os.path.isdir(os.path.dirname(out_wav)):
            os.makedirs(os.path.dirname(out_wav), exist_ok=True)
        if (req.get("engine") or "").strip().lower() == "cloud":
            dur, provider = _cloud_tts(req, out_wav)
            emit({"id": rid, "ok": True, "out": out_wav, "sec": round(dur, 2), "ms": int((time.time() - t0) * 1000),
                  "engine": "cloud", "provider": provider})
            return
        mp3_path = out_wav + ".part.mp3"
        dur = asyncio.run(_synth(
            text, voice,
            req.get("rate"), req.get("pitch"), req.get("volume"),
            out_wav, mp3_path,
        ))
        emit({"id": rid, "ok": True, "out": out_wav, "sec": round(dur, 2), "ms": int((time.time() - t0) * 1000)})
    except Exception as e:  # noqa: BLE001
        detail = "%s: %s" % (type(e).__name__, str(e)[:300])
        emit({"id": rid, "ok": False, "error": detail, "ms": int((time.time() - t0) * 1000)})


def main():
    try:
        version = getattr(edge_tts, "__version__", "?")
    except Exception:
        version = "?"
    emit({"ready": True, "engine": "edge-tts " + str(version), "providers": list(PROVIDERS), "pid": os.getpid()})
    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
        try:
            req = json.loads(line)
        except Exception as e:  # noqa: BLE001
            emit({"id": None, "ok": False, "error": "bad json: " + str(e)[:200]})
            continue
        if req.get("cmd") == "quit":
            break
        if req.get("cmd") == "ping":
            emit({"id": req.get("id"), "ok": True, "pong": True})
            continue
        handle(req)


if __name__ == "__main__":
    try:
        main()
    except Exception:  # noqa: BLE001
        traceback.print_exc()
        sys.exit(1)