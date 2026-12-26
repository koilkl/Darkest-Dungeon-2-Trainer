using System.Collections.Generic;

namespace DD2CheatCn
{
    /// <summary>
    /// 作弊菜单英中对照词典。作弊菜单的按钮文字是硬编码英文（不走游戏本地化），
    /// 这里做运行时替换。未知文字原样返回。
    /// </summary>
    internal static class Cn
    {
        private static readonly Dictionary<string, string> Map = new Dictionary<string, string>
        {
            // ---- 暂停菜单 - 作弊按钮区 ----
            { "Give Lots of Stuff", "打开物品作弊器" },
            { "Add Trophy", "添加战利品" },
            { "Add 10 Candles", "添加 10 根蜡烛" },
            { "Reveal Region", "揭示区域" },
            { "Skip To Inn", "跳到旅店" },
            { "Skip To Altar", "跳到希望祭坛" },
            { "Skip To Hero", "跳到英雄选择" },
            { "+ Armor", "+ 马车装甲" },
            { "- Armor", "- 马车装甲" },
            { "+ Wheel", "+ 马车车轮" },
            { "- Wheel", "- 马车车轮" },
            { "Toggle Graphy (Consoles)", "切换性能监控 (Graphy)" },
            { "Adv. Graphy (Consoles)", "高级性能监控 (Graphy)" },
            { "Show Cheat Menu", "显示作弊菜单" },
            { "Gfx Debug Menu", "画面调试菜单" },
            { "Achievements", "成就" },

            // ---- 调试作弊菜单（由 CheatHotKeyType 枚举名动态生成）----
            { "AddGold", "添加金币" },
            { "AddTorch", "添加火把" },
            { "ReduceTorch", "减少火把" },
            { "AddDoom", "添加厄运" },
            { "ReduceDoom", "减少厄运" },
            { "AddUpgradePts", "添加升级点数" },
            { "ShowActorEditor", "显示角色编辑器" },
            { "Add Kingdom Currency Materials", "添加王国材料" },
            { "AddBaubles", "添加小玩意" },
            { "ClearBiomeModifiers", "清除区域修正" },
            { "SkipQuestStep", "跳过任务步骤" },
            { "HealHealth", "治疗生命值" },
            { "HealStress", "治疗压力" },
            { "DealDamage", "造成伤害" },
            { "DealStress", "造成压力" },
            { "TriggerBanter", "触发闲聊" },
            { "TriggerActOut", "触发崩溃行为" },
            { "AddStageCoachArmor", "增加马车装甲" },
            { "RemoveStageCoachArmor", "减少马车装甲" },
            { "AddStageCoachWheel", "增加马车车轮" },
            { "RemoveStageCoachWheel", "减少马车车轮" },
            { "OpenCombatDebug", "打开战斗调试" },
            { "OpenCombatDebugGamepad", "打开战斗调试 (手柄)" },
            { "ResetStagecoach", "重置马车" },
            { "IncreaseGameSpeed", "提高游戏速度" },
            { "IncreaseGameSpeedGamepad", "提高游戏速度 (手柄)" },
            { "DecreaseGameSpeed", "降低游戏速度" },
            { "DecreaseGameSpeedGamepad", "降低游戏速度 (手柄)" },
            { "OpenActorEditorToCurrent", "打开当前角色编辑器" },
            { "AdvanceActorEditorToNext", "切换下一个角色" },
            { "ShowNonDefaultEditorPrefs", "显示非默认调试项" },
            { "DeleteAllSaves", "删除所有存档" },
            { "DeleteAllSavesAndProfiles", "删除所有存档与档案" },
            { "ToggleDebugAudioPlayer", "切换调试音频播放器" },
            { "AddIdToLocalization", "显示本地化 ID" },
            { "NextLanguage", "切换下一个语言" },
            { "Screenshot", "截图" },
            { "Screenshotx1", "截图 x1" },
            { "Screenshotx2", "截图 x2" },
            { "Screenshotx3", "截图 x3" },

            // ---- 画面调试菜单（GFX Debug）----
            { "FrameTimings", "帧耗时统计" },
            { "ToggleDefaultLayer", "切换默认图层" },
            { "ToggleSkyboxLayer", "切换天空盒图层" },
            { "OutlinePass", "描边通道" },
            { "DDFogPass", "雾效通道" },
            { "BlurPass", "模糊通道" },
            { "LutPass", "LUT 通道" },
            { "RenderMgrDebug", "渲染管理器调试" },
            { "FlipDeferredExclusitivity", "切换延迟渲染独占" },
            { "Faster Outline", "快速描边" },
            { "TransparentObj", "透明物体" },
            { "TransparentSeparate", "透明物体分离" },
            { "TransparentGaussBlur", "透明高斯模糊" },
            { "DeferredPass", "延迟渲染通道" },
            { "DeferredPointLights", "延迟点光源" },
            { "DeferredSpotLights", "延迟聚光灯" },
            { "ToggleDeferredTiled", "切换延迟分块渲染" },
            { "ToggleDeferredFallback", "切换延迟回退" },
            { "TransparentRefrac", "透明折射" },
            { "Driving Torch Vignette", "驾驶火把暗角" },
            { "ToggleSlimeStencilOpt", "切换黏液模板优化" },
            { "CPUCull", "CPU 剔除" },
            { "GPUCull", "GPU 剔除" },
            { "MovementCull", "移动剔除" },
            { "WindCull", "风效剔除" },
            { "RefreshPhotoFilter", "刷新照片滤镜" },
            { "ShowRTControls", "显示渲染目标控制" },
        };

        /// <summary>前缀替换（用于动态拼接的文案）。</summary>
        private static readonly KeyValuePair<string, string>[] Prefixes =
        {
            new KeyValuePair<string, string>("FPS Lock: ", "帧率锁定: "),
        };

        /// <summary>帧率锁定取值翻译。</summary>
        private static readonly Dictionary<string, string> FpsValues = new Dictionary<string, string>
        {
            { "OFF", "关闭" },
            { "VSync", "垂直同步" },
            { "VSync Half", "垂直同步 (半)" },
        };

        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }

            if (Map.TryGetValue(s, out string exact))
            {
                return exact;
            }

            foreach (KeyValuePair<string, string> p in Prefixes)
            {
                if (s.StartsWith(p.Key))
                {
                    string tail = s.Substring(p.Key.Length).Trim();
                    if (FpsValues.TryGetValue(tail, out string tv))
                    {
                        tail = tv;
                    }
                    return p.Value + tail;
                }
            }

            return s;
        }
    }
}
