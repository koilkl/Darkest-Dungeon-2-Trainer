using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Code.Actor;
using Assets.Code.Actor.Queries;
using Assets.Code.Combat;
using Assets.Code.DLC;
using Assets.Code.Game;
using Assets.Code.Library;
using Assets.Code.Map;
using Assets.Code.Map.Generation.Biome;
using Assets.Code.Profile;
using Assets.Code.Source;
using Assets.Code.Unlock;
using Assets.Code.Utils;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace DD2Companion
{
    public sealed partial class TrainerOverlay
    {
        private string pending;
        private object confirmationOwner;
        private GameModeType confirmMode;
        private int confirmPage;
        private float expires;
        private void Confirm(string key, string text, object owner, Func<string> apply)
        {
            bool armed = pending == key && ReferenceEquals(owner,confirmationOwner) && Time.unscaledTime <= expires;
            GUILayout.BeginHorizontal();
            if (Btn(armed ? T("确认：","Confirm: ")+text : text+"…"))
            {
                if (armed) { pending=null; Act(apply); }
                else { pending=key; confirmationOwner=owner; confirmMode=Mode; confirmPage=page; expires=Time.unscaledTime+12; }
            }
            if (armed && Btn(T("取消","Cancel"))) pending=null;
            GUILayout.EndHorizontal();
        }
        private void JourneyActions()
        {
            if (Mode==GameModeType.DRIVING && Singleton<GameTypeMgr>.Instance.CurrentGameType==GameType.EXPEDITION)
            {
                var map=SingletonMonoBehaviour<MapMgrBhv>.Instance;
                if (map && GameTypeMgr.ActiveBiome!=null && GameTypeMgr.ActiveBiome.m_SubType!=BiomeSubType.END && Party().Length>0)
                    Confirm("inn",T("直接进入下一旅馆","Go straight to the inn"),map,()=>{
                        RequireRun();
                        if (Mode!=GameModeType.DRIVING || GameTypeMgr.ActiveBiome==null || GameTypeMgr.ActiveBiome.m_SubType==BiomeSubType.END || Party().Length==0)
                            throw new InvalidOperationException(Phase());
                        Singleton<GameModeMgr>.Instance.SetMode(GameModeType.INN,false);
                        return T("正在进入旅馆；不补发沿途奖励。","Entering the inn; skipped nodes grant no rewards.");
                    });
            }
            if (Mode!=GameModeType.COMBAT) return;
            var combat=SingletonMonoBehaviour<CombatBhv>.Instance;
            if (!combat || !combat.IsPartyInBattle) return;
            Confirm("strike",T("秒杀全场敌人","Kill every enemy now"),combat,()=>Command("strike"));
        }

        private static ProfileInstance AtAltar()
        {
            // 档案在内存里常驻，征程中也能读写；不再要求人先跑到希望祭坛。
            return CurrentProfile();
        }
        private static IReadOnlyList<V> All<V>() where V: class, ILibraryElement<string>
            => SingletonMonoBehaviour<Library<string,V>>.Instance.GetLibraryElements();

        private void ProgressPage()
        {
            var p = AtAltar();
            Card();
            Section(T("当前档案", "Profile") + "：" + p.GetName());
            GUILayout.Label(T("改动前自动留档案快照。英雄线给本体、被动和道途；技能在回忆神龛 5 章，外观要等 5 章开完才出现。",
                "A snapshot is saved first. Hero tracks give the hero, passives and paths; skills come from the shrine's five chapters."), muted);
            GUILayout.Space(4);
            Confirm("city", T("全部英雄线点满（本体/被动/道途）", "Fill every hero track (hero, passives, paths)"), p, () => Advance("city"));
            Confirm("looks", T("外观全解锁（会先补满英雄线）", "Unlock cosmetics (fills hero lines first)"), p, () =>
            {
                string first = Advance("city");
                return first + " / " + Advance("looks");
            });
            EndCard();

            Card();
            Section(T("回忆神龛 · 技能（不在祭坛）", "Shrine of Reflection · skills (not the altar)"));
            if (Btn(T("全部英雄技能（回忆神龛 5 章）", "All hero skills (5 shrine chapters)"))) Act(() => UnlockHeroSkills());
            GUILayout.Label(T("技能只能靠远征里的回忆神龛 5 章换；外观要等这 5 章开完才会出现，所以先点这个。",
                "Skills come only from the shrine's five chapters; cosmetics appear after them, so unlock skills first."), muted);
            EndCard();

            Card();
            Section(T("原版记忆槽", "Native memory slots"));
            var flag = TextBasedEditorPrefsBaseType.ALTAR_OF_HOPE_ALL_MEMORIES;
            if (Btn(T("记忆槽全开：", "All memories: ") + (flag.GetValue() ? "ON" : "OFF")))
                Act(() => { AtAltar(); flag.SetValue(!flag.GetValue()); return T("请重新进入记忆建筑选择英雄和记忆；不会改写首领记录。", "Reopen the memory building to choose; boss records are unchanged."); });
            GUILayout.Label(T("只是放开原版选择入口，不替英雄选记忆，也不覆盖已有记录。",
                "Opens the native picker; it never picks or overwrites memories for you."), muted);
            EndCard();
        }
        /// <summary>诊断：列出所有解锁轨道与里程碑，用于核对祭坛各场景的分组。</summary>
        internal static string DumpTracks()
        {
            try { return DumpTracksInner(); } catch (Exception e) { return "FAIL " + e; }
        }

        private static string DumpTracksInner()
        {
            var p = TrainerOverlay.CurrentProfilePublic();
            var lines = new System.Collections.Generic.List<string>();
            var ids = new[] { "infernal_flame", "prestige", "resources", "stagecoach", "pets", "memory",
                "abomination", "bounty_hunter", "crusader", "duelist", "flagellant", "grave_robber", "hellion",
                "highwayman", "jester", "leper", "man_at_arms", "occultist", "plague_doctor", "runaway", "vestal" };
            foreach (var id in ids)
            {
                bool can = false; float next = -1, pct = -1;
                try { can = p.GetCanProgressOnUnlockTrack(id); } catch (Exception e) { lines.Add(id + " can? " + e.GetType().Name); }
                try { next = p.GetUnlockTrackSpentNextProgress(id, Assets.Code.Profile.ProfileValueType.CANDLES); } catch { }
                try { pct = p.GetUnlockTrackUnlockPercent(id); } catch { }
                lines.Add(id + " can=" + can + " next=" + next + " pct=" + pct);
            }
            lines.Add("candles=" + p.GetHopeCollected());
            try
            {
                var tables = TrainerOverlay.TablesPublic();
                foreach (var kv in tables) lines.Add("group " + kv.Key + " tables=" + kv.Value.Count);
                if (tables.TryGetValue("base_item", out var l1))
                    foreach (var t in l1) lines.Add("item " + t + " possible=" + p.HasPossibleUnlockTableRoll(t));
            }
            catch (Exception e) { lines.Add("tables fail " + e.GetType().Name); }
            return string.Join("\n", lines);
        }

        private static string Advance(string kind)
        {
            var profile=AtAltar();
            var blocked=DLCManager.Instance.GetUnownedDLCNumbers();
            var heroes=All<ActorDataClass>().Where(c=>c.IsPopulateInRoster && !blocked.Contains(c.DLCNumber)).ToArray();
            var goals=new Dictionary<UnlockTrackDefinition,int>();
            var singles=new HashSet<string>();
            void Goal(string id)
            {
                if(string.IsNullOrEmpty(id) || profile.GetIsUnlocked(id)) return;
                var track=LibraryUnlockTrack.LibraryUnlockTrackInstance.GetUnlockTrackDefinitionForUnlockId(id);
                if(track==null) { singles.Add(id); return; }
                for(int i=0;i<track.Unlocks.Count;i++) if(track.Unlocks[i].m_Id==id)
                { goals[track]=Math.Max(goals.TryGetValue(track,out var old)?old:-1,i); break; }
            }
            if(kind=="city")
            {
                var tracks=All<UnlockTrackDefinition>().ToDictionary(t=>t.m_Id);
                foreach(var hero in heroes)
                    if(tracks.TryGetValue(hero.Id,out var t) && t.Unlocks.Count>0) Goal(t.Unlocks.Last().m_Id);
            }
            else if(kind=="paths")
            {
                foreach(var path in All<ActorDataPath>())
                    if(path.GetHasUnlock() && heroes.Any(path.GetIsValidForActorDataClass)) Goal(path.GetUnlockId());
            }
            else
            {
                foreach(var hero in heroes)
                {
                    var actor=Singleton<ResourceDatabaseActors>.Instance.GetResource(hero.Id,false);
                    if(!actor) continue;
                    actor=actor.GetTopMostParent();
                    var palettes=Singleton<ResourceDatabaseActorPalettes>.Instance.GetCosmeticsForActor(actor);
                    var kits=Singleton<ResourceDatabaseActorWeaponKits>.Instance.GetCosmeticsForActor(actor);
                    var skins=Singleton<ResourceDatabaseActorSkins>.Instance.GetCosmeticsForActor(actor);
                    foreach(var c in palettes.Cast<ResourceActorCosmetic>().Concat(kits).Concat(skins))
                    {
                        if(!c || c.IsMod || !DLCManager.Instance.IsActorCosmeticDLCOwned(c.name)) continue;
                        string id=c.name;
                        if(c is ResourceActorSkin skin)
                        {
                            if(!skin.IsRequiredDLCOwned()) continue;
                            id=(string)AccessTools.Field(typeof(ResourceActorSkin),"m_UnlockId").GetValue(skin);
                        }
                        if(!string.IsNullOrEmpty(id) && SingletonMonoBehaviour<Library<string,UnlockDefinition>>.Instance.GetHasLibraryKey(id)) Goal(id);
                    }
                }
            }
            if(goals.Count+singles.Count==0) return T("没有待解锁项目。","Nothing to unlock.");
            var folder=Directory.CreateDirectory(Path.Combine(Paths.BepInExRootPath,"TrainerBackups")).FullName;
            var json=(Newtonsoft.Json.Linq.JObject)profile.ToJson(); json["is_current"]=true;
            File.WriteAllText(Path.Combine(folder,$"profile_{profile.ProfileGuid}_{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}.json"),json.ToString());
            int steps=0;
            foreach(var id in singles) {profile.AddUnlock(id); if(profile.GetIsUnlocked(id)) steps++;}
            foreach(var entry in goals)
            {
                var track=entry.Key; var candles=ProfileValueType.CANDLES;
                var spent=profile.GetProfileValuesForUnlockTrack(track.m_Id);
                for(int i=track.GetLastUnlockedIndex(spent)+1;i<=entry.Value;i++)
                {
                    if (!profile.GetCanProgressOnUnlockTrack(track.m_Id)) break;
                    float total=track.GetTotalCosts(track.Unlocks[i].m_Id).Where(c=>c.ProfileValueType==candles).Sum(c=>c.GetProfileValueValue(1));
                    float cost=total-spent.GetValue(candles);
                    if(cost<=0) break;
                    var balance=profile.ProfileValues.GetValue(candles);
                    try
                    {
                        if(balance<cost) profile.ProfileValues.ChangeValue(candles,cost-balance);
                        if(!profile.TryUnlockTrackSpend(track.m_Id,candles,cost) || !profile.GetIsUnlocked(track.Unlocks[i].m_Id)) break;
                        steps++;
                    }
                    finally
                    {
                        var diff=balance-profile.ProfileValues.GetValue(candles);
                        if(diff!=0) profile.ProfileValues.ChangeValue(candles,diff);
                    }
                }
            }
            int left=goals.Count(e=>!profile.GetIsUnlocked(e.Key.Unlocks[e.Value].m_Id))+singles.Count(id=>!profile.GetIsUnlocked(id));
            return T("新增里程碑/外观：","New milestones/cosmetics: ")+steps+T("；未达目标：","; unmet targets: ")+left;
        }
    }
}
