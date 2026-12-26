#!/bin/sh
# 构建插件，并把成品按平台打成两个 zip（macOS / Windows）到 dist/
# 用法: ./scripts/package.sh [版本号]   例如 ./scripts/package.sh 1.0.0
set -e

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VER="${1:-1.0.0}"
PROJ_DIR="$ROOT/plugin"
DLL="$PROJ_DIR/bin/Release/DD2Companion.dll"

echo "==> 编译 ($VER)"
dotnet build "$PROJ_DIR/DD2Companion.csproj" -c Release

mkdir -p "$ROOT/dist"

# ---------- macOS ----------
OUT_MAC="$ROOT/dist/DD2Companion-$VER-macos"
rm -rf "$OUT_MAC"
mkdir -p "$OUT_MAC"
cp "$DLL" "$OUT_MAC/"
cp "$ROOT/scripts/install-macos.sh" "$OUT_MAC/"
cp "$ROOT/scripts/launch-macos.command" "$OUT_MAC/"
chmod +x "$OUT_MAC/launch-macos.command"
cat > "$OUT_MAC/INSTALL.txt" <<'TXT'
暗黑地牢2小助手（macOS）
======================

前置：游戏根目录里已经有 BepInEx 5（macOS universal 版）

安装：
  1) 运行安装脚本，或手动复制：
       ./install-macos.sh "/path/to/Darkest Dungeon II"
     手动方式：把 DD2Companion.dll 放进
       <游戏目录>/BepInEx/plugins/
  2) 启动游戏：双击 launch-macos.command（放在游戏根目录最省事）。
     它会自动打开 ENABLE_CHEATS，并以 -allowEditorPrefs 启动游戏。
  3) 进游戏后点左上角「小助手」或按 F8（部分 Mac 为 Fn+F8）开关面板。

语言：面板顶部点「中 / EN」立即切换，选择会自动记住；不用再改配置文件。

这是运行时注入的修改器，不是 mod：不会切到另一套 mod 存档，可以继续用现在的存档。
卸载：删除 BepInEx/plugins/DD2Companion.dll（存档不受影响）。
TXT
( cd "$ROOT/dist" && rm -f "DD2Companion-$VER-macos.zip" \
  && zip -rq "DD2Companion-$VER-macos.zip" "DD2Companion-$VER-macos" )
echo "  -> dist/DD2Companion-$VER-macos.zip"

# ---------- Windows ----------
OUT_WIN="$ROOT/dist/DD2Companion-$VER-windows"
rm -rf "$OUT_WIN"
mkdir -p "$OUT_WIN"
cp "$DLL" "$OUT_WIN/"
cp "$ROOT/scripts/install-windows.ps1" "$OUT_WIN/"
cp "$ROOT/scripts/launch-windows.bat" "$OUT_WIN/"
cat > "$OUT_WIN/INSTALL.txt" <<'TXT'
暗黑地牢2小助手（Windows）
========================

前置：游戏根目录里已经有 BepInEx 5（x64 版）

安装：
  1) 运行安装脚本，或手动复制：
       .\install-windows.ps1 -GameDir "D:\...\Darkest Dungeon II"
     手动方式：把 DD2Companion.dll 放进
       <游戏目录>\BepInEx\plugins\
  2) 启动游戏：双击 launch-windows.bat（放在游戏根目录最省事）。
     它会自动打开 ENABLE_CHEATS，并以 -allowEditorPrefs 启动游戏。
  3) 进游戏后点左上角「小助手」或按 F8 开关面板。

语言：面板顶部点「中 / EN」立即切换，选择会自动记住；不用再改配置文件。

这是运行时注入的修改器，不是 mod：不会切到另一套 mod 存档，可以继续用现在的存档。
卸载：删除 BepInEx\plugins\DD2Companion.dll（存档不受影响）。
TXT
( cd "$ROOT/dist" && rm -f "DD2Companion-$VER-windows.zip" \
  && zip -rq "DD2Companion-$VER-windows.zip" "DD2Companion-$VER-windows" )
echo "  -> dist/DD2Companion-$VER-windows.zip"

echo "完成:"
echo "  $ROOT/dist/DD2Companion-$VER-macos.zip"
echo "  $ROOT/dist/DD2Companion-$VER-windows.zip"
