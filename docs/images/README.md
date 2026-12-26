# 截图目录 / Screenshots

README 里用到的图：

| 文件 | 内容 |
|---|---|
| `desktop-cn.png` | 桌面端中文界面（已连接状态） |
| `desktop-en.png` | 桌面端 English 界面 |
| `overlay-cn.png` | 游戏主菜单上的中文面板 |
| `overlay-en.png` | 游戏主菜单上的英文面板 |
| `torch-72.png` | 面板收起后左上角那枚像素火把（README 开头用，72×72，按原尺寸插入） |
| `badge-cn.png` | 火把徽章的原始截图（几乎全黑，只用来当裁图素材，别直接放进文档） |

`torch-72.png` 是从 `badge-cn.png` 里裁出徽章再缩放的：`ffmpeg -i badge-cn.png -vf "crop=280:280:2592:1570,scale=512:512"` → 再 `scale=72:72`。

重新截图：启动桌面端后，用 `screencapture -x -o -l <window-id> <file>` 按窗口截，保持 2x 原样即可，不要加桌面背景。
