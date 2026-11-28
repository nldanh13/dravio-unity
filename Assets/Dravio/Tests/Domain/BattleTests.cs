using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;
using NUnit.Framework;
using static Dravio.Domain.Tests.Support.Fixtures;

namespace Dravio.Domain.Tests
{
    /// <summary>U7.1 — thi đấu giao hữu theo lượt (PvE): chỉ số dẫn xuất, khắc hệ, lượt, kỹ năng, AI, chiến dịch, lệnh claimBattle và cân bằng.</summary>
    public sealed class BattleTests
    {
        private const long G = 1_000_000;

        private static BattleUnitSpec Spec(string species, GrowthStage stage = GrowthStage.Adult, Personality p = Personality.Calm, MutationType m = MutationType.Normal, int bond = 0) =>
            new BattleUnitSpec(species, "u-" + species, BattleStatRules.Compute(SpeciesCatalog.Get(species), stage, m, bond, p));

        /// <summary>Người chơi do AI Master điều khiển (RNG riêng) — đủ để tạo chuỗi lựa chọn thắng hợp lệ.</summary>
        private static BattleSession AutoPlay(BattleSession s, uint seed = 99, BattleAiLevel level = BattleAiLevel.Master)
        {
            IRng rng = Rng.Create(seed);
            while (!s.IsOver) s.Submit(BattleAi.Choose(s, s.Active, level, rng));
            return s;
        }

        private static (GameState, FixedClock) Team(params string[] species)
        {
            (GameState s, FixedClock clock) = NewGame();
            s.Dragons.Clear();
            s.ProductionDragonIds.Clear();
            for (int i = 0; i < species.Length; i++) s.Dragons.Add(Adult("d" + i, species[i]));
            // Đã nhận thưởng trưởng thành: tránh +100 G làm lệch các phép so vàng.
            s.UnlockedAchievements.Add("ACH_FIRST_ADULT"); s.ClaimedAchievements.Add("ACH_FIRST_ADULT");
            Assert.That(GameStateValidator.Validate(s).IsValid, Is.True, GameStateValidator.Validate(s).ToString());
            return (s, clock);
        }

        private static string[] Uids(GameState s) => s.Dragons.Select(d => d.Uid).ToArray();

        private static ClaimBattleCommand Claim(GameState s, string stageId, string[] uids, uint seed = 7)
        {
            BattleSession session = AutoPlay(BattleRules.CreateSession(s, stageId, uids, seed));
            Assert.That(session.Outcome, Is.EqualTo(BattleOutcome.PlayerWon), "fixture team must win " + stageId);
            return new ClaimBattleCommand(Rid(), stageId, uids, seed, session.PlayerChoices);
        }

        // ---------------- Khắc hệ ----------------

        [Test]
        public void Element_cycle_is_water_fire_nature_sky_and_every_element_beats_exactly_one()
        {
            Assert.That(ElementChart.Beats(ElementType.Water), Is.EqualTo(ElementType.Fire));
            Assert.That(ElementChart.Beats(ElementType.Fire), Is.EqualTo(ElementType.Nature));
            Assert.That(ElementChart.Beats(ElementType.Nature), Is.EqualTo(ElementType.Sky));
            Assert.That(ElementChart.Beats(ElementType.Sky), Is.EqualTo(ElementType.Water));
            var all = (ElementType[])Enum.GetValues(typeof(ElementType));
            Assert.That(all.Select(ElementChart.Beats).Distinct().Count(), Is.EqualTo(4));
            Assert.That(ElementChart.Multiplier(ElementType.Water, new[] { ElementType.Fire }), Is.EqualTo((3, 2)));
            Assert.That(ElementChart.Multiplier(ElementType.Fire, new[] { ElementType.Water }), Is.EqualTo((3, 4)));
            Assert.That(ElementChart.Multiplier(ElementType.Fire, new[] { ElementType.Sky }), Is.EqualTo((1, 1)), "hệ đối diện trung tính");
            Assert.That(ElementChart.Multiplier(ElementType.Fire, new[] { ElementType.Fire }), Is.EqualTo((1, 1)));
            // Hai hệ: khắc một hệ, bị hệ kia khắc → 3/2 × 3/4 = 9/8 (vẫn tính là khắc nhẹ).
            Assert.That(ElementChart.Multiplier(ElementType.Water, new[] { ElementType.Fire, ElementType.Sky }), Is.EqualTo((9, 8)));
            Assert.That(ElementChart.Effectiveness(ElementType.Nature, new[] { ElementType.Water, ElementType.Sky }), Is.EqualTo(1));
        }

