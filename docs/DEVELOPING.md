# 开发与实现说明

面向要编译、改代码、查问题的人。普通使用请看 [README](../README.md)。

## 目录结构

```
plugin/          BepInEx 插件（DD2Companion.dll）：游戏内面板、桌面桥、作弊菜单汉化
desktop/         Avalonia 桌面壳（DD2Trainer，App 名 DD2 Companion）：启动、选路径、连接状态
scripts/         打包与安装脚本
docs/images/     README 截图
dist/            构建产物
```

两端通过游戏目录里的 `BepInEx/TrainerLink` 文件通道通信（`session` / `ui-language` / `app` / `*.req` / `*.reply`），不联网、不开端口。

## 从源码构建

```sh
# 插件（需要游戏已安装：工程会引用游戏的 IronCrown.dll）
dotnet build plugin/DD2Companion.csproj -c Release

# 桌面端
dotnet build desktop/DD2Companion.Desktop.csproj -c Release

# 出包
sh scripts/package.sh 1.0.0
sh scripts/package-desktop.sh
```

- 插件产物：`plugin/bin/Release/DD2Companion.dll`
- 桌面端产物：`desktop/bin/Release/net10.0/osx-arm64/DD2Trainer`
- 桌面端内嵌插件 DLL（`EmbeddedResource`），所以改完插件要重新发布桌面端，否则启动器装的还是旧插件
- 发布桌面端必须带 `-p:FrameworkArchive=<BepInEx 5 zip>`，否则 App 会提示"请使用完整桌面发行包"

## 命名与升级兼容

| | 当前 | 旧（1.0.0 之前） |
|---|---|---|
| 插件目录 | `plugin/` | `dd2-cheat-cn/` |
| 插件 DLL | `DD2Companion.dll` | `DD2CheatCn.dll` |
| BepInEx GUID | `dd2.companion` | `dd2.cheat.cn` |
| 配置文件 | `BepInEx/config/dd2.companion.cfg` | `dd2.cheat.cn.cfg` |

- 启动器启动游戏时会主动删掉残留的 `DD2CheatCn.dll`：两个 DLL 同时存在会把同一批方法补两遍，游戏直接崩
- 首次启动会从旧 cfg 里继承界面语言，面板位置回默认值
- 桌面端二进制名仍是 `DD2Trainer`（App 名 `DD2 Companion`），改它会牵动 App 结构、签名和已装位置

## 作弊菜单汉化怎么做的

游戏自带的作弊菜单按钮是硬编码英文，不走本地化表，只能运行时替换：

1. `Patches.PauseMenuOpenPostfix` 只扫暂停菜单的作弊按钮区（`m_cheatButtons`），扫全屏会把语言切换、音量等原生控件一起卷进来
2. `Patches.CreateButtonPostfix` 处理调试作弊菜单，标签来自 `CheatHotKeyType` 枚举名
3. 译文先查 `Localization.cs` 的整句表（按游戏 72 个 `CheatHotKeyType` 枚举名逐条对照过），整句没命中再按词表拼装（`Add Gold`、`GFX_TOGGLE_LUT_PASS` 这类）
4. 游戏自带 TMP 字体没有汉字，替换前必须把带汉字的字体挂进 fallback 链；找不到就宁可留英文，不出方块
5. 语言 = 英文时走反查表还原原文，保证切回去还是原版
6. 扫描到但翻不出来的条目会写进日志：`[诊断] 暂停菜单汉化：... 仍是英文 N 条：…`，照着补整句表即可

## 解锁的三种机制

| 类别 | 游戏原本怎么给 | 插件怎么做 |
|---|---|---|
| 人物 / 通用 / 记忆（轨道） | 按顺序逐段花蜡烛 | 走游戏购买流程 + 把该轨「已花蜡烛」推到总价 + 写里程碑 id；临时补足蜡烛，结算后还原 |
| 物品（四类奖池） | 花蜡烛抽奖随机命中 | 按解锁表把表内全部 id 写进档案，跳过抽奖 |
| 外观 / 技能 | 祭坛购买 / 回忆神龛 5 章 | 直接写解锁 id（`pal_`、`_wpn_`、皮肤、`herostory_`） |

**只写解锁 id 是不够的**：祭坛界面按「这条线已花掉多少蜡烛」显示点到第几级，所以点满时必须同时推进度，否则「档案里 id 全在、界面上却一格没亮」。物品解锁绕过抽奖，所以「回忆 x/y」这类抽奖计数不会涨，但图鉴确实解锁。

在真实档案上核对过（`m_Unlocks` 329 条）：轨道 18/18 到 100%、饰品 73/73、三类物品各 30/30、外观 66/66、英雄技能 51/51。

## 排查

- 游戏目录 `BepInEx/LogOutput.log`：插件加载、`[心跳]`、`[模式]`、`[祭坛]`、`[汉化]` 诊断行都在这
- `~/Library/Logs/RedHook/Darkest Dungeon II/Player.log`：Unity 侧，卡加载时看这里
- `~/Library/Application Support/DD2Trainer/launch.log`：桌面端启动记录、Steam 注入结果

**点了启动游戏一闪就没**：通常是没有通过 Steam 启动。启动器会注入 `SteamAppId`；手动在终端跑 `run_bepinex.sh` 时也要带上，否则 Steam 会重启进程。

## 已知现象

- 启动期偶尔卡在 RedHook 标题画面（带不带插件都出现过，未定性；内存分配失败是可疑点）
- 解锁后界面要重新进入才刷新
- 创意工坊装不了这个：工坊 mod 只有 `manifest.json` + `*.Group.csv` + `Assets/` 这类数据，游戏自带加载器不执行代码
