using System;
using System.Reflection;
using Assets.Code.Game;
using Assets.Code.Inputs;
using Assets.Code.UI.Controllers;
using Assets.Code.UI.Screens;
using Assets.Code.Utils;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DD2Companion
{
    [BepInPlugin(Guid, "DD2 Companion（暗黑地牢 2 小助手）", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "dd2.companion";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        /// <summary>插件配置（也用来记住浮窗与火把的位置、尺寸）。</summary>
        internal static ConfigFile Cfg;

        /// <summary>界面语言：zh（中文，默认）或 en（English）。游戏内左上角/桌面端可一键切换，无需改文件。</summary>
        internal static ConfigEntry<string> Language;

        /// <summary>是否汉化游戏自带的作弊菜单（默认开，出问题可关）。</summary>
        internal static ConfigEntry<bool> PauseMenuCn;

        internal static DesktopBridge desktop;

        /// <summary>是否汉化游戏自带的作弊菜单：界面语言为中文、且没被配置关掉。</summary>
        internal static bool CnMenu => PauseMenuCn != null && PauseMenuCn.Value && Language != null && Language.Value == "zh";

        private static void PollDesktop(InputSystemBhv __instance)
        {
            if (!TrainerOverlay.Host) __instance.gameObject.AddComponent<TrainerOverlay>();
            try { desktop?.Poll(); }
            catch (Exception e)
            {
                desktop = null;
                Log.LogError("桌面连接已停止：" + e);
            }
        }

        internal static volatile bool Quit;

        private void OnApplicationQuit() { Quit = true; }

        /// <summary>
        /// 老版本叫 dd2.cheat.cn / DD2CheatCn.dll，配置文件也跟着 GUID 走。
        /// 改名后新插件读 dd2.companion.cfg；这里把旧文件里的界面语言搬过来，
        /// 免得升级后语言被重置成默认值（面板位置同理可加，但拖一下更省事）。
        /// </summary>
        private static string LegacyLanguage()
        {
            try
            {
                string legacy = System.IO.Path.Combine(Paths.ConfigPath, "dd2.cheat.cn.cfg");
                if (!System.IO.File.Exists(legacy)) return null;

                string section = null;
                foreach (string raw in System.IO.File.ReadAllLines(legacy))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]")) { section = line.Substring(1, line.Length - 2).Trim(); continue; }
                    if (section != "General") continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    if (line.Substring(0, eq).Trim() != "Language") continue;

                    string value = line.Substring(eq + 1).Trim();
                    return value == "en" || value == "zh" ? value : null;
                }
            }
            catch
            {
                // 迁移失败就用默认值，不影响功能
            }

            return null;
        }

        private void Awake()
        {
            Log = Logger;
            Cfg = Config;

            string legacyLanguage = LegacyLanguage();

            Language = Config.Bind(
                "General",
                "Language",
                legacyLanguage ?? "zh",
                new ConfigDescription(
                    "界面语言 / UI language：zh（中文）或 en（English）",
                    new AcceptableValueList<string>("zh", "en")));

            // 游戏自带作弊菜单的汉化：只改暂停菜单里那几个作弊按钮，不碰游戏其他文本。
            // 出问题可在 BepInEx\config\DD2Companion.cfg 里关掉，面板功能不受影响。
            PauseMenuCn = Config.Bind(
                "General",
                "LocalizeGameCheatMenu",
                true,
                "汉化游戏自带的作弊菜单（暂停菜单里的那些按钮）/ Localize the game's own cheat menu");

            Log.LogInfo("DD2 Companion v" + Version + " 启动，开始打补丁…（语言 / Language = " + Language.Value + "）");

            Harmony harmony = new Harmony(Guid);
            harmony.Patch(AccessTools.Method(typeof(InputSystemBhv), "Update"),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(PollDesktop)));
            try
            {
                desktop = new DesktopBridge(harmony);
                Application.runInBackground = true;
            }
            catch (Exception e) { Log.LogError("桌面连接初始化失败：" + e); }

            // 主菜单等场景没有 InputSystemBhv，改为自己挂一个常驻对象驱动浮窗与桌面连接。
            try
            {
                var host = new GameObject("DD2CompanionRuntime");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.hideFlags = HideFlags.HideAndDontSave;
                host.AddComponent<TrainerOverlay>();
                host.AddComponent<TrainerTicker>();
                Log.LogInfo("[完成] 常驻运行器（主菜单也可连接）/ Resident ticker");
                // 启动期如果卡住，只有心跳能区分「进程还活着但主线程被卡」还是「整个进程卡死」。
                var beat = new System.Threading.Thread(() =>
                {
                    for (int i = 1; i <= 200 && !Quit; i++)
                    {
                        System.Threading.Thread.Sleep(3000);
                        try { Log.LogInfo("[心跳] " + (i * 3) + "s  帧=" + Time.frameCount); } catch { }
                    }
                }) { IsBackground = true, Name = "DD2CompanionHeartbeat" };
                beat.Start();
            }
            catch (Exception e) { Log.LogError("[失败] 常驻运行器 -> " + e); }

            // 汉化补丁照旧挂上，但改不改文本由 CnMenu 在运行时决定：
            // 界面语言是中文才汉化暂停菜单；英文（或任何非中文）保持游戏原版，来回切语言立刻生效。
            Log.LogInfo(CnMenu
                ? "[汉化] 界面语言 = zh，汉化游戏自带作弊菜单"
                : "[保持原版] 界面语言 = " + Language.Value + "，游戏自带作弊菜单不汉化");

            TryPatch(harmony,
                AccessTools.Method(typeof(PauseMenuUiControllerBhv), "CheatButtonGiveLotsOfStuff"),
                prefix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.GiveLotsPrefix), BindingFlags.Static | BindingFlags.NonPublic)),
                description: "暂停菜单-物品作弊器按钮");

            TryPatch(harmony,
                AccessTools.Method(typeof(PauseMenuUiControllerBhv), "OnScreenOpenStart"),
                postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.PauseMenuOpenPostfix), BindingFlags.Static | BindingFlags.NonPublic)),
                description: "暂停菜单-汉化");

            TryPatch(harmony,
                AccessTools.Method(typeof(PauseMenuUiControllerBhv), "OnScreenCloseStart"),
                postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.PauseMenuClosePostfix), BindingFlags.Static | BindingFlags.NonPublic)),
                description: "暂停菜单-关闭时收起窗口");

            TryPatch(harmony,
                AccessTools.Method(typeof(PauseMenuUiControllerBhv), "CheatButtonToggleFpsLock"),
                postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.FpsTextPostfix), BindingFlags.Static | BindingFlags.NonPublic)),
                description: "帧率锁定按钮-汉化");

            TryPatch(harmony,
                AccessTools.Method(typeof(PauseMenuUiControllerBhv), "CheatButtonToggleGraphy"),
                postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.GraphyTextPostfix), BindingFlags.Static | BindingFlags.NonPublic)),
                description: "Graphy 按钮-汉化");

            TryPatch(harmony,
                AccessTools.Method(typeof(DebugCheatMenuUiBhv), "CreateButton"),
                postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.CreateButtonPostfix), BindingFlags.Static | BindingFlags.NonPublic)),
                description: "调试作弊菜单-汉化");

            // 这里原先还挂过一个全局兜底：拦截 TMP_Text.text 的 setter，任何代码赋值的文本都过一遍词典。
            // 它会把游戏里所有文本都卷进来（含剧情、提示、动态数字），只要词典撞上同名字符串就会改错，
            // 是这一块最不稳定的来源，已移除；汉化只走上面那些明确标注的方法。

            Log.LogInfo("补丁流程结束。");
        }

        private void TryPatch(Harmony harmony, MethodInfo target, HarmonyMethod prefix = null, HarmonyMethod postfix = null, string description = null)
        {
            if (target == null)
            {
                Log.LogWarning("[跳过] 找不到方法: " + description);
                return;
            }

            try
            {
                harmony.Patch(target, prefix, postfix);
                Log.LogInfo("[完成] " + description);
            }
            catch (Exception e)
            {
                Log.LogError("[失败] " + description + " -> " + e);
            }
        }

        private void OnGUI()
        {
            try
            {
                ItemCheatWindow.Draw();
            }
            catch (Exception e)
            {
                Log?.LogError("绘制物品作弊器窗口出错: " + e);
            }
        }
    }

    /// <summary>驱动桌面端心跳与指令轮询，不依赖游戏自己的输入系统。</summary>
    internal sealed class TrainerTicker : MonoBehaviour
    {
        private float nextCheck;
        private int lastMode = -1;

        private void Update()
        {
            // 卡在启动画面时，这一行能说明游戏模式走到了哪一步（卡住就不会再变）。
            try
            {
                int now = (int)GameModeMgr.CurrentMode;
                if (now != lastMode) { lastMode = now; Plugin.Log?.LogInfo("[模式] " + GameModeMgr.CurrentMode); }
            }
            catch { }
            // 窗口被盖住/切到别的 Space 时 Unity 会按“未激活”暂停，加载协程就停在半路；
            // 每秒重申一次后台运行，避免一启动就卡在加载画面。
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 1f;
                try { if (!Application.runInBackground) Application.runInBackground = true; } catch { }
            }
            try { DesktopBridge.FlushKills(); }
            catch (Exception e) { Plugin.Log?.LogWarning("秒杀队列处理失败：" + e.Message); }
            try { Plugin.desktop?.Poll(); }
            catch (Exception e)
            {
                Plugin.desktop = null;
                Plugin.Log?.LogError("桌面连接已停止：" + e);
            }
        }
    }

    internal static class Patches
    {
        // 把原本“塞满背包”的按钮改成打开我们自己的物品作弊器
        internal static bool GiveLotsPrefix(PauseMenuUiControllerBhv __instance)
        {
            try
            {
                TrainerOverlay.OpenSupplies();
            }
            catch (Exception e)
            {
                Plugin.Log?.LogError("打开物品作弊器失败: " + e);
            }

            return false; // 跳过原方法
        }

        internal static void PauseMenuOpenPostfix(PauseMenuUiControllerBhv __instance)
        {
            if (!Plugin.CnMenu) return;
            try
            {
                GameObject cheatButtons = FieldRef<PauseMenuUiControllerBhv, GameObject>(__instance, "m_cheatButtons");
                bool cheatRefOk = cheatButtons != null;

                int total = 0;
                int hit = 0;
                var leftEnglish = new System.Collections.Generic.List<string>();

                // 只扫作弊按钮区（m_cheatButtons）。拿不到才退回整个暂停菜单——
                // 扫根节点会把语言切换、音量等原生控件一起卷进来，中文一换就顶掉游戏自己的本地化文本。
                Component scope = cheatRefOk ? (Component)cheatButtons.transform : (Component)__instance;
                int noFont = 0;
                foreach (TextMeshProUGUI t in scope.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    total++;
                    string before = t.text;
                    string after = Loc.T(before);
                    if (string.Equals(after, before) && !string.IsNullOrEmpty(before) && before.Length > 1)
                    {
                        // 没翻出来的一律记下来：下一次往 Loc 的 Map 里补一条就够，不用重编代码逻辑
                        if (leftEnglish.Count < 30 && System.Text.RegularExpressions.Regex.IsMatch(before, "[A-Za-z]"))
                        {
                            leftEnglish.Add(before);
                        }
                    }
                    if (!string.Equals(after, before))
                    {
                        // 没有中文字形就直接留英文，宁可英文也别显示方块
                        if (!EnsureCjk(t.font))
                        {
                            noFont++;
                            continue;
                        }

                        t.text = after;
                        // 字体 fallback 是后挂上去的，不清一次网格会保留上一版（方块）的字形。
                        t.havePropertiesChanged = true;
                        t.ForceMeshUpdate();
                        hit++;
                    }
                }

                LocalizeSingle(__instance, "m_fpsLockText");
                LocalizeSingle(__instance, "m_toggleGraphyText");

                Plugin.Log?.LogInfo(
                    "[诊断] 暂停菜单汉化：m_cheatButtons=" + (cheatRefOk ? "有" : "空") +
                    "，扫描 TMP 文本 " + total + " 个，命中翻译 " + hit + " 个" +
                    (noFont > 0 ? "，缺中文字形而跳过 " + noFont + " 个" : "") +
                    (leftEnglish.Count > 0 ? "，仍是英文 " + leftEnglish.Count + " 条：" + string.Join(" | ", leftEnglish) : "") + "。");
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("暂停菜单汉化失败: " + e);
            }
        }

        internal static void PauseMenuClosePostfix(PauseMenuUiControllerBhv __instance)
        {
            if (ItemCheatWindow.Visible)
            {
                ItemCheatWindow.Close();
            }
        }

        internal static void FpsTextPostfix(PauseMenuUiControllerBhv __instance)
        {
            if (!Plugin.CnMenu) return;
            LocalizeSingle(__instance, "m_fpsLockText");
        }

        internal static void GraphyTextPostfix(PauseMenuUiControllerBhv __instance)
        {
            if (!Plugin.CnMenu) return;
            LocalizeSingle(__instance, "m_toggleGraphyText");
        }

        internal static void CreateButtonPostfix(Button __result, string label)
        {
            if (!Plugin.CnMenu) return;
            try
            {
                if (__result == null)
                {
                    return;
                }

                TextMeshProUGUI tmp = __result.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp == null)
                {
                    return;
                }

                bool canCn = EnsureCjk(tmp.font);
                if (canCn)
                {
                    tmp.text = Loc.T(label);
                }

                // 原按钮点击后会把文字改回英文，这里再补一次翻译
                __result.onClick.AddListener(() =>
                {
                    try
                    {
                        if (canCn)
                        {
                            tmp.text = Loc.T(label);
                        }
                    }
                    catch
                    {
                        // ignore
                    }
                });
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("调试菜单汉化失败: " + e.Message);
            }
        }

        // ---- 物品作弊器快捷键：反引号 ` ----

        private const string HotkeyAction = "DD2CompanionOpenSupplies";

        private static bool _hotkeyBound;
        private static InputActionDelegate _hotkeyDelegate;

        internal static void SubscribeCheatButtonsPostfix()
        {
            if (_hotkeyBound)
            {
                return;
            }

            try
            {
                InputSystemBhv input = SingletonMonoBehaviour<InputSystemBhv>.Instance;
                if (input == null)
                {
                    return;
                }

                input.SetInputActionMapEnabled(InputSystemBhv.MAP_UI, false);
                input.GenerateInputAction(HotkeyAction, "backquote", "", InputSystemBhv.MAP_UI, "Keyboard");
                _hotkeyDelegate = OnTrainerHotkey;
                InputSystemBhv.AddListener(HotkeyAction, _hotkeyDelegate);
                input.SetInputActionMapEnabled(InputSystemBhv.MAP_UI, true);

                _hotkeyBound = true;
                Plugin.Log?.LogInfo("已注册快捷键：按 ` 打开/关闭物品作弊器");
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("注册物品作弊器快捷键失败: " + e);
            }
        }

        internal static void UnsubscribeCheatButtonsPostfix()
        {
            if (!_hotkeyBound)
            {
                return;
            }

            try
            {
                if (_hotkeyDelegate != null)
                {
                    InputSystemBhv.RemoveListener(HotkeyAction, _hotkeyDelegate);
                }
            }
            catch
            {
                // ignore
            }

            _hotkeyBound = false;
        }

        private static void OnTrainerHotkey(string actionName, InputActionDelegateValues values)
        {
            if (!values.m_performed)
            {
                return;
            }

            try
            {
                ItemCheatWindow.Toggle();
            }
            catch (Exception e)
            {
                Plugin.Log?.LogError("快捷键打开物品作弊器失败: " + e);
            }
        }

        // ---- 中文 TMP 字形 ----
        // 游戏自带的 TMP 字体普遍不含汉字，直接写中文就是方块/空白。
        // 做法：找一份有汉字的字体资源挂到该文本所用字体的 fallback 链上；找不到就宁可不汉化。

        private static TMP_FontAsset _cjkFont;
        private static bool _cjkTried;

        // 判定用的探针字：要能覆盖实际译文里出现的生僻字，否则只会拿到“碰巧烘焙了几个字”的字体。
        private static readonly char[] CjkProbe = { '暗', '黑', '烛', '缚', '炬', '芸', '涛', '祭', '坛', '渊' };

        private static bool CoversAll(TMP_FontAsset f)
        {
            if (f == null)
            {
                return false;
            }

            foreach (char c in CjkProbe)
            {
                bool ok;
                try { ok = f.HasCharacter(c, false, true); }
                catch { ok = false; }

                if (!ok)
                {
                    return false;
                }
            }

            return true;
        }

        private static TMP_FontAsset CjkFont()
        {
            if (_cjkTried)
            {
                return _cjkFont;
            }

            _cjkTried = true;

            // 1) 游戏里自带的字体：只认“动态图集”的，且要能覆盖全部探针字。
            //    之前这里只试了「暗」「希」两个字，结果挑中 ReggaeOne —— 它只是烘焙了那两个字，
            //    其余汉字全是方块 / 空白，就是“一堆方块字”的来源。
            try
            {
                foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                {
                    if (f == null || f.atlasPopulationMode != AtlasPopulationMode.Dynamic)
                    {
                        continue;
                    }

                    if (CoversAll(f))
                    {
                        _cjkFont = f;
                        break;
                    }
                }
            }
            catch
            {
                // ignore
            }

            // 2) 退到自己用系统字体现造一份动态字体。
            if (_cjkFont == null)
            {
                string[] families = { "PingFang SC", "Hiragino Sans GB", "Heiti SC", "Songti SC", "Microsoft YaHei", "Noto Sans CJK SC", "SimHei", "Arial Unicode MS" };
                foreach (string family in families)
                {
                    try
                    {
                        TMP_FontAsset made = TMP_FontAsset.CreateFontAsset(family, "Regular", 48);
                        if (made == null)
                        {
                            continue;
                        }

                        made.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                        made.isMultiAtlasTexturesEnabled = true;
                        if (CoversAll(made))
                        {
                            _cjkFont = made;
                            break;
                        }
                    }
                    catch
                    {
                        // 下一个家族
                    }
                }
            }

            Plugin.Log?.LogInfo("[字体] 中文字形来源：" + (_cjkFont != null
                ? _cjkFont.name + (string.IsNullOrEmpty(_cjkFont.sourceFontFile ? _cjkFont.sourceFontFile.name : null) ? "" : " / " + _cjkFont.sourceFontFile.name)
                : "未找到，作弊菜单保持英文"));
            return _cjkFont;
        }

        private static bool EnsureCjk(TMP_FontAsset font)
        {
            if (font == null)
            {
                return false;
            }

            TMP_FontAsset cjk = CjkFont();
            if (cjk == null)
            {
                return false;
            }

            if (font == cjk)
            {
                return true;
            }

            try
            {
                if (font.fallbackFontAssetTable == null)
                {
                    font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                }

                if (!font.fallbackFontAssetTable.Contains(cjk))
                {
                    font.fallbackFontAssetTable.Add(cjk);
                }

                // 汉化文本的字数远超单张图集容量，不开多图集会在控制台刷 “atlas full” 并回落成方块。
                cjk.isMultiAtlasTexturesEnabled = true;
                font.isMultiAtlasTexturesEnabled = true;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void LocalizeSingle(PauseMenuUiControllerBhv instance, string fieldName)
        {
            try
            {
                TextMeshProUGUI t = FieldRef<PauseMenuUiControllerBhv, TextMeshProUGUI>(instance, fieldName);
                if (t != null)
                {
                    string after = Loc.T(t.text);
                    if (!string.Equals(after, t.text) && EnsureCjk(t.font))
                    {
                        t.text = after;
                        t.havePropertiesChanged = true;
                        t.ForceMeshUpdate();
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        private static TField FieldRef<TType, TField>(TType instance, string fieldName)
        {
            try
            {
                var access = AccessTools.FieldRefAccess<TType, TField>(fieldName);
                return access(instance);
            }
            catch
            {
                return default;
            }
        }
    }
}
