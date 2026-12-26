using System;
using System.IO;
using System.Linq;
using Assets.Code.Actor;
using Assets.Code.Actor.Events;
using Assets.Code.Actor.Queries;
using Assets.Code.Combat;
using Assets.Code.Source;
using Assets.Code.Game;
using Assets.Code.Item;
using Assets.Code.Library;
using Assets.Code.Skill;
using Assets.Code.Utils;
using BepInEx;
using HarmonyLib;

namespace DD2Companion
{
    internal sealed class DesktopBridge
    {
        private readonly string dir = Path.Combine(Paths.BepInExRootPath, "TrainerLink");
        private readonly string session = Guid.NewGuid().ToString("N");
        private DateTime next, beat;
        private static int multiplier = 1;
        private static bool lethal;
        private static readonly System.Collections.Generic.List<uint> pendingKills = new System.Collections.Generic.List<uint>();
        private static readonly System.Collections.Generic.Dictionary<uint, string> pendingNames = new System.Collections.Generic.Dictionary<uint, string>();
        private static readonly System.Collections.Generic.Dictionary<uint, int> pendingTeams = new System.Collections.Generic.Dictionary<uint, int>();
        private static readonly System.Collections.Generic.Dictionary<uint, uint> killerGuids = new System.Collections.Generic.Dictionary<uint, uint>();

        internal static bool Lethal => lethal;
        internal static int Multiplier => multiplier;
        private readonly bool damageReady, killsReady;

        internal DesktopBridge(Harmony harmony)
        {
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "*.req").Concat(Directory.GetFiles(dir, "*.reply")).Concat(Directory.GetFiles(dir, "*.tmp")))
                File.Delete(f);
            File.WriteAllText(Path.Combine(dir, "session"), session);
            try
            {
                var ctor = typeof(SkillCalculation.ActorResult.Damage).GetConstructors().Single();
                harmony.Patch(ctor, prefix: new HarmonyMethod(typeof(DesktopBridge), nameof(Scale)));
                damageReady = true;
            }
            catch (Exception e) { Plugin.Log.LogError("伤害倍率不可用：" + e); }

