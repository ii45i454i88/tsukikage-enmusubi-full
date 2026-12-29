# -*- coding: utf-8 -*-
import json
p = r"D:\galagame\Game\Assets\Resources\Story\endings.json"
data = json.load(open(p, encoding="utf-8"))
items = data["endings"]
items = [e for e in items if e.get("id") not in ("yan_together", "yan_cage", "yan_lost")]
items += [
    {
        "id": "yan_together",
        "title": "隐藏线 True End · 门锁之外",
        "category": "yandere",
        "secret": True,
        "hidden": False,
        "desc": "小穗终于把钥匙交给小汐。她们不再用门锁证明爱，而是用每一个愿意留下的清晨。月蚀之后，门开着，灯也开着，两个人都在。"
    },
    {
        "id": "yan_cage",
        "title": "隐藏线 Bad End · 只属于我们的房间",
        "category": "yandere",
        "secret": True,
        "hidden": False,
        "desc": "你替她们关上了门。窗帘再也没有拉开，学校再也没有她们的名字。她们只剩下彼此，也只剩下一间没有出口的房间。"
    },
    {
        "id": "yan_lost",
        "title": "隐藏线 Bad End · 红线断口",
        "category": "yandere",
        "secret": True,
        "hidden": False,
        "desc": "你拨通了电话，却把两个人推上了同一班远行的列车。多年后寄来的明信片上只有一句「我们还活着」。有些红线不是被剪断的，是被两个人一起拉到了再也接不上的地方。"
    }
]
json.dump({"endings": items}, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("endings=", len(items))
