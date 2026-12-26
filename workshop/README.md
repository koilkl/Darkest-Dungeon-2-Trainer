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

## 4. 关于"在工坊宣传修改器"

能理解你想借工坊的流量，但有几件事得先说清：

- **工坊条目本身必须是能用的 mod**。只挂一张"来用我的修改器"的空条目，容易被举报/下架，反复发还有账号风险 —— 所以示例是一个真能用的数据 mod，简介里带一句修改器链接。
- 修改器真正的传播渠道是 **GitHub / Nexus**，以及 B 站、贴吧、Reddit 的帖子；工坊页面顶多算个"顺带的入口"。
- 想让工坊条目更有说服力，内容最好和修改器的卖点对齐，比如"希望祭坛更宽裕"（本示例）、"马车容量更大"、"物品掉率更高"这类**只改数值、不破坏存档**的改动。带代码的功能（秒杀、速度、解锁全开）在工坊里做不出来。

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

`mod/icon.png`（即 `mod/mod_icon.png`）用的就是修改器面板收起时那枚**像素火把徽章**，同一张图，项目只认这一个记号。

- 来源：`docs/images/badge-cn.png` 原图（2940×1912）里右下角那枚徽章，`ffmpeg` 裁 280×280 后 lanczos 放大到 512×512，轻微 unsharp 收边。
- 为什么不用生成图：生成的火把和面板里的火把不是同一个东西，玩家认图标认的是"那个火把"。
- 要重做：从 `badge-cn.png` 再裁一次即可，别用已经 `sips -Z 1400` 压过的小图（像素边缘会被糊掉）。