        // ---------------- Chỉ số ----------------

        [Test]
        public void Stats_scale_with_rarity_stage_mutation_bond_and_personality()
        {
            BattleStats adult = Spec("emberling").Stats;
            BattleStats juv = Spec("emberling", GrowthStage.Juvenile).Stats;
            Assert.That(adult, Is.EqualTo(new BattleStats(360, 90, 105, 90)), "Common tròn, Calm +5 % Thủ");
            Assert.That(juv.Stamina, Is.EqualTo(adult.Stamina * 3 / 4));
            Assert.That(Spec("gaia").Stats.Stamina, Is.GreaterThan(Spec("leviathan").Stats.Stamina));
            Assert.That(Spec("leviathan").Stats.Stamina, Is.GreaterThan(Spec("mossback").Stats.Stamina));
            Assert.That(Spec("mossback").Stats.Stamina, Is.GreaterThan(Spec("droplet").Stats.Stamina));
            Assert.That(Spec("emberling", m: MutationType.Prismatic).Stats.Attack, Is.GreaterThan(Spec("emberling", m: MutationType.Golden).Stats.Attack));
            Assert.That(Spec("emberling", bond: 100).Stats.Attack, Is.EqualTo(99), "gắn bó 100 → +10 %");
            Assert.That(Spec("emberling", p: Personality.Playful).Stats.Speed, Is.EqualTo(94));
            Assert.That(Spec("zephyr").Stats.Speed, Is.GreaterThan(Spec("emberling").Stats.Speed), "rồng có cánh nhanh hơn");
            Assert.That(Spec("magma").Stats.Defense, Is.GreaterThan(Spec("steamdrake").Stats.Defense), "rồng có sừng thủ chắc hơn");
            Assert.Throws<DomainInvariantException>(() => Spec("emberling", GrowthStage.Baby));
        }

        [Test]
        public void Every_dragon_has_four_skills_and_dual_element_dragons_burst_with_their_second_element()
        {
            foreach (DragonSpecies sp in SpeciesCatalog.All)
            {
                var u = new BattleUnitSpec(sp.Id, null, new BattleStats(1, 1, 1, 1));
                Assert.That(u.Skills.Select(k => k.Id), Is.EqualTo(new[] { "basic", "burst", BattleSkills.BodySkill(sp.BodyStyle).Id, "guard" }));
            }
            BattleUnitSpec steam = Spec("steamdrake");
            Assert.That(steam.ElementOf(BattleSkills.Basic), Is.EqualTo(ElementType.Fire));
            Assert.That(steam.ElementOf(BattleSkills.Burst), Is.EqualTo(ElementType.Water));
            Assert.That(Spec("emberling").ElementOf(BattleSkills.Burst), Is.EqualTo(ElementType.Fire));
        }

        // ---------------- Lượt, kỹ năng ----------------

        [Test]
        public void Turn_order_is_by_speed_then_player_side_then_slot()
        {
            var s = new BattleSession(new[] { Spec("emberling"), Spec("zephyr") }, new[] { Spec("zephyr"), Spec("emberling") }, 1, BattleAiLevel.Rookie);
            var order = s.TurnOrder.Select(u => (u.Side, u.Slot)).ToArray();
            Assert.That(order, Is.EqualTo(new[] { (BattleSide.Player, 1), (BattleSide.Enemy, 0), (BattleSide.Player, 0), (BattleSide.Enemy, 1) }));
            Assert.That(s.AwaitingPlayer, Is.True);
            Assert.That(s.Active.Slot, Is.EqualTo(1));
        }

        [Test]
        public void Enemy_turns_run_automatically_until_the_player_must_choose()
        {
            // Đối thủ nhanh hơn: constructor đã chạy lượt của nó.
            var s = new BattleSession(new[] { Spec("emberling") }, new[] { Spec("zephyr") }, 3, BattleAiLevel.Adept);
            Assert.That(s.Log.Count, Is.EqualTo(1));
            Assert.That(s.Log[0].ActorSide, Is.EqualTo(BattleSide.Enemy));
            Assert.That(s.PlayerTeam[0].Stamina, Is.LessThan(s.PlayerTeam[0].MaxStamina));
            Assert.That(s.AwaitingPlayer, Is.True);
        }

