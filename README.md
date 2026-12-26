# Darkest Dungeon II 作弊修改器（含作弊菜单汉化）

一个基于 **BepInEx** 的运行时插件，为《暗黑地牢 2 / Darkest Dungeon II》提供：

- 🀄 **作弊菜单汉化** —— 把游戏内置的英文作弊调试菜单实时翻译成中文。
- 🎒 **物品修改器** —— 一个可搜索的物品窗口，点一下就把任意物品**直接放进马车背包**（绕过背包上限），不用再一个个刷 / 抽。
- ⚔️ 配合游戏自带的作弊热键，还能加金币、治疗、跳关、揭示地图等（需开启 `ENABLE_CHEATS`，见下文）。

> **English README:** [README.en.md](README.en.md)

---

## ⚠️ 重要：这是"修改器"，不是 "mod"

很多人在意的一点：**只要装了 mod，游戏就会切到 mod 专用存档（`mod_profile_`），等于必须重开新档。**

本插件**不是 mod**，而是运行时注入的修改器：

| | 官方 mod | 本修改器 |
|---|---|---|
| 需要放进 `mods/` 目录 | ✅ | ❌ |
| 走游戏 mod 管理器 / 创意工坊 | ✅ | ❌ |
| 修改游戏本体数据文件 | 通常 ✅ | ❌ |
| **强制开新档 / `modded` 模式** | ✅ | ❌ |
| **可否续用当前正规存档** | ❌ | ✅ |

技术依据（来自游戏代码）：

- 游戏分两套存档 `profile_*` / `mod_profile_*`，走哪套由 `SaveUtils.inMods` 决定，而它只在**游戏自己的 mod 管理器加载 `StreamingAssets/mods/` 或创意工坊 mod 时**才为真。
- 另有 `AnalyticsBhv.s_modDetected` 通过**游戏本体 Excel 数据文件哈希**判定，只对游戏本体数据文件敏感。
- 本插件两者都不碰 → 判定为**非 mod** → 继续使用你现在的存档，**无需开新游戏**。

> 真正会强制开新档的是"把文件塞进 `mods/` 或用创意工坊"那种 mod；本修改器不是。

---

## 前置条件

