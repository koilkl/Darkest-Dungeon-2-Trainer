using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Code.Profile;
using Assets.Code.Source;
using Assets.Code.Library;
using Assets.Code.Unlock;
using Assets.Code.Utils;
using HarmonyLib;
using UnityEngine;

namespace DD2Companion
{
    // 希望祭坛：英雄 / 物品 / 外观 / 通用 / 记忆 五个场景的整场景解锁与单条线路点满。
    public sealed partial class TrainerOverlay
    {
        private sealed class Line
        {
            internal string Id, Zh, En;
            internal Line(string id, string zh, string en) { Id = id; Zh = zh; En = en; }
        }

        // 众生芸芸之城（Living City）：每位英雄各一条升级路。
        private static readonly Line[] HeroLines =
        {
            new Line("abomination", "咒缚者", "Abomination"),
            new Line("bounty_hunter", "赏金猎人", "Bounty Hunter"),
            new Line("crusader", "十字军", "Crusader"),
            new Line("duelist", "决斗家", "Duelist"),
            new Line("flagellant", "鞭笞者", "Flagellant"),
            new Line("grave_robber", "盗墓贼", "Grave Robber"),
            new Line("hellion", "野蛮人", "Hellion"),
            new Line("highwayman", "强盗", "Highwayman"),
            new Line("jester", "小丑", "Jester"),
            new Line("leper", "麻风病人", "Leper"),
            new Line("man_at_arms", "老兵", "Man-at-Arms"),
            new Line("occultist", "神秘学家", "Occultist"),
            new Line("plague_doctor", "瘟疫医生", "Plague Doctor"),
            new Line("runaway", "逃离者", "Runaway"),
            new Line("vestal", "圣女", "Vestal"),
        };

        // 千涛拍岸之滨（Intrepid Coast）里的五条通用线；记忆单独成场景。
        private static readonly Line[] GeneralLines =
        {
            new Line("infernal_flame", "渊狱之炬", "Infernal Flame"),
            new Line("prestige", "声望", "Prestige"),
            new Line("resources", "资源", "Resources"),
            new Line("stagecoach", "旅程", "Stagecoach"),
            new Line("pets", "宠物", "Pets"),
        };

        private static readonly Line MemoryLine = new Line("memory", "记忆", "Memories");

        /// <summary>这条轨是不是已经点满（用于面板上给每一条养成打勾）。</summary>
        private static bool TrackFull(string trackId)
        {
            try
            {
                // 以「每个里程碑是否真的解锁」为准；已花蜡烛只是显示用的进度。
                UnlockTrackDefinition track = All<UnlockTrackDefinition>().FirstOrDefault(t => t != null && t.m_Id == trackId);
                if (track != null && track.Unlocks != null && track.Unlocks.Count > 0)
                {
                    ProfileInstance profile = CurrentProfile();
                    return track.Unlocks.All(m => m == null || string.IsNullOrEmpty(m.m_Id) || profile.GetIsUnlocked(m.m_Id));
                }
                return !CurrentProfile().GetCanProgressOnUnlockTrack(trackId);
            }
            catch { return false; }
        }

        private static string Tick(string trackId) => TrackFull(trackId) ? "  ✓" : "";

        /// <summary>养成页当前选中的那一处（0 人物 / 1 旅程外观 / 2 物品 / 3 记忆 / 4 回忆收藏）。</summary>
        private int altarBuilding;

        private static Dictionary<string, List<string>> tableCache;

        internal static ProfileInstance CurrentProfilePublic() { return CurrentProfile(); }

        internal static Dictionary<string, List<string>> TablesPublic() { return Tables(); }

        private static ProfileInstance CurrentProfile()
        {
            ProfileBhv bhv = SingletonMonoBehaviour<ProfileBhv>.Instance;
            ProfileInstance profile = bhv?.GetCurrentProfile();
            if (profile == null) throw new InvalidOperationException(T("还没读到档案，先进一次主菜单。", "Profile not loaded yet."));
            return profile;
        }

