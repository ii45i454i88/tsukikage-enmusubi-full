# -*- coding: utf-8 -*-
"""挑选演示/首屏样本：序章开头 8 句 + 三声线各情绪代表句，输出去重后的 sample_jobs.jsonl。"""
import json
picks = [("ch00", 1), ("ch00", 2), ("ch00", 3), ("ch00", 5), ("ch00", 9), ("ch00", 12), ("ch00", 15), ("ch00", 18),
         ("ch00", 64), ("ch00", 153), ("ch00", 249), ("ch00", 173), ("ch00", 198),
         ("ch01b", 62), ("ch05", 68), ("shio04", 18), ("sui07", 18)]
want = set(picks)
by_loc = {}
for ln in open(r"D:\galagame\VoiceTool\manifest\voice_lines.jsonl", encoding="utf-8"):
    r = json.loads(ln)
    loc = (r["chapter"], r["line"])
    if loc in want and loc not in by_loc:
        by_loc[loc] = r
V = {"barbara": "hydro_083", "columbia": "hydro_022", "paimon": "paimon"}
INS = {
    "happy": "用开心、明快的语气说", "gentle": "用温柔、柔和的语气说", "shy": "用害羞、轻声的语气说",
    "sad": "用难过、失落的语气说", "surprise": "用惊讶的语气说", "angry": "用有点生气的语气说", "neutral": "用自然、口语化的语气说",
}
NINS = {
    "happy": "用轻快、带笑意的旁白语气说", "gentle": "用平静、柔和的旁白语气说", "shy": "用轻柔、略带羞意的旁白语气说",
    "sad": "用低沉、感伤的旁白语气说", "surprise": "用略带惊讶的旁白语气说", "angry": "用严肃、压抑着怒意的旁白语气说", "neutral": "用自然、平稳的旁白语气说",
}
DV = {"小穗": "barbara", "悠": "columbia", "小汐": "paimon", "旁白": "columbia", "其他": "barbara"}
out = []
for loc in picks:
    r = by_loc.get(loc)
    if not r:
        print("MISSING", loc); continue
    dv = DV[r["role"]]
    ins = (NINS if r["role"] == "旁白" else INS)[r["emo"]]
    j = {"key": r["key"], "ph": "%s:%d %s " % (r["chapter"], r["line"], r["who"]), "who": r["who"], "role": r["role"],
         "voice": dv, "cosyId": V[dv], "emo": r["emo"], "instruct": ins, "text": r["text"],
         "chapter": r["chapter"], "line": r["line"]}
    out.append(j)
    print(len(out), loc, r["who"], dv, r["emo"], r["text"][:30])
with open(r"D:\galagame\VoiceTool\manifest\sample_jobs.jsonl", "w", encoding="utf-8") as fp:
    for j in out:
        fp.write(json.dumps(j, ensure_ascii=False) + "\n")
print("total", len(out))