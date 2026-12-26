#!/bin/sh
# 暗黑地牢2小助手：把 DD2Companion.dll 装进游戏的 BepInEx/plugins（需先装好 BepInEx 5）
# 用法: ./install-macos.sh ["/path/to/Darkest Dungeon II"]
set -e

DLL_DIR="$(cd "$(dirname "$0")" && pwd)"
GAME="${1:-$HOME/Library/Application Support/Steam/steamapps/common/Darkest Dungeon® II}"

if [ ! -d "$GAME/BepInEx/core" ]; then
    echo "未找到 BepInEx：$GAME/BepInEx/core"
    echo "请先安装 BepInEx 5 macOS universal 版（解压到游戏根目录）后再运行。"
    echo "用法: $0 \"/path/to/Darkest Dungeon II\""
    exit 1
fi

PLUGINS="$GAME/BepInEx/plugins"
mkdir -p "$PLUGINS"
cp -f "$DLL_DIR/DD2Companion.dll" "$PLUGINS/"
echo "已安装到: $PLUGINS/DD2Companion.dll"
echo "提示：用参数 -allowEditorPrefs 启动游戏，并在 editor_prefs.txt 里把 ENABLE_CHEATS 设为 true。"
echo "进游戏后点左上角「小助手」或按 F8；面板顶部可切换中 / EN。"
