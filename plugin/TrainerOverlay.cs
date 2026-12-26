using System;
using System.Linq;
using Assets.Code.Actor;
using Assets.Code.Game;
using Assets.Code.Game.Events;
using Assets.Code.Map;
using Assets.Code.Map.Minimap;
using Assets.Code.Item;
using Assets.Code.Rules;
using Assets.Code.Run;
using Assets.Code.Presentation;
using Assets.Code.Profile;
using Assets.Code.Source;
using Assets.Code.Utils;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DD2Companion
{
    // 挂在跨场景输入管理器上，而不是某个暂停菜单的预制体上。
    public sealed partial class TrainerOverlay : MonoBehaviour
    {
        internal static TrainerOverlay Host;
        private static bool visible;
        private static int page;
        private static int lastPanelFrame = -100;
        internal static string Status => Phase() + " / " +
            (visible && Time.frameCount-lastPanelFrame < 10 ? "panel rendered" : "panel closed or not drawn");
        private Rect window = new Rect(24, 60, 604, 620);
        private Rect badge = new Rect(24, 96, 44, 52);
        private Texture2D torchTex;
        private Rect layoutSaved = new Rect(-1, -1, 0, 0), badgeSaved = new Rect(-1, -1, 0, 0);
        private bool badgePressed;
        private float badgeMoved;
        private float Scale => Mathf.Clamp(Screen.height / 950f, 1, 2);
        private string note = "", query = "", qty = "1";
        private bool noteOk = true;
        private string[] catalog = Array.Empty<string>(), filtered = Array.Empty<string>();
        private int offset;

        private Font font;
        private GUIStyle title, chip, muted, label, section, foot, noteStyle, noteErr,
            button, primary, tab, tabOn, cell, field, frame, card, line, badgeStyle, badgeFrame, badgeTip;
        private readonly System.Collections.Generic.List<Texture2D> swatches = new System.Collections.Generic.List<Texture2D>();
        private MapMgrBhv confirmMap;
        private float confirmUntil;
        private RectTransform shield;
        private GameObject canvas;
        // Loc 的静态构造一旦抛异常（例如词表里有重复键），整类就永久不可用，
        // 之后每一帧 T() 都抛、面板只剩一块黑底。这里兜一层：定位失败就退回中文原文，
        // 至少界面能画出来、能点，而不是整块黑屏。
        private static bool locBroken;
        private static string T(string zh, string en)
        {
            if (locBroken) return zh;
            try { return Loc.Pick(zh, en); }
            catch (Exception e)
            {
                locBroken = true;
                Plugin.Log?.LogError("[汉化] 词表初始化失败，界面退回中文原文：" + e.Message);
                return zh;
            }
        }
        private static GameModeType Mode => GameModeMgr.CurrentMode;
        private static bool Stable
        {
            get
            {
                // 主菜单里 GameModeMgr 没有模式（UNDETERMINED），以前这里直接判死，
                // 结果就是「在菜单里永远看不到火把徽章、面板也点不出来」——外面那个启动器
                // 说「已连接」，点「打开面板」却什么都没发生。
                // 现在只要不在切场景、且过了启动那几秒，就允许画；真正需要行车的页面自己会拦。
                try
                {
                    if (Time.realtimeSinceStartup < 6f) return false;
                    var mgr = Singleton<GameModeMgr>.Instance;
                    return mgr == null || !mgr.IsChangingState();
                }
                catch { return false; }
            }
        }
        private static bool Run => Stable && (Mode == GameModeType.DRIVING || Mode == GameModeType.COMBAT || Mode == GameModeType.INN);
        internal static void RequireRun()
        {
            if (!Run) throw new InvalidOperationException(T("请先进入行车、旅馆或战斗。", "Enter driving, an inn or combat first."));
        }
        internal static void Open()
        {
            if (Host != null) Host.AnchorPanelToBadge();
            visible = true;
        }

        internal static void Hide()
        {
            if (Host != null) Host.AnchorBadgeToPanel();
            visible = false;
        }
        internal static bool IsVisible => visible;
        internal static bool Toggle() { visible = !visible; return visible; }
        internal static void OpenSupplies() { visible = true; page = 1; }

        private void Awake()
        {
            Host = this;
            canvas = new GameObject("DD2Trainer.PointerShield", typeof(Canvas), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            var layer = canvas.GetComponent<Canvas>();
            layer.renderMode = RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder = short.MaxValue;
            var target = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            target.transform.SetParent(canvas.transform, false);
            target.GetComponent<Image>().color = Color.clear;
            shield = target.GetComponent<RectTransform>();
            shield.anchorMin = shield.anchorMax = shield.pivot = new Vector2(0, 1);
            LoadLayout();
            Plugin.Log.LogInfo("暗黑地牢2小助手浮窗已安装 / Companion overlay ready (F8)");
        }
        private void OnDestroy() { SaveLayout(); if (Host == this) Host = null; if (canvas) Destroy(canvas); foreach (var tex in swatches) Destroy(tex); }
        private void Update()
        {
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true)
            {
                if (visible) Hide(); else Open();
            }
            if (!visible || !Stable || confirmPage != page || Mode != confirmMode || Time.unscaledTime > expires) pending = null;
            if (!visible || page != 3 || !Stable || Mode != GameModeType.DRIVING || Time.unscaledTime >= confirmUntil)
                confirmMap = null;
            var r = visible ? window : badge;
            shield.anchoredPosition = new Vector2(r.x, -r.y) * Scale;
            shield.sizeDelta = r.size * Scale;
        }

        // ---------------- 记住位置与尺寸 ----------------

        /// <summary>展开面板：面板左上角落在火把现在的位置，看起来就是同一个东西展开。</summary>
        private void AnchorPanelToBadge()
        {
            window.x = Mathf.Clamp(badge.x, 0, Mathf.Max(0, Screen.width / Scale - window.width));
            window.y = Mathf.Clamp(badge.y, 0, Mathf.Max(0, Screen.height / Scale - window.height));
        }

        /// <summary>收起成火把：火把停在面板左上角，不在别处冒出来。</summary>
        private void AnchorBadgeToPanel()
        {
            badge.x = Mathf.Clamp(window.x, 0, Mathf.Max(0, Screen.width / Scale - badge.width));
            badge.y = Mathf.Clamp(window.y, 0, Mathf.Max(0, Screen.height / Scale - badge.height));
            SaveLayout();
        }

        private void LoadLayout()
        {
            var cfg = Plugin.Cfg;
            if (cfg == null) return;
            window = new Rect(
                cfg.Bind("Layout", "WindowX", window.x).Value,
                cfg.Bind("Layout", "WindowY", window.y).Value,
                cfg.Bind("Layout", "WindowWidth", window.width).Value,
                cfg.Bind("Layout", "WindowHeight", window.height).Value);
            badge = new Rect(
                cfg.Bind("Layout", "BadgeX", badge.x).Value,
                cfg.Bind("Layout", "BadgeY", badge.y).Value,
                badge.width, badge.height);
        }

        private void SaveLayout()
        {
            var cfg = Plugin.Cfg;
            if (cfg == null) return;
            if (layoutSaved == window && badgeSaved == badge) return;
            cfg.Bind("Layout", "WindowX", window.x).Value = window.x;
            cfg.Bind("Layout", "WindowY", window.y).Value = window.y;
            cfg.Bind("Layout", "WindowWidth", window.width).Value = window.width;
            cfg.Bind("Layout", "WindowHeight", window.height).Value = window.height;
            cfg.Bind("Layout", "BadgeX", badge.x).Value = badge.x;
            cfg.Bind("Layout", "BadgeY", badge.y).Value = badge.y;
            cfg.Save();
            layoutSaved = window;
            badgeSaved = badge;
        }

        // ---------------- 视觉样式 ----------------

        private void Styles()
        {
            if (label != null) return;
            try { BuildStyles(); }
            catch (Exception e)
            {
                // 半成品样式会让后面每一帧都在 GUILayout 里炸；失败就整体丢掉，下一帧重建。
                label = null; title = null; chip = null; button = null; primary = null; tab = null; tabOn = null;
                frame = null; card = null; line = null; field = null; badgeStyle = null; badgeTip = null; badgeFrame = null; cell = null;
                Plugin.Log?.LogWarning("样式构建失败：" + e);
            }
        }

        private void BuildStyles()
        {

            var cream = new Color(.93f, .90f, .85f);
            var gold = new Color(.78f, .63f, .35f);
            var quiet = new Color(.62f, .68f, .63f);
            var faint = new Color(.48f, .54f, .50f);
            var ink = new Color(.09f, .11f, .11f);

            font = Font.CreateDynamicFontFromOSFont(new[] { "PingFang SC", "Microsoft YaHei", "Arial Unicode MS", "Arial" }, 16);

            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, wordWrap = true };
            label.normal.textColor = cream;

            title = new GUIStyle(label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            chip = new GUIStyle(label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            chip.normal.textColor = gold;
            chip.padding = new RectOffset(10, 10, 0, 0);
            chip.border = new RectOffset(0, 0, 0, 0);
            chip.normal.background = Swatch(.144f, .190f, .180f);
            muted = new GUIStyle(label) { fontSize = 13 };
            muted.normal.textColor = quiet;
            section = new GUIStyle(label) { fontSize = 12, fontStyle = FontStyle.Bold };
            section.normal.textColor = gold;
            foot = new GUIStyle(label) { fontSize = 11, wordWrap = false, clipping = TextClipping.Clip };
            foot.normal.textColor = faint;
            noteStyle = new GUIStyle(label) { fontSize = 13 };
            noteStyle.normal.textColor = new Color(.58f, .76f, .58f);
            noteErr = new GUIStyle(noteStyle);
            noteErr.normal.textColor = new Color(.86f, .56f, .50f);

            frame = new GUIStyle(GUI.skin.window)
            {
                padding = new RectOffset(16, 16, 14, 10),
                border = new RectOffset(0, 0, 0, 0),
                overflow = new RectOffset(0, 0, 0, 0)
            };
            var shell = Swatch(.071f, .094f, .102f);
            frame.normal.background = frame.onNormal.background = frame.hover.background = shell;
            frame.focused.background = shell;

            card = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(14, 14, 10, 10),
                margin = new RectOffset(0, 0, 0, 8),
                border = new RectOffset(0, 0, 0, 0)
            };
            card.normal.background = Swatch(.110f, .149f, .145f);

            button = new GUIStyle(GUI.skin.button)
            {
                font = font, fontSize = 14, fixedHeight = 27,
                padding = new RectOffset(10, 10, 3, 3)
            };
            foreach (var state in new[] { button.normal, button.hover, button.active, button.focused, button.onNormal })
                state.textColor = cream;
            button.hover.textColor = Color.white;
            button.normal.background = button.focused.background = Swatch(.165f, .212f, .204f);
            button.hover.background = Swatch(.231f, .286f, .271f);
            button.active.background = Swatch(.125f, .165f, .161f);

            primary = new GUIStyle(button) { fontStyle = FontStyle.Bold };
            foreach (var state in new[] { primary.normal, primary.hover, primary.active, primary.focused, primary.onNormal })
                state.textColor = ink;
            primary.normal.background = primary.focused.background = Swatch(.784f, .631f, .353f);
            primary.hover.background = Swatch(.855f, .714f, .443f);
            primary.active.background = Swatch(.694f, .549f, .286f);

            cell = new GUIStyle(button) { fontSize = 12, clipping = TextClipping.Clip, wordWrap = false };
            cell.padding = new RectOffset(6, 6, 3, 3);
            cell.margin = new RectOffset(0, 0, 2, 2);

            tab = new GUIStyle(button) { fontSize = 13, fixedHeight = 30 };
            tabOn = new GUIStyle(primary) { fontSize = 13, fixedHeight = 30 };

            field = new GUIStyle(GUI.skin.textField) { font = font, fontSize = 14, fixedHeight = 27, padding = new RectOffset(8, 8, 4, 4) };
            field.normal.background = Swatch(.070f, .098f, .098f);
            field.normal.textColor = cream;
            field.focused.textColor = cream;
            field.hover.textColor = cream;
            field.active.textColor = cream;

            // IMGUI 自带的 button/label 样式带左右 margin（Unity 默认各 4px）。
            // 只要用 GUILayout.Width(Col(n)) 精确算宽，这部分 margin 就会让整行右侧溢出，
            // 速度档位、伤害倍率那几行一直「顶出边界」就是这个原因。全部清零，让 Width 就是实际占地。
            button.margin = new RectOffset(0, 0, 2, 2);
            primary.margin = new RectOffset(0, 0, 2, 2);
            tab.margin = new RectOffset(0, 0, 0, 0);
            tabOn.margin = new RectOffset(0, 0, 0, 0);
            label.margin = new RectOffset(0, 0, 2, 2);
            title.margin = new RectOffset(0, 0, 2, 0);
            chip.margin = new RectOffset(0, 0, 0, 0);
            muted.margin = new RectOffset(0, 0, 1, 1);
            section.margin = new RectOffset(0, 0, 6, 3);
            foot.margin = new RectOffset(0, 0, 0, 0);
            field.margin = new RectOffset(0, 0, 2, 2);

            line = new GUIStyle { fixedHeight = 1, margin = new RectOffset(0, 0, 0, 0), padding = new RectOffset(0, 0, 0, 0) };
            line.normal.background = Swatch(.204f, .255f, .243f);

            badgeStyle = new GUIStyle(primary) { fontSize = 12, fixedHeight = 20, fontStyle = FontStyle.Bold };
            badgeStyle.margin = new RectOffset(0, 0, 0, 0);
            badgeTip = new GUIStyle(label) { fontSize = 10, alignment = TextAnchor.MiddleCenter };
            badgeTip.margin = new RectOffset(0, 0, 0, 0);
            badgeTip.normal.textColor = gold;
            badgeFrame = new GUIStyle(GUI.skin.window)
            {
                padding = new RectOffset(0, 0, 0, 0),
                border = new RectOffset(0, 0, 0, 0),
                overflow = new RectOffset(0, 0, 0, 0)
            };
            var clear = Swatch(.784f, .631f, .353f);
            clear.SetPixel(0, 0, new Color(0, 0, 0, 0)); clear.Apply();
            badgeFrame.normal.background = badgeFrame.onNormal.background = badgeFrame.hover.background =
                badgeFrame.focused.background = clear;
        }

        private Texture2D Swatch(float r, float g, float b)
        {
            var tex = new Texture2D(1, 1);
            // 项目是线性色彩空间：直接写 sRGB 数值会被当成线性值，显示发灰。先转线性再写入。
            tex.SetPixel(0, 0, new Color(r, g, b, 1).linear); tex.Apply(); swatches.Add(tex);
            return tex;
        }

        // ---------------- 基础排版 ----------------

        private void Card() => GUILayout.BeginVertical(card);
        private static void EndCard() => GUILayout.EndVertical();
        private void Section(string text) => GUILayout.Label(text, section);
        private bool Btn(string text) => GUILayout.Button(text, button);
        private bool Btn(string text, float width) => GUILayout.Button(text, button, GUILayout.Width(width));
        private const int PerRow = 5;
        // 内容区宽度 = 窗口 - frame 左右内边距；列宽按这一行实际有几个按钮算，避免超出行尾。
        private float Content => window.width - 60f;
        // 列宽刻意比“刚好均分”再窄一点：GUILayout 行内还有一个我们读不到的默认间距，
        // 按均分算宽度，英文长标签会让最后一列顶出卡片。宁可右侧留几像素，也不要越界。
        private float Col(int n) => Mathf.Max(40f, (Content - (n - 1) * 8f) / Mathf.Max(1, n) - 2f);
        private float ColWidth => Col(PerRow);
        private bool Cell(string text) => Cell(text, PerRow);
        // 不写死宽度：让 GUILayout 均分剩余空间。自己算 Width 一定会被 margin/spacing 的细节坑到右边溢出，
        // 交给 ExpandWidth 之后，行内不管几个按钮都不会顶出卡片。
        // 网格必须给死宽度：GUILayout.Button 的最小宽度等于文字宽度，用 ExpandWidth 时
        // 英文长标签会把整行顶出卡片右边（表现为最后那一列被面板边缘切掉）。
        // 宽度按 Content 和列数算出，顺带用省略号兜住放不下的长标签。
        private bool Cell(string text, int n) => GUILayout.Button(text, cell, GUILayout.Width(Col(n)));
        private static bool inRow;
        // 行内已经由 Row() 统一给了 6px 间距，行里再调 Gap() 会把列宽挤出去，直接忽略。
        private static void Gap() { if (!inRow) GUILayout.Space(6); }
        private void Row(Action body)
        {
            // Col(n) 里按 6px 间距算的列宽，这里把行内间距也钉成 6，两边才对得上。
            inRow = true;
            GUILayout.BeginHorizontal();
            body();
            GUILayout.EndHorizontal();
            inRow = false;
        }

        private void OnGUI()
        {
            // 场景切换 / 启动加载期间不画也不碰游戏单例：IMGUI 一路读 Singleton 会把加载卡住。
            if (!Stable) return;
            try { DrawGui(); }
            catch (Exception e) { if (Time.unscaledTime > 5f) Plugin.Log?.LogWarning("浮窗绘制失败：" + e.Message); }
        }

        private void DrawGui()
        {
            Styles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            GUI.depth = -10000;
            if (!visible)
            {
                if (Event.current.type == EventType.MouseUp) SaveLayout();
                badge.x = Mathf.Clamp(badge.x, 0, Screen.width / Scale - badge.width);
                badge.y = Mathf.Clamp(badge.y, 0, Screen.height / Scale - badge.height);
                badge = GUI.Window(0xDD31, badge, DrawBadge, "", badgeFrame);
                return;
            }
            float maxW = Mathf.Min(980, Screen.width / Scale - 24);
            float maxH = Mathf.Min(900, Screen.height / Scale - 30);
            window.width = Mathf.Clamp(window.width, 520, Mathf.Max(520, maxW));
            window.height = Mathf.Clamp(window.height, 600, Mathf.Max(600, maxH));
            window.x = Mathf.Clamp(window.x, 0, Screen.width / Scale - window.width);
            window.y = Mathf.Clamp(window.y, 0, Screen.height / Scale - window.height);
            window = GUI.Window(0xDD30, window, DrawPanel, "", frame);
            if (Event.current.type == EventType.MouseUp) SaveLayout();
        }

        private static string Phase()
        {
            if (!Stable) return T("场景切换中", "Transition");
            if (Mode == GameModeType.ALTAR_OF_HOPE) return T("准备期 · 希望祭坛", "Preparation · Altar of Hope");
            if (Mode == GameModeType.HERO_SELECT || Mode == GameModeType.EMBARK) return T("准备期 · 组队出发", "Preparation · Embark");
            if (Mode == GameModeType.COMBAT) return T("征程 · 交战", "Expedition · Combat");
            if (Mode == GameModeType.INN) return T("征程 · 旅馆", "Expedition · Inn");
            if (Mode == GameModeType.DRIVING) return T("征程 · 行车", "Expedition · Driving");
            return Mode.GetName();
        }

        private void Act(Func<string> action)
        {
            try { note = action(); noteOk = true; }
            catch (Exception e) { note = e.Message; noteOk = false; Plugin.Log.LogWarning(e.Message); }
        }

        private string Command(params string[] command)
        {
            if (Plugin.desktop == null) throw new InvalidOperationException(T("游戏连接组件未就绪。", "Bridge unavailable."));
            return Plugin.desktop.Execute(new[] { "" }.Concat(command).ToArray());
        }

        // ---------------- 主面板 ----------------

        private string chipText = "";
        private float chipWidth = 100;
        private bool resizing;
        private readonly GUIStyle gripStyle = new GUIStyle { fontSize = 11, alignment = TextAnchor.MiddleCenter };

        private void ResizeHandle()
        {
            var grip = new Rect(window.width - 20, window.height - 20, 20, 20);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && grip.Contains(e.mousePosition)) { resizing = true; e.Use(); }
            else if (resizing && e.type == EventType.MouseDrag)
            {
                window.width += e.delta.x;
                window.height += e.delta.y;
                e.Use();
            }
            else if (resizing && (e.type == EventType.MouseUp || e.type == EventType.Ignore || !(Mouse.current?.leftButton.isPressed ?? false))) resizing = false;
            if (e.type == EventType.Repaint)
            {
                gripStyle.normal.textColor = grip.Contains(e.mousePosition) ? new Color(.86f, .72f, .45f) : new Color(.42f, .48f, .45f);
                GUI.Label(new Rect(window.width - 24, window.height - 24, 20, 20), "◢", gripStyle);
            }
        }

        private void DrawPanel(int id)
        {
            if (Event.current.type == EventType.Repaint) lastPanelFrame = Time.frameCount;
            ResizeHandle();

            GUILayout.BeginHorizontal(GUILayout.Height(34));
            GUILayout.Label(T("暗黑地牢2小助手", "DD2 Companion"), title, GUILayout.Height(34));
            GUILayout.Space(10);
            string phase = Phase();
            if (phase != chipText)
            {
                chipText = phase;
                chipWidth = chip.CalcSize(new GUIContent(phase)).x + 20;
            }
            GUILayout.Label(phase, chip, GUILayout.Height(34), GUILayout.Width(chipWidth));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("中", Loc.IsEnglish ? button : tabOn, GUILayout.Width(32), GUILayout.Height(34))) Loc.SetLanguage(Loc.Chinese);
            if (GUILayout.Button("EN", Loc.IsEnglish ? tabOn : button, GUILayout.Width(38), GUILayout.Height(34))) Loc.SetLanguage(Loc.English);
            GUILayout.Space(6);
            if (GUILayout.Button(T("收起  F8", "Hide  F8"), button, GUILayout.Width(88), GUILayout.Height(34))) Hide();
            GUILayout.EndHorizontal();

            GUILayout.Box("", line, GUILayout.Height(1), GUILayout.ExpandWidth(true));

            GUILayout.BeginHorizontal();
            var tabs = new[] { T("队伍", "Party"), T("物资", "Supplies"), T("英雄关系", "Affinity"), T("行动", "Actions"), T("养成头衔", "Progression") };
            float tabWidth = Mathf.Floor((window.width - 32f - (tabs.Length - 1) * 4f) / tabs.Length);
            for (int i = 0; i < tabs.Length; i++)
                if (GUILayout.Button(tabs[i], i == page ? tabOn : tab, GUILayout.Width(tabWidth)) && i != page)
                {
                    page = i; note = ""; confirmMap = null; pending = null;
                }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            if (page == 0) PartyPage();
            else if (page == 4) ProgressionPage();
            else if (!Run) Unavailable();
            else if (page == 1) Supplies();
            else if (page == 2) Relations();
            else Actions();

            GUILayout.FlexibleSpace();
            GUILayout.Box("", line, GUILayout.Height(1), GUILayout.ExpandWidth(true));
            GUILayout.BeginHorizontal();
            GUILayout.Label(note.Length == 0 ? T("拖动标题栏移动 · 右下角缩放", "Drag header to move · corner to resize") : note, noteOk ? noteStyle : noteErr);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("v" + Plugin.Version + "  ·  koilkl", foot, GUILayout.Width(150));
            GUILayout.FlexibleSpace();
            GUILayout.Label("github.com/koilkl/Darkest-Dungeon-2-Trainer", foot, GUILayout.Width(300));
            GUILayout.EndHorizontal();

            GUI.DragWindow(new Rect(0, 0, window.width - 220, 40));
        }

        // 收起态就是一个像素小火把：点一下展开面板，按住可以拖到任何位置。
        private void DrawBadge(int id)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0) { badgePressed = true; badgeMoved = 0f; }
            else if (badgePressed && e.type == EventType.MouseDrag) badgeMoved += e.delta.magnitude;
            else if (e.type == EventType.MouseUp && e.button == 0 && badgePressed)
            {
                badgePressed = false;
                // 拖动时窗口跟着鼠标走，局部坐标几乎不变，只能按累计位移判定「点击」。
                if (badgeMoved < 6f) Open();
            }
            if (torchTex == null) torchTex = TorchArt();
            var box = new Rect(2, 2, badge.width - 4, badge.height - 4);
            GUI.DrawTexture(box, torchTex, ScaleMode.ScaleToFit, true);
            if (box.Contains(e.mousePosition)) GUI.Label(new Rect(0, badge.height - 2, badge.width, 16), T("F8", "F8"), badgeTip);
            GUI.DragWindow(new Rect(0, 0, badge.width, badge.height));
        }

        private static Texture2D TorchArt()
        {
            string[] rows =
            {
                "............",
                ".....yy.....",
                "....yyyy....",
                "...yyoyyy...",
                "...yoooyy...",
                "...rooooor..",
                "....roorr...",
                "....ggggg...",
                ".....hh.....",
                ".....hh.....",
                ".....kk.....",
                ".....kk.....",
                ".....hh.....",
                ".....kk.....",
                ".....kk.....",
                "............",
            };
            var tex = new Texture2D(rows[0].Length, rows.Length) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    Color c;
                    switch (rows[y][x])
                    {
                        case 'y': c = new Color(1f, .85f, .42f, 1f); break;
                        case 'o': c = new Color(.94f, .62f, .22f, 1f); break;
                        case 'r': c = new Color(.70f, .34f, .12f, 1f); break;
                        case 'g': c = new Color(.78f, .63f, .35f, 1f); break;
                        case 'h': c = new Color(.42f, .29f, .17f, 1f); break;
                        case 'k': c = new Color(.24f, .16f, .10f, 1f); break;
                        default: c = new Color(0, 0, 0, 0); break;
                    }
                    tex.SetPixel(x, rows.Length - 1 - y, c.linear);
                }
            tex.Apply();
            return tex;
        }

        // 养成头衔：祭坛（蜡烛、技能线、饰品、通用）和档案（道途/外观/记忆槽）合成一页，用两个小条目切换。
        private int progressionSub;

        private void ProgressionPage()
        {
            string[] subs = { T("希望祭坛", "Altar of Hope"), T("档案与记忆", "Profile") };
            GUILayout.BeginHorizontal();
            for (int i = 0; i < subs.Length; i++)
            {
                if (GUILayout.Button(subs[i], progressionSub == i ? tabOn : tab, GUILayout.Width((window.width - 60f - 4f) / 2f)) && progressionSub != i)
                    progressionSub = i;
                if (i < subs.Length - 1) GUILayout.Space(4);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            if (progressionSub == 0) AltarPage();
            else ProgressPage();
        }

        private void Unavailable()
        {
            Card();
            Section(T("征程尚未开始", "Not in a run yet"));
            GUILayout.Label(T("选完英雄、进入山谷后，队伍、补给、关系和行动页可用。行车、旅馆与交战都支持。",
                "Party, supplies, affinity and actions unlock after hero selection. Driving, inns and combat all work."), label);
            EndCard();
        }

        // ---------------- 队伍 ----------------

        private void PartyPage()
        {
            if (!Run)
            {
                Card();
                if (Stable && Mode == GameModeType.ALTAR_OF_HOPE)
                {
                    Section(T("准备期 · 希望祭坛", "Preparation · Altar of Hope"));
                    GUILayout.Label(T("先领蜡烛，再按游戏原本的方式解锁项目。", "Grant candles, then use the altar to unlock upgrades."), label);
                    if (Btn(T("增加 10 根蜡烛", "Add 10 candles"))) Act(() => {
                        if (!Stable || Mode != GameModeType.ALTAR_OF_HOPE) throw new InvalidOperationException(Phase());
                        SingletonMonoBehaviour<ProfileBhv>.Instance.GetCurrentProfile().ProfileValues.ChangeValue(ProfileValueType.CANDLES, 10);
                        return T("已增加 10 根蜡烛。", "Added 10 candles.");
                    });
                }
                else
                {
                    Section(T("准备期", "Preparation"));
                    GUILayout.Label(T("在希望祭坛可以增加蜡烛；选人完成后可调整速度、伤害和治疗。",
                        "Visit the altar for candles. Speed, damage and healing unlock during an expedition."), label);
                }
                EndCard();
                return;
            }

            Card();
            float[] scales = SpeedScales();
            int[] usable = UsableScaleIndexes();
            int raw = SpeedIndex();
            int pos = Mathf.Max(0, Array.IndexOf(usable, raw));
            Section(T("游戏速度", "Game speed"));
            Row(() =>
            {
                GUILayout.Label(T("当前", "Now") + " ×" + (scales.Length > 0 ? scales[raw].ToString("0.##") : "1"), label, GUILayout.Width(92));
                Gap();
                float sliderWidth = Mathf.Max(80f, Content - 92f - 40f - 12f);
                int nextPos = Mathf.RoundToInt(GUILayout.HorizontalSlider(pos, 0, Mathf.Max(0, usable.Length - 1), GUILayout.Width(sliderWidth), GUILayout.Height(18)));
                if (nextPos != pos) Act(() => SetSpeed(usable[nextPos]));
                Gap();
                GUILayout.Label("×" + scales[usable[usable.Length - 1]].ToString("0.##"), muted, GUILayout.Width(28));
            });
            Row(() =>
            {
                for (int i = 0; i < usable.Length; i++)
                {
                    int target = usable[i];
                    if (Cell("×" + scales[target].ToString("0.##"), usable.Length) && target != SpeedIndex()) Act(() => SetSpeed(target));
                    if (i < usable.Length - 1) Gap();
                }
            });
            if (Time.timeScale <= 0.01f)
            {
                if (GUILayout.Button(T("速度卡在 0 了 · 点此恢复 ×1", "Stuck at 0 — restore ×1"), primary))
                    Act(() => SetSpeed(NormalScaleIndex()));
            }
            GUILayout.Label(T("拖动滑条即刻生效；暂停菜单打开时不能调速。", "Drag to apply instantly. Blocked while the pause menu is open."), muted);
            EndCard();

            Card();
            Section(T("英雄对敌伤害", "Outgoing hero damage"));
            Row(() =>
            {
                int[] steps = { 1, 2, 3, 5, 10 };
                for (int i = 0; i < steps.Length; i++)
                {
                    int n = steps[i];
                    if (Cell((DesktopBridge.Lethal ? "" : (DesktopBridge.Multiplier == n ? "● " : "")) + "×" + n, steps.Length)) Act(() => Command("damage", n.ToString()));
                    if (i < steps.Length - 1) Gap();
                }
            });
            if (Btn(T("秒杀全场敌人", "Kill all enemies now"))) Act(() => Command("strike"));
            GUILayout.Label(DesktopBridge.Lethal ? T("一击必杀已开", "one-hit kill on") : T("单点伤害倍率生效中", "damage multiplier active"), muted);
            bool lethalOn = DesktopBridge.Lethal;
            if (GUILayout.Button(T(lethalOn ? "● 秒杀：开（敌人进场上就死）" : "○ 秒杀：关（开启后敌人进场上就死）",
                    lethalOn ? "● Instant kill: ON (enemies die as they spawn)" : "○ Instant kill: OFF"), lethalOn ? primary : button))
                Act(() => Command("kill", lethalOn ? "off" : "on"));
            GUILayout.Label(T("开关打开后不用你动手：敌人一进战斗就自己死掉，只对敌人生效。想让它们站着挨打，就用上面的「秒杀全场敌人」点一次。",
                "While on you do nothing: enemies die the moment they enter combat, enemies only. To wipe them once with a hit instead, use Kill all enemies now above."), muted);
            EndCard();

            Card();
            Section(T("队伍状态", "Party status"));
            foreach (var hero in Party())
            {
                Row(() =>
                {
                    GUILayout.Label($"{Name(hero)}", label, GUILayout.Width(88));
                    GUILayout.Label($"HP {hero.HpRounded}/{hero.CurrentHpMax}", label, GUILayout.Width(92));
                    GUILayout.Label(T("压力", "Stress") + " " + hero.Stress, label, GUILayout.Width(70));
                    GUILayout.FlexibleSpace();
                    if (Btn(T("治疗 +10", "Heal +10"), 84)) Act(() => Heal(hero.ActorGuid, false));
                    Gap();
                    if (Btn(T("减压 2", "Stress −2"), 84)) Act(() => Heal(hero.ActorGuid, true));
                });
            }
            if (Party().Length == 0) GUILayout.Label(T("暂无可用英雄。", "No heroes available."), muted);
            EndCard();
        }

        private static float[] SpeedScales()
        {
            var speed = SingletonMonoBehaviour<GameSpeedMgr>.Instance;
            if (!speed) return new[] { 1f, 2f, 3f, 4f };
            return (float[])AccessTools.Field(typeof(GameSpeedMgr), "m_timeScales").GetValue(speed) ?? new[] { 1f };
        }

        private static int SpeedIndex()
        {
            var speed = SingletonMonoBehaviour<GameSpeedMgr>.Instance;
            if (!speed) return 0;
            return Mathf.Clamp((int)AccessTools.Field(typeof(GameSpeedMgr), "m_timeScaleIndex").GetValue(speed), 0, SpeedScales().Length - 1);
        }

        /// <summary>可选的档位：0 是游戏的暂停档（m_timeScales 的第一格），选进去时间就停住、事件循环也不再跑。</summary>
        private static int[] UsableScaleIndexes()
        {
            float[] scales = SpeedScales();
            var list = new System.Collections.Generic.List<int>();
            for (int i = 0; i < scales.Length; i++)
            {
                if (scales[i] > 0.05f) list.Add(i);
            }

            if (list.Count == 0) list.Add(Mathf.Clamp(SpeedIndex(), 0, Mathf.Max(0, scales.Length - 1)));
            return list.ToArray();
        }

        /// <summary>×1 所在的档位（找不到就取最接近 1 的）。</summary>
        private static int NormalScaleIndex()
        {
            float[] scales = SpeedScales();
            int best = 0;
            float bestDelta = float.MaxValue;
            for (int i = 0; i < scales.Length; i++)
            {
                float delta = Mathf.Abs(scales[i] - 1f);
                if (scales[i] > 0.05f && delta < bestDelta) { bestDelta = delta; best = i; }
            }

            return best;
        }

        private static string SetSpeed(int target)
        {
            RequireRun();
            var speed = SingletonMonoBehaviour<GameSpeedMgr>.Instance;
            if (!speed) throw new InvalidOperationException(T("速度组件未就绪。", "Speed manager unavailable."));

            float[] scales = SpeedScales();
            if (target < 0 || target >= scales.Length) throw new InvalidOperationException(T("此档位不可用。", "Speed unavailable."));
            if (scales[target] <= 0.05f) throw new InvalidOperationException(T("这一档是暂停档，不能当速度用。", "That slot is the pause slot, not a speed."));

            // 卡在 0 的时候游戏自己认为在暂停，这时不该再以「暂停中」为由拒绝恢复。
            bool stuckAtZero = Time.timeScale <= 0.01f;
            if (!stuckAtZero && speed.IsGamePaused()) throw new InvalidOperationException(T("请先关闭游戏暂停菜单。", "Unpause first."));

            // 直接写档位字段，不靠 EventIncrease/Decrease：事件在时间停住时可能永远不被处理，
            // 那就会出现「调到 0 再也调不回来」。
            try
            {
                AccessTools.Field(typeof(GameSpeedMgr), "m_timeScaleIndex").SetValue(speed, target);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("写速度档位失败：" + e.Message);
            }

            try
            {
                AccessTools.Method(typeof(GameSpeedMgr), "SetTimeScale", new[] { typeof(float) })
                    ?.Invoke(speed, new object[] { scales[target] });
            }
            catch
            {
                // 走兜底，直接设时间缩放
            }

            Time.timeScale = scales[target];
            return T("游戏速度", "Game speed") + " ×" + scales[target].ToString("0.##");
        }

        private static ActorInstance[] Party() => Singleton<GameTypeMgr>.Instance?.RosterManager?.GetPartyActors()?.Where(a => a != null).ToArray() ?? Array.Empty<ActorInstance>();

        // ---------------- 行动 ----------------

        private void Actions()
        {
            JourneyActions();

            Card();
            Section(T("01　征程资源", "01   Expedition resources"));
            GUILayout.BeginHorizontal();
            if (Cell(T("遗物 +10", "Relics +10"), 3)) Act(() => Command("give", RulesManager.GetRules<InventoryRules>().GOLD.m_id, "10"));
            Gap();
            if (Cell(T("珍宝 +10", "Baubles +10"), 3)) Act(() => Command("give", "valley_baubles", "10"));
            Gap();
            if (Cell(T("精通点 +4", "Mastery +4"), 3)) Act(() => ChangeRun(RunValueType.HERO_UPGRADE_POINTS, 4, T("精通点", "Mastery")));
            GUILayout.EndHorizontal();
            EndCard();

            Card();
            Section(T("02　火炬与怨念", "02   Flame and loathing"));
            GUILayout.BeginHorizontal();
            if (Cell(T("火炬 +10", "Flame +10"), 3)) Act(() => ChangeRun(RunValueType.TORCH, 10, T("火炬", "Flame")));
            Gap();
            if (Cell(T("火炬 −10", "Flame −10"), 3)) Act(() => ChangeRun(RunValueType.TORCH, -10, T("火炬", "Flame")));
            Gap();
            if (Cell(T("怨念 −1", "Loathing −1"), 3)) Act(() => ChangeRun(RunValueType.DOOM, -1, T("怨念", "Loathing")));
            GUILayout.EndHorizontal();
            EndCard();

            Card();
            Section(T("03　驿站马车整备", "03   Coach repairs"));
            GUILayout.BeginHorizontal();
            if (Cell(T("装甲 +1", "Armor +1"), 2)) Act(() => ChangeRun(RunValueType.STAGE_COACH_ARMOR, 1, T("装甲", "Armor")));
            Gap();
            if (Cell(T("车轮 +1", "Wheels +1"), 2)) Act(() => ChangeRun(RunValueType.STAGE_COACH_WHEELS, 1, T("车轮", "Wheels")));
            GUILayout.EndHorizontal();
            EndCard();

            Card();
            Section(T("04　区域情报", "04   Region scouting"));
            var map = Mode == GameModeType.DRIVING && SingletonMonoBehaviour<MapMgrBhv>.HasInstance() ? SingletonMonoBehaviour<MapMgrBhv>.Instance : null;
            if (!map || map.GetMinimapMgr() == null)
            {
                GUILayout.Label(T("行车且地图就绪时可以侦察。", "Available on the road once the map is ready."), label);
                EndCard();
                return;
            }
            if (!confirmMap || confirmMap != map)
            {
                if (Btn(T("侦察本区域地图…", "Scout this region…"))) { confirmMap = map; confirmUntil = Time.unscaledTime + 12; }
                GUILayout.Label(T("侦察会揭示整张区域地图，确认后无法撤销。", "Scouting reveals the whole region map; it cannot be undone."), muted);
                EndCard();
                return;
            }
            GUILayout.Label(T("揭示当前区域地图？此操作无法撤销。", "Reveal this region? This cannot be undone."), muted);
            GUILayout.BeginHorizontal();
            if (Cell(T("确认侦察", "Confirm scout"), 2)) Act(() => {
                RequireRun();
                if (Mode != GameModeType.DRIVING || confirmMap != map || Time.unscaledTime >= confirmUntil) throw new InvalidOperationException(Phase());
                confirmMap = null;
                map.GetMinimapMgr().StartScoutPulse(1000, new MinimapRevealFilter(1f, null, null));
                return T("已开始侦察当前区域。", "Scouting the current region.");
            });
            Gap();
            if (Cell(T("取消", "Cancel"), 2)) confirmMap = null;
            GUILayout.EndHorizontal();
            EndCard();
        }

        private static string ChangeRun(RunValueType type, int delta, string name)
        {
            RequireRun();
            var values = Singleton<GameTypeMgr>.Instance.RunValues;
            float before = values.GetValue(type);
            if (type == RunValueType.STAGE_COACH_ARMOR) Cheats.ChangeStageCoachArmor(delta);
            else if (type == RunValueType.STAGE_COACH_WHEELS) Cheats.ChangeStageCoachWheel(delta);
            else values.ChangeValue(type, delta, SourceType.DEBUG);
            return $"{name}：{before:0.##} → {values.GetValue(type):0.##}";
        }

        private static string Name(ActorInstance a) => string.IsNullOrEmpty(a.ActorName) ? a.ActorDataId : a.ActorName;

        private static string Heal(uint guid, bool stress)
        {
            RequireRun();
            var hero = Party().Single(a => a.ActorGuid == guid);
            float before = stress ? hero.Stress : hero.HpRounded;
            if (stress) hero.ApplyStressHeal(2, SourceType.DEBUG);
            else hero.ApplyHealthHeal(10, false, SourceType.DEBUG, false);
            return $"{Name(hero)}   {before} → {(stress ? hero.Stress : hero.HpRounded)}";
        }

        // ---------------- 英雄关系 ----------------

        private void Relations()
        {
            Card();
            Section(T("和睦值", "Affinity"));
            GUILayout.Label(T("调整两位英雄的和睦值；关系类型仍在旅馆按原规则判定。", "Adjust a pair's affinity. Relationship types still resolve at the inn."), muted);
            var party = Party();
            var manager = Singleton<GameTypeMgr>.Instance?.AffinityManager;
            int count = 0;
            for (int i = 0; i < party.Length; i++) for (int j = i + 1; j < party.Length; j++)
            {
                var a = party[i]; var b = party[j];
                var c = manager?.GetConnection(a.ActorGuid, b.ActorGuid);
                if (c == null || !c.IsActive) continue;
                count++;
                int min = c.GetLeaningMin(), max = c.GetLeaningMax(), value = c.GetLeaning();
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{Name(a)}  ·  {Name(b)}", label, GUILayout.Width(230));
                GUILayout.Label($"{value - min}/{max - min}", label, GUILayout.Width(60));
                GUILayout.FlexibleSpace();
                foreach (int delta in new[] { -1, 1 }) if (Btn(delta > 0 ? "+1" : "−1", 62)) Act(() => {
                    RequireRun();
                    c.SetLeaning(Mathf.Clamp(value + delta, min, max), null, SourceType.DEBUG);
                    return $"{Name(a)} · {Name(b)}   {value - min} → {c.GetLeaning() - min}";
                });
                GUILayout.EndHorizontal();
            }
            if (count == 0) GUILayout.Label(T("当前队伍还没有可调整的关系。", "No active pairs in the current party."), label);
            EndCard();
        }

        // ---------------- 马车补给 ----------------

        private void Supplies()
        {
            Card();
            Section(T("物品目录", "Item catalogue"));
            GUILayout.BeginHorizontal();
            string next = GUILayout.TextField(query, field, GUILayout.MinWidth(140));
            if (next != query) { query = next; Filter(); }
            if (Btn(T("读取物品", "Load items"))) Act(() => {
                catalog = Command("list").Split('\n').Where(s => s.Contains("\t")).ToArray(); Filter();
                return T("已读取物品：", "Items loaded: ") + catalog.Length;
            });
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(T("数量", "Qty"), muted, GUILayout.Width(36));
            qty = GUILayout.TextField(qty, 3, field, GUILayout.Width(52));
            GUILayout.Label(T("点「放入物品栏」直接把物品放进背包，不受容量上限限制。", "Give drops an item straight into the inventory, ignoring capacity limits."), muted);
            GUILayout.EndHorizontal();

            if (catalog.Length == 0)
            {
                GUILayout.Label(T("先点「读取物品」，再按名称或 ID 搜索。", "Load the item list, then search by name or ID."), label);
                EndCard();
                return;
            }

            GUILayout.BeginHorizontal();
            if (Btn("‹", 34)) offset = Math.Max(0, offset - 10);
            GUILayout.Label($"{(filtered.Length == 0 ? 0 : offset + 1)}–{Math.Min(offset + 10, filtered.Length)} / {filtered.Length}", muted);
            if (Btn("›", 34) && offset + 10 < filtered.Length) offset += 10;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            foreach (string row in filtered.Skip(offset).Take(10))
            {
                var entry = row.Split('\t');
                GUILayout.BeginHorizontal();
                GUILayout.Label(entry[1] + "   " + entry[0], label);
                GUILayout.FlexibleSpace();
                if (Btn(T("放入物品栏", "Give"))) Act(() => Command("give", entry[0], qty));
                GUILayout.EndHorizontal();
            }

            EndCard();
        }

        private void Filter() { filtered = catalog.Where(s => s.IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0).ToArray(); offset = 0; }
    }
}