        private static string AddCandles(int amount)
        {
            ProfileInstance profile = CurrentProfile();
            profile.ProfileValues.ChangeValue(ProfileValueType.CANDLES, amount);
            profile.IncrementHopeCollected(amount);
            return T("蜡烛 +" + amount + "，现在 " + profile.GetHopeCollected() + " 根。",
                "Candles +" + amount + ", now " + profile.GetHopeCollected() + ".");
        }

        private static string SetCandles(int target)
        {
            ProfileInstance profile = CurrentProfile();
            int now = profile.GetHopeCollected();
            if (target > now) profile.IncrementHopeCollected(target - now);
            profile.ProfileValues.SetValue(ProfileValueType.CANDLES, target);
            return T("蜡烛已设为 " + target + " 根。", "Candles set to " + target + ".");
        }

        /// <summary>
        /// 点满一条升级线。两件事必须都做：
        /// ① 走游戏自己的购买流程，把「已花蜡烛」推到满（祭坛界面靠这个显示进度）；
        /// ② 把这条线每个里程碑的解锁 id 真的写进档案（AddUnlock）。
        /// 只做①的话存档里进度是满的，但英雄、道途、记忆在游戏里一个都没解锁——这就是
        /// 「只有物品生效、其他都不生效」的原因：物品是直接写 id，轨道却只推了蜡烛。
        /// </summary>
        private static int FillTrack(ProfileInstance profile, string trackId)
        {
            UnlockTrackDefinition track = null;
            try { track = All<UnlockTrackDefinition>().FirstOrDefault(t => t != null && t.m_Id == trackId); }
            catch (Exception e) { Plugin.Log?.LogWarning("读取升级线 " + trackId + " 失败：" + e.Message); }
            if (track == null || track.Unlocks == null || track.Unlocks.Count == 0)
                throw new InvalidOperationException(T(
                    "没找到「" + trackId + "」的升级数据，先打开一次希望祭坛再点。",
                    "Upgrade data for " + trackId + " not loaded. Open the Altar of Hope once, then retry."));

            try
            {
                Plugin.Log?.LogInfo("[祭坛] 线=" + trackId + " 里程碑=" + track.Unlocks.Count
                    + " 希望=" + profile.GetHopeCollected() + " 蜡烛余额=" + profile.ProfileValues.GetValue(ProfileValueType.CANDLES)
                    + " 已花=" + profile.GetUnlockTrackSpentNextProgress(trackId, ProfileValueType.CANDLES));
            }
            catch (Exception e) { Plugin.Log?.LogWarning("[祭坛] 现场记录失败 " + trackId + " -> " + e.Message); }

            // ① 蜡烛推进
            for (int i = 0; i < 120; i++)
            {
                bool can;
                float cost;
                try
                {
                    can = profile.GetCanProgressOnUnlockTrack(trackId);
                    cost = profile.GetUnlockTrackSpentNextProgress(trackId, ProfileValueType.CANDLES);
                }
                catch (NullReferenceException)
                {
                    throw new InvalidOperationException(T("升级数据还没加载，先打开一次希望祭坛再点。", "Upgrade data not loaded yet. Open the Altar of Hope once, then retry."));
                }
                if (!can) break;
                if (cost < 0f) cost = 0f;
                float balance = profile.ProfileValues.GetValue(ProfileValueType.CANDLES);
                bool ok;
                try
                {
                    if (balance < cost) profile.ProfileValues.ChangeValue(ProfileValueType.CANDLES, cost - balance);
                    ok = profile.TryUnlockTrackSpend(trackId, ProfileValueType.CANDLES, cost);
                }
                finally
                {
                    float diff = balance - profile.ProfileValues.GetValue(ProfileValueType.CANDLES);
                    if (diff != 0f) profile.ProfileValues.ChangeValue(ProfileValueType.CANDLES, diff);
                }
                if (!ok) break;
            }

            // ①.5 进度条：祭坛界面是按「这条线已花掉多少蜡烛」显示点到第几级的。
            // 只写解锁 id 的话，id 是进去了（重开游戏确实解锁了），但线上一格都不亮，
            // 看起来就是「点了没用」。这里把已花蜡烛直接推到这条线的总价。
            try
            {
                var values = profile.GetProfileValuesForUnlockTrack(trackId);
                float total = 0f;
                try { total = track.GetTotalCostValue(ProfileValueType.CANDLES); } catch { }
                if (values != null && total > 0f)
                {
                    values.SetValue(ProfileValueType.CANDLES, total);
                    Plugin.Log?.LogInfo("[祭坛] 进度已推满 " + trackId + " = " + total);
                }
            }
            catch (Exception e) { Plugin.Log?.LogWarning("[祭坛] 推进度失败 " + trackId + " -> " + e.Message); }

            // ② 里程碑解锁 id 落档案
            foreach (var milestone in track.Unlocks)
            {
                string id = milestone?.m_Id;
                if (string.IsNullOrEmpty(id)) continue;
                bool before = false;
                try { before = profile.GetIsUnlocked(id); }
                catch (Exception e) { Plugin.Log?.LogWarning("[祭坛] 读状态失败 " + id + " -> " + e.Message); }
                try
                {
                    if (!before) profile.AddUnlock(id);
                }
                catch (Exception e) { Plugin.Log?.LogWarning("[祭坛] 解锁 " + id + " 抛错 -> " + e.Message); }
                bool after = false;
                try { after = profile.GetIsUnlocked(id); }
                catch (Exception e) { Plugin.Log?.LogWarning("[祭坛] 复查失败 " + id + " -> " + e.Message); }
                Plugin.Log?.LogInfo("[祭坛]   " + id + " 之前=" + before + " 之后=" + after);
            }

            int done = 0;
            foreach (var milestone in track.Unlocks)
            {
                string id = milestone?.m_Id;
                if (!string.IsNullOrEmpty(id) && profile.GetIsUnlocked(id)) done++;
            }
            return done;
        }

