"""从本机游戏导出英雄生城轨道上的可装备饰品，不使用玩家档案。"""
import csv
import html
import json
import re
import sys
from collections import defaultdict
from pathlib import Path

assets, dest = map(Path, sys.argv[1:3])
names, tracks, items = {}, {}, {}
for path in sorted((assets / "Localization/Poedit").rglob("zh_CN.po")):
    raw = path.read_text(encoding="utf-8-sig")
    for key, en, zh in re.findall(r'^msgctxt "([^"\n]+)"\nmsgid ("[^\n]+")\nmsgstr ("[^\n]+")', raw, re.M):
        if not key.startswith(("item_name_", "hero_select_")):
            continue
        names[key] = tuple(re.sub("<[^>]+>", "", json.loads(x)) for x in (zh, en))

for path in sorted((assets / "Excel").rglob("*.csv")):
    if not path.name.startswith(("progression_data_export", "trinkets_data_export")):
        continue
    with path.open(encoding="utf-8-sig", newline="") as src:
        fields = {}
        for row in csv.reader(src):
            if not row:
                continue
            if row[0] == "element_start":
                _, key, kind = row[:3]
                fields = {}
            elif row[0] == "element_end":
                if kind == "UnlockTrack" and "unlocks" in fields:
                    tracks[key] = fields["unlocks"]
                if kind == "Item" and fields.get("m_type") == ["trinket"] and "m_UnlockId" in fields:
                    items[key] = fields["m_UnlockId"][0]
            else:
                fields[row[0]] = [v for v in row[1:] if v]

groups = defaultdict(list)
for hero, milestones in tracks.items():
    if "hero_select_" + hero not in names:
        continue
    for item, gate in items.items():
        if gate in milestones:
            groups[hero].append((milestones.index(gate) + 1, item))
assert groups and (2, "trinket_hero_pd_annotated_textbook") in groups["plague_doctor"]
esc = html.escape
cards = []
for hero, entries in sorted(groups.items()):
    zh, en = names["hero_select_" + hero]
    nodes = []
    for stage, item in sorted(entries):
        zh_item, en_item = names["item_name_" + item]
        nodes.append(f'<li><b>{stage:02}</b><span>{esc(zh_item)}<small>{esc(en_item)}</small><code>{esc(item)}</code></span></li>')
    cards.append(f'<article><h2>{esc(zh)} <small>{esc(en)}</small></h2><ol>{"".join(nodes)}</ol></article>')
dest.write_text('''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>英雄饰品解锁图 · Hero trinkets</title><style>
*{box-sizing:border-box}body{background:#172022;color:#f0eee6;font:16px/1.55 system-ui,sans-serif;max-width:1240px;margin:auto;padding:28px}h1,h2,p{margin:8px 0}header{border-bottom:1px solid #5b645f;padding-bottom:18px}strong,b{color:#eed39a}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,345px),1fr));gap:14px;margin-top:20px}article{background:#242e2e;padding:16px;border-radius:8px}small,code{display:block;color:#c4cfc6;font-size:13px}code{overflow-wrap:anywhere;color:#ddca9e}ol{margin:14px 0 0 14px;padding:0;border-left:2px solid #b39b68}li{display:flex;gap:12px;align-items:baseline;margin:8px 0 12px -15px}b{background:#354342;border:1px solid #99855e;border-radius:15px;padding:0 6px}input{width:min(100%,420px);padding:9px;font-size:16px}button{padding:9px}article[hidden]{display:none}</style>
<header><strong>DD2 / FIELD GUIDE</strong><h1>英雄饰品解锁图 · Hero trinkets</h1>
<p>永久解锁：希望祭坛 → 生城 → 英雄轨道 → 对应里程碑。数字是轨道顺序，不是蜡烛价格。</p>
<p>助手捷径：希望祭坛 → F8 → 养成 →「生城：全部英雄升级线升满」→ 确认。批量操作会同时推进其他英雄升级。</p>
<p>只想本局拿一件：进入征程 → 马车补给 → 读取物品 → 搜索图中的名字或 ID → 放入马车 → 在游戏内给英雄装备。领取不等于永久解锁。</p>
<p>Permanent: Altar of Hope → Living City → hero milestone. For a single copy: Supplies → Load items → search → Give. Equipping still follows game rules.</p>
<p>仅列本机游戏数据中明确挂在英雄轨道的饰品，含资料片英雄；不包含通用掉落、奖杯或外观，不代表当前存档或 DLC 所有权。</p>
<input id="q" aria-label="搜索英雄、物品或 ID" placeholder="搜索英雄 / Item name / ID"> <button onclick="q.value='';filter()">清空 / Clear</button>
<span aria-live="polite" id="count"></span></header><main>''' + "".join(cards) + '''</main>
<script>const q=document.querySelector('#q'),cards=[...document.querySelectorAll('article')];function filter(){let n=0;for(const c of cards){c.hidden=!c.textContent.toLowerCase().includes(q.value.trim().toLowerCase());if(!c.hidden)n++}document.querySelector('#count').textContent=n+' / '+cards.length}q.oninput=filter;filter()</script></html>''', encoding="utf-8")
print(len(groups), "位英雄；", sum(map(len, groups.values())), "条饰品节点")
