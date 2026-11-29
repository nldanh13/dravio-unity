using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using Dravio.Domain.World;
using NUnit.Framework;
using static Dravio.Domain.Tests.Support.Fixtures;

namespace Dravio.Domain.Tests
{
    /// <summary>U8.1: cấp người chơi, thành tựu 3 sao, nhiệm vụ chương/ngày, cấp rồng 1–30 và 6 chỉ số, bậc habitat.</summary>
    public sealed class U81PlayerProgressionTests
    {
        /// <summary>Thả một phần ăn ở đồng cỏ rồi cho Emberling ăn (qua cooldown 8 s).</summary>
        private static GameState FeedEmber(GameState s, FixedClock clock)
        {
            clock.Advance(8_000);
            s = Ok(s, Feed(), clock).State;
            string food = s.Food.Drops[s.Food.Drops.Count - 1].Id;
            return Ok(s, new ConsumeFoodCommand(Rid(), food, Ember(s).Uid), clock).State;
        }

        // ---------------- 6 test bắt buộc của spec (test SaveLoad nằm ở Persistence/PlayerProgressSaveTests) ----------------

        [Test]
        public void PlayerXp_MultiLevelUp_CarriesOverflowXpCorrectly()
        {
            var (s, clock) = NewGame();
            s.PlayerProgress.TotalXp = 50;
            var events = new List<DomainEvent>();
            PlayerProgression.AddXp(s, 400, PlayerXpSource.Achievement, "x", events);
            var e = (PlayerXpGained)events.Single();
            // 450 XP: qua mốc Lv 2 (100) và Lv 3 (280), chưa tới Lv 4 (560); 170 XP dư nằm trong Lv 3.
            Assert.That((e.FromLevel, e.ToLevel, e.TotalXp), Is.EqualTo((1, 3, 450L)));
            Assert.That(PlayerLevels.LevelOf(s), Is.EqualTo(3));
            Assert.That(PlayerLevels.XpIntoLevel(s.PlayerProgress.TotalXp), Is.EqualTo(170));

            // Qua lệnh thật: ★★★ của Người Gác Trứng (+400) đẩy từ Lv 3 lên Lv 4 và giữ phần dư.
            s.Player.Stats.TotalHatched = 15;
            s.PlayerProgress.AchievementStars["STAR_EGG_KEEPER"] = 2;
            DispatchResult r = Ok(s, new ClaimStarAchievementCommand(Rid(), "STAR_EGG_KEEPER"), clock);
            Assert.That(r.State.PlayerProgress.TotalXp, Is.EqualTo(850));
            Assert.That(PlayerLevels.LevelOf(r.State), Is.EqualTo(4));
            Assert.That(PlayerLevels.XpIntoLevel(850), Is.EqualTo(290));
        }

        [Test]
        public void Achievement_ThreeStarTiers_ClaimableInOrderOnly()
        {
            var (s, clock) = NewGame();
            s.Player.Stats.TotalHatched = 1;
            Fail(s, new ClaimStarAchievementCommand(Rid(), "STAR_NOPE"), clock, DomainErrorCode.UnknownAchievement);
            Fail(s, new ClaimStarAchievementCommand(Rid(), "STAR_WARM_HANDS"), clock, DomainErrorCode.AchievementNotReady);

            s = Ok(s, new ClaimStarAchievementCommand(Rid(), "STAR_EGG_KEEPER"), clock).State;
            Assert.That(StarAchievements.StarsOf(s, "STAR_EGG_KEEPER"), Is.EqualTo(1));
            Assert.That(s.PlayerProgress.TotalXp, Is.EqualTo(50));
            // ★★ cần 6 lần nở: chưa đủ, và không nhận lại ★.
            Fail(s, new ClaimStarAchievementCommand(Rid(), "STAR_EGG_KEEPER"), clock, DomainErrorCode.AchievementNotReady);

            // Đủ cả 15 cùng lúc vẫn phải nhận lần lượt ★★ rồi ★★★, mỗi lệnh một sao.
            s.Player.Stats.TotalHatched = 15;
            DispatchResult r = Ok(s, new ClaimStarAchievementCommand(Rid(), "STAR_EGG_KEEPER"), clock);
            Assert.That(r.Events.OfType<StarAchievementClaimed>().Single().Stars, Is.EqualTo(2));
            s = Ok(r.State, new ClaimStarAchievementCommand(Rid(), "STAR_EGG_KEEPER"), clock).State;
            Assert.That(StarAchievements.StarsOf(s, "STAR_EGG_KEEPER"), Is.EqualTo(3));
            Assert.That(s.PlayerProgress.TotalXp, Is.EqualTo(50 + 150 + 400));
            Fail(s, new ClaimStarAchievementCommand(Rid(), "STAR_EGG_KEEPER"), clock, DomainErrorCode.AchievementMaxed);
        }

