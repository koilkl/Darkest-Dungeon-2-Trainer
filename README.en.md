# Darkest Dungeon II Trainer (with Chinese cheat-menu localization)

A **BepInEx** runtime plugin for *Darkest Dungeon II*:

- 🀄 **Chinese localization** of the game's built-in cheat/debug menu (English → 中文).
- 🎒 **Item trainer** — a searchable window; one click puts any item **straight into your stagecoach inventory**, bypassing the stack/capacity limits.
- ⚔️ Works alongside the game's own cheat hotkeys (gold, heal, region reveal, skips, …) once `ENABLE_CHEATS` is on.

> **中文说明:** [README.md](README.md)

---

## ⚠️ This is a "trainer", NOT a "mod"

In this game, installing a mod switches you to a separate **modded profile** (`mod_profile_`), i.e. you must start a new save.

This plugin is **not a mod** — it's a runtime injector:

| | Official mod | This trainer |
|---|---|---|
| Must be placed in `mods/` | ✅ | ❌ |
| Goes through the in-game mod manager / Workshop | ✅ | ❌ |
| Modifies game data files | usually ✅ | ❌ |
| **Forces a new save / `modded` mode** | ✅ | ❌ |
| **Keeps your current regular save** | ❌ | ✅ |

Why (from the game's code):

- The game keeps two save sets, `profile_*` / `mod_profile_*`, selected by `SaveUtils.inMods`, which is only set when the game's own mod manager loads mods from `StreamingAssets/mods/` or the Workshop.
- `AnalyticsBhv.s_modDetected` is driven by hashes of the game's own Excel data files.
- This plugin touches neither → it is treated as **not a mod** → your current save works, **no new game required**.

---

## Requirements

1. The game (Steam, Windows or macOS).
2. **BepInEx 5**:
   - Windows: [BepInEx 5 x64](https://github.com/BepInEx/BepInEx/releases) — extract into the game root.
   - macOS: [BepInEx 5 macOS universal (v5.4.23.x)](https://github.com/BepInEx/BepInEx/releases) — extract into the game root and launch via `run_bepinex.sh`.

---

## Install

### Option 1 — Release package (recommended)

1. Download the latest `DD2CheatCn-x.x.x.zip` from **Releases**.
2. Copy `DD2CheatCn.dll` into:
   - Windows: `<game>\BepInEx\plugins\`
   - macOS: `<game>/BepInEx/plugins/`
3. Or run the bundled installer:
   - Windows: `.\install-windows.ps1 -GameDir "D:\...\Darkest Dungeon II"`
   - macOS: `./install-macos.sh "/path/to/Darkest Dungeon II"`

### Option 2 — Build from source

See [Build from source](#build-from-source).

---

## Usage

### 1. Make the cheat menu appear

The cheat button area only shows when editor prefs are enabled:

- Set `ENABLE_CHEATS` to `true` in `StreamingAssets/editor_prefs.txt` (add `ENABLE_CHEATS-true` if missing).
- Launch the game with `-allowEditorPrefs`.

### 2. Localization

Open the pause menu (`Esc`) — the cheat buttons are shown in Chinese automatically.

### 3. Item trainer

1. Be in a run (inn / driving / combat).
2. `Esc` → click **「打开物品作弊器」**.
3. In the window: search items, pick a **quantity** (1 / 10 / 99 / 999), click **「获取」** on a row (or **「全部获取」** for all filtered results).
4. Click **「关闭」** to close.

> Items are added via `AddItemsWithOverflow`, so inventory limits are bypassed.

### Screenshots

<!-- Placeholder: drop images into docs/images/ and uncomment -->

<!-- ![Chinese cheat menu](docs/images/menu-cn.png) -->
<!-- ![Item trainer window](docs/images/item-trainer.png) -->

<!-- ![Demo GIF](docs/images/demo.gif) -->

---

## Uninstall / Rollback

1. Delete `<game>/BepInEx/plugins/DD2CheatCn.dll`.
2. To fully remove BepInEx: delete `<game>/BepInEx/`, `libdoorstop.dylib` (macOS), `winhttp.dll` (Windows), etc., and remove the launch parameter.
3. This trainer **does not modify your save**; it stays usable after uninstall.

---

## Build from source

Requires the [.NET SDK](https://dotnet.microsoft.com/download) (targets `net472`).

```bash
git clone https://github.com/koilkl/Darkest-Dungeon-2-Trainer.git
cd Darkest-Dungeon-2-Trainer/dd2-cheat-cn

# macOS (default paths assume the Steam build)
dotnet build -c Release

# Other paths / Windows: override the dependency dirs
dotnet build -c Release \
  -p:Dd2GameDir="/path/to/Darkest Dungeon II" \
  -p:Dd2ManagedDir="/path/to/Darkest Dungeon II_Data/Managed"
```

Output: `dd2-cheat-cn/bin/Release/DD2CheatCn.dll`.

Package a release:

```bash
./scripts/package.sh 1.0.0     # produces dist/DD2CheatCn-1.0.0.zip
```

---

## FAQ

**Will this be treated as a mod and force a new save?**
No — it's a runtime injector, not registered in the game's mod system. See above.

**The cheat area / item window doesn't show.**
Make sure `ENABLE_CHEATS` is on and you launched with `-allowEditorPrefs`; verify `DD2CheatCn.dll` is in `BepInEx/plugins/`; check `BepInEx/LogOutput.log` for `DD2 作弊插件启动`.

**How do I launch on macOS with BepInEx?**
Follow BepInEx's macOS instructions: place `run_bepinex.sh` in the game root with `executable_name` set, then launch through it (or point Steam's launch options at it).

---

## Disclaimer

For single-player / offline use and learning only. Not for any online or competitive use. Use at your own risk. All game rights belong to Red Hook Studios.

---

## Layout

```
.
├── README.md              # 中文 (primary)
├── README.en.md           # English
├── dd2-cheat-cn/          # plugin source (C# / .NET)
│   ├── DD2CheatCn.csproj
│   ├── Plugin.cs          # entrypoint + Harmony patches
│   ├── ItemCheatWindow.cs # item trainer window
│   └── Cn.cs              # EN→CN dictionary
├── scripts/
│   ├── package.sh         # build + package release
│   ├── install-macos.sh
│   └── install-windows.ps1
└── docs/
    └── images/            # screenshots / GIFs
```
