# 创意工坊：怎么做一个 mod、怎么传上去

《暗黑地牢 2》的工坊 mod **只能是数据**：一张目录表 `manifest.json` + 覆盖用的 `*.Group.csv`（可选 `Assets/` 里的资源），游戏自带的加载器不执行任何代码。所以这个目录里做的东西**不是** DD2 Companion 修改器本体，而是一个独立的数据 mod —— 修改器因为要跑代码（BepInEx 插件），上不了工坊。

这里已经放好一个能直接上传的最小示例，改数值、改图、跑一条命令就能发。

## 目录里有什么

```
workshop/
├── mod/                                      ← 上传的就是这个文件夹
│   ├── manifest.json                         ← 名称 / 简介 / 版本 / 模式
│   ├── altar_of_hope_rules_data_export.Group.csv   ← 覆盖用的数据表（示例：开局蜡烛 12→120、祭坛刷新 3→20）
│   ├── mod_icon.png                          ← 512×512 图标（工坊封面 + 游戏内列表）
│   └── Assets/catalog.json                   ← 空目录表，游戏挂载 mod 时要用，别删
├── workshop.vdf                              ← steamcmd 的上传配置
└── publish.sh                                ← 一条命令上传
```

## 1. 先做内容

数据表在 `<游戏>/Darkest Dungeon II.app/Contents/Resources/Data/StreamingAssets/Excel/`（Windows 是 `Darkest Dungeon II_Data/StreamingAssets/Excel/`），430 张 `*.Group.csv`，绝大多数数值都在里面。

规则三条：

1. **文件名必须和原表完全一致**，放在 mod 根目录，游戏用它覆盖原表
2. **整张表都要带上**，不是只给改过的那几行
3. **换行符保持原样**（这批表是 CRLF）。用 Python/脚本改数值，别整份重写，否则一行都不会被替换

示例里只动了两个数字：

```
m_SkipIntroProfileValue,12,   →   120     # 跳过教学时给的蜡烛
m_MaxRerollInventory,3,       →   20      # 祭坛刷新次数
```

## 2. 本地先测

把 `workshop/mod/` 整个文件夹复制到：

```
<游戏>/Darkest Dungeon II.app/Contents/Resources/Data/StreamingAssets/mods/你的mod名/
```

进游戏 → 主菜单 Mods → 勾上它 → 新开一局验证。**Mods 里能勾上、进游戏数值变了**，再上传；否则先查 `manifest.json` 有没有写坏、CSV 是不是整份。

## 3. 上传

```sh
# Steam 先完全退出；STEAM_USER 换成你的账号
STEAM_USER=你的账号 ./workshop/publish.sh
```

脚本做的事就是官方推荐的那条命令：

```
steamcmd +login <账号> +workshop_build_item workshop/workshop.vdf +quit
```

- 没装 steamcmd：`brew install --cask steamcmd`（或 `STEAMCMD=/path/to/steamcmd` 指过去）
- 第一次 `publishedfileid` 是 `0` → 创建新条目，成功后 steamcmd 会把 id 写回 `workshop.vdf`
- 之后同一条命令就是**更新**，`changenote` 里写更新说明
- 条目建好后，在 Steam 网页端补截图、标签、可见性

## 4. 这个条目的定位：宣传页 + 顺手给点东西

不是"用 mod 复刻修改器"，两件事分工明确：

- **工坊条目 = 曝光位**。标题带 `DD2 Companion`，描述第一段就说清"这是修改器的宣传页"，让搜 mod 的人知道有这个工具、去哪拿。
- **附带内容 = 让人订阅得下去的理由**。订阅了就有两个数字变宽松（开局蜡烛、祭坛刷新），取消订阅就回原版，不动存档。所以它不是空壳，也不会让"装了跟没装一样"的人给差评。
- 真正带代码的功能（解锁全部、秒杀、调速度）**工坊做不出来**，只能留在 GitHub / Nexus，这也是为什么必须让工坊页把人往那边引。

几条别踩的线：

- 别做成"没有任何数据改动、只有一段广告"的条目：玩家订阅后发现毫无变化 → 差评 + 举报，条目会被下架，反复发还有账号风险。
- 同一个账号别重复发多个同类条目刷曝光，工坊对这种行为处理很直接。
- 上架顺序建议：先 `visibility` 留 `0`（私有/仅自己）传一次，确认 Steam 那边不拦、页面正常，再改 `2`（公开）。

## 5. 换个题材怎么做

复制 `workshop/mod/`，按需要改：

| 想改的 | 动哪张表 |
|---|---|
| 开局资源、马车装甲/车轮上限 | `kingdom_rules_data_export.Group.csv`、`run_rules_data_export.Group.csv` |
| 马车容量、装备槽 | `stagecoach_upgrades_export.Group.csv` |
| 祭坛价格、抽取次数 | `altar_of_hope_rules_data_export.Group.csv`、`cost_data_export.Group.csv` |
| 英雄数值、技能 | `hero_*_data_export.Group.csv`、`effect_data_export.Group.csv` |

改完记得同步 `manifest.json` 的 `title` / `description` / `version`，以及 `workshop.vdf` 的同名字段。

## 6. 图标

`mod/mod_icon.png` 用的就是面板收起时那枚**像素火把**——和 `plugin/TrainerOverlay.cs` 里 `TorchArt()` 画的是同一份 12×16 像素格子、同一组色值，放大到 512×512（最近邻，不插值）。

- 重画：直接照 `TorchArt()` 的 rows 和色值重绘，别用平滑缩放，像素边会糊。
- 不要用 `docs/images/badge-cn.png`：那是早期的一张截图，右下角那枚徽章不是我们的火把，看着像但不是同一个东西。
- README 开头那张小图（`docs/images/torch-pixel.png`）也是同一份画法，只是尺寸小。