        [Test]
        public void DragonFeed_FourSteps_IncrementsLevelAndUpdatesStage()
        {
            // Qua lệnh thật: 4 phần ăn → Lv 2, nấc về 0; mỗi phần một event dragonFeedStep.
            var (s, clock) = NewGame();
            string uid = Ember(s).Uid;
            for (int i = 1; i <= 3; i++)
            {
                s = FeedEmber(s, clock);
                Assert.That((DragonLevels.LevelOf(s, uid), DragonLevels.FeedStepOf(s, uid)), Is.EqualTo((1, i)));
            }
            s = FeedEmber(s, clock);
            Assert.That((DragonLevels.LevelOf(s, uid), DragonLevels.FeedStepOf(s, uid)), Is.EqualTo((2, 0)));
            Assert.That(s.PlayerProgress.Counter(ProgressCounters.Feeds), Is.EqualTo(4));

            // Luật thuần: giai đoạn đổi đúng ở Lv 5 / 10 / 20.
            var d = new DragonLevelState();
            var stages = new Dictionary<int, DragonLevelStage> { [1] = DragonLevels.StageOf(1) };
            while (d.Level < DragonLevels.MaxLevel)
            {
                for (int k = 0; k < DragonLevels.FeedStepsPerLevel; k++) Assert.That(DragonLevels.ApplyFeedStep(d, 30, out _), Is.True);
                stages[d.Level] = DragonLevels.StageOf(d.Level);
            }
            Assert.That((stages[4], stages[5], stages[9], stages[10], stages[19], stages[20], stages[30]),
                Is.EqualTo((DragonLevelStage.Baby, DragonLevelStage.Juvenile, DragonLevelStage.Juvenile, DragonLevelStage.Adult, DragonLevelStage.Adult, DragonLevelStage.Elder, DragonLevelStage.Elder)));
            Assert.That(DragonLevels.ApplyFeedStep(d, 30, out _), Is.False, "Lv 30 không nhận thêm nấc");
            Assert.That(DragonLevels.ScalePermille(DragonLevelStage.Elder), Is.EqualTo(1120));
        }

        [Test]
        public void DragonLevel_RespectsPlayerLevelSoftCap()
        {
            Assert.That(Enumerable.Range(1, 16).Select(PlayerLevels.MaxDragonLevel),
                Is.EqualTo(new[] { 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30, 30, 30 }));

            var (s, clock) = NewGame();
            string uid = Ember(s).Uid;
            s.PlayerProgress.Dragons[uid] = new DragonLevelState { Level = 4, FeedStep = 2 };
            s = FeedEmber(s, clock);
            Assert.That((DragonLevels.LevelOf(s, uid), DragonLevels.FeedStepOf(s, uid)), Is.EqualTo((4, 3)));
            DispatchResult capped = Ok(FeedEmberPrepared(s, clock, out GameCommand eat), eat, clock);
            DragonFeedStep step = capped.Events.OfType<DragonFeedStep>().Single();
            Assert.That((step.Capped, step.Level, step.FeedStep), Is.EqualTo((true, 4, 3)), "Player Lv 1: rồng dừng ở Lv 4");

            // Lên Player Lv 2 (100 XP) mở trần Lv 6: phần ăn kế tiếp làm rồng lên Lv 5.
            s = capped.State;
            s.PlayerProgress.TotalXp = 100;
            s = FeedEmber(s, clock);
            Assert.That((DragonLevels.LevelOf(s, uid), DragonLevels.StageOf(s, uid)), Is.EqualTo((5, DragonLevelStage.Juvenile)));
        }

