# 截图目录 / Screenshots

README 里用到的图：

| 文件 | 内容 |
|---|---|
| `desktop-cn.png` | 桌面端中文界面（已连接状态） |
| `desktop-en.png` | 桌面端 English 界面 |
| `overlay-cn.png` | 游戏主菜单上的中文面板 |
| `overlay-en.png` | 游戏主菜单上的英文面板 |
| `torch-pixel.png` | 面板收起态那枚像素火把（96×128，按代码里的画法重绘，透明底） |
| `badge-cn.png` | 早前的一张截图，右下角那枚徽章**不是**我们的火把，别再拿它当图标 |

`torch-pixel.png` / 工坊 `mod_icon.png` 都是按 `plugin/TrainerOverlay.cs` 里 `TorchArt()` 的 12×16 像素格子 + 色值重绘的（放大用最近邻，别用平滑缩放，否则像素边会糊）。

重新截图：启动桌面端后，用 `screencapture -x -o -l <window-id> <file>` 按窗口截，保持 2x 原样即可，不要加桌面背景。