        [Test]
        public void Burst_waits_two_own_turns_and_illegal_choices_are_rejected()
        {
            var s = new BattleSession(new[] { Spec("gaia") }, new[] { Spec("gaia") }, 5, BattleAiLevel.Rookie);
            Assert.That(s.IsLegal(new BattleChoice("burst", 0)), Is.True);
            Assert.That(s.IsLegal(new BattleChoice("burst", 1)), Is.False, "không có ô 1");
            Assert.That(s.IsLegal(new BattleChoice("sweep")), Is.False, "không phải kỹ năng của dáng sừng");
            s.Submit(new BattleChoice("burst", 0));
            Assert.That(s.PlayerTeam[0].CooldownOf("burst"), Is.EqualTo(2));
            Assert.That(s.IsLegal(new BattleChoice("burst", 0)), Is.False);
            s.Submit(new BattleChoice("basic", 0));
            Assert.That(s.IsLegal(new BattleChoice("burst", 0)), Is.False);
            s.Submit(new BattleChoice("basic", 0));
            Assert.That(s.IsLegal(new BattleChoice("burst", 0)), Is.True, "dùng lại được ở lượt thứ ba");
            Assert.Throws<ArgumentException>(() => s.Submit(new BattleChoice("burst", 2)));
        }

        [Test]
        public void Guard_halves_damage_until_the_guarded_dragons_next_turn()
        {
            var s = new BattleSession(new[] { Spec("magma") }, new[] { Spec("emberling") }, 11, BattleAiLevel.Adept);
            BattleUnit me = s.PlayerTeam[0], foe = s.EnemyTeam[0];
            int open = Math.Max(BattleSession.ExpectedDamage(foe, BattleSkills.Basic, me), BattleSession.ExpectedDamage(foe, BattleSkills.Burst, me));
            s.Submit(new BattleChoice("guard"));
            BattleLogEntry hit = s.Log.Last(e => e.ActorSide == BattleSide.Enemy);
            Assert.That(hit.Hits.Single().ProtectedHit, Is.True);
            Assert.That(me.Protected, Is.False, "hết che chắn khi tới lượt rồng của người chơi");
            Assert.That(hit.Hits.Single().Damage, Is.LessThanOrEqualTo(open * 110 / 100 / 2 + 1));
        }

        [Test]
        public void Curl_heals_and_sweep_hits_every_standing_enemy()
        {
            var s = new BattleSession(new[] { Spec("emberling"), Spec("steamdrake") }, new[] { Spec("sprout"), Spec("sprout"), Spec("sprout") }, 2, BattleAiLevel.Adept);
            while (s.Active.Spec.SpeciesId != "steamdrake") s.Submit(new BattleChoice("guard"));
            s.Submit(new BattleChoice("sweep"));
            BattleLogEntry sweep = s.Log.Last(e => e.SkillId == "sweep");
            Assert.That(sweep.Hits.Count, Is.EqualTo(3));
            Assert.That(sweep.Hits.All(h => h.Damage > 0 && h.Side == BattleSide.Enemy), Is.True);
            while (!s.IsOver && s.Active.Spec.SpeciesId != "emberling") s.Submit(new BattleChoice("guard"));
            BattleUnit ember = s.PlayerTeam[0];
            Assume.That(ember.Stamina < ember.MaxStamina, "sprout đã đánh trúng emberling");
            int before = ember.Stamina;
            s.Submit(new BattleChoice("curl"));
            Assert.That(ember.Stamina, Is.GreaterThan(before));
            Assert.That(s.Log.Last(e => e.SkillId == "curl").Hits.Single().Healed, Is.EqualTo(Math.Min(ember.MaxStamina - before, ember.MaxStamina * 30 / 100)));
        }

        [Test]
        public void Battle_times_out_as_a_loss_after_max_rounds()
        {
            var s = new BattleSession(new[] { Spec("gaia") }, new[] { Spec("gaia") }, 1, BattleAiLevel.Rookie, maxRounds: 2);
            while (!s.IsOver) s.Submit(new BattleChoice("guard"));
            Assert.That(s.Outcome, Is.EqualTo(BattleOutcome.TimedOut));
            Assert.That(s.Round, Is.EqualTo(2));
        }