        private static GameState FeedEmberPrepared(GameState s, FixedClock clock, out GameCommand eat)
        {
            clock.Advance(8_000);
            s = Ok(s, Feed(), clock).State;
            eat = new ConsumeFoodCommand(Rid(), s.Food.Drops[s.Food.Drops.Count - 1].Id, Ember(s).Uid);
            return s;
        }

        [Test]
        public void DragonStats_BondBonus_AppliesAtThreshold80()
        {
            DragonSpecies ember = SpeciesCatalog.Get("emberling");
            DragonStatsSnapshot lv1 = DragonStatRules.Compute(ember, 1, 0, 0);
            Assert.That((lv1.MaxHp, lv1.Attack, lv1.Defense, lv1.Speed, lv1.HarvestPerCycle), Is.EqualTo((120, 26, 16, 18, 12)));
            DragonStatsSnapshot lv10 = DragonStatRules.Compute(ember, 10, 0, 79);
            Assert.That((lv10.MaxHp, lv10.Attack, lv10.HarvestPerCycle, lv10.Stage), Is.EqualTo((246, 62, 39, DragonLevelStage.Adult)));
            // Bond ≥ 80: +15 % HARVEST bằng số nguyên: 39 × 115 / 100 = 44.
            Assert.That(DragonStatRules.Compute(ember, 10, 0, 80).HarvestPerCycle, Is.EqualTo(44));
            Assert.That(DragonStatRules.Compute(ember, 1, 0, 100).HarvestPerCycle, Is.EqualTo(13));
            // Bond không đổi HP/ATK/DEF/SPD.
            Assert.That(DragonStatRules.Compute(ember, 10, 0, 80).MaxHp, Is.EqualTo(246));

            // Độ hiếm nhân phần tăng theo cấp: Steamdrake (Rare, hệ Lửa) Lv 10 HP = 120 + 9 × 14 × 115 / 100 = 264.
            Assert.That(DragonStatRules.Compute(SpeciesCatalog.Get("steamdrake"), 10, 0, 0).MaxHp, Is.EqualTo(264));
            // Huyền thoại dùng dòng Tinh Tú.
            Assert.That(DragonStatRules.ProfileOf(SpeciesCatalog.Get("celestia")).Id, Is.EqualTo("Sky_Astral"));
            Assert.That(DragonStatRules.MitigatedDamage(100, 25), Is.EqualTo(80));
        }

        // ---------------- Bổ sung ----------------

        [Test]
        public void Xp_table_matches_the_spec_totals_and_act_levels()
        {
            long[] totals = Enumerable.Range(1, 16).Select(l => PlayerLevels.TotalXpForLevel(l)).ToArray();
            Assert.That(totals, Is.EqualTo(new long[] { 0, 100, 280, 560, 980, 1560, 2320, 3280, 4480, 5960, 7760, 9910, 12460, 15460, 18960, 23060 }));
            Assert.That(PlayerLevels.XpToNext(16), Is.EqualTo(4800));
            Assert.That(PlayerLevels.LevelForXp(23059), Is.EqualTo(15));
            Assert.That(PlayerLevels.LevelForXp(23060), Is.EqualTo(16));
            Assert.That(PlayerLevels.RequiredLevelForAct("Act1B"), Is.EqualTo(3));
            Assert.That(PlayerLevels.RequiredLevelForAct("Act6_RuinsAndFullView"), Is.EqualTo(15));
            Assert.That(PlayerLevels.RequiredLevelForAct("Act9"), Is.EqualTo(-1));
            Assert.That(Enumerable.Range(1, 4).Select(DragonLevels.FoodPerStep), Is.EqualTo(new[] { 10, 15, 22, 29 }));
        }

