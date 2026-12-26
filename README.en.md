[简体中文](README.md) ｜ **English**

# DD2 Companion

**A free, open-source trainer for Darkest Dungeon II: a desktop launcher plus an in-game panel.**

No Workshop mod is required, no original game files are replaced, and your existing saves can be used directly.

**v1.0.0** ｜ Windows · macOS ｜ MIT

[**Download the latest release**](https://github.com/koilkl/Darkest-Dungeon-2-Trainer/releases/latest) ｜ [Installation](#download-and-install) ｜ [FAQ](#faq)

![DD2 Companion desktop launcher](docs/images/desktop-en.png)

## What it does

- **Combat**: adjust game speed and hero damage, enable one-hit kills, and heal or relieve stress.
- **Supplies**: search for an item, choose an amount, and add it directly to your inventory.
- **Hero relations**: set the relationship value between each pair of heroes.
- **Expeditions**: change resources, torch and loathing, repair the stagecoach, scout areas, and travel to the next inn.
- **Progression**: unlock Hope Altar heroes, paths, items, memories and cosmetics, plus hero skills.
- **Chinese UI**: switch the panel between Chinese and English, or translate the game's built-in cheat menu into Chinese.

## Download and install

On the GitHub repository page, find **Releases** in the right-hand sidebar and download the package for your system:

| System | Download | After downloading |
| --- | --- | --- |
| macOS (Apple silicon) | `DD2Companion-macOS-arm64.dmg` | Open the dmg and drag **DD2 Companion** into Applications |
| 64-bit Windows | `DD2Companion-Windows-x64.zip` | Unzip it to get `DD2 Companion.exe` |

You can also go directly to the [Releases page](https://github.com/koilkl/Darkest-Dungeon-2-Trainer/releases/latest).

Once installed, follow these four steps:

1. **Quit the game normally** and keep Steam signed in.
2. Open **DD2 Companion**.
3. Click **Launch game**. The first launch installs the required components automatically; later launches use them directly.
4. In game, press `F8` (`Fn + F8` on some Macs) or click the pixel torch to open the panel.

**If macOS blocks the app on first launch:** right-click the app → **Open**. If it is still blocked, run this in Terminal:

```bash
xattr -dr com.apple.quarantine "/Applications/DD2 Companion.app"
```

**If the game folder is not detected:** click **Game folder** and select your Darkest Dungeon II installation directory in Steam. Your choice will be remembered.

> Quit the game normally before launching it through DD2 Companion. Do not force-kill the game process; Steam may otherwise relaunch a clean instance without the panel.

## Open and collapse the panel

- Press `F8`, or click **Collapse F8** at the top of the panel, to switch between the expanded and collapsed states.
- Drag the title bar to move the panel and drag `◢` in the bottom-right corner to resize it. Position and size are remembered.
- When collapsed, only this **pixel torch** remains:

![The collapsed panel is this pixel torch](docs/images/torch-pixel.png)

Drag the torch anywhere you like. Click it to expand the panel at that same position.

## Panel features

![DD2 Companion in-game panel](docs/images/overlay-en.png)

| Tab | Features |
| --- | --- |
| **Party** | Game speed, damage multiplier, one-hit kills, healing and stress relief |
| **Supplies** | Search for items, choose an amount, add them to the inventory |
| **Affinity** | Adjust the relationship value between hero pairs |
| **Actions** | Resources, torch and loathing, stagecoach, scouting, clear encounters, travel to an inn |
| **Progression** | Hope Altar progression, hero skills and memories |

The panel can also be opened from the main menu. Features involving the current party or expedition require you to be travelling, at an inn, or in combat.

### Hope Altar

The Progression tab follows the five locations in the game:

| Location | Contents |
| --- | --- |
| **Living City** | Heroes, base stats and paths |
| **Intrepid Coast** | Stagecoach, resources, prestige, pets and Infernal Flame |
| **Working Fields** | Trinkets, combat items, inn items and stagecoach equipment |
| **The Timeless Wood** | Hero memories |
| **The Mountain** | Palettes, weapon kits and skins |

Filling a progression track through the panel does not spend your existing candles. Separate `+1000`, `9999` and `Reset to 0` candle buttons are also available.

If unlocked content does not appear in the game UI, **re-enter the Hope Altar or reload your save** to refresh it.

> **Memories and skills are different:** the Timeless Wood contains equippable memories; Shrines of Reflection during an expedition grant skills. Recollection on the main menu is a collection screen, not one of the five Hope Altar locations.

## 中文 / English

Click `中` / `EN` at the top of the panel. The desktop launcher and in-game panel switch together and remember your choice—no configuration files or restart required.

The game's built-in cheat menu follows the same setting: translated in Chinese mode, untouched in English mode.

## Uninstall

1. Delete `BepInEx/plugins/DD2Companion.dll` from the game folder.
2. Delete the desktop app: move **DD2 Companion** to the Trash on macOS, or delete the extracted program files on Windows.

Uninstalling does not delete your saves.

## FAQ

**Q: F8 or the torch does nothing?**

**A:** The current game instance was not launched with the trainer. Click **Launch game** in the desktop app. To also enable the panel when launching directly from Steam, quit Steam completely, then open the desktop app once to complete the setup.

**Q: The game stays on the title screen for a long time?**

**A:** The initial load can be slow when Workshop mods are installed. Wait a minute or two instead of clicking Launch repeatedly.

**Q: The altar buttons say the upgrade data has not loaded?**

**A:** Enter the Hope Altar once in game, then return to the panel.

**Q: Unlocks succeeded, but nothing changed in game?**

**A:** Re-enter the Hope Altar or reload your save to refresh the game UI.

**Q: Why isn't the trainer published on the Steam Workshop?**

**A:** Workshop data mods cannot run this kind of in-game panel, so the trainer is distributed through GitHub Releases.

**Q: Can Steam ban me for using it?**

**A:** This is a single-player tool that changes values locally. However, trainers can still cause save or achievement issues. Back up your save first and use it at your own risk.

## Disclaimer

For personal, offline saves only. Back up your save before use. You are responsible for any save corruption, achievement issues or other consequences caused by using this tool. Do not use it online or commercially.

## Development and source code

Build, release and implementation notes are in [docs/DEVELOPING.md](docs/DEVELOPING.md).

Source repository: [koilkl/Darkest-Dungeon-2-Trainer](https://github.com/koilkl/Darkest-Dungeon-2-Trainer)
