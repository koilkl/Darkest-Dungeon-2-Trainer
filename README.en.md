# DD2 Companion · Darkest Dungeon II Trainer

A standalone **trainer** for *Darkest Dungeon II*: a small desktop launcher plus an in-game panel. Nothing in the game folder is rewritten and nothing goes into `mods/`, so your current save keeps working.

[中文](README.md) ｜ **🌐 English**

![version](https://img.shields.io/badge/version-1.0.0-c8a15a?style=flat-square)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20macOS-4a6fa5?style=flat-square)
![BepInEx](https://img.shields.io/badge/BepInEx-5.4.23-ff8c00?style=flat-square)
![license](https://img.shields.io/badge/license-MIT-2ea44f?style=flat-square)

---

## Two halves

| | Desktop | In-game panel |
|---|---|---|
| Job | Install the injection point, start the game, pick its folder, connection state, language, open/hide the panel | Every cheat and unlock lives here |
| UI | One toolbar, no feature spam | `F8` or the top-left torch, five tabs |

The desktop app draws nothing itself; its job is to **get the panel into the game** (BepInEx injection + plugin deployment). The panel is drawn by the plugin inside the game process, which means:

- closing the desktop app collapses the in-game overlay instead of leaving a floating window you cannot dismiss
- the panel also opens on the main menu (the torch is always there)
- torch and panel are two states of one thing: the panel unfolds at the torch's current spot, and collapsing puts the torch back at the panel's top-left corner

They talk through the `BepInEx/TrainerLink` folder inside the game directory — no network, no open ports.

## Quick start

1. Launch and sign in to Steam. **Quit the game normally first** — the launcher will not kill it for you.
2. Open `DD2 Companion.app` (macOS) or `DD2Trainer.exe` (Windows).
3. Hit **Start game**. The first run installs the runtime and the plugin for you.
4. In game, press `F8` (`Fn + F8` on some Macs) or click the top-left pixel torch.

### Also want the panel when launching from Steam

The desktop app writes the injection into this game's Steam launch options. It only has to succeed once:

1. **Quit Steam completely** from its menu (closing the window is not enough — Steam rewrites the config on exit)
2. Open the desktop app once; its footer should read "Done: launching straight from Steam now loads the panel"
3. From then on, starting the game from Steam loads the panel too — no "open the game first and the trainer cannot connect" case

The previous config is backed up as `localconfig.vdf.dd2backup` (macOS); if the game ever refuses to start, clear the launch options for this title in Steam.

Pick **Game folder** if the game isn't found; the choice is remembered.

> Hitting Start while the game is already running only asks you to quit: force-killing it makes Steam relaunch a clean instance without the plugin, which looks like a frozen screen.

## The panel

| Tab | What it does |
|---|---|
| **Party** | Game speed (slider, live multiplier, one click per speed step — steps come from the game), hero damage multiplier (×1/×2/×3/×5/×10), **one-hit kill: enemies die as they spawn**, per-hero heal and stress relief |
| **Supplies** | Search an item → pick an amount → straight into the inventory, ignoring capacity and stack limits |
| **Hero relations** | Set the relation value of each hero pair |
| **Actions** | Journey resources, torch and loathing, coach upgrades, region scouting, kill all enemies, jump to the next inn |
| **Progression** | Hope Altar (five buildings) + Profile & memories (skills, memory slots) |

Window behaviour: drag the title bar to move, drag `◢` at the bottom-right to resize (520–980 × 600–900); position and size are saved to the BepInEx config. Collapsed, the panel becomes a **pixel torch** you can drag anywhere and click to expand — the panel unfolds where the torch currently is, so the two share one position instead of keeping separate coordinates.

Features that change game state need you to be driving, in an inn or in combat; on the menu the panel still opens, it just tells you to enter a run.

## Progression · Hope Altar

The panel is split exactly like the game's own **five altar buildings**:

| Building | In-game category | What's inside | Granularity |
|---|---|---|---|
| **Living City** | Heroes | Hero unlocks, base stats and **paths** — one track per hero (15) | All / per hero |
| **Intrepid Coast** | General | **Stagecoach** (equipment slots, capacity), **Resources** (starting supplies, location rewards: hoarder, hospital, spring), **Prestige**, **Pets**, **Infernal Flame** | All / per track |
| **Working Fields** | Items | Four pools: **trinkets / combat items / inn items / stagecoach items**, tiers 1–3 (12 unlock tables) | Per category / all |
| **The Timeless Wood** | Memories | **Memories** equipped on heroes — an 8-step stat line | Fill the track |
| **The Mountain** | Cosmetics | **Palettes / weapon kits / skins** — cosmetic only | All / per type |

Two things people mix up:

- **Memories** (Timeless Wood) are equippable stat items. **Shrines of Reflection** during a run grant **skills** — those live on the Profile & memories tab, not in the altar.
- **The Recollection** is a browse-only screen in the game, costs no candles and is not one of the five places, so it is not listed in the panel.
- **The Dam** is a tutorial location name, not an altar section — it does not appear in the panel.

### Three different unlock mechanisms

| Category | How the game grants it | What the trainer does |
|---|---|---|
| Heroes / General / Memories (tracks) | Sequential: buy step by step with candles, later steps locked until earlier ones are bought | Does three things: walks the game's own purchase call, **pushes the track's "candles spent" to its total**, and writes every milestone unlock id into the profile; candles are topped up temporarily and restored afterwards, so it costs you nothing |
| Items (four pools) | Candle-priced rolls that randomly pick one id from the table | Writes **every id** of the unlock table straight into the profile, skipping the roll and the cost |
| Cosmetics / Skills | Cosmetics bought in the altar; skills from 5 shrine chapters | Writes the unlock ids directly (`pal_`, `_wpn_`, outfits, `herostory_`) |

**Candles:** `+1000`, `9999`, and **reset to 0** (handy when the tutorial wants you to spend them). The cap follows the game up to 9999 instead of a hardcoded 3000. The vanilla rule "spend all candles before leaving the altar" still applies.

### Verified against a real profile

Checked on an actual save (`m_Unlocks`, 329 entries):

| Item | Result |
|---|---|
| 18 tracks (15 heroes + stagecoach / resources / prestige / pets / infernal flame / memories) | spent candles = track total, **18/18 at 100%** |
| Trinkets | 73/73 |
| Combat / inn / stagecoach items | 30/30 each |
| Cosmetics (11 heroes × 6) | 66/66 |
| Hero skills (shrines) | 51/51 |

> Unlocks are written straight to the profile, so **the altar UI only refreshes after you re-enter it or reload the save** — that is not a failure.
>
> Writing unlock ids alone is not enough: the altar draws each track by "candles already spent", so filling a track must advance that value too, otherwise you get ids in the save and not a single lit step on screen. Item unlocks skip the roll, so roll counters such as "memories x/y" do not move, but the codex entries are unlocked.

## Language

Click `中` / `EN` at the top of the panel. Desktop and in-game stay in sync and both remember the choice — no config editing, no restart.

Localisation of the game's own cheat menu (the extra buttons in the pause menu) follows that language:

- language = Chinese → those buttons are translated
- language = English (or anything else) → left untouched, the game stays vanilla

Switching applies immediately, no restart.

## Requirements

- Windows 10/11 x64, or macOS (Apple Silicon)
- A legit Steam copy of *Darkest Dungeon II*, signed in
- `ENABLE_CHEATS` for the in-game buttons: the launcher writes it for you

## Build from source

```sh
# Plugin (needs the game installed; the project references IronCrown.dll)
dotnet build plugin/DD2Companion.csproj -c Release

# Desktop app
dotnet build desktop/DD2Companion.Desktop.csproj -c Release

# Packages
sh scripts/package.sh 1.0.0
sh scripts/package-desktop.sh
```

Plugin output: `plugin/bin/Release/DD2Companion.dll`
Desktop output: `desktop/bin/Release/net10.0/osx-arm64/DD2Trainer`

## Uninstall

Delete `<game>/BepInEx/plugins/DD2Companion.dll`. Saves and settings are untouched. Remove the desktop app to uninstall it; settings stay in `~/Library/Application Support/DD2Trainer` (macOS) or `%LOCALAPPDATA%\DD2Trainer` (Windows).

## FAQ

**The app keeps saying "not connected"**
Make sure the game was started from the companion (Steam icon lit, game window up). If Steam isn't signed in, Steam relaunches the game once and that run carries no plugin.

**Start flashes and the game is gone**
Usually means it wasn't started through Steam. The launcher injects `SteamAppId`; when running `run_bepinex.sh` manually, set it too, or Steam restarts the process.

**It sits on the loading screen for a long time**
The first screen is slow with Workshop mods; the panel draws nothing at all during transitions and won't hold up loading. Give it 1–2 minutes instead of pressing Start again.

**An altar button says the upgrade data isn't loaded**
Open the Hope Altar once in game, then come back to the panel.

**Can this go on the Steam Workshop?**
No. Workshop items for *Darkest Dungeon II* are pure data (`manifest.json` + `*.Group.csv` + `Assets/`); the game's own loader runs no code, so it cannot touch live memory. A trainer needs BepInEx, so the distribution channel is GitHub / Nexus.

**Will Steam ban me?**
Single-player game, and the plugin only changes values inside the local process — it writes no game files. Use at your own risk; see the disclaimer.

## Disclaimer

For personal, offline saves only. Back up your save. Save corruption, broken achievements or anything else caused by this tool is on you. Don't use it online or commercially.

## Layout

```
plugin/          BepInEx plugin (DD2Companion.dll): localization, in-game panel, desktop bridge
desktop/         Avalonia shell (DD2Trainer, shipped as DD2 Companion): launching, folder picking, connection state
scripts/         Packaging and install scripts
docs/images/     README screenshots
dist/            Build output
```

The plugin file is `DD2Companion.dll` (it used to be `DD2CheatCn.dll`; the launcher deletes the old one on sight, because two copies patch the same methods twice and crash the game). Its config is `BepInEx/config/dd2.companion.cfg`, which inherits the UI language from the old file on first run.

Repo: <https://github.com/koilkl/Darkest-Dungeon-2-Trainer>