        [Test]
        public void Automatic_xp_from_habitat_unlock_and_no_xp_from_rejected_commands()
        {
            var (s, clock) = NewGame();
            GameState before = s;
            Fail(s, new UnlockHabitatCommand(Rid(), "origin_warm_rocks"), clock, DomainErrorCode.UnlockRequirementMissing);
            Assert.That(before.PlayerProgress.TotalXp, Is.EqualTo(0));
            s.Discoveries.Add("DISC_EMBERLING_THERMAL");
            DispatchResult r = Ok(s, new UnlockHabitatCommand(Rid(), "origin_warm_rocks"), clock);
            var xp = r.Events.OfType<PlayerXpGained>().Single();
            Assert.That((xp.Source, xp.Amount, xp.SourceId), Is.EqualTo((PlayerXpSource.Habitat, 40, "origin_warm_rocks")));
            Assert.That(r.State.PlayerProgress.TotalXp, Is.EqualTo(40));
        }

        [Test]
        public void Story_milestones_are_claimed_one_after_another()
        {
            var (s, clock) = NewGame();
            Assert.That(StoryMilestones.Current(s).Id, Is.EqualTo("STORY_01_FIRST_HEARTBEAT"));
            Fail(s, new ClaimStoryMilestoneCommand(Rid(), "STORY_02_WARM_MEAL"), clock, DomainErrorCode.MilestoneLocked);
            s = Ok(s, new ClaimStoryMilestoneCommand(Rid(), "STORY_01_FIRST_HEARTBEAT"), clock).State;
            Assert.That(s.PlayerProgress.TotalXp, Is.EqualTo(60));
            Fail(s, new ClaimStoryMilestoneCommand(Rid(), "STORY_01_FIRST_HEARTBEAT"), clock, DomainErrorCode.MilestoneClaimed);
            Fail(s, new ClaimStoryMilestoneCommand(Rid(), "STORY_02_WARM_MEAL"), clock, DomainErrorCode.MilestoneNotReady);
            for (int i = 0; i < 4; i++) s = FeedEmber(s, clock);
            s = Ok(s, new ClaimStoryMilestoneCommand(Rid(), "STORY_02_WARM_MEAL"), clock).State;
            Assert.That(s.PlayerProgress.StoryClaimed, Is.EqualTo(new[] { "STORY_01_FIRST_HEARTBEAT", "STORY_02_WARM_MEAL" }));
            Assert.That(s.PlayerProgress.TotalXp, Is.EqualTo(100));
            Assert.That(PlayerLevels.LevelOf(s), Is.EqualTo(2));
            Assert.That(StoryMilestones.All.Count, Is.EqualTo(12));
            Assert.That(StoryMilestones.All.Sum(m => m.Xp), Is.EqualTo(60 + 40 + 100 + 150 + 180 + 200 + 240 + 300 + 350 + 380 + 450 + 500));
        }

