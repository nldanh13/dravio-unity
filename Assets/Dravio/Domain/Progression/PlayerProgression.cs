using System;
using System.Collections.Generic;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;

namespace Dravio.Domain.Progression
{
    /// <summary>
    /// U8.1: luật cấp người chơi và cấp rồng. Chỉ đọc event mà chính lệnh vừa phát (không đọc thao tác UI), nên lệnh bị từ chối
    /// hoặc trùng requestId không cộng gì. Không đụng vàng, XP thời gian, bond hay RNG domain.
    /// - Tự động: XP khi mở habitat, ấp nở, phát hiện nghiên cứu; nấc cho ăn mỗi phần ăn rồng ăn được (foodConsumed).
    /// - Nhận tay (lệnh): thành tựu 3 sao, nhiệm vụ chương, nhiệm vụ ngày, nâng bậc habitat.
    /// </summary>
    public static class PlayerProgression
    {
        /// <summary>Chạy trước khi xử lý lệnh, trên state làm việc: sinh nhiệm vụ ngày mới khi sang ngày UTC (mốc tính trước lệnh này).</summary>
        public static void BeforeCommand(GameState s, long nowMs)
        {
            Ensure(s);
            DailyTasks.EnsureDay(s, JsCompat.UtcDay(nowMs));
        }

        /// <summary>Chạy sau lệnh thành công. <paramref name="firstEvent"/> = chỉ số event đầu tiên của lệnh này.</summary>
        public static void AfterCommand(GameState s, List<DomainEvent> events, int firstEvent)
        {
            Ensure(s);
            PlayerProgress p = s.PlayerProgress;
            int end = events.Count;
            for (int i = firstEvent; i < end; i++)
            {
                switch (events[i])
                {
                    case FoodConsumed e:
                        Bump(p, ProgressCounters.Feeds, 1);
                        FeedStep(s, e.DragonUid, events);
                        break;
                    case DragonPetted _:
                        Bump(p, ProgressCounters.Pets, 1);
                        break;
                    case DragonObserved e:
                        Bump(p, ProgressCounters.Observations, 1);
                        ResearchFindings(s, e.Findings.Count, e.DragonUid, events);
                        break;
                    case NightJournalWritten e:
                        ResearchFindings(s, e.Findings.Count, null, events);
                        break;
                    case DragonDischarged _:
                        Bump(p, ProgressCounters.Care, 1);
                        break;
                    case HabitatUnlocked e:
                    {
                        Realm realm = s.FindZone(e.ZoneId)?.Realm ?? Realm.Land;
                        AddXp(s, PlayerXpRewards.HabitatBuilt(realm), PlayerXpSource.Habitat, e.HabitatId, events);
                        break;
                    }
                    case DragonHatched e:
                    {
                        CodexEntry entry = null;
                        foreach (CodexEntry c in s.Codex) if (c.SpeciesId == e.SpeciesId) { entry = c; break; }
                        bool isNew = entry == null || entry.TotalHatched <= 1;
                        AddXp(s, isNew ? PlayerXpRewards.HatchNewSpecies : PlayerXpRewards.HatchKnownSpecies, PlayerXpSource.Hatch, e.DragonUid, events);
                        DragonState d = s.FindDragon(e.DragonUid);
                        if (d != null && d.Origin == DragonOrigin.Breed && SpeciesCatalog.Get(d.SpeciesId).Rarity >= Rarity.Rare) Bump(p, ProgressCounters.RareBred, 1);
                        RadiantRules.OnHatched(s, d, e.Tutorial, events);
                        break;
                    }
                }
            }
            Prune(s);
        }

        private static void Ensure(GameState s)
        {
            if (s.PlayerProgress == null) s.PlayerProgress = new PlayerProgress();
        }

        private static void Bump(PlayerProgress p, string id, long by) => p.Counters[id] = checked(p.Counter(id) + by);

