# -*- coding: utf-8 -*-
"""生成 edge-tts 全部声线清单（309 条）→ Unity Resources/Voice/edge_voices.json 与网页版 tts/edge_voices.json。
用法: python gen_edge_voices.py
"""
import asyncio, json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "pydeps"))
import edge_tts  # noqa: E402

OUT_UNITY = r"D:\galagame\GameWeb\Assets\Resources\Voice\edge_voices.json"
OUT_WEB = r"D:\galagame\WebTTS\edge\edge_voices.json"

ZH_LABELS = {
    "zh-CN-XiaoxiaoNeural": "晓晓 · 温暖女声（大陆）",
    "zh-CN-XiaoyiNeural": "晓伊 · 活泼女声（大陆）",
    "zh-CN-YunjianNeural": "云健 · 激昂男声（大陆）",
    "zh-CN-YunxiNeural": "云希 · 阳光男声（大陆）",
    "zh-CN-YunxiaNeural": "云夏 · 可爱少年（大陆）",
    "zh-CN-YunyangNeural": "云扬 · 专业男声（大陆）",
    "zh-CN-liaoning-XiaobeiNeural": "晓北 · 幽默女声（东北）",
    "zh-CN-shaanxi-XiaoniNeural": "晓妮 · 明亮女声（陕西）",
    "zh-HK-HiuGaaiNeural": "曉佳 · 粤语女声（香港）",
    "zh-HK-HiuMaanNeural": "曉曼 · 粤语女声（香港）",
    "zh-HK-WanLungNeural": "雲龍 · 粤语男声（香港）",
    "zh-TW-HsiaoChenNeural": "曉臻 · 台湾女声",
    "zh-TW-HsiaoYuNeural": "曉雨 · 台湾女声",
    "zh-TW-YunJheNeural": "雲哲 · 台湾男声",
}
LOCALE_CN = {
    "zh-CN": "中文（大陆）", "zh-HK": "中文（粤语·香港）", "zh-TW": "中文（台湾）",
}

# 常用外语声线排前面：英语(美/英/澳/加)、日语、韩语，其余按 locale 排序
LOCALE_RANK = {
    "zh-CN": 0, "zh-HK": 1, "zh-TW": 2,
    "en-US": 10, "en-GB": 11, "en-AU": 12, "en-CA": 13, "en-IN": 14,
    "ja-JP": 20, "ko-KR": 21,
}


async def main():
    raw = await edge_tts.list_voices()
    voices = []
    for v in raw:
        short = v.get("ShortName") or ""
        locale = v.get("Locale") or ""
        gender = v.get("Gender") or ""
        tag = v.get("VoiceTag") or {}
        pers = tag.get("VoicePersonalities") or []
        friendly = (v.get("FriendlyName") or "").replace("Microsoft ", "").strip()
        # FriendlyName 形如: Xiaoxiao Online (Natural) - Chinese (Mainland)
        name_part = friendly.split(" Online")[0].strip() or short
        locale_name = (friendly.split(" - ")[-1].strip() if " - " in friendly else locale)
        if short in ZH_LABELS:
            label = ZH_LABELS[short]
            locale_name = LOCALE_CN.get(locale, locale_name)
        else:
            g = {"Female": "女声", "Male": "男声"}.get(gender, "")
            label = "%s · %s%s" % (name_part, locale_name, (" · " + g) if g else "")
        voices.append({
            "name": short, "locale": locale, "localeName": locale_name,
            "gender": gender, "label": label, "friendly": friendly,
            "personalities": ", ".join(pers),
            "cn": 1 if locale.startswith("zh") else 0,
            "rank": LOCALE_RANK.get(locale, 50),
        })
    voices.sort(key=lambda x: (x["rank"], x["locale"], x["name"]))
    doc = {"version": "4.2.9", "source": "edge-tts", "count": len(voices),
           "defaults": {"小穗": "zh-CN-XiaoyiNeural", "悠": "zh-CN-XiaoxiaoNeural",
                        "小汐": "zh-CN-YunxiaNeural", "旁白": "zh-CN-XiaoxiaoNeural",
                        "其他": "zh-CN-XiaoyiNeural"},
           "voices": voices}
    for p in (OUT_UNITY, OUT_WEB):
        os.makedirs(os.path.dirname(p), exist_ok=True)
        json.dump(doc, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print("wrote", p, len(voices))
    zh = [v for v in voices if v["cn"]]
    print("zh voices:", len(zh), "total:", len(voices))
    for v in voices[:16]:
        print(" ", v["name"], "|", v["label"])


if __name__ == "__main__":
    asyncio.run(main())