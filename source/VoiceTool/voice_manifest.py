# -*- coding: utf-8 -*-
"""V4.2.8 语音工程：扫描全部剧本 → 为每一句台词推断情绪 / 归属角色 / 声线 → 输出去重后的批量渲染任务表。
输出：
  manifest/voice_jobs.jsonl     去重后的全部待渲染句（14,681 条）
  manifest/voice_lines.jsonl    逐句（含重复，26,721 条）带 key 的完整清单
  manifest/voice_stats.json     统计
约定：
  key    = sha1(who + "|" + text)[:16]           （Unity / 网页 / 批处理共用同一稳定键）
  声线   短名 barbara / columbia / paimon ↔ CosyVoice3 声线 id：hydro_083 / hydro_022 / paimon
"""
import json, os, glob, re, hashlib, collections, sys

STORY = r"D:\galagame\GameWeb\Assets\Resources\Story"
OUT = r"D:\galagame\VoiceTool\manifest"
os.makedirs(OUT, exist_ok=True)

VOICE_SHORT_NAMES = {"barbara": "芭芭拉", "columbia": "哥伦比娅", "paimon": "派蒙"}
VOICE_COSY_ID = {"barbara": "hydro_083", "columbia": "hydro_022", "paimon": "paimon"}
DEFAULT_ROLE_VOICE = {"小穗": "barbara", "悠": "columbia", "小汐": "paimon", "旁白": "columbia", "其他": "barbara"}

INSTRUCT = {
    "happy":    "用开心、明快的语气说",
    "gentle":   "用温柔、柔和的语气说",
    "shy":      "用害羞、轻声的语气说",
    "sad":      "用难过、失落的语气说",
    "surprise": "用惊讶的语气说",
    "angry":    "用有点生气的语气说",
    "neutral":  "用自然、口语化的语气说",
}
NARRATION_INSTRUCT = {
    "happy":    "用轻快、带笑意的旁白语气说",
    "gentle":   "用平静、柔和的旁白语气说",
    "shy":      "用轻柔、略带羞意的旁白语气说",
    "sad":      "用低沉、感伤的旁白语气说",
    "surprise": "用略带惊讶的旁白语气说",
    "angry":    "用严肃、压抑着怒意的旁白语气说",
    "neutral":  "用自然、平稳的旁白语气说",
}

EXPLICIT = {"smile": "happy", "happy": "happy", "shy": "shy", "sad": "sad", "surprise": "surprise", "angry": "angry", "blink": "gentle"}


def role_of(who):
    w = (who or "").strip()
    if w in ("小穗", "悠", "小汐"):
        return w
    if w == "" or w == "旁白":
        return "旁白"
    return "其他"


def infer_emotion(who, text, raw_emo):
    e = (raw_emo or "").strip().lower()
    if e in EXPLICIT:
        return EXPLICIT[e], "script"
    t = text or ""
    if re.search(r"(笨蛋|混蛋|讨厌死了|烦死|闭嘴|可恶|气死|过分|太过分|不许|不准|哼[！!])", t):
        return "angry", "text"
    if re.search(r"(呜|呜呜|对不起|抱歉|难过|想哭|寂寞|舍不得|不要走|别走|永别|眼泪|哭了|伤心|孤单|再也见不到|离开我)", t):
        return "sad", "text"
    if re.search(r"(？！|\?!|诶[？?]|欸[？?]|咦[？?]|哎[？?]|真的吗|怎么会|不会吧|竟然|居然|骗人|骗人的吧|怎么会这样)", t):
        return "surprise", "text"
    if re.search(r"(才不是|才没有|别说了|不许看|不准看|好害羞|好难为情|脸红|（脸红|人家才|别、别)", t):
        return "shy", "text"
    if re.search(r"(哈哈|嘿嘿|嘻嘻|太好了|好开心|开心|高兴|太棒|真棒|干杯|万岁|呀呼|好耶)", t):
        return "happy", "text"
    if re.search(r"[！!]", t) and re.search(r"(吧|呀|哦|啦|呢|嘛|啊|哟|咯)[！!]+[」”\"』）)]*$", t):
        return ("happy", "text")
    if role_of(who) == "旁白":
        return ("gentle", "ctx")
    if re.search(r"(谢谢|拜托|请问|辛苦了|加油|没关系|慢点|小心|保重|晚安|早上好|早安)", t):
        return ("gentle", "text")
    return ("neutral", "ctx")


