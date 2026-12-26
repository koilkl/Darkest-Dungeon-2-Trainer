#!/usr/bin/env python3
"""检查 Localization.cs 里每个词典有没有重复键。

重复键会让 C# 的集合初始化器在静态构造时抛 ArgumentException，整类 Loc 初始化失败，
游戏内面板就会变成一块全黑的空壳（每帧 T() 都抛，界面一行都画不出来）。
已经踩过一次，改词表后先跑这个。

用法：python3 scripts/check-localization.py
"""
import re
import sys
from collections import Counter

SRC = "plugin/Localization.cs"
# 忽略大小写的词典（Words）和普通词典要分开算
BLOCK = re.compile(r"Dictionary<string, string>\s*(\w+)\s*=\s*new\s+Dictionary<string, string>(\(StringComparer\.\w+\))?\s*\{(.*?)\}\s*;", re.S)
PAIR = re.compile(r'\{\s*"((?:[^"\\]|\\.)*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\}')


def main() -> int:
    text = open(SRC, encoding="utf-8").read()
    bad = 0
    for m in BLOCK.finditer(text):
        name, cmp, body = m.group(1), m.group(2) or "", m.group(3)
        pairs = PAIR.findall(body)
        keys = [k.lower() if "IgnoreCase" in cmp else k for k, _ in pairs]
        dups = [k for k, n in Counter(keys).items() if n > 1]
        print(f"{name}: {len(pairs)} 条" + (f"，重复 {len(dups)} 组" if dups else "，无重复"))
        for d in dups:
            values = [v for k, v in pairs if (k.lower() if "IgnoreCase" in cmp else k) == d]
            print(f"  DUP {d!r} -> {values}")
            bad += 1
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
