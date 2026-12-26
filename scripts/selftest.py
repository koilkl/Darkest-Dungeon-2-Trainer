#!/usr/bin/env python3
"""暗黑地牢2小助手 · 只读自检

游戏开着、插件已加载时运行：python3 scripts/selftest.py
只发只读指令（status / tracks / altar / list），不会改存档。
会改数据的指令（damage、kill、strike、give、altar-*）不在这里跑，
那些要按游戏状态单独确认。
"""

import os
import pathlib
import sys
import time
import uuid

LINK = pathlib.Path(
    "/Users/koil/Library/Application Support/Steam/steamapps/common/"
    "Darkest Dungeon® II/BepInEx/TrainerLink"
)

CASES = [
    ("status", [], "连接与场景识别"),
    ("tracks", [], "解锁线路清单"),
    ("altar", [], "希望祭坛存档数据"),
    ("list", [], "物品目录"),
]


def send(cmd, args, timeout=15.0):
    sess = (LINK / "session").read_text().strip()
    req = LINK / (uuid.uuid4().hex + ".req")
    req.write_text(sess + "\n" + "\n".join([cmd] + list(args)))
    rep = req.with_suffix(".reply")
    deadline = time.time() + timeout
    while time.time() < deadline:
        if rep.exists():
            text = rep.read_text().strip()
            rep.unlink(missing_ok=True)
            return text
        time.sleep(0.2)
    req.unlink(missing_ok=True)
    return None


def main():
    if not (LINK / "session").exists():
        print("找不到会话文件：游戏没开，或插件没加载。先启动游戏再来。")
        return 1
    bad = 0
    for cmd, args, what in CASES:
        out = send(cmd, args)
        if out is None:
            print(f"[超时] {cmd:<7} {what}")
            bad += 1
        elif out.startswith("ERR") or out.startswith("ERR:"):
            print(f"[失败] {cmd:<7} {what} → {out}")
            bad += 1
        else:
            head = out.splitlines()[0][:90]
            print(f"[通过] {cmd:<7} {what} → {head}")
    print()
    print("只读项全部通过" if bad == 0 else f"{bad} 项未通过")
    return 0 if bad == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