        private static void ResearchFindings(GameState s, int count, string uid, List<DomainEvent> events)
        {
            if (count <= 0) return;
            Bump(s.PlayerProgress, ProgressCounters.Research, count);
            AddXp(s, count * PlayerXpRewards.ResearchFinding, PlayerXpSource.Research, uid, events);
        }

        private static void FeedStep(GameState s, string uid, List<DomainEvent> events)
        {
            if (uid == null || s.FindDragon(uid) == null) return;
            PlayerProgress p = s.PlayerProgress;
            DragonLevelState d = p.DragonOf(uid);
            if (d == null) { d = new DragonLevelState(); p.Dragons[uid] = d; }
            int cap = DragonLevels.CapOf(s);
            if (!DragonLevels.CanTakeStep(d, cap)) { events.Add(new DragonFeedStep(uid, d.Level, d.FeedStep, false, true)); return; }
            long cost = DragonLevels.FoodPerStep(d.Level);
            if (p.Food < cost) { events.Add(new DragonFeedStep(uid, d.Level, d.FeedStep, false, false, 0, outOfFood: true)); return; }
            DragonLevels.ApplyFeedStep(d, cap, out bool up);
            p.Food -= cost;
            events.Add(new DragonFeedStep(uid, d.Level, d.FeedStep, up, false, cost));
        }

        /// <summary>Cộng XP người chơi và phát playerXpGained (lên nhiều cấp một lần, XP dư giữ nguyên vì chỉ lưu tổng).</summary>
        public static void AddXp(GameState s, int amount, string source, string sourceId, List<DomainEvent> events)
        {
            if (amount <= 0) return;
            Ensure(s);
            PlayerProgress p = s.PlayerProgress;
            int from = PlayerLevels.LevelForXp(p.TotalXp);
            p.TotalXp = checked(p.TotalXp + amount);
            int to = PlayerLevels.LevelForXp(p.TotalXp);
            events?.Add(new PlayerXpGained(source, sourceId, amount, p.TotalXp, from, to));
        }

        /// <summary>Bỏ mục cấp của rồng không còn trong save (đã bán).</summary>
        private static void Prune(GameState s)
        {
            PlayerProgress p = s.PlayerProgress;
            if (p.Radiant.Count > 0) p.Radiant.RemoveAll(uid => s.FindDragon(uid) == null);
            if (p.Dragons.Count == 0) return;
            List<string> gone = null;
            foreach (string uid in p.Dragons.Keys) if (s.FindDragon(uid) == null) (gone ??= new List<string>()).Add(uid);
            if (gone != null) foreach (string uid in gone) p.Dragons.Remove(uid);
        }

        // ---------------- Lệnh nhận tay ----------------

        public static DomainErrorCode? ClaimStar(GameState s, string id, List<DomainEvent> events)
        {
            Ensure(s);
            StarAchievementDef def = StarAchievements.Get(id);
            if (def == null) return DomainErrorCode.UnknownAchievement;
            int have = StarAchievements.StarsOf(s, id);
            if (have >= 3) return DomainErrorCode.AchievementMaxed;
            if (!StarAchievements.CanClaimNext(s, def)) return DomainErrorCode.AchievementNotReady;
            int stars = have + 1;
            s.PlayerProgress.AchievementStars[id] = stars;
            int xp = StarAchievements.StarXp[stars - 1];
            events.Add(new StarAchievementClaimed(id, stars, xp));
            AddXp(s, xp, PlayerXpSource.Achievement, id, events);
            return null;
        }

        public static DomainErrorCode? ClaimStory(GameState s, string id, List<DomainEvent> events)
        {
            Ensure(s);
            StoryMilestoneDef def = StoryMilestones.Get(id);
            if (def == null) return DomainErrorCode.UnknownMilestone;
            if (s.PlayerProgress.StoryClaimed.Contains(id)) return DomainErrorCode.MilestoneClaimed;
            if (StoryMilestones.Current(s) != def) return DomainErrorCode.MilestoneLocked;
            if (!def.IsMet(s)) return DomainErrorCode.MilestoneNotReady;
            s.PlayerProgress.StoryClaimed.Add(id);
            events.Add(new StoryMilestoneClaimed(id, def.Xp));
            AddXp(s, def.Xp, PlayerXpSource.Story, id, events);
            RewardChoiceRules.Offer(s, RewardChoiceRules.StoryKey(id));
            return null;
        }

