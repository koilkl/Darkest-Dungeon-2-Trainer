# 暗黑地牢2小助手：把 DD2Companion.dll 装进游戏的 BepInEx\plugins（需先装好 BepInEx 5 x64）
# 用法: .\install-windows.ps1 [-GameDir "D:\...\Darkest Dungeon II"]
param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Darkest Dungeon II"
)

$ErrorActionPreference = "Stop"
$src = Join-Path $PSScriptRoot "DD2Companion.dll"

if (-not (Test-Path (Join-Path $GameDir "BepInEx\core"))) {
    Write-Host "未找到 BepInEx：$GameDir\BepInEx\core"
    Write-Host "请先安装 BepInEx 5 x64 版（解压到游戏根目录）后再运行。"
    Write-Host "用法: .\install-windows.ps1 -GameDir `"D:\...\Darkest Dungeon II`""
    exit 1
}

$dst = Join-Path $GameDir "BepInEx\plugins"
New-Item -ItemType Directory -Force -Path $dst | Out-Null
Copy-Item -Force $src $dst
Write-Host "已安装到: $dst\DD2Companion.dll"
Write-Host "提示：用参数 -allowEditorPrefs 启动游戏，并在 editor_prefs.txt 里把 ENABLE_CHEATS 设为 true。"
Write-Host "进游戏后点左上角「小助手」或按 F8；面板顶部可切换中 / EN。"