1. **游戏本体**（Steam 版，Windows 或 macOS）。
2. **BepInEx 5**（运行时插件框架）：
   - Windows：下载 [BepInEx 5 x64](https://github.com/BepInEx/BepInEx/releases)，解压到游戏根目录（与 `Darkest Dungeon II.exe` 同级）。
   - macOS：下载 [BepInEx 5 macOS universal (v5.4.23.x)](https://github.com/BepInEx/BepInEx/releases)，解压到游戏根目录，并按官方说明用 `run_bepinex.sh` 启动游戏。

---

## 安装

### 方式一：下载 Release 成品包（推荐）

1. 到本仓库的 **Releases** 页面下载最新的 `DD2CheatCn-x.x.x.zip`。
2. 解压，把 `DD2CheatCn.dll` 放进：
   - Windows： `<游戏目录>\BepInEx\plugins\`
   - macOS： `<游戏目录>/BepInEx/plugins/`
3. 也可以直接运行包内的安装脚本：
   - Windows（PowerShell）：`.\install-windows.ps1 -GameDir "D:\...\Darkest Dungeon II"`
   - macOS：`./install-macos.sh "/path/to/Darkest Dungeon II"`

### 方式二：自行编译

见 [从源码构建](#从源码构建)。

---

## 使用

### 1. 让作弊菜单出现

游戏的作弊按钮区只有在**开启了编辑器选项**时才显示：

- 把 `StreamingAssets/editor_prefs.txt` 里的 `ENABLE_CHEATS` 设为 `true`（若没有该行则添加 `ENABLE_CHEATS-true`）；
- 启动游戏时带上参数 `-allowEditorPrefs`。

> Steam：右键游戏 → 属性 → 启动选项，填入 `-allowEditorPrefs`。
>
> macOS 用 `run_bepinex.sh` 启动时，把参数追加在后面：`./run_bepinex.sh -allowEditorPrefs`。

### 2. 汉化

作弊菜单区（暂停菜单 Esc 打开）的按钮会自动显示为中文，无需额外操作。

### 3. 物品修改器

1. 进入任意一局游戏（旅店 / 驾驶 / 战斗均可）。
2. 按 `Esc` 打开暂停菜单 → 点击 **「打开物品作弊器」**。
3. 在弹出的窗口里：
   - 顶部**搜索**物品名或 ID；
   - 选择**数量**（1 / 10 / 99 / 999）；
   - 点某行的 **「获取」** 直接拿到该物品；或点 **「全部获取」** 一键拿满当前筛选结果。
4. 点 **「关闭」** 退出窗口。

> 物品通过 `AddItemsWithOverflow` 加入，**不受背包容量/物品上限限制**。

### 截图

<!-- 截图/GIF 占位：把图片放到 docs/images/ 后，取消下面的注释即可显示 -->

<!-- ![中文作弊菜单](docs/images/menu-cn.png) -->
<!-- ![物品作弊器窗口](docs/images/item-trainer.png) -->

<!-- ![演示 GIF](docs/images/demo.gif) -->

---

## 卸载 / 回滚

1. 删除 `<游戏目录>/BepInEx/plugins/DD2CheatCn.dll`。
2. 如需完全移除 BepInEx：删除 `<游戏目录>/BepInEx/`、`libdoorstop.dylib`（macOS）、`winhttp.dll`（Windows）等注入文件，并去掉启动参数。
3. 本修改器**不会改动存档**，卸载后存档照常可用。

---

## 从源码构建

需要 [.NET SDK](https://dotnet.microsoft.com/download)（编译目标为 `net472`，SDK 版本不限，实测 dotnet 8/10 均可）。

```bash
git clone https://github.com/koilkl/Darkest-Dungeon-2-Trainer.git
cd Darkest-Dungeon-2-Trainer/dd2-cheat-cn

# macOS（默认路径已按 Steam 版设置，直接编译即可）
dotnet build -c Release

# 其他路径 / Windows 请覆盖依赖目录
dotnet build -c Release \
  -p:Dd2GameDir="/path/to/Darkest Dungeon II" \
  -p:Dd2ManagedDir="/path/to/Darkest Dungeon II_Data/Managed"   # Windows 是 ..._Data/Managed
```

产物：`dd2-cheat-cn/bin/Release/DD2CheatCn.dll`。

打 Release 包：

```bash
./scripts/package.sh 1.0.0     # 生成 dist/DD2CheatCn-1.0.0.zip
```

---

## 常见问题

**Q：装了这个会不会被当成 mod、要重开档？**
A：不会。见上文「这是修改器，不是 mod」。它是运行时注入，不注册进游戏 mod 系统。

**Q：作弊按钮区/物品窗口没出现？**
A：确认已开启 `ENABLE_CHEATS` 且启动带 `-allowEditorPrefs`；确认 `DD2CheatCn.dll` 在 `BepInEx/plugins/` 下；查看 `BepInEx/LogOutput.log` 是否有 `DD2 作弊插件启动` 日志。

**Q：macOS 上游戏怎么用 BepInEx 启动？**
A：按 BepInEx 官方 macOS 说明操作：把 `run_bepinex.sh` 放到游戏根目录并设好 `executable_name`，然后通过它启动（或在 Steam 启动选项里指向该脚本）。

**Q：会影响成就吗？**
A：本修改器不被识别为 mod；用不用由你自行判断，风险自负。

---

## 免责声明

本项目仅供**单人离线**游戏体验与学习交流使用。请勿用于任何联机/竞技场景。使用产生的任何后果由使用者自行承担。游戏版权归 Red Hook Studios 所有。

---

## 目录结构

```
.
├── README.md              # 中文说明（本文件）
├── README.en.md           # English README
├── dd2-cheat-cn/          # 插件源码（C# / .NET）
│   ├── DD2CheatCn.csproj
│   ├── Plugin.cs          # 入口 + Harmony 补丁
│   ├── ItemCheatWindow.cs # 物品修改器窗口
│   └── Cn.cs              # 作弊菜单英中词典
├── scripts/
│   ├── package.sh         # 构建 + 打 Release 包
│   ├── install-macos.sh   # macOS 一键安装到 BepInEx/plugins
│   └── install-windows.ps1# Windows 一键安装
└── docs/
    └── images/            # 截图 / GIF 放这里
```
