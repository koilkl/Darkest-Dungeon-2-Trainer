#!/bin/sh
# 把 workshop/mod 上传（或更新）到《暗黑地牢 2》的创意工坊。
#
#   第一次：STEAM_USER=你的账号 ./workshop/publish.sh
#   更新：  上传成功后 vdf 里的 publishedfileid 会被写回，之后同一条命令就是更新
#
# Steam 需要先完全退出；Steam Guard 验证码按提示输入。
set -eu

here="$(cd "$(dirname "$0")" && pwd)"
vdf="$here/workshop.vdf"
content="$here/mod"

[ -f "$content/manifest.json" ] || { echo "缺少 $content/manifest.json"; exit 1; }
[ -f "$content/mod_icon.png" ] || { echo "缺少预览图 $content/mod_icon.png"; exit 1; }

: "${STEAM_USER:?先设置 Steam 账号：STEAM_USER=你的账号 ./workshop/publish.sh}"
STEAMCMD="${STEAMCMD:-steamcmd}"
command -v "$STEAMCMD" >/dev/null 2>&1 || {
    cat <<'TXT'
没找到 steamcmd。装一个再来：
  macOS:  brew install --cask steamcmd   （或从 developer.valvesoftware.com/wiki/SteamCMD 下载）
  Windows/Linux: 官方 zip 解压即可
然后用 STEAMCMD=/path/to/steamcmd 指过来。
TXT
    exit 1
}

echo "== 内容目录：$content"
find "$content" -type f | sed "s|$content/||" | sort
echo
echo "== 上传中（首次会创建新条目，并回写 publishedfileid）"
"$STEAMCMD" +login "$STEAM_USER" +workshop_build_item "$vdf" +quit
