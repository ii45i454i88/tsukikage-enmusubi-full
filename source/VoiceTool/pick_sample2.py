# -*- coding: utf-8 -*-
"""第二批优先渲染列表：让小穗(芭芭拉)/小汐(派蒙)/旁白(哥伦比娅)三条声线与常见情绪先各有样本（已渲染的会自动跳过）。"""
import json
picks = [("ch00", 153), ("ch00", 249), ("ch00", 173), ("ch00", 198), ("ch00", 64), ("ch01b", 62),
         ("shio04", 18), ("sui07", 18), ("ch05", 68),
         ("ch00", 5), ("ch00", 9), ("ch00", 12), ("ch00", 15), ("ch00", 18)]
want = set(picks)
by_loc = {}
for ln in open(r"D:\galagame\VoiceTool\manifest\voice_lines.jsonl", encoding="utf-8"):
    r = json.loads(ln)
    loc = (r["chapter"], r["line"])
    if loc in want and loc not in by_loc:
        by_loc[loc] = r
V = {"barbara": "hydro_083", "columbia": "hydro_022", "paimon": "paimon"}
INS = {"happy": "用开心、明快的语气说", "gentle": "用温柔、柔和的语气说", "shy": "用害羞、轻声的语气说",
       "sad": "用难过、失落的语气说", "surprise": "用惊讶的语气说", "angry": "用有点生气的语气说", "neutral": "用自然、口语化的语气说"}
NINS = {"happy": "用轻快、带笑意的旁白语气说", "gentle": "用平静、柔和的旁白语气说", "shy": "用轻柔、略带羞意的旁白语气说",
        "sad": "用低沉、感伤的旁白语气说", "surprise": "用略带惊讶的旁白语气说", "angry": "用严肃、压抑着怒意的旁白语气说", "neutral": "用自然、平稳的旁白语气说"}
DV = {"小穗": "barbara", "悠": "columbia", "小汐": "paimon", "旁白": "columbia", "其他": "barbara"}
out = []
for loc in picks:
    r = by_loc.get(loc)
    if not r: print("MISSING", loc); continue
    dv = DV[r["role"]]
    out.append({"key": r["key"], "ph": "%s:%d %s " % (r["chapter"], r["line"], r["who"]), "who": r["who"], "role": r["role"],
                "voice": dv, "cosyId": V[dv], "emo": r["emo"], "instruct": (NINS if r["role"] == "旁白" else INS)[r["emo"]],
                "text": r["text"], "chapter": r["chapter"], "line": r["line"]})
with open(r"D:\galagame\VoiceTool\manifest\sample_jobs2.jsonl", "w", encoding="utf-8") as fp:
    for j in out: fp.write(json.dumps(j, ensure_ascii=False) + "\n")
print("jobs", len(out))
for j in out: print(" ", j["ph"], j["voice"], j["emo"], j["text"][:26])