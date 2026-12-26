using System;
using System.Collections.Generic;

namespace DD2Companion
{
    /// <summary>
    /// 作弊菜单英中对照词典。作弊菜单的按钮文字是硬编码英文（不走游戏本地化），
    /// 这里做运行时替换。未知文字原样返回。
    /// </summary>
    internal static class Loc
    {
        internal const string Chinese = "zh";
        internal const string English = "en";

        private static readonly Dictionary<string, string> Map = new Dictionary<string, string>
        {
            // ---- 暂停菜单 - 作弊按钮区 ----
            { "Give Lots of Stuff", "打开物品作弊器" },
            { "Add Trophy", "添加战利品" },
            { "Add 10 Candles", "添加 10 根蜡烛" },
            { "Reveal Region", "揭示区域" },
            { "Skip To Inn", "跳到旅馆" },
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

            // ---- 调试作弊菜单：枚举原名（CheatHotKeyType.ToString()）----
            // 游戏里若直接显示枚举名，走这一组；显示成 "Add Gold" 的走下面的拆词拼装。
            { "ADD_GOLD", "添加金币" },
            { "ADD_TORCH", "添加火把" },
            { "REDUCE_TORCH", "减少火把" },
            { "ADD_DOOM", "添加厄运" },
            { "REDUCE_DOOM", "减少厄运" },
            { "ADD_UPGRADE_PTS", "添加升级点数" },
            { "SHOW_ACTOR_EDITOR", "显示角色编辑器" },
            { "ADD_KINGDOM_CURRENCY_MATERIALS", "添加王国货币材料" },
            { "ADD_BAUBLES", "添加小玩意" },
            { "CLEAR_BIOME_MODIFIERS", "清除区域修正" },
            { "SKIP_QUEST_STEP", "跳过任务步骤" },
            { "HEAL_HEALTH", "治疗生命" },
            { "HEAL_STRESS", "治疗压力" },
            { "DEAL_DAMAGE", "造成伤害" },
            { "DEAL_STRESS", "造成压力" },
            { "TRIGGER_BANTER", "触发闲聊" },
            { "TRIGGER_ACTOUT", "触发行为失控" },
            { "ADD_STAGE_COACH_ARMOR", "增加马车装甲" },
            { "REMOVE_STAGE_COACH_ARMOR", "减少马车装甲" },
            { "ADD_STAGE_COACH_WHEEL", "增加马车车轮" },
            { "REMOVE_STAGE_COACH_WHEEL", "减少马车车轮" },
            { "OPEN_COMBAT_DEBUG", "打开战斗调试" },
            { "OPEN_COMBAT_DEBUG_GAMEPAD", "打开战斗调试（手柄）" },
            { "RESET_STAGECOACH", "重置马车" },
            { "INCREASE_GAME_SPEED", "提高游戏速度" },
            { "INCREASE_GAME_SPEED_GAMEPAD", "提高游戏速度（手柄）" },
            { "DECREASE_GAME_SPEED", "降低游戏速度" },
            { "DECREASE_GAME_SPEED_GAMEPAD", "降低游戏速度（手柄）" },
            { "OPEN_ACTOR_EDITOR", "打开角色编辑器" },
            { "ADVANCE_ACTOR_EDITOR_TO_NEXT_ACTOR", "切换到下一个角色" },
            { "SHOW_NON_DEFAULT_EDITOR_PREFS", "显示非默认调试项" },
            { "DELETE_SAVES", "删除所有存档" },
            { "DELETE_SAVES_AND_PROFILES", "删除所有存档与档案" },
            { "TOGGLE_DEBUG_AUDIO_PLAYER", "切换调试音频播放器" },
            { "TOGGLE_ID_LOCALIZATION", "显示本地化 ID" },
            { "NEXT_LANGUAGE", "切换语言" },
            { "TAKE_SCREENSHOT", "截图" },
            { "TAKE_SCREENSHOT_X1", "截图 x1" },
            { "TAKE_SCREENSHOT_X2", "截图 x2" },
            { "TAKE_SCREENSHOT_X3", "截图 x3" },
            { "GFX_FRAME_TIMINGS", "帧耗时统计" },
            { "GFX_TOGGLE_DEFAULT_LAYER", "切换默认图层" },
            { "GFX_TOGGLE_SKYBOX_LAYER", "切换天空盒图层" },
            { "GFX_TOGGLE_OUTLINE_PASS", "描边通道" },
            { "GFX_TOGGLE_DDFOG_PASS", "雾效通道" },
            { "GFX_TOGGLE_BLUR_PASS", "模糊通道" },
            { "GFX_TOGGLE_LUT_PASS", "LUT 通道" },
            { "GFX_RENDER_MGR_DEBUG_GUI", "渲染管理器调试界面" },
            { "GFX_TOGGLE_RENDER_DEBUG_GUI", "切换渲染调试界面" },
            { "GFX_TOGGLE_FASTER_OUTLINE", "快速描边" },
            { "GFX_TOGGLE_TRANSPARENT_OBJ_PASS", "透明物体通道" },
            { "GFX_TOGGLE_TRANSPARENT_SEPARATE", "透明物体分离" },
            { "GFX_TOGGLE_TRANSPARENT_GAUSSIAN_BLUR", "透明高斯模糊" },
            { "GFX_TOGGLE_DEFERRED_PASS", "延迟渲染通道" },
            { "GFX_TOGGLE_DEFERRED_POINT", "延迟点光源" },
            { "GFX_TOGGLE_DEFERRED_SPOT", "延迟聚光灯" },
            { "GFX_TOGGLE_DEFERRED_TILED", "切换延迟分块渲染" },
            { "GFX_TOGGLE_DEFERRED_FALLBACK", "切换延迟回退" },
            { "GFX_TOGGLE_TRANSPARENT_REFRACTION", "透明折射" },
            { "GFX_TOGGLE_DRIVING_VIGNETTE", "驾驶火把暗角" },
            { "GFX_TOGGLE_DEBUG_PER_OBJ_FOG", "调试物体雾效" },
            { "GFX_TOGGLE_DISABLE_PER_OBJ_FOG", "关闭物体雾效" },
            { "GFX_TOGGLE_USE_GAMMA_CORRECTION", "使用伽马校正" },
            { "GFX_TOGGLE_STENCIL_OPTIMIZATION", "模板优化" },
            { "GFX_ENABLE_CULLING", "启用剔除" },
            { "GFX_ENABLE_GPU_CULLING", "启用 GPU 剔除" },
            { "GFX_ENABLE_MOVEMENT_CULLING", "启用移动剔除" },
            { "GFX_ENABLE_WIND_CULLING", "启用风效剔除" },
            { "GFX_TOGGLE_DEBUG_LIGHT_CONTRIBUTION", "调试光照贡献" },
            { "GFX_TOGGLE_PHOTO_FILTER", "照片滤镜" },
            { "GFX_REFRESH_PHOTO_FILTER", "刷新照片滤镜" },
            { "GFX_SHOW_RT_CTL", "显示渲染目标控制" },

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

        /// <summary>
        /// 拆词表：作弊菜单里凡是「英文单词拼起来的标签」（AddGold、GFX_TOGGLE_LUT_PASS、
        /// Toggle Deferred Spot Lights…）都能靠它现拼中文，不用为每个新标签补一条整句。
        /// 键一律小写，值是可以直接和别的词拼在一起的短词。
        /// </summary>
        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // 动词
            { "add", "添加" }, { "give", "给予" }, { "reduce", "减少" }, { "remove", "移除" },
            { "toggle", "切换" }, { "show", "显示" }, { "open", "打开" }, { "close", "关闭" },
            { "next", "下一个" }, { "skip", "跳过" }, { "reset", "重置" }, { "clear", "清除" },
            { "heal", "治疗" }, { "deal", "造成" }, { "trigger", "触发" },
            { "increase", "提高" }, { "decrease", "降低" }, { "advance", "切换" },
            { "delete", "删除" }, { "take", "拍摄" }, { "refresh", "刷新" }, { "reveal", "揭示" },
            { "enable", "启用" }, { "disable", "禁用" }, { "set", "设置" }, { "kill", "击杀" },
            { "spawn", "生成" }, { "unlock", "解锁" }, { "fill", "填满" }, { "repair", "修复" },

            // 名词
            { "gold", "金币" }, { "torch", "火把" }, { "doom", "厄运" }, { "upgrade", "升级" },
            { "pts", "点数" }, { "actor", "角色" }, { "editor", "编辑器" }, { "kingdom", "王国" },
            { "currency", "货币" }, { "materials", "材料" }, { "material", "材料" },
            { "baubles", "小玩意" }, { "biome", "区域" }, { "modifiers", "修正" },
            { "quest", "任务" }, { "step", "步骤" }, { "health", "生命" }, { "stress", "压力" },
            { "damage", "伤害" }, { "banter", "闲聊" }, { "actout", "崩溃行为" },
            { "stage", "马车" }, { "coach", "马车" }, { "stagecoach", "马车" },
            { "armor", "装甲" }, { "wheel", "车轮" }, { "wheels", "车轮" },
            { "combat", "战斗" }, { "debug", "调试" }, { "gamepad", "手柄" },
            { "game", "游戏" }, { "speed", "速度" }, { "current", "当前" },
            { "prefs", "设置项" }, { "saves", "存档" }, { "profiles", "档案" }, { "profile", "档案" },
            { "audio", "音频" }, { "player", "播放器" }, { "localization", "本地化" },
            { "language", "语言" }, { "screenshot", "截图" }, { "savesandprofiles", "存档与档案" },
            { "hero", "英雄" }, { "heroes", "英雄" }, { "trophy", "战利品" }, { "candles", "蜡烛" },
            { "candle", "蜡烛" }, { "region", "区域" }, { "inn", "旅馆" }, { "altar", "祭坛" },
            { "inventory", "背包" }, { "items", "物品" }, { "item", "物品" },
            { "achievements", "成就" }, { "achievement", "成就" }, { "stuff", "物资" },

            // 画面调试
            { "gfx", "画面" }, { "frame", "帧" }, { "timings", "耗时" }, { "mgr", "管理器" },
            { "gui", "界面" }, { "layer", "图层" }, { "skybox", "天空盒" }, { "outline", "描边" },
            { "pass", "通道" }, { "ddfog", "雾效" }, { "fog", "雾效" }, { "blur", "模糊" },
            { "render", "渲染" }, { "rendering", "渲染" }, { "faster", "快速" },
            { "transparent", "透明" }, { "obj", "物体" }, { "separate", "分离" },
            { "gaussian", "高斯" }, { "deferred", "延迟" }, { "point", "点" }, { "spot", "聚光" },
            { "lights", "光源" }, { "light", "光" }, { "tiled", "分块" }, { "fallback", "回退" },
            { "refraction", "折射" }, { "contribution", "贡献" }, { "photo", "照片" },
            { "filter", "滤镜" }, { "ctl", "控制" }, { "controls", "控制" }, { "cull", "剔除" },
            { "movement", "移动" }, { "wind", "风效" }, { "stencil", "模板" }, { "slime", "黏液" },
            { "opt", "优化" }, { "optimization", "优化" }, { "rt", "渲染目标" },

            // 连接词与修饰
            { "to", "到" }, { "of", "的" }, { "non", "非" }, { "default", "默认" },
            { "all", "全部" }, { "lots", "大量" }, { "id", "标识" }, { "advanced", "高级" },
            { "graphy", "性能监控" }, { "consoles", "控制台" }, { "menu", "菜单" },
            { "and", "与" }, { "act", "行为" }, { "out", "失控" }, { "lut", "LUT" },
            { "activate", "启用" }, { "vignette", "暗角" }, { "gamma", "伽马" },
            { "correction", "校正" }, { "disable", "关闭" }, { "use", "使用" },
            { "per", "每" }, { "driving", "驾驶" }, { "culling", "剔除" },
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

        /// <summary>
        /// 中文 → 英文反查表。切回英文界面时，把已经替换成中文的控件文字还原，
        /// 避免游戏内来回切换语言后残留上一门语言。
        /// </summary>
        private static readonly Dictionary<string, string> Reverse = BuildReverse();

        private static Dictionary<string, string> BuildReverse()
        {
            var reverse = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in Map)
            {
                if (!reverse.ContainsKey(pair.Value))
                {
                    reverse.Add(pair.Value, pair.Key);
                }
            }

            return reverse;
        }

        /// <summary>当前是否为英文界面。由 BepInEx 配置 <c>Language</c> 驱动，可随时切换。</summary>
        internal static bool IsEnglish => string.Equals(Current, English, StringComparison.OrdinalIgnoreCase);

        /// <summary>当前语言代码（zh / en）。配置缺失时按中文处理。</summary>
        internal static string Current
        {
            get
            {
                try
                {
                    return string.IsNullOrEmpty(Plugin.Language?.Value) ? Chinese : Plugin.Language.Value;
                }
                catch
                {
                    return Chinese;
                }
            }
        }

        /// <summary>切换语言。写回 BepInEx 配置，下一次启动保持选择，不需要手动改 cfg。</summary>
        internal static void SetLanguage(string lang)
        {
            if (lang != Chinese && lang != English)
            {
                return;
            }

            try
            {
                if (Plugin.Language != null && Plugin.Language.Value != lang)
                {
                    Plugin.Language.Value = lang;
                    Plugin.Log?.LogInfo("界面语言已切换为 " + lang);
                }
                // 同步给桌面端：否则它下次心跳仍按旧值把界面翻回去。
                Plugin.desktop?.PushLanguage(lang);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("切换界面语言失败: " + e.Message);
            }
        }

        /// <summary>中 / 英互切。</summary>
        internal static void Toggle()
        {
            SetLanguage(IsEnglish ? Chinese : English);
        }

