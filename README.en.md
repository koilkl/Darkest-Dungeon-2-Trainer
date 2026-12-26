# DD2 Companion · Darkest Dungeon II Trainer

A trainer for *Darkest Dungeon II*: **a small desktop launcher outside the game, a panel inside it**. Nothing in the game folder is rewritten, no mod install needed, and your current save keeps working.

The **pixel torch** in the top-left corner of the game *is* that tool — the exact 12×16 pixel art below. When the panel is collapsed, the torch is all that's left. Click it to open, click again to collapse; wherever you drag the torch, the panel opens there.

![The collapsed panel is this torch](docs/images/torch-pixel.png)

<sub>[中文](README.md) ｜ **English**</sub>

**v1.0.0** ｜ Windows · macOS ｜ MIT

![Desktop](docs/images/desktop-en.png)

## What it does

- **Easier fights**: game speed, hero damage multiplier, one-hit kills, heal and stress relief
- **Free supplies**: search any item, pick an amount, straight into the inventory
- **Hero relations**: set how each pair in the party feels about each other
- **Quality of life**: resources, torch and loathing, coach repairs, scouting, jump to the next inn
- **Everything unlocked**: all five Hope Altar buildings in one click, plus hero skills and memories
- **Chinese UI**: the panel and the game's own cheat menu can be translated — or switched back to English in one click

## Install (first time)

**First, download it** — open the GitHub page, go to **Releases** in the right-hand sidebar, and pick the file for your system: `DD2Companion-macOS-arm64.dmg` for macOS (Apple silicon), `DD2Companion-Windows-x64.zip` for 64-bit Windows (unzip it to get `DD2 Companion.exe`).

Download page: <https://github.com/koilkl/Darkest-Dungeon-2-Trainer/releases/latest>

1. Open the **DD2 Companion** you just downloaded (`.app` on macOS, `.exe` on Windows)

2. Quit the game normally, stay signed in to Steam

3. Hit **Start game** — it sets everything up in the game folder on the first run, and is faster after that

4. In game, press `F8` (`Fn + F8` on some Macs), or click the little **pixel torch** in the top-left corner — that's the collapsed panel

If macOS refuses to open it the first time ("unidentified developer"): right-click → Open, or run `xattr -dr com.apple.quarantine "/Applications/DD2 Companion.app"`.

Can't find the game? Click **Game folder** and point it at your Steam install; it remembers the choice.

> Pressing Start while the game is running only asks you to quit first. Let it quit on its own — force-killing makes Steam relaunch a clean instance without the panel.

## Using the panel

Five tabs, nothing cryptic:

| Tab | What it does |
|---|---|
| **Party** | Game speed, damage multiplier, one-hit kills, per-hero heal and stress relief |
| **Supplies** | Search an item → pick an amount → into the inventory |
| **Hero relations** | Set the relation value of each hero pair |
| **Actions** | Resources, torch and loathing, coach, scouting, kill all, jump to inn |
| **Progression** | The five altar buildings, plus hero skills and memories |

![Panel](docs/images/overlay-en.png)

- Drag the title bar to move, drag `◢` at the bottom-right to resize; both are remembered
- Collapsing turns the panel into a pixel torch you can drag anywhere and click to expand — the panel opens right where the torch is
- The panel opens on the main menu too; features that change the game need you to be driving, in an inn or in combat

## Progression · Hope Altar

The panel follows the game's own five altar places — pick one, and only that place's tracks are shown:

| Place | What's inside |
|---|---|
| **Living City** | Heroes, base stats, **paths** (one track per hero, 15 of them) |
| **Intrepid Coast** | **Stagecoach** (equipment slots and capacity), **Resources**, **Prestige**, **Pets**, **Infernal Flame** |
| **Working Fields** | Four item pools: trinkets / combat items / inn items / stagecoach items |
| **The Timeless Wood** | **Memories** equipped on heroes (8-step stat line) |
| **The Mountain** | **Palettes / weapon kits / skins** — cosmetic only |

- Filling a track **costs you no candles**: they are topped up temporarily and restored afterwards
- Candles also have `+1000`, `9999` and `reset to 0` buttons — handy when the tutorial wants you to spend them
- After unlocking, **re-enter the altar or reload the save** for the UI to refresh — it did work

> Two things people mix up: **Memories** in the Timeless Wood are equippable stat items; **Shrines of Reflection** during a run grant **skills**, and skills live on the Profile & memories tab, not in the altar. The **Recollection** on the main menu is a browse-only screen and not one of the five places.

## 中文 / English

Click `中` / `EN` at the top of the panel. Desktop and in-game switch together and remember the choice — no config editing, no restart.

The game's own cheat menu (the extra buttons in the pause menu) follows the same switch: translated in Chinese, left completely untouched in English.

## Uninstall

Delete `BepInEx/plugins/DD2Companion.dll` from the game folder — saves and settings are untouched — then drag the app to the trash.

## FAQ

**Q: I clicked the torch / F8 and nothing happens?**
**A:** This game session wasn't started with the panel attached. The reliable way is to use **Start game** in the desktop app. To also get the panel when launching straight from Steam: **quit Steam completely** from its menu, then open the desktop app once — it will tell you it's set up.

**Q: Stuck on the title screen for a long time?**
**A:** With Workshop mods installed the first screen is genuinely slow. Give it a minute or two instead of hitting Start again.

**Q: The altar buttons say the data isn't loaded yet?**
**A:** Enter the Hope Altar in game once, then go back to the panel.

**Q: I unlocked everything but the game looks the same?**
**A:** Unlocks are written into the profile; the altar UI only refreshes after you re-enter it or reload the save.

**Q: Is this on the Steam Workshop?**
**A:** No. Workshop items are data mods and can't run this kind of trainer, so it's only published here.

**Q: Will Steam ban me?**
**A:** Single-player game, values are only changed locally, no game files are written. Still your own risk — see the disclaimer.

## Disclaimer

For personal, offline saves only. Back up your save first. Save corruption, broken achievements or anything else caused by this tool is on you. Don't use it online or commercially.

## Building from source

See [docs/DEVELOPING.md](docs/DEVELOPING.md).

Repo: <https://github.com/koilkl/Darkest-Dungeon-2-Trainer>