        public static DomainErrorCode? ClaimDaily(GameState s, string taskId, List<DomainEvent> events)
        {
            Ensure(s);
            DailyTasksState daily = s.PlayerProgress.Daily;
            if (taskId == ClaimDailyTaskCommand.ChestId)
            {
                if (daily.ChestClaimed) return DomainErrorCode.DailyTaskClaimed;
                if (daily.TaskIds.Count == 0 || daily.Claimed.Count < daily.TaskIds.Count) return DomainErrorCode.DailyTaskNotReady;
                daily.ChestClaimed = true;
                events.Add(new DailyTaskClaimed(daily.Day, taskId, PlayerXpRewards.DailyChest));
                AddXp(s, PlayerXpRewards.DailyChest, PlayerXpSource.DailyChest, taskId, events);
                RewardChoiceRules.Offer(s, RewardChoiceRules.DailyKey(daily.Day));
                return null;
            }
            DailyTaskDef def = DailyTasks.Get(taskId);
            if (def == null || !daily.TaskIds.Contains(taskId)) return DomainErrorCode.UnknownDailyTask;
            if (daily.Claimed.Contains(taskId)) return DomainErrorCode.DailyTaskClaimed;
            if (DailyTasks.ProgressOf(s, def) < def.Target) return DomainErrorCode.DailyTaskNotReady;
            daily.Claimed.Add(taskId);
            events.Add(new DailyTaskClaimed(daily.Day, taskId, PlayerXpRewards.DailyTask));
            AddXp(s, PlayerXpRewards.DailyTask, PlayerXpSource.Daily, taskId, events);
            return null;
        }

        /// <summary>U8.3: pay the gold, record the research (catalog order), +100 XP like a research finding.</summary>
        public static DomainErrorCode? CompleteResearch(GameState s, string id, List<DomainEvent> events)
        {
            Ensure(s);
            DomainErrorCode? err = ResearchCatalog.Check(s, id);
            if (err != null) return err;
            ResearchDef def = ResearchCatalog.Get(id);
            var price = MicroGold.FromWholeGold(def.CostG);
            s.Player.Gold = s.Player.Gold - price;
            var done = new List<string>();
            foreach (ResearchDef r in ResearchCatalog.All) if (r.Id == id || s.PlayerProgress.ResearchDone.Contains(r.Id)) done.Add(r.Id);
            s.PlayerProgress.ResearchDone = done;
            events.Add(new ResearchCompleted(id, price.Micro));
            AddXp(s, PlayerXpRewards.ResearchFinding, PlayerXpSource.Research, id, events);
            return null;
        }

        public static DomainErrorCode? UpgradeHabitatTier(GameState s, string habitatId, List<DomainEvent> events)
        {
            Ensure(s);
            if (!HabitatTiers.IsUnlockedHabitat(s, habitatId))
                return Catalog.HabitatCatalog.ZoneOf(habitatId) == null ? DomainErrorCode.UnknownHabitat : DomainErrorCode.HabitatLocked;
            int from = s.PlayerProgress.HabitatTierOf(habitatId);
            if (from >= HabitatTiers.MaxTier) return DomainErrorCode.HabitatTierMaxed;
            int to = from + 1;
            if (PlayerLevels.LevelOf(s) < HabitatTiers.RequiredPlayerLevel(to)) return DomainErrorCode.PlayerLevelTooLow;
            s.PlayerProgress.HabitatTiers[habitatId] = to;
            events.Add(new HabitatTierUpgraded(habitatId, from, to));
            AddXp(s, PlayerXpRewards.HabitatTierUpgrade(to), PlayerXpSource.HabitatTier, habitatId, events);
            return null;
        }
    }
}