        /// <summary>
        /// 界面文案二选一：中文界面返回 <paramref name="zh"/>，英文界面返回 <paramref name="en"/>。
        /// 用于物品作弊器等自绘界面的固定文案。
        /// </summary>
        public static string Pick(string zh, string en)
        {
            return IsEnglish ? en : zh;
        }

        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }

            // 英文界面：还原成游戏原文，避免中英来回切换后残留中文
            if (IsEnglish)
            {
                if (Reverse.TryGetValue(s, out string original))
                {
                    return original;
                }

                if (s.StartsWith("帧率锁定: ", StringComparison.Ordinal))
                {
                    string value = s.Substring("帧率锁定: ".Length).Trim();
                    foreach (KeyValuePair<string, string> pair in FpsValues)
                    {
                        if (pair.Value == value)
                        {
                            value = pair.Key;
                            break;
                        }
                    }

                    return "FPS Lock: " + value;
                }

                return s;
            }

            if (Map.TryGetValue(s, out string exact))
            {
                return exact;
            }

            foreach (KeyValuePair<string, string> p in Prefixes)
            {
                if (s.StartsWith(p.Key, StringComparison.Ordinal))
                {
                    string tail = s.Substring(p.Key.Length).Trim();
                    if (FpsValues.TryGetValue(tail, out string tv))
                    {
                        tail = tv;
                    }

                    return p.Value + tail;
                }
            }

