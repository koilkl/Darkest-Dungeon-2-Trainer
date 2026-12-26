#!/bin/sh
# 构建插件并把 Release 成品包打到 dist/ 目录
# 用法: ./scripts/package.sh [版本号]   例如 ./scripts/package.sh 1.0.0
set -e

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VER="${1:-1.0.0}"
PROJ_DIR="$ROOT/dd2-cheat-cn"
OUT_DIR="$ROOT/dist/DD2CheatCn-$VER"

echo "==> 编译 ($VER)"
dotnet build "$PROJ_DIR/DD2CheatCn.csproj" -c Release

echo "==> 组装发布目录"
rm -rf "$OUT_DIR"
mkdir -p "$OUT_DIR"
cp "$PROJ_DIR/bin/Release/DD2CheatCn.dll" "$OUT_DIR/"
cp "$ROOT/scripts/install-macos.sh" "$OUT_DIR/"
cp "$ROOT/scripts/install-windows.ps1" "$OUT_DIR/"

cat > "$OUT_DIR/INSTALL.txt" <<'EOF'
Darkest Dungeon II 作弊修改器 - 安装说明
=========================================

前置：先安装 BepInEx 5
  - Windows：https://github.com/BepInEx/BepInEx/releases （选 x64 版），解压到游戏根目录
  - macOS ：https://github.com/BepInEx/BepInEx/releases （选 macOS universal 版），解压到游戏根目录

安装：
  1) 把 DD2CheatCn.dll 复制到 <游戏目录>/BepInEx/plugins/
     也可直接运行同目录下的安装脚本：
       Windows:  .\install-windows.ps1 -GameDir "D:\...\Darkest Dungeon II"
       macOS  :  ./install-macos.sh "/path/to/Darkest Dungeon II"
  2) 让作弊菜单显示出来：把 StreamingAssets/editor_prefs.txt 里的 ENABLE_CHEATS 设为 true，
     并用参数 -allowEditorPrefs 启动游戏。
  3) 进游戏后按 Esc 打开暂停菜单：作弊按钮已汉化；点「打开物品作弊器」即可直接拿物品。

这是运行时注入的“修改器”，不是 mod：不触发 modded 模式，可继续使用当前正规存档。
卸载：删除 BepInEx/plugins/DD2CheatCn.dll 即可（存档不受影响）。
EOF

echo "==> 打包 zip"
( cd "$ROOT/dist" && zip -rq "DD2CheatCn-$VER.zip" "DD2CheatCn-$VER" )

echo "完成: $ROOT/dist/DD2CheatCn-$VER.zip"