            // 秒杀不依赖伤害数值：谁挨了打、只要是我方打的、对面是敌人，就在结算后排队走死亡流程。
            try
            {
                var after = new HarmonyMethod(typeof(DesktopBridge), nameof(AfterHealthDamage));
                foreach (var m in typeof(ActorInstance).GetMethods().Where(m => m.Name == "ApplyHealthDamage"))
                {
                    if (!m.GetParameters().Any(x => x.ParameterType == typeof(float))) continue;
                    harmony.Patch(m, postfix: after);
                }
                killsReady = true;
                Plugin.Log.LogInfo("秒杀补丁已就绪 / Instant-kill hooks ready");
            }
            catch (Exception e) { Plugin.Log.LogError("秒杀补丁不可用：" + e); }
        }

        private static void Scale(ref float healthDamage, ref float healthDamageBase, ref float healthDamageRange,
            ActorInstance performerActor, ActorInstance targetActor)
        {
            if (multiplier == 1 || performerActor == null || targetActor == null ||
                performerActor.TeamIndex == targetActor.TeamIndex) return;
            var party = Singleton<GameTypeMgr>.Instance?.RosterManager?.GetPartyActors();
            if (party == null || !party.Any(a => a != null && a.ActorGuid == performerActor.ActorGuid)) return;
            healthDamage *= multiplier;
            healthDamageBase *= multiplier;
            healthDamageRange *= multiplier;
        }

        private static void AfterHealthDamage(ActorInstance __instance)
        {
            if (!lethal || __instance == null) return;
            try
            {
                if (!__instance.IsLiving || __instance.GetIsDestroyed()) return;
                if (__instance.TeamIndex != BattleTeams.ENEMY_TEAM_INDEX) return;
                if (!__instance.GetIsHealthEnabled()) return;
                uint killer = 0;
                try { var c = SingletonMonoBehaviour<CombatBhv>.Instance; if (c && c.GetHasCurrentActor()) killer = c.GetCurrentActor().ActorGuid; }
                catch { }
                Queue(__instance, killer);
            }
            catch { }
        }

        // 秒杀不靠"打很多血"：血量见底只是进死亡之门。这里排队，等下一次心跳统一走游戏自己的死亡流程。
        private static void Queue(ActorInstance target, uint killer = 0) => Queue(target == null ? 0u : target.ActorGuid, killer,
            target == null ? null : target.ActorDataId, target == null ? -1 : target.TeamIndex);

        private static void Queue(uint guid, uint killer, string dataId = null, int team = -1)
        {
            if (guid == 0) return;
            if (dataId == null || team < 0)
            {
                try
                {
                    var a = SingletonMonoBehaviour<Library<uint, ActorInstance>>.Instance?.GetLibraryElement(guid);
                    if (a != null) { dataId = dataId ?? a.ActorDataId; if (team < 0) team = a.TeamIndex; }
                }
                catch { }
            }
            lock (pendingKills)
            {
                if (pendingKills.Contains(guid)) return;
                pendingKills.Add(guid);
                pendingNames[guid] = dataId;
                pendingTeams[guid] = team;
                killerGuids[guid] = killer;
            }
        }

        private static uint[] EnemyGuids()
        {
            try
            {
                var ids = QueryEnemyTeamActors.Trigger().m_EnemyActorGuids;
                if (ids == null) return Array.Empty<uint>();
                var lib = SingletonMonoBehaviour<Library<uint, ActorInstance>>.Instance;
                return ids.Distinct().Where(id =>
                {
                    var a = lib?.GetLibraryElement(id);
                    return a != null && a.IsLiving && !a.GetIsDestroyed() && a.GetIsHealthEnabled() &&
                           a.TeamIndex == BattleTeams.ENEMY_TEAM_INDEX;
                }).ToArray();
            }
            catch (Exception e) { Plugin.Log.LogWarning("读取敌人列表失败：" + e.Message); return Array.Empty<uint>(); }
        }

        // 战斗事件 QueryEnemyTeamActors 给的是「当前可选中/可打」的敌人，战斗刚开、敌人刚生成时经常是空的，
        // 于是「出现即死」实际表现变成「打一下才死」。这里直接扫演员库，敌人一进场景就能抓到。
        private static System.Collections.Generic.IEnumerable<ActorInstance> LibraryEnemies()
        {
            var lib = SingletonMonoBehaviour<Library<uint, ActorInstance>>.Instance;
            if (lib == null)
            {
                yield break;
            }

            int count = 0;
            try { count = lib.GetNumberOfLibraryElements(); }
            catch { yield break; }

            for (int i = 0; i < count; i++)
            {
                ActorInstance a = null;
                try { a = lib.GetLibraryElementAtIndex(i); }
                catch { }

                if (a == null) continue;
                bool keep;
                try
                {
                    keep = a.IsLiving && !a.GetIsDestroyed() && a.GetIsHealthEnabled() &&
                           a.TeamIndex == BattleTeams.ENEMY_TEAM_INDEX;
                }
                catch { keep = false; }

                if (keep) yield return a;
            }
        }

        internal static void FlushKills()
        {
            // 「秒杀：开」是常驻开关：每个 tick 把场上所有存活敌人排进处决队列，敌人一出现就死。
            // 「秒杀全场敌人」是一次性动作，只往队列里塞一次。
            // 两者互不依赖——开关关着时，一次性动作也要能照常执行，绝不能被当成「顺手把开关打开」。
            if (lethal)
            {
                try
                {
                    var lib = SingletonMonoBehaviour<Library<uint, ActorInstance>>.Instance;
                    foreach (uint id in EnemyGuids())
                    {
                        var actor = lib?.GetLibraryElement(id);
                        if (actor != null) Queue(actor, 0);
                    }

                    foreach (ActorInstance actor in LibraryEnemies())
                    {
                        Queue(actor, 0);
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("秒杀扫描失败：" + e.Message); }
            }

            uint[] guids;
            lock (pendingKills)
            {
                if (pendingKills.Count == 0) return;
                guids = pendingKills.ToArray();
                pendingKills.Clear();
            }
            foreach (uint guid in guids)
            {
                try
                {
                    string dataId;
                    int team;
                    lock (pendingKills)
                    {
                        pendingNames.TryGetValue(guid, out dataId);
                        pendingTeams.TryGetValue(guid, out team);
                    }
                    var actor = SingletonMonoBehaviour<Library<uint, ActorInstance>>.Instance?.GetLibraryElement(guid);
                    if (actor == null || !actor.IsLiving || actor.GetIsDestroyed()) continue;
                    uint killer;
                    lock (pendingKills) killerGuids.TryGetValue(guid, out killer);
                    ActorInstance src = null;
                    try { src = SingletonMonoBehaviour<Library<uint, ActorInstance>>.Instance?.GetLibraryElement(killer); } catch { }

                    // 伤害流程必须有一个「出手者」，src 为空时游戏内部会拿空引用去查表，直接抛
                    // 「Specified argument was out of the range…index」（日志里那一片秒杀失败就是它）。
                    // 没有击杀者就借用队伍里第一个活着的英雄当名义出手者。
                    if (src == null)
                    {
                        try
                        {
                            var party = Singleton<GameTypeMgr>.Instance?.RosterManager?.GetPartyActors();
                            if (party != null) src = party.FirstOrDefault(a => a != null && a.IsLiving);
                        }
                        catch { }
                    }

                    // 先走游戏自己的伤害流程：boss 的换阶段、遗言、掉落、战利品结算都挂在这条链上。
                    // 以前是先丢一个 DEBUG 死亡事件，boss 会被判「已死」但没走完结算，看起来就像卡住/没死；
                    // 现在改成打空血优先，事件只在还活着时兜底。
                    if (src != null)
                    {
                        for (int i = 0; i < 8 && actor.IsLiving && !actor.GetIsDestroyed(); i++)
                        {
                            try
                            {
                                actor.ApplyHealthDamage(actor.CurrentHpMax * 10f + 99999f, false, false, src, DeathType.DEBUG, SourceType.DEBUG, null, false);
                            }
                            catch (Exception e)
                            {
                                Plugin.Log.LogWarning("秒杀伤害失败：" + e.Message);
                                break;
                            }
                        }
                    }

                    if (actor.IsLiving && !actor.GetIsDestroyed())
                    {
                        EventActorDeath.Trigger(killer == 0 ? Array.Empty<uint>() : new[] { killer }, guid, dataId,
                            DeathType.DEBUG, SourceType.DEBUG, Array.Empty<string>(), 99999f, true, team);
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("秒杀失败：" + e.Message); }
            }
        }

        /// <summary>把语言写回给桌面端，避免它下一次心跳又按旧值改回来。</summary>
        internal void PushLanguage(string lang)
        {
            try
            {
                string path = Path.Combine(dir, "ui-language");
                string tmp = path + Guid.NewGuid().ToString("N");
                File.WriteAllText(tmp, lang);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal void Poll()
        {
            var now = DateTime.UtcNow;
            if (now < next) return;
            next = now.AddMilliseconds(250);
            if (now >= beat)
            {
                beat = now.AddSeconds(1);
                File.SetLastWriteTimeUtc(Path.Combine(dir, "session"), now);
                // 桌面端每秒给 TrainerLink/app 打一次时间戳。它停了就说明外面那个窗口已经关掉，
                // 游戏里的浮窗跟着收起——不给用户留一个「外面的关了、里面的关不掉」的悬浮层。
                try
                {
                    var app = Path.Combine(dir, "app");
                    if (File.Exists(app))
                    {
                        if (now - File.GetLastWriteTimeUtc(app) > TimeSpan.FromSeconds(6))
                        {
                            if (TrainerOverlay.IsVisible)
                            {
                                TrainerOverlay.Hide();
                                Plugin.Log?.LogInfo("桌面端已关闭，浮窗自动收起 / Desktop closed, overlay hidden");
                            }
                        }
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                try
                {
                    var path=Path.Combine(dir,"ui-language");
                    if(File.Exists(path))
                    {
                        var lang=File.ReadAllText(path).Trim();
                        if((lang=="zh" || lang=="en") && Plugin.Language.Value!=lang)
                            Plugin.Language.Value=lang;
                    }
                }
                catch(IOException) { } // 桌面端替换文件时，下一次心跳再读取。
                catch(UnauthorizedAccessException) { }
            }
            foreach (var f in Directory.GetFiles(dir, "*.req").Take(4))
            {
                string reply;
                try
                {
                    var parts = File.ReadAllLines(f);
                    // 只按“新鲜度 + 一次性消费”判定：构造时已清空旧请求，跨进程残留不会串。
                    // 早期版本还比对 session，一旦 session 文件被别的实例/工具写旧，桌面端所有按钮都会被判过期，功能看起来全废。
                    if (parts.Length < 2 || now - File.GetLastWriteTimeUtc(f) > TimeSpan.FromSeconds(6))
                        throw new InvalidOperationException("指令已过期 / Request expired");
                    File.Delete(f); // 先消费，再执行；同一条操作不因回执失败而重放。
                    reply = "OK\n" + Execute(parts);
                }
                catch (Exception e) { reply = "ERR\n" + e.Message; }
                File.Delete(f);
                var output = Path.ChangeExtension(f, "reply");
                File.WriteAllText(output + ".tmp", reply);
                File.Move(output + ".tmp", output);
            }
        }

        internal string Execute(string[] p)
        {
            if (p[1] == "status") return TrainerOverlay.Status;
            if (p[1] == "tracks") return TrainerOverlay.DumpTracks();
            if (p[1] == "altar") return TrainerOverlay.AltarSnapshot();
            if (p[1] == "altar-all") return TrainerOverlay.AltarAllPublic();
            if (p[1] == "skills") return TrainerOverlay.SkillsPublic();
            if (p[1] == "looks") return TrainerOverlay.LooksPublic();
            if (p[1] == "altar-track" && p.Length == 3) return TrainerOverlay.AltarTrack(p[2]);
            if (p[1] == "altar-group" && p.Length == 3) return TrainerOverlay.AltarGroup(p[2]);
            if (p[1] == "overlay") { TrainerOverlay.Open(); return Loc.Pick("浮窗已打开","Overlay opened"); }
            if (p[1] == "panel") { bool open = TrainerOverlay.Toggle(); return open ? Loc.Pick("浮窗已打开","Panel opened") : Loc.Pick("浮窗已收起","Panel hidden"); }
            if (p[1] == "damage" && p.Length == 3 && int.TryParse(p[2], out int m) && new[] { 1, 2, 3, 5, 10 }.Contains(m))
            {
                if (!damageReady) throw new InvalidOperationException("伤害组件不可用 / Damage hook unavailable");
                multiplier = m;
                return Loc.Pick("技能伤害：×","Skill damage: ×") + m;
            }
            if (p[1] == "strike")
            {
                uint[] targets = EnemyGuids();
                if (targets.Length == 0) return Loc.Pick("当前没有可秒杀的敌人。", "No enemies to kill.");
                uint killer = 0;
                try { var c = SingletonMonoBehaviour<CombatBhv>.Instance; if (c && c.GetHasCurrentActor()) killer = c.GetCurrentActor().ActorGuid; }
                catch { }
                foreach (uint guid in targets) Queue(guid, killer);
                return Loc.Pick("已秒杀 " + targets.Length + " 名敌人（一次性，不改变「秒杀」开关）",
                    "Killed " + targets.Length + " enemies (one-shot, toggle untouched)");
            }
            if (p[1] == "kill" && p.Length == 3 && (p[2] == "on" || p[2] == "off"))
            {
                if (!killsReady) throw new InvalidOperationException("秒杀组件不可用 / Instant-kill hook unavailable");
                lethal = p[2] == "on";
                return lethal ? Loc.Pick("秒杀：已开启","Instant kill: on") : Loc.Pick("秒杀：已关闭","Instant kill: off");
            }
            var lib = SingletonMonoBehaviour<Library<string, ItemDefinition>>.Instance;
            if (lib == null) throw new InvalidOperationException("物品库未就绪 / Item library not ready");
            if (p[1] == "list")
                return string.Join("\n", lib.GetLibraryElements().Where(d => d != null && !string.IsNullOrEmpty(d.m_id))
                    .Select(d => d.m_id + "\t" + (ItemDescription.GetTitle(d) ?? d.m_id).Replace('\t',' ').Replace('\n',' ').Replace('\r',' ')));
            if (p[1] != "give" || p.Length != 4 || !int.TryParse(p[3], out int n) || n < 1 || n > 999)
                throw new InvalidOperationException("无效指令 / Invalid request");
            TrainerOverlay.RequireRun();
            var inv = Singleton<GameTypeMgr>.Instance?.PlayerInventory;
            if (inv == null) throw new InvalidOperationException("请先进入征程 / Enter a run first");
            var def = lib.GetLibraryElement(p[2]);
            if (def == null) throw new InvalidOperationException("未知物品 / Unknown item");
            int before = inv.GetItemQty(i => i.Is(def));
            inv.AddItemsWithOverflow(def, n, false);
            return def.m_id + "  " + before + " → " + inv.GetItemQty(i => i.Is(def));
        }
    }
}