        [Test]
        public void Same_seed_and_choices_replay_identically_and_bad_replays_are_rejected()
        {
            BattleStageDef st = BattleCampaign.All[3];
            var team = new[] { Spec("emberling"), Spec("droplet"), Spec("zephyr") };
            BattleSession a = AutoPlay(new BattleSession(team, st.OpponentSpecs(), 42, st.Ai));
            BattleSession b = BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, a.PlayerChoices, out string err);
            Assert.That(err, Is.Null);
            Assert.That(b.Outcome, Is.EqualTo(a.Outcome));
            Assert.That(b.Log.Select(e => e.SkillId + string.Join(",", e.Hits.Select(h => h.Damage))), Is.EqualTo(a.Log.Select(e => e.SkillId + string.Join(",", e.Hits.Select(h => h.Damage)))));
            BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, a.PlayerChoices.Take(a.PlayerChoices.Count - 1).ToList(), out err);
            Assert.That(err, Is.EqualTo("incomplete"));
            BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, a.PlayerChoices.Concat(new[] { new BattleChoice("guard") }).ToList(), out err);
            Assert.That(err, Is.EqualTo("extra-choices"));
            BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, new[] { new BattleChoice("sweep") }, out err);
            Assert.That(err, Is.EqualTo("illegal-choice-0"));
        }

        [Test]
        public void Smarter_ai_levels_win_more_often()
        {
            BattleStageDef st = BattleCampaign.All[4];
            int Wins(BattleAiLevel level)
            {
                int w = 0;
                for (uint seed = 1; seed <= 20; seed++)
                    if (AutoPlay(new BattleSession(new[] { Spec("steamdrake"), Spec("magma"), Spec("sparkwing") }, st.OpponentSpecs(), seed, st.Ai), seed, level).Outcome == BattleOutcome.PlayerWon) w++;
                return w;
            }
            Assert.That(Wins(BattleAiLevel.Master), Is.GreaterThan(Wins(BattleAiLevel.Rookie)));
        }

        // ---------------- Chiến dịch ----------------

        [Test]
        public void Campaign_has_fifteen_stages_in_three_chapters_with_a_boss_at_each_end()
        {
            Assert.That(BattleCampaign.All.Count, Is.EqualTo(15));
            Assert.That(BattleCampaign.All.Select(s => s.Index), Is.EqualTo(Enumerable.Range(0, 15)));
            Assert.That(BattleCampaign.All.Select(s => s.Id).Distinct().Count(), Is.EqualTo(15));
            foreach (string ch in BattleCampaign.ChapterIds)
            {
                var stages = BattleCampaign.All.Where(s => s.ChapterId == ch).ToList();
                Assert.That(stages.Count, Is.EqualTo(5), ch);
                Assert.That(stages.Last().Boss && stages.Take(4).All(s => !s.Boss), Is.True, ch);
                Assert.That(stages.Last().Opponents.Any(o => SpeciesCatalog.Get(o.SpeciesId).Rarity >= Rarity.Epic), Is.True, ch + " boss is Epic+");
            }
            foreach (BattleStageDef s in BattleCampaign.All)
            {
                Assert.That(s.Opponents.Count, Is.InRange(1, BattleSession.MaxTeamSize));
                Assert.That(s.OpponentSpecs().All(o => SpeciesCatalog.TryGet(o.SpeciesId, out _)), Is.True);
            }
            // Vàng thắng lần đầu không giảm theo tiến trình trong mỗi chặng.
            foreach (string ch in BattleCampaign.ChapterIds)
            {
                var g = BattleCampaign.All.Where(s => s.ChapterId == ch).Select(s => s.FirstClearG).ToList();
                Assert.That(g, Is.Ordered, ch);
            }
        }

        /// <summary>Đường cong độ khó (AI Master điều khiển người chơi, 20 seed): đội đúng tầm thắng, đội yếu hơn thua. Khóa cân bằng hiện tại.</summary>
        [TestCase("meadow_1", new[] { "emberling@j" }, 20, 20)]
        [TestCase("meadow_3", new[] { "emberling", "droplet", "zephyr" }, 20, 20)]
        [TestCase("meadow_5", new[] { "emberling", "droplet", "zephyr" }, 0, 0)]
        [TestCase("meadow_5", new[] { "steamdrake", "magma", "sparkwing" }, 18, 20)]
        [TestCase("ocean_3", new[] { "steamdrake", "magma", "sparkwing" }, 15, 20)]
        [TestCase("ocean_5", new[] { "steamdrake", "magma", "sparkwing" }, 0, 0)]
        [TestCase("sky_3", new[] { "solaris", "leviathan", "amberhorn" }, 15, 20)]
        [TestCase("sky_5", new[] { "solaris", "leviathan", "amberhorn" }, 0, 3)]
        [TestCase("sky_5", new[] { "celestia", "gaia", "aurorawing" }, 15, 20)]
        public void Difficulty_curve(string stageId, string[] team, int minWins, int maxWins)
        {
            BattleCampaign.TryGet(stageId, out BattleStageDef st);
            var specs = team.Select(t => t.EndsWith("@j") ? Spec(t.Substring(0, t.Length - 2), GrowthStage.Juvenile) : Spec(t)).ToArray();
            int wins = 0;
            for (uint seed = 1; seed <= 20; seed++)
                if (AutoPlay(new BattleSession(specs, st.OpponentSpecs(), seed, st.Ai), seed ^ 0xABCDu).Outcome == BattleOutcome.PlayerWon) wins++;
            Assert.That(wins, Is.InRange(minWins, maxWins));
        }

        // ---------------- Lệnh claimBattle ----------------

        [Test]
        public void First_win_grants_gold_stars_bond_and_unlocks_the_next_stage()
        {
            (GameState s, FixedClock clock) = Team("emberling", "droplet", "zephyr");
            BattleCampaign.TryGet("meadow_2", out BattleStageDef second);
            Assert.That(BattleRules.IsUnlocked(s, BattleCampaign.All[0]), Is.True);
            Assert.That(BattleRules.IsUnlocked(s, second), Is.False);
            MicroGold gold0 = s.Player.Gold;
            DispatchResult r = Ok(s, Claim(s, "meadow_1", Uids(s)), clock);
            BattleWon won = r.Events.OfType<BattleWon>().Single();
            Assert.That((won.StageId, won.Stars, won.FirstClear, won.GoldMicro), Is.EqualTo(("meadow_1", 3, true, 40 * G)));
            Assert.That(r.State.Player.Gold.Micro - gold0.Micro, Is.EqualTo(40 * G));
            Assert.That(r.State.BattleProgress.StarsOf("meadow_1"), Is.EqualTo(3));
            Assert.That(r.State.BattleProgress.Wins, Is.EqualTo(1));
            Assert.That(r.State.Dragons.All(d => d.Bond == 1), Is.True);
            Assert.That(won.Bond.Select(kv => kv.Value), Is.EqualTo(new[] { 1, 1, 1 }));
            Assert.That(BattleRules.IsUnlocked(r.State, second), Is.True);
            Assert.That(r.State.Player.TotalGoldEarned, Is.EqualTo(s.Player.TotalGoldEarned), "thưởng không tính vào vàng sản xuất");
        }

        [Test]
        public void Replays_pay_twenty_percent_up_to_five_times_per_utc_day()
        {
            (GameState s, FixedClock clock) = Team("emberling", "droplet", "zephyr");
            s = Ok(s, Claim(s, "meadow_1", Uids(s)), clock).State;
            var paid = new List<long>();
            for (int i = 0; i < 6; i++)
            {
                DispatchResult r = Ok(s, Claim(s, "meadow_1", Uids(s), seed: (uint)(100 + i)), clock);
                paid.Add(r.Events.OfType<BattleWon>().Single().GoldMicro);
                s = r.State;
            }
            Assert.That(paid, Is.EqualTo(new[] { 8 * G, 8 * G, 8 * G, 8 * G, 8 * G, 0L }));
            Assert.That(s.BattleProgress.ReplayRewards, Is.EqualTo(5));
            Assert.That(s.BattleProgress.Wins, Is.EqualTo(7));
            Assert.That(BattleRules.PreviewReward(s, BattleCampaign.All[0], clock.NowMs()).ReplayCapped, Is.True);
            clock.Set(clock.NowMs() + 24L * 3600 * 1000);
            DispatchResult next = Ok(s, Claim(s, "meadow_1", Uids(s), seed: 200), clock);
            Assert.That(next.Events.OfType<BattleWon>().Single().GoldMicro, Is.EqualTo(8 * G), "ngày mới mở lại lượt có thưởng");
            Assert.That(next.State.BattleProgress.ReplayRewards, Is.EqualTo(1));
        }

        [Test]
        public void Best_stars_are_kept()
        {
            (GameState s, FixedClock clock) = Team("emberling");
            s.BattleProgress.Stars["meadow_1"] = 3;
            s.BattleProgress.Wins = 1;
            s.Dragons[0].Bond = 0;
            DispatchResult r = Ok(s, Claim(s, "meadow_1", Uids(s)), clock);
            Assert.That(r.State.BattleProgress.StarsOf("meadow_1"), Is.EqualTo(3));
        }

        [Test]
        public void Claim_is_rejected_for_bad_stage_team_or_replay_without_changing_state()
        {
            (GameState s, FixedClock clock) = Team("emberling", "droplet");
            string[] uids = Uids(s);
            Fail(s, new ClaimBattleCommand(Rid(), "nowhere", uids, 1, new BattleChoice[0]), clock, DomainErrorCode.UnknownBattleStage);
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_2", uids, 1, new BattleChoice[0]), clock, DomainErrorCode.BattleStageLocked);
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_1", new[] { "d0", "d0" }, 1, new BattleChoice[0]), clock, DomainErrorCode.BattleTeamInvalid);
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_1", new[] { "ghost" }, 1, new BattleChoice[0]), clock, DomainErrorCode.UnknownDragon);
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_1", new[] { "a", "b", "c", "d" }, 1, new BattleChoice[0]), clock, DomainErrorCode.InvalidCommand);
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_1", uids, 1, new BattleChoice[0]), clock, DomainErrorCode.BattleReplayInvalid);

            ClaimBattleCommand good = Claim(s, "meadow_1", uids, 5);
            // Cùng chuỗi lựa chọn với seed khác hay đội khác không còn khớp (hoặc không còn thắng).
            DispatchResult other = CommandDispatcher.Dispatch(s, new ClaimBattleCommand(Rid(), "meadow_1", new[] { "d1", "d0" }, 5, good.Choices), clock);
            Assert.That(other.Ok, Is.False);
            Assert.That(other.State, Is.SameAs(s));

            // Thua: không ghi gì.
            var lose = BattleRules.CreateSession(s, "meadow_1", uids, 9);
            while (!lose.IsOver) lose.Submit(new BattleChoice("guard"));
            Assert.That(lose.Outcome, Is.Not.EqualTo(BattleOutcome.PlayerWon));
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_1", uids, 9, lose.PlayerChoices), clock, DomainErrorCode.BattleNotWon);
        }

        [Test]
        public void Baby_busy_and_unwell_dragons_cannot_battle()
        {
            (GameState s, FixedClock clock) = Team("emberling", "droplet", "zephyr");
            s.Dragons[0].XpSec = 0;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d0" }).Code, Is.EqualTo(DomainErrorCode.DragonUnsuited));
            s.Dragons[1].Vitals.Health = BattleRewardRules.MinHealth - 1;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d1" }).Code, Is.EqualTo(DomainErrorCode.VitalsBelowThreshold));
            s.Dragons[2].Activity = DragonActivity.Breeding;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d2" }).Code, Is.EqualTo(DomainErrorCode.DragonBusy));
            Assert.Throws<InvalidOperationException>(() => BattleRules.CreateSession(s, "meadow_1", new[] { "d0" }, 1));
        }

        [Test]
        public void Baby_that_grew_up_by_now_can_claim_after_time_is_settled()
        {
            (GameState s, FixedClock clock) = Team("emberling");
            DragonState d = s.Dragons[0];
            d.XpSec = 0;
            d.Location = DragonLocation.Zone("origin", "origin_meadow");
            // 105 s đến Juvenile (35 % của 5 phút); chơi xong trận sau 10 phút.
            clock.Set(clock.NowMs() + 10 * 60 * 1000);
            GameState grown = CommandDispatcher.Dispatch(s, Online(), clock).State;
            ClaimBattleCommand claim = Claim(grown, "meadow_1", new[] { "d0" });
            DispatchResult r = CommandDispatcher.Dispatch(s, new ClaimBattleCommand(Rid(), claim.StageId, claim.DragonUids, claim.Seed, claim.Choices), clock);
            Assert.That(r.Ok, Is.True, r.Error?.ToString());
        }

        [Test]
        public void Validator_rejects_corrupt_battle_progress()
        {
            (GameState s, _) = Team("emberling");
            s.BattleProgress.Stars["nowhere"] = 2;
            s.BattleProgress.Wins = 1;
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("battle.stars: invalid"));
            s.BattleProgress.Stars.Clear();
            s.BattleProgress.Stars["meadow_1"] = 4;
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("battle.stars: invalid"));
            s.BattleProgress.Stars["meadow_1"] = 2;
            s.BattleProgress.ReplayRewards = 6;
            s.BattleProgress.ReplayDay = "2026-11-24";
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("battle.replayRewards: invalid"));
            s.BattleProgress.ReplayRewards = 1;
            s.BattleProgress.Wins = 0;
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("battle.wins: invalid"));
            s.BattleProgress = null;
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("battle: not an object"));
        }
    }
}
