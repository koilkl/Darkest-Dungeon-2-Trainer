#!/bin/sh
# 在 Apple Silicon Mac 上构建两个自包含桌面发行包。
set -eu
root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/dist"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$out"
dotnet build "$root/plugin/DD2Companion.csproj" -c Release
for rid in osx-arm64 win-x64; do
    case "$rid" in
        osx-arm64) platform=macos_universal; digest=2e711e21f6570da964fce4654b1976500dbe043f61778bce0008500078564638 ;;
        win-x64) platform=win_x64; digest=6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755 ;;
    esac
    payload="$tmp/BepInEx_${platform}_5.4.23.6.zip"
    curl -fsSL --retry 2 "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/$(basename "$payload")" -o "$payload"
    printf '%s  %s\n' "$digest" "$payload" | shasum -a 256 -c -
    dotnet publish "$root/desktop/DD2Companion.Desktop.csproj" -c Release -r "$rid" --self-contained true -p:FrameworkArchive="$payload" -o "$tmp/$rid"
done
app="$out/DD2 Companion.app"
mkdir -p "$app/Contents/MacOS"
cp "$root/desktop/Info.plist" "$app/Contents/"
cp "$tmp/osx-arm64/DD2Trainer" "$app/Contents/MacOS/"
codesign --force --sign - "$app"
ditto -c -k --keepParent "$app" "$out/DD2Companion-macOS-arm64.zip"
mkdir -p "$tmp/disk"
ditto "$app" "$tmp/disk/DD2 Companion.app"
hdiutil create -quiet -ov -format UDZO -volname "DD2 Companion" -srcfolder "$tmp/disk" "$out/DD2Companion-macOS-arm64.dmg"
cp "$tmp/win-x64/DD2Trainer.exe" "$out/"
(cd "$out" && zip -q -j DD2Companion-Windows-x64.zip DD2Trainer.exe)
