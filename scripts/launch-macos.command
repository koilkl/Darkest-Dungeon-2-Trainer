#!/bin/sh
# 暗黑地牢2小助手 · macOS 双击启动器
#
# 双击本文件即可：自动开启编辑者选项（-allowEditorPrefs），并以 BepInEx 启动游戏。
# 建议把它放在游戏根目录（与 run_bepinex.sh 同级）；也可以放在别处，脚本会自动
# 尝试常见的 Steam 默认路径。
#
# 前置：已装好 BepInEx 5（含 run_bepinex.sh）与 DD2Companion.dll。
set -e

SELF_DIR="$(cd "$(dirname "$0")" && pwd -P)"
DEFAULT_GAME="$HOME/Library/Application Support/Steam/steamapps/common/Darkest Dungeon® II"

# 定位游戏根目录（以 run_bepinex.sh 为标志）
if [ -f "$SELF_DIR/run_bepinex.sh" ]; then
    GAME="$SELF_DIR"
elif [ -f "$DEFAULT_GAME/run_bepinex.sh" ]; then
    GAME="$DEFAULT_GAME"
else
    echo "✗ 找不到游戏目录（目录内应有 run_bepinex.sh）。"
    echo "  请把本文件放到游戏根目录，或编辑脚本里的 DEFAULT_GAME。"
    printf "  按回车键退出..."
    read -r _dummy
    exit 1
fi

cd "$GAME"

# 开启作弊：确保 editor_prefs.txt 里有 ENABLE_CHEATS-true（幂等，值不对则就地改）
PREFS="$GAME/Darkest Dungeon II.app/Contents/Resources/Data/StreamingAssets/editor_prefs.txt"
if [ -f "$PREFS" ]; then
    if grep -q '^ENABLE_CHEATS-true[[:space:]]*$' "$PREFS"; then
        :
    elif grep -q '^ENABLE_CHEATS-' "$PREFS"; then
        sed -i '' 's/^ENABLE_CHEATS-.*/ENABLE_CHEATS-true/' "$PREFS"
    else
        printf '\nENABLE_CHEATS-true\n' >> "$PREFS"
    fi
else
    echo "⚠ 未找到 editor_prefs.txt：$PREFS"
fi

# 以 BepInEx + -allowEditorPrefs 启动
[ -x ./run_bepinex.sh ] || chmod +x ./run_bepinex.sh 2>/dev/null || true
echo "▶ 正在启动 Darkest Dungeon II（已开启作弊菜单）..."
export SteamAppId=1940340 SteamGameId=1940340
exec ./run_bepinex.sh -allowEditorPrefs