        [Test]
        public void Daily_tasks_roll_deterministically_track_progress_and_pay_the_chest_once()
        {
            var (s, clock) = NewGame();
            s = Ok(s, Online(), clock).State;
            DailyTasksState daily = s.PlayerProgress.Daily;
            Assert.That(daily.Day, Is.EqualTo(JsCompat.UtcDay(clock.NowMs())));
            Assert.That(daily.TaskIds.Count, Is.EqualTo(3));
            Assert.That(daily.TaskIds.Distinct().Count(), Is.EqualTo(3));
            Assert.That(daily.TaskIds, Does.Not.Contain("DAILY_HATCH_1"), "chưa nở rồng nào thì không giao nhiệm vụ ấp nở");
            var (s2, clock2) = NewGame();
            Assert.That(Ok(s2, Online(), clock2).State.PlayerProgress.Daily.TaskIds, Is.EqualTo(daily.TaskIds), "cùng save + ngày → cùng bộ");

            Fail(s, new ClaimDailyTaskCommand(Rid(), ClaimDailyTaskCommand.ChestId), clock, DomainErrorCode.DailyTaskNotReady);
            Fail(s, new ClaimDailyTaskCommand(Rid(), "DAILY_NOT_TODAY"), clock, DomainErrorCode.UnknownDailyTask);
            // Hoàn thành từng nhiệm vụ bằng bộ đếm (nhanh hơn chơi thật), rồi nhận.
            foreach (string id in daily.TaskIds)
                foreach (string c in DailyTasks.Get(id).Counters)
                    if (ProgressCounters.All.Contains(c)) s.PlayerProgress.Counters[c] = s.PlayerProgress.Counter(c) + DailyTasks.Get(id).Target;
                    else if (c == DailyTasks.BattleWins) s.BattleProgress.Wins += 1;
            foreach (string id in daily.TaskIds) s = Ok(s, new ClaimDailyTaskCommand(Rid(), id), clock).State;
            Fail(s, new ClaimDailyTaskCommand(Rid(), daily.TaskIds[0]), clock, DomainErrorCode.DailyTaskClaimed);
            s = Ok(s, new ClaimDailyTaskCommand(Rid(), ClaimDailyTaskCommand.ChestId), clock).State;
            Assert.That(s.PlayerProgress.TotalXp, Is.EqualTo(3 * 40 + 60));
            Fail(s, new ClaimDailyTaskCommand(Rid(), ClaimDailyTaskCommand.ChestId), clock, DomainErrorCode.DailyTaskClaimed);

            // Ngày mới: bộ mới, chưa nhận gì.
            clock.Advance(24 * 3600_000L);
            s = Ok(s, Online(), clock).State;
            Assert.That(s.PlayerProgress.Daily.Day, Is.EqualTo(JsCompat.UtcDay(clock.NowMs())));
            Assert.That((s.PlayerProgress.Daily.Claimed.Count, s.PlayerProgress.Daily.ChestClaimed), Is.EqualTo((0, false)));
        }

        [Test]
        public void Habitat_tiers_unlock_at_player_level_5_and_10_and_pay_xp()
        {
            var (s, clock) = NewGame();
            Fail(s, new UpgradeHabitatTierCommand(Rid(), "origin_warm_rocks"), clock, DomainErrorCode.HabitatLocked);
            Fail(s, new UpgradeHabitatTierCommand(Rid(), "nowhere"), clock, DomainErrorCode.UnknownHabitat);
            Fail(s, new UpgradeHabitatTierCommand(Rid(), "origin_meadow"), clock, DomainErrorCode.PlayerLevelTooLow);
            s.PlayerProgress.TotalXp = PlayerLevels.TotalXpForLevel(5);
            s = Ok(s, new UpgradeHabitatTierCommand(Rid(), "origin_meadow"), clock).State;
            Assert.That(s.PlayerProgress.HabitatTierOf("origin_meadow"), Is.EqualTo(2));
            Assert.That(s.PlayerProgress.TotalXp, Is.EqualTo(PlayerLevels.TotalXpForLevel(5) + 80));
            Fail(s, new UpgradeHabitatTierCommand(Rid(), "origin_meadow"), clock, DomainErrorCode.PlayerLevelTooLow);
            s.PlayerProgress.TotalXp = PlayerLevels.TotalXpForLevel(10);
            s = Ok(s, new UpgradeHabitatTierCommand(Rid(), "origin_meadow"), clock).State;
            Assert.That(s.PlayerProgress.HabitatTierOf("origin_meadow"), Is.EqualTo(3));
            Fail(s, new UpgradeHabitatTierCommand(Rid(), "origin_meadow"), clock, DomainErrorCode.HabitatTierMaxed);
            Assert.That((HabitatTiers.DragonSlots(3), HabitatTiers.StoragePercent(3), HabitatTiers.HarvestPercent(3)), Is.EqualTo((3, 400, 130)));
        }

