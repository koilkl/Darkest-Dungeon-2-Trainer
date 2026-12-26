using System;
using System.Reflection;
using Assets.Code.UI.Controllers;
using Assets.Code.UI.Screens;
using Assets.Code.Utils;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DD2CheatCn
{
    [BepInPlugin(Guid, "DD2 作弊菜单汉化 + 物品作弊器", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "dd2.cheat.cn";

        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo("DD2 作弊插件启动，开始打补丁...");

            Harmony harmony = new Harmony(Guid);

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

    internal static class Patches
    {
        // 把原本“塞满背包”的按钮改成打开我们自己的物品作弊器
        internal static bool GiveLotsPrefix(PauseMenuUiControllerBhv __instance)
        {
            try
            {
                ItemCheatWindow.Open(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogError("打开物品作弊器失败: " + e);
            }

            return false; // 跳过原方法
        }

        internal static void PauseMenuOpenPostfix(PauseMenuUiControllerBhv __instance)
        {
            try
            {
                GameObject cheatButtons = FieldRef<PauseMenuUiControllerBhv, GameObject>(__instance, "m_cheatButtons");
                if (cheatButtons != null)
                {
                    foreach (TextMeshProUGUI t in cheatButtons.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.text = Cn.T(t.text);
                    }
                }

                LocalizeSingle(__instance, "m_fpsLockText");
                LocalizeSingle(__instance, "m_toggleGraphyText");
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("暂停菜单汉化失败: " + e.Message);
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
            LocalizeSingle(__instance, "m_fpsLockText");
        }

        internal static void GraphyTextPostfix(PauseMenuUiControllerBhv __instance)
        {
            LocalizeSingle(__instance, "m_toggleGraphyText");
        }

        internal static void CreateButtonPostfix(Button __result, string label)
        {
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

                tmp.text = Cn.T(label);

                // 原按钮点击后会把文字改回英文，这里再补一次翻译
                __result.onClick.AddListener(() =>
                {
                    try
                    {
                        tmp.text = Cn.T(label);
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

        private static void LocalizeSingle(PauseMenuUiControllerBhv instance, string fieldName)
        {
            try
            {
                TextMeshProUGUI t = FieldRef<PauseMenuUiControllerBhv, TextMeshProUGUI>(instance, fieldName);
                if (t != null)
                {
                    t.text = Cn.T(t.text);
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