            // 整句没收录：退一步按词拼，能拼出来就拼（保证新标签也有中文）
            string composed = Compose(s);
            return composed ?? s;
        }

        /// <summary>
        /// 把「英文单词组成的标签」按词译成中文；只要有一个词不认识就放弃（返回 null），
        /// 宁可整句保留英文，也不要给出半中半英的怪句子。
        /// </summary>
        internal static string Compose(string s)
        {
            List<string> tokens = SplitWords(s);
            if (tokens == null || tokens.Count == 0)
            {
                return null;
            }

            var parts = new List<string>(tokens.Count);
            bool anyTranslated = false;

            foreach (string token in tokens)
            {
                if (token.Length == 0)
                {
                    return null;
                }

                // 数字、x1、标点之类原样保留
                if (!HasLetter(token))
                {
                    parts.Add(token);
                    continue;
                }

                // x1 / x2 这类倍数标记原样保留
                if (System.Text.RegularExpressions.Regex.IsMatch(token, "^[xX]?[0-9]+$"))
                {
                    parts.Add(token);
                    continue;
                }

                if (Words.TryGetValue(token, out string zh))
                {
                    // STAGE_COACH 两个词都译成「马车」，拼起来会变成「马车马车」，去掉紧挨着的重复
                    if (parts.Count > 0 && string.Equals(parts[parts.Count - 1], zh, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    parts.Add(zh);
                    anyTranslated = true;
                    continue;
                }

                return null;
            }

            if (!anyTranslated)
            {
                return null;
            }

            return Join(parts);
        }

        private static bool HasLetter(string token)
        {
            foreach (char c in token)
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>按空格、下划线、连字符和驼峰边界切词。</summary>
        private static List<string> SplitWords(string s)
        {
            var tokens = new List<string>();
            var current = new System.Text.StringBuilder();

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];

                if (c == ' ' || c == '_' || c == '-' || c == '.' || c == '/')
                {
                    if (current.Length > 0) { tokens.Add(current.ToString()); current.Clear(); }
                    continue;
                }

                if (c == '(' || c == ')' || c == ':' || c == ',' || c == '!')
                {
                    if (current.Length > 0) { tokens.Add(current.ToString()); current.Clear(); }
                    tokens.Add(c.ToString());
                    continue;
                }

                // 截图之类的 x1、x2 保持一个词
                if ((c == 'x' || c == 'X') && current.Length == 0
                    && i + 1 < s.Length && char.IsDigit(s[i + 1]))
                {
                    current.Append(c);
                    continue;
                }

                if (char.IsDigit(c))
                {
                    if (current.Length > 0 && !char.IsDigit(current[current.Length - 1]) && current.Length > 1)
                    {
                        tokens.Add(current.ToString());
                        current.Clear();
                    }

                    current.Append(c);
                    continue;
                }

                // 驼峰：AddGold -> Add | Gold
                if (char.IsUpper(c) && current.Length > 0 && char.IsLower(current[current.Length - 1]))
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }

                current.Append(c);
            }

            if (current.Length > 0) { tokens.Add(current.ToString()); }

            return tokens;
        }

        /// <summary>中文之间不加空格，汉字和拉丁文之间补一个空格。</summary>
        private static string Join(List<string> parts)
        {
            var sb = new System.Text.StringBuilder();
            char prev = '\0';

            foreach (string part in parts)
            {
                if (part.Length == 0) continue;

                char first = part[0];
                bool prevCjk = prev != '\0' && prev > 0x2E80;
                bool nextCjk = first > 0x2E80;
                bool nextAscii = !nextCjk;

                if (sb.Length > 0 && (prevCjk && nextAscii || !prevCjk && nextCjk))
                {
                    sb.Append(' ');
                }

                sb.Append(part);
                prev = part[part.Length - 1];
            }

            return sb.ToString();
        }
    }
}