        [Test]
        public void Sold_dragons_lose_their_level_entry()
        {
            var (s, clock) = NewGame();
            DragonState buddy = Adult("buddy", "sprout");
            s.Dragons.Add(buddy);
            s.PlayerProgress.Dragons["buddy"] = new DragonLevelState { Level = 7, FeedStep = 1 };
            s = Ok(s, new SellDragonCommand(Rid(), "buddy"), clock).State;
            Assert.That(s.PlayerProgress.DragonOf("buddy"), Is.Null);
        }

        // ---------------- U8.2: kho thức ăn, sạp chợ, bậc habitat cho sức chứa và vàng ----------------

        [Test]
        public void Food_StarterPackLevelsEmberlingToLv2_ThenRunsOutWithoutBlockingTheMeal()
        {
            var (s, clock) = NewGame();
            string uid = Ember(s).Uid;
            Assert.That(FoodRules.FoodOf(s), Is.EqualTo(FoodRules.StarterFood));
            for (int i = 0; i < 4; i++) s = FeedEmber(s, clock);
            Assert.That((DragonLevels.LevelOf(s, uid), s.PlayerProgress.Food), Is.EqualTo((2, 60 - 4 * DragonLevels.FoodPerStep(1))), "4 nấc × 10 ở Lv 1");
            s = FeedEmber(s, clock);
            Assert.That((DragonLevels.FeedStepOf(s, uid), s.PlayerProgress.Food), Is.EqualTo((1, 20 - DragonLevels.FoodPerStep(2))));

            // Còn 5 < 15: rồng vẫn ăn (lệnh thành công, có XP thời gian và bond) nhưng không lên nấc, không tốn thức ăn.
            int bond = Ember(s).Bond;
            DispatchResult r = Ok(FeedEmberPrepared(s, clock, out GameCommand eat), eat, clock);
            DragonFeedStep step = r.Events.OfType<DragonFeedStep>().Single();
            Assert.That((step.OutOfFood, step.Capped, step.FoodSpent, step.FeedStep), Is.EqualTo((true, false, 0L, 1)));
            Assert.That(r.State.PlayerProgress.Food, Is.EqualTo(5));
            Assert.That(Ember(r.State).Bond, Is.GreaterThan(bond));
            Assert.That(r.Events.OfType<FoodConsumed>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Market_sells_15_food_for_10_gold_per_pack_and_rejects_bad_orders()
        {
            var (s, clock) = NewGame();
            long gold = s.Player.Gold.Micro;
            DispatchResult r = Ok(s, new BuyFoodCommand(Rid(), 3), clock);
            FoodPurchased e = r.Events.OfType<FoodPurchased>().Single();
            Assert.That((e.Packs, e.Food, e.FoodTotal, e.GoldMicro), Is.EqualTo((3, 45L, FoodRules.StarterFood + 45, 30_000_000L)));
            Assert.That(r.State.Player.Gold.Micro, Is.EqualTo(gold - 30_000_000L));
            Fail(s, new BuyFoodCommand(Rid(), 0), clock, DomainErrorCode.InvalidCommand);
            Fail(s, new BuyFoodCommand(Rid(), FoodRules.MaxPacksPerOrder + 1), clock, DomainErrorCode.InvalidCommand);
            Fail(s, new BuyFoodCommand(Rid(), 16), clock, DomainErrorCode.NotEnoughGold); // 160 G > 150 G khởi đầu
        }

        [Test]
        public void Habitat_tier_adds_one_zone_slot_per_tier_above_1()
        {
            var (s, clock) = NewGame();
            for (int i = 0; i < 4; i++) s.Dragons.Add(Adult("z" + i, "emberling", d => d.Location = DragonLocation.Zone("origin", "origin_meadow")));
            s.Dragons.Add(Adult("sixth", "sprout"));
            ZoneState origin = s.FindZone("origin");
            Assert.That(HabitatTiers.ZoneCapacity(s, origin), Is.EqualTo(WorldCatalog.P0ZoneCapacity));
            var move = MoveTarget.Zone("origin", "origin_meadow");
            Fail(s, new MoveDragonCommand(Rid(), "sixth", move), clock, DomainErrorCode.ZoneFull);

            s.PlayerProgress.TotalXp = PlayerLevels.TotalXpForLevel(5);
            s = Ok(s, new UpgradeHabitatTierCommand(Rid(), "origin_meadow"), clock).State;
            Assert.That(HabitatTiers.ZoneCapacity(s, s.FindZone("origin")), Is.EqualTo(WorldCatalog.P0ZoneCapacity + 1));
            Assert.That(s.FindZone("origin").Capacity, Is.EqualTo(WorldCatalog.P0ZoneCapacity), "sức chứa gốc trong save không đổi");
            s = Ok(s, new MoveDragonCommand(Rid(), "sixth", move), clock).State;
            Assert.That(Dravio.Domain.World.Zones.ZoneOccupancy(s, "origin"), Is.EqualTo(6));
        }

        [Test]
        public void Habitat_tier_raises_gold_rate_by_15_and_30_percent()
        {
            DragonState d = Adult("g", "emberling");
            const long hour = 3_600_000;
            long g100 = Lifecycle.AdvanceDragon(d, hour, producing: true, AdvanceMode.Online, 0).GoldMicro;
            long g115 = Lifecycle.AdvanceDragon(d, hour, producing: true, AdvanceMode.Online, 0, ratePercent: HabitatTiers.GoldPercent(2)).GoldMicro;
            long g130 = Lifecycle.AdvanceDragon(d, hour, producing: true, AdvanceMode.Online, 0, ratePercent: HabitatTiers.GoldPercent(3)).GoldMicro;
            Assert.That(g100, Is.GreaterThan(0));
            Assert.That(g115, Is.EqualTo(g100 * 115 / 100).Within(1));
            Assert.That(g130, Is.EqualTo(g100 * 130 / 100).Within(1));

            // Rồng ngoài zone (kho) luôn bậc 1.
            var (s, _) = NewGame();
            s.PlayerProgress.HabitatTiers["origin_meadow"] = 3;
            Assert.That(HabitatTiers.TierOf(s, Adult("st", "sprout")), Is.EqualTo(1));
        }

        // ---------------- U8.3: named greenhouse research ----------------

        [Test]
        public void Named_research_needs_order_level_and_gold_then_is_recorded_once()
        {
            var (s, clock) = NewGame();
            Fail(s, new CompleteResearchCommand(Rid(), "R_NOPE"), clock, DomainErrorCode.UnknownResearch);
            Fail(s, new CompleteResearchCommand(Rid(), "R_SUN_GATE"), clock, DomainErrorCode.ResearchLocked);
            Fail(s, new CompleteResearchCommand(Rid(), "R_ANCIENT_STREAM"), clock, DomainErrorCode.PlayerLevelTooLow);
            s.PlayerProgress.TotalXp = PlayerLevels.TotalXpForLevel(3);
            Fail(s, new CompleteResearchCommand(Rid(), "R_ANCIENT_STREAM"), clock, DomainErrorCode.NotEnoughGold); // 150 G < 400 G
            s.Player.Gold = MicroGold.FromWholeGold(1000);
            DispatchResult r = Ok(s, new CompleteResearchCommand(Rid(), "R_ANCIENT_STREAM"), clock);
            Assert.That(r.State.PlayerProgress.ResearchDone, Is.EqualTo(new[] { "R_ANCIENT_STREAM" }));
            Assert.That(r.State.Player.Gold.Micro, Is.EqualTo(600_000_000L));
            Assert.That(r.Events.OfType<ResearchCompleted>().Single().GoldMicro, Is.EqualTo(400_000_000L));
            Assert.That(r.Events.OfType<PlayerXpGained>().Single().Amount, Is.EqualTo(PlayerXpRewards.ResearchFinding));
            Fail(r.State, new CompleteResearchCommand(Rid(), "R_ANCIENT_STREAM"), clock, DomainErrorCode.ResearchDone);
            Assert.That(ResearchCatalog.All.Select(x => x.CostG), Is.EqualTo(new[] { 400L, 1800L, 4200L }));
        }
    }
}