def instruct_for(role, emo):
    return (NARRATION_INSTRUCT if role == "旁白" else INSTRUCT)[emo]


def key_of(who, text):
    return hashlib.sha1(((who or "") + "|" + (text or "")).encode("utf-8")).hexdigest()[:16]


def main():
    files = sorted(glob.glob(os.path.join(STORY, "*.json")))
    lines_out = []
    jobs = {}
    job_order = []
    stats = collections.Counter()
    emo_stats = collections.Counter()
    src_stats = collections.Counter()
    chars = 0
    for f in files:
        j = json.load(open(f, encoding="utf-8"))
        chap = j.get("id") or os.path.splitext(os.path.basename(f))[0]
        title = j.get("title", "")
        for idx, ln in enumerate(j.get("lines", [])):
            t = (ln.get("text") or "").strip()
            if not t:
                continue
            who = (ln.get("who") or "").strip() or "旁白"
            role = role_of(who)
            raw_emo = ln.get("emo") or ""
            emo, src = infer_emotion(who, t, raw_emo)
            key = key_of(who, t)
            rec = {"key": key, "chapter": chap, "line": idx, "who": who, "role": role, "text": t,
                   "rawEmo": raw_emo, "emo": emo, "emoSrc": src}
            lines_out.append(rec)
            stats["lines"] += 1; chars += len(t); emo_stats[emo] += 1; src_stats[src] += 1
            if key not in jobs:
                voice = DEFAULT_ROLE_VOICE[role]
                jobs[key] = {"key": key, "who": who, "role": role, "voice": voice, "voiceName": VOICE_SHORT_NAMES[voice],
                             "cosyId": VOICE_COSY_ID[voice], "emo": emo, "instruct": instruct_for(role, emo),
                             "text": t, "chapter": chap, "line": idx}
                job_order.append(key)
    # 统计
    est_sec = chars / 4.3
    per_voice = collections.Counter(jobs[k]["voice"] for k in job_order)
    per_voice_chars = collections.Counter()
    for k in job_order:
        per_voice_chars[jobs[k]["voice"]] += len(jobs[k]["text"])
    summary = {
        "storyFiles": len(files),
        "lines": stats["lines"], "uniqueLines": len(job_order), "chars": chars,
        "uniqueChars": sum(len(jobs[k]["text"]) for k in job_order),
        "estAudioHoursAllLines": round(est_sec / 3600, 1),
        "estRenderHoursAt80sPerClipUnique": round(len(job_order) * 80 / 3600, 1),
        "emotion": dict(emo_stats.most_common()), "emotionSource": dict(src_stats),
        "uniqueByVoice": dict(per_voice), "uniqueCharsByVoice": dict(per_voice_chars),
        "voices": {"barbara": "hydro_083", "columbia": "hydro_022", "paimon": "paimon"},
        "defaultRoleVoice": DEFAULT_ROLE_VOICE,
    }
    with open(os.path.join(OUT, "voice_jobs.jsonl"), "w", encoding="utf-8") as fp:
        for k in job_order:
            fp.write(json.dumps(jobs[k], ensure_ascii=False) + "\n")
    with open(os.path.join(OUT, "voice_lines.jsonl"), "w", encoding="utf-8") as fp:
        for r in lines_out:
            fp.write(json.dumps(r, ensure_ascii=False) + "\n")
    json.dump(summary, open(os.path.join(OUT, "voice_stats.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(json.dumps(summary, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()