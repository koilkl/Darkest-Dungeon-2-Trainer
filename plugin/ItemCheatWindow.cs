using System;
using System.Collections.Generic;
using Assets.Code.Game;
using Assets.Code.Item;
using Assets.Code.Library;
using Assets.Code.Player;
using Assets.Code.UI.Controllers;
using Assets.Code.Utils;
using UnityEngine;

namespace DD2Companion
{
    /// <summary>
    /// 物品作弊器：列出全部物品，点一下“获取”即可直接加入背包，
    /// 使用 AddItemsWithOverflow 绕过背包容量上限（不受原有“物品限定”影响）。
    /// 界面用 Unity IMGUI 绘制，会自动叠加在游戏画面之上。
    /// </summary>
    internal static class ItemCheatWindow
    {
        internal static bool Visible;

        private const int WindowId = 0xDD2C;
        private static Rect _rect = new Rect(70f, 50f, 820f, 640f);

        private static string _search = string.Empty;
        private static string _lastSearch = null;
        private static int _qty = 1;
        private static Vector2 _scroll;

        private static object _libRef;
        private static readonly List<Entry> _shown = new List<Entry>();

        private static PauseMenuUiControllerBhv _pauseMenu;

        private static GUIStyle _box;
        private static GUIStyle _label;
        private static GUIStyle _title;
        private static GUIStyle _id;
        private static GUIStyle _header;
        private static Font _cjkFont;

        private sealed class Entry
        {
            public ItemDefinition Def;
            public string Title;
        }

        internal static void Open(PauseMenuUiControllerBhv pauseMenu)
        {
            _pauseMenu = pauseMenu;
            Visible = true;
            _lastSearch = null; // 强制重建列表
            try
            {
                pauseMenu?.SetCanvasGroupInteractable(false);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("禁用暂停菜单交互失败: " + e.Message);
            }
        }

        internal static void Toggle()
        {
            if (Visible)
            {
                Close();
            }
            else
            {
                Open(null);
            }
        }

        internal static void Close()
        {
            Visible = false;
            try
            {
                _pauseMenu?.SetCanvasGroupInteractable(true);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("恢复暂停菜单交互失败: " + e.Message);
            }
        }

        internal static void Draw()
        {
            if (!Visible)
            {
                return;
            }

            EnsureStyles();
            _rect = GUI.Window(
                WindowId,
                _rect,
                DrawWindow,
                Loc.Pick(
                    "物品作弊器（点击“获取”直接拿取，不受背包上限限制）",
                    "Item Trainer (click Get to take items directly, ignores inventory limits)"),
                _header);
        }

        private static void EnsureStyles()
        {
            if (_label != null)
            {
                return;
            }

            try
            {
                _cjkFont = Font.CreateDynamicFontFromOSFont(
                    new[]
                    {
                        // macOS
                        "PingFang SC", "Heiti SC", "STHeiti", "Hiragino Sans GB", "Arial Unicode MS",
                        // Windows
                        "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "SimSun", "MS Gothic", "Malgun Gothic"
                    }, 16);
            }
            catch
            {
                _cjkFont = null;
            }

            _label = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = false };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _id = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.65f, 0.65f, 0.65f) } };
            _header = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            _box = new GUIStyle(GUI.skin.box);

            if (_cjkFont != null)
            {
                _label.font = _cjkFont;
                _title.font = _cjkFont;
                _header.font = _cjkFont;
                _id.font = _cjkFont;
                GUI.skin.textField.font = _cjkFont;
                GUI.skin.button.font = _cjkFont;
            }
        }

        private static void DrawWindow(int id)
        {
            GUILayout.BeginVertical(_box);

            // 顶部工具栏
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.Pick("搜索:", "Search:"), _label, GUILayout.Width(52f));
            _search = GUILayout.TextField(_search ?? string.Empty, GUILayout.Width(200f));
            if (GUILayout.Button(Loc.Pick("清空", "Clear"), GUILayout.Width(56f)))
            {
                _search = string.Empty;
            }

            GUILayout.Space(12f);
            GUILayout.Label(Loc.Pick("数量:", "Qty:"), _label, GUILayout.Width(45f));
            foreach (int q in new[] { 1, 10, 99, 999 })
            {
                string cap = (_qty == q) ? ("[" + q + "]") : q.ToString();
                if (GUILayout.Button(cap, GUILayout.Width(46f)))
                {
                    _qty = q;
                }
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.Pick("全部获取", "Get All"), GUILayout.Width(80f)))
            {
                AddAll();
            }

            if (GUILayout.Button(Loc.Pick("关闭", "Close"), GUILayout.Width(58f)))
            {
                Close();
            }

            GUILayout.EndHorizontal();

            PlayerItemInventory inv = GetInventory();
            List<Entry> list = GetShown();

            if (inv == null)
            {
                GUILayout.Space(10f);
                GUILayout.Label(
                    Loc.Pick(
                        "请先进入一局游戏（旅馆 / 行车 / 战斗）后再打开本窗口。",
                        "Enter a run (inn / driving / combat) before opening this window."),
                    _title);
            }
            else
            {
                GUILayout.Label(
                    Loc.Pick(
                        "共 " + list.Count + " 项。点右侧“获取”直接把该物品加入马车背包。",
                        list.Count + " item(s). Click \"Get\" on a row to add it to your stagecoach inventory."),
                    _label);
                _scroll = GUILayout.BeginScrollView(_scroll);
                foreach (Entry e in list)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(e.Title, _label, GUILayout.Width(430f));
                    GUILayout.Label(e.Def.m_id, _id, GUILayout.Width(210f));
                    if (GUILayout.Button(Loc.Pick("获取", "Get"), GUILayout.Width(70f)))
                    {
                        Add(inv, e.Def, _qty);
                    }

                    GUILayout.EndHorizontal();
                }

                GUILayout.EndScrollView();
            }

            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }

        private static List<Entry> GetShown()
        {
            Library<string, ItemDefinition> lib = GetLibrary();
            if (lib == null)
            {
                _shown.Clear();
                return _shown;
            }

            if (!ReferenceEquals(_libRef, lib) || _lastSearch != _search)
            {
                _libRef = lib;
                _lastSearch = _search;
                Rebuild(lib);
            }

            return _shown;
        }

        private static void Rebuild(Library<string, ItemDefinition> lib)
        {
            _shown.Clear();
            string needle = (_search ?? string.Empty).Trim().ToLowerInvariant();

            IReadOnlyList<ItemDefinition> all;
            try
            {
                all = lib.GetLibraryElements();
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("读取物品库失败: " + e.Message);
                return;
            }

            if (all == null)
            {
                return;
            }

            foreach (ItemDefinition def in all)
            {
                if (def == null)
                {
                    continue;
                }

                string title;
                try
                {
                    title = ItemDescription.GetTitle(def);
                }
                catch
                {
                    title = def.m_id ?? "(未知)";
                }

                if (string.IsNullOrEmpty(title))
                {
                    title = def.m_id ?? "(未知)";
                }

                if (needle.Length > 0)
                {
                    string id = def.m_id ?? string.Empty;
                    if (title.ToLowerInvariant().IndexOf(needle, StringComparison.Ordinal) < 0 &&
                        id.ToLowerInvariant().IndexOf(needle, StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }
                }

                _shown.Add(new Entry { Def = def, Title = title });
            }

            _shown.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.Ordinal));
        }

        private static Library<string, ItemDefinition> GetLibrary()
        {
            try
            {
                return SingletonMonoBehaviour<Library<string, ItemDefinition>>.Instance;
            }
            catch
            {
                return null;
            }
        }

        private static PlayerItemInventory GetInventory()
        {
            try
            {
                GameTypeMgr mgr = Singleton<GameTypeMgr>.Instance;
                return mgr?.PlayerInventory;
            }
            catch
            {
                return null;
            }
        }

        private static void Add(PlayerItemInventory inv, ItemDefinition def, int qty)
        {
            try
            {
                inv.AddItemsWithOverflow(def, qty, false);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogError("添加物品失败 [" + def?.m_id + "]: " + e);
            }
        }

        private static void AddAll()
        {
            PlayerItemInventory inv = GetInventory();
            if (inv == null)
            {
                return;
            }

            List<Entry> list = GetShown();
            foreach (Entry e in list)
            {
                Add(inv, e.Def, _qty);
            }

            Plugin.Log?.LogInfo("一键获取：已尝试添加 " + list.Count + " 种物品 x" + _qty);
        }
    }
}