        private static string FillTracks(Line[] lines, string what)
        {
            ProfileInstance profile = CurrentProfile();
            int total = 0, hit = 0;
            foreach (Line line in lines)
            {
                total++;
                int done = FillTrack(profile, line.Id);
                if (done > 0) hit++;
            }
            Plugin.Log?.LogInfo("[祭坛] " + what + " 汇总：成功 " + hit + "/" + total);
            return T(what + "：点满 " + hit + "/" + total + " 条线。", what + ": filled " + hit + "/" + total + " tracks.");
        }

        private static Dictionary<string, List<string>> Tables()
        {
            if (tableCache != null) return tableCache;
            var map = new Dictionary<string, List<string>>();
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Excel/unlock_tables_data_export.Group.csv");
                string table = null;
                foreach (string raw in File.ReadAllLines(path))
                {
                    string[] cells = raw.Split(',');
                    if (cells.Length < 2) continue;
                    if (cells[0] == "element_start") table = cells[1];
                    else if (cells[0] == "m_ProgressGroupId" && table != null)
                    {
                        if (!map.TryGetValue(cells[1], out List<string> list)) map[cells[1]] = list = new List<string>();
                        list.Add(table);
                        table = null;
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("读取解锁表失败：" + e.Message); }
            tableCache = map;
            return map;
        }

        private static string FillGroup(string group)
        {
            ProfileInstance profile = CurrentProfile();
            if (!Tables().TryGetValue(group, out List<string> tables) || tables.Count == 0)
                throw new InvalidOperationException(T("没找到这组解锁表。", "Unlock tables not found."));
            int got = 0;
            foreach (string table in tables)
                for (int i = 0; i < 400; i++)
                {
                    bool possible;
                    try { possible = profile.HasPossibleUnlockTableRoll(table); }
                    catch (NullReferenceException)
                    {
                        throw new InvalidOperationException(T("解锁表还没加载，先打开一次希望祭坛再点。", "Unlock tables not loaded yet. Open the Altar of Hope once, then retry."));
                    }
                    if (!possible) break;
                    if (!profile.AttemptUnlockTableRoll(table, SourceType.DEBUG)) break;
                    got++;
                }
            return T("解锁 " + got + " 项（" + tables.Count + " 张表）。", "Unlocked " + got + " items (" + tables.Count + " tables).");
        }

        private static List<string> idCache;

        /// <summary>解锁表里登记过的全部可解锁 id（230 个左右）。</summary>
        private static List<string> AllIds()
        {
            if (idCache != null) return idCache;
            var ids = new List<string>();
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Excel/unlock_tables_data_export.Group.csv");
                foreach (string raw in File.ReadAllLines(path))
                {
                    if (!raw.StartsWith("m_ids,")) continue;
                    string[] cells = raw.Split(',');
                    for (int i = 1; i < cells.Length; i++)
                        if (cells[i].Length > 0 && !ids.Contains(cells[i])) ids.Add(cells[i]);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("读取解锁 id 失败：" + e.Message); }
            idCache = ids;
            return ids;
        }

        private static UnlockContainer Unlocks()
        {
            var field = AccessTools.Field(typeof(ProfileInstance), "m_UnlockContainer");
            return field?.GetValue(CurrentProfile()) as UnlockContainer;
        }

        /// <summary>跳过随机 roll，直接把某前缀的 id 全部塞进档案（prefix 为空表示全部物品）。</summary>
        private static string UnlockIds(string prefix, string label)
        {
            var container = Unlocks();
            if (container == null) throw new InvalidOperationException(T("读不到解锁档案，先进一次主菜单。", "Unlock profile unavailable."));
            int added = 0, already = 0;
            foreach (string id in AllIds())
            {
                if (prefix.Length > 0 && !id.Contains(prefix)) continue;
                if (container.GetIsUnlocked(id)) { already++; continue; }
                container.AddUnlock(id);
                added++;
            }
            if (added == 0)
                return T(label + "：已经全部解锁（" + already + " 项），没有可加的。",
                    label + ": already fully unlocked (" + already + " ids).");
            return T(label + "：新解锁 " + added + " 项。", label + ": " + added + " ids unlocked.");
        }

        /// <summary>英雄技能：回忆神龛（Shrine of Reflection）5 章的产物，id 形如 herostory_HEL_01。</summary>
        private static string UnlockHeroSkills()
        {
            var container = Unlocks();
            if (container == null) throw new InvalidOperationException(T("读不到解锁档案，先进一次主菜单。", "Unlock profile unavailable."));
            var lib = SingletonMonoBehaviour<Library<string, UnlockDefinition>>.Instance;
            if (lib == null) throw new InvalidOperationException(T("技能库还没加载，进一次希望祭坛再点。", "Skill library not loaded yet."));
            var ids = lib.GetLibraryElements().Select(d => d.m_Id)
                .Where(id => !string.IsNullOrEmpty(id) && id.StartsWith("herostory_")).Distinct().ToList();
            int added = 0, already = 0;
            foreach (string id in ids)
            {
                if (container.GetIsUnlocked(id)) { already++; continue; }
                container.AddUnlock(id);
                added++;
            }
            if (added == 0)
                return T("英雄技能：已经全解（" + already + " 章）。", "Hero skills: already complete (" + already + ").");
            return T("英雄技能：新解锁 " + added + " 章（回忆神龛）。", "Hero skills: " + added + " chapters unlocked.");
        }

        private static string AltarAll()
        {
            ProfileInstance profile = CurrentProfile();
            SetCandles(Math.Max(profile.GetHopeCollected(), 9999));
            int heroes = 0;
            foreach (Line line in HeroLines) heroes += FillTrack(profile, line.Id);
            foreach (Line line in GeneralLines) heroes += FillTrack(profile, line.Id);
            heroes += FillTrack(profile, MemoryLine.Id);
            string items = FillGroup("base_item");
            string cosmetics = FillGroup("base_cosmetic");
            return T("全部解锁：线路 " + heroes + " 段；物品 " + items + "；外观 " + cosmetics,
                "All unlocked: " + heroes + " milestones; items " + items + "; cosmetics " + cosmetics);
        }

        internal static string AltarSnapshot()
        {
            ProfileInstance profile = CurrentProfile();
            return T("蜡烛 " + profile.GetHopeCollected() + "；英雄线 " + HeroLines.Length + "；通用线 " + GeneralLines.Length,
                "Candles " + profile.GetHopeCollected() + "; heroes " + HeroLines.Length + "; general " + GeneralLines.Length);
        }

        internal static string AltarAllPublic() { return AltarAll(); }

        internal static string SkillsPublic() { return UnlockHeroSkills(); }

        internal static string LooksPublic() { return Advance("looks"); }

        internal static string AltarTrack(string id)
        {
            int done = FillTrack(CurrentProfile(), id);
            return T(id + " 点满 " + done + " 段。", id + " filled " + done + " milestones.");
        }

        internal static string AltarGroup(string group) { return FillGroup(group); }

        private void RegionCell(string prefix, string zh, string en, int perRow)
        {
            if (Cell(T(zh, en), perRow)) Act(() => UnlockIds(prefix, T(zh, en)));
        }

        /// <summary>表名 -> 该 unlock_table 里的全部可解锁 id。</summary>
        private static Dictionary<string, List<string>> tableIdsCache;
        private static Dictionary<string, List<string>> TableIds()
        {
            if (tableIdsCache != null) return tableIdsCache;
            var map = new Dictionary<string, List<string>>();
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Excel/unlock_tables_data_export.Group.csv");
                string table = null;
                foreach (string raw in File.ReadAllLines(path))
                {
                    string[] cells = raw.Split(',');
                    if (cells.Length < 2) continue;
                    if (cells[0] == "element_start") table = cells[1];
                    else if (cells[0] == "m_ids" && table != null)
                    {
                        if (!map.TryGetValue(table, out List<string> list)) map[table] = list = new List<string>();
                        for (int i = 1; i < cells.Length; i++)
                            if (cells[i].Length > 0 && !list.Contains(cells[i])) list.Add(cells[i]);
                        table = null;
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("读取解锁 id 失败：" + e.Message); }
            tableIdsCache = map;
            return map;
        }

        private static string UnlockTableIds(string namePart, string label)
        {
            var container = Unlocks();
            if (container == null) throw new InvalidOperationException(T("读不到解锁档案，先进一次主菜单。", "Unlock profile unavailable."));
            int added = 0, already = 0, tables = 0;
            foreach (KeyValuePair<string, List<string>> kv in TableIds())
            {
                if (!kv.Key.Contains(namePart)) continue;
                tables++;
                foreach (string id in kv.Value)
                {
                    if (container.GetIsUnlocked(id)) { already++; continue; }
                    container.AddUnlock(id);
                    added++;
                }
            }
            if (tables == 0) throw new InvalidOperationException(T("没找到「" + label + "」对应的解锁表。", "No unlock table for " + label + "."));
            if (added == 0) return T(label + "：已经全解（" + already + " 项）。", label + ": already unlocked (" + already + ").");
            return T(label + "：新解锁 " + added + " 项（" + tables + " 张表）。", label + ": " + added + " ids (" + tables + " tables).");
        }

        /// <summary>希望祭坛：和游戏里一一对应的五处地方，各管一类东西。</summary>
        private void AltarPage()
        {
            Card();
            Section(T("蜡烛", "Candles"));
            Row(() =>
            {
                if (Cell(T("蜡烛 +1000", "Candles +1000"), 3)) Act(() => AddCandles(1000));
                Gap();
                if (Cell(T("蜡烛 9999", "Candles 9999"), 3)) Act(() => SetCandles(9999));
                Gap();
                if (Cell(T("蜡烛清零", "Candles 0"), 3)) Act(() => SetCandles(0));
            });
            GUILayout.Label(T("原版规则：离开祭坛前必须花完蜡烛。这里点满不扣你的蜡烛。",
                "Vanilla rule: candles must be spent before leaving; filling here costs you none."), muted);
            EndCard();

            Card();
            Section(T("希望祭坛 · 五处 · 先选一处", "Altar of Hope · five sections · pick one"));
            string[] cities = {
                T("众生芸芸之城 · 人物", "Living City · heroes"),
                T("千涛拍岸之滨 · 旅程与外观", "Intrepid Coast · journey & looks"),
                T("天工开物之原 · 物品", "Working Fields · items"),
                T("万古如一之林 · 记忆", "Timeless Wood · memories"),
                T("高耸入云之峰 · 外观", "The Mountain · looks"),
            };
            for (int r = 0; r < 2; r++)
            {
                int rowStart = r * 3;
                if (rowStart >= cities.Length) break;
                Row(() =>
                {
                    for (int c = rowStart; c < rowStart + 3; c++)
                    {
                        if (c >= cities.Length)
                        {
                            // 占位，保证两行都是三等分，不会一半长一半短
                            Cell(" ", 3);
                            continue;
                        }
                        int pick = c;
                        if (Cell((altarBuilding == pick ? "● " : "") + cities[pick], 3) && altarBuilding != pick) altarBuilding = pick;
                        if (c < rowStart + 2) Gap();
                    }
                });
            }
            GUILayout.Label(T("这五处就是游戏里希望祭坛的五块地方（众生芸芸之城 / 千涛拍岸之滨 / 天工开物之原 / 万古如一之林 / 高耸入云之峰）。选中哪一处，下面就只显示那一处的养成线。",
                "These five are the altar's five places. Only the selected one is shown below."), muted);
            EndCard();

            if (altarBuilding == 0)
            {
            Card();
            Section(T("01　众生芸芸之城 · 人物", "01   The Living City · heroes"));
            if (Btn(T("全部英雄（解锁 + 本体 + 道途）", "Every hero (unlock + body + paths)"))) Act(() => FillTracks(HeroLines, T("英雄", "Heroes")));
            for (int i = 0; i < HeroLines.Length; i += 5)
            {
                Row(() =>
                {
                    for (int k = i; k < i + 5 && k < HeroLines.Length; k++)
                    {
                        Line line = HeroLines[k];
                        if (Cell(T(line.Zh, line.En) + Tick(line.Id), 5)) Act(() =>
                        {
                            int done = FillTrack(CurrentProfile(), line.Id);
                            return T(line.Zh + " 点满 " + done + " 段（含解锁该英雄）。", line.En + " filled " + done + " (including unlocking the hero).");
                        });
                        if (k < i + 4 && k < HeroLines.Length - 1) Gap();
                    }
                });
            }
            GUILayout.Label(T("带 ✓ 的是已经点满的。一条英雄轨道会给：解锁这位英雄、本体属性、以及他的道途。",
                "A ✓ means that track is fully unlocked. A hero track unlocks the hero, their body stats and their paths."), muted);
            EndCard();
            }

            if (altarBuilding == 1)
            {
            Card();
            Section(T("02　千涛拍岸之滨 · 旅程与外观", "02   The Intrepid Coast · journey & looks"));
            if (Btn(T("五条线全部点满", "Fill all five tracks"))) Act(() => FillTracks(GeneralLines, T("旅程", "Journey")));
            Row(() =>
            {
                for (int i = 0; i < GeneralLines.Length; i++)
                {
                    Line captured = GeneralLines[i];
                    if (Cell(T(captured.Zh, captured.En) + Tick(captured.Id), GeneralLines.Length)) Act(() =>
                    {
                        int done = FillTrack(CurrentProfile(), captured.Id);
                        return T(captured.Zh + " 点满 " + done + " 段。", captured.En + " filled " + done + " milestones.");
                    });
                    if (i < GeneralLines.Length - 1) Gap();
                }
            });
            GUILayout.Label(T("旅程＝马车装备槽与容量；资源＝开局资源与地点奖励（商人、医院、泉水等）；声望；伙伴（宠物）；渊狱之炬。",
                "Journey = coach slots and capacity; Resourcefulness = starting resources and location rewards; Renown; Companionship (pets); Infernal Flame."), muted);
            EndCard();
            }

            if (altarBuilding == 2)
            {
            Card();
            Section(T("03　天工开物之原 · 物品", "03   The Working Fields · items"));
            Row(() =>
            {
                if (Cell(T("饰品", "Trinkets"), 4)) Act(() => UnlockTableIds("trinkets", T("饰品", "Trinkets")));
                Gap();
                if (Cell(T("战斗物品", "Combat items"), 4)) Act(() => UnlockTableIds("combat_items", T("战斗物品", "Combat items")));
                Gap();
                if (Cell(T("旅馆物品", "Inn items"), 4)) Act(() => UnlockTableIds("inn_items", T("旅馆物品", "Inn items")));
                Gap();
                if (Cell(T("马车装备", "Stagecoach items"), 4)) Act(() => UnlockTableIds("stagecoach_items", T("马车装备", "Stagecoach items")));
            });
            if (Btn(T("四类物品全部解锁（各 3 档）", "Unlock all four categories (3 tiers each)")))
                Act(() => UnlockTableIds("unlock_table_", T("全部物品", "All items")).Replace("unlock_table_", ""));
            GUILayout.Label(T("对应游戏里的四类奖池：饰品 / 战斗物品 / 旅馆物品 / 驿站马车装备，每类 1～3 档。",
                "The game's four reward pools: trinkets, combat items, inn items, coach equipment; three tiers each."), muted);
            EndCard();
            }

            if (altarBuilding == 3)
            {
            Card();
            Section(T("04　万古如一之林 · 记忆", "04   The Timeless Wood · memories"));
            if (Btn(T("回忆线点满（8 段，英雄属性）", "Fill the recollection track (8 milestones)"))) Act(() =>
            {
                int done = FillTrack(CurrentProfile(), MemoryLine.Id);
                return T("回忆线点满 " + done + " 段。", "Recollection track filled " + done + " milestones.");
            });
            GUILayout.Label(T("这是给英雄装备的「记忆」，长线强化属性；不是远征里的回忆神龛（那个给技能）。",
                "These are equipable memories that buff heroes long-term — not the in-run Shrine of Reflection, which gives skills."), muted);
            EndCard();
            }

            if (altarBuilding == 4)
            {
            Card();
            Section(T("05　高耸入云之峰 · 外观", "05   The Mountain · looks"));
            if (Btn(T("全部外观（配色 + 武器外观 + 皮肤）", "All looks (palettes + weapon kits + skins)"))) Act(() => Advance("looks"));
            Row(() =>
            {
                if (Cell(T("配色", "Palettes"), 3)) Act(() => UnlockIds("pal_", T("配色", "Palettes")));
                Gap();
                if (Cell(T("武器外观", "Weapon kits"), 3)) Act(() => UnlockIds("_wpn_", T("武器外观", "Weapon kits")));
                Gap();
                if (Cell(T("皮肤", "Skins"), 3)) Act(() => Advance("looks"));
            });
            GUILayout.Label(T("这一处只管外观：每位英雄的配色、武器外观与皮肤，不改任何数值。",
                "Cosmetics only: per-hero palettes, weapon kits and skins — no stats."), muted);
            EndCard();
            }
        }
    }
}
