using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.Battle;
using Dravio.Domain.Biology;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;
using static Dravio.Domain.Tests.Support.Fixtures;

namespace Dravio.Domain.Tests
{
    /// <summary>Cozy extras (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): rồng Ánh Sắc, đồ trang trí tự do, phiên tập trung của Zen Mode.</summary>
    public sealed class CozyExtrasTests
    {
        static string UidRolling(string saveId, System.Func<int, bool> want)
        {
            for (int i = 0; i < 100000; i++) { string uid = "drg-test-" + i; if (want(RadiantRules.RollValue(saveId, uid))) return uid; }
            throw new System.InvalidOperationException("no uid");
        }

        static DragonState Hatch(GameState s, string uid, DragonOrigin origin, params string[] parents)
        {
            DragonState d = Adult(uid, "emberling", x => { x.Origin = origin; x.ParentIds = parents.Length == 0 ? null : parents; });
            s.Dragons.Add(d);
            var events = new List<DomainEvent> { new DragonHatched(uid, d.SpeciesId, d.Mutation, d.Location, false) };
            PlayerProgression.AfterCommand(s, events, 0);
            return d;
        }

        [Test]
        public void RadiantRoll_IsDeterministicAndAppliesHarvestBonusOnly()
        {
            var (s, _) = NewGame();
            // Cùng save + uid luôn cho cùng giá trị; khác uid thì phân bố đều trên 0..999.
            Assert.That(RadiantRules.RollValue(s.SaveId, "drg-a"), Is.EqualTo(RadiantRules.RollValue(s.SaveId, "drg-a")));
            int hits = Enumerable.Range(0, 20000).Count(i => RadiantRules.Roll(s.SaveId, "u" + i, RadiantRules.BasePermille));
            Assert.That(hits, Is.InRange(480, 720), "≈3% của 20000");

            // Nở một rồng có giá trị tung < 30: thành Ánh Sắc; giá trị 30..49 thì không (không có bố mẹ được quý).
            string lucky = UidRolling(s.SaveId, v => v < 30);
            string near = UidRolling(s.SaveId, v => v >= 30 && v < 50);
            Hatch(s, lucky, DragonOrigin.Pack);
            Hatch(s, near, DragonOrigin.Pack);
            Assert.That(RadiantRules.IsRadiant(s, lucky), Is.True);
            Assert.That(RadiantRules.IsRadiant(s, near), Is.False);

            // Lai từ bố/mẹ Bond ≥ 80: +2% → 5%, giá trị 30..49 nay trúng.
            var (s2, _) = NewGame();
            DragonState parent = Adult("drg-parent", "emberling", x => x.Bond = 80);
            s2.Dragons.Add(parent);
            DragonState child = Adult(near, "emberling", x => { x.Origin = DragonOrigin.Breed; x.ParentIds = new[] { "drg-parent", null }; });
            Assert.That(RadiantRules.ChancePermille(s2, child), Is.EqualTo(50));
            parent.Bond = 0;
            s2.PlayerProgress.Dragons["drg-parent"] = new DragonLevelState { Level = DragonLevels.ElderLevel };
            Assert.That(RadiantRules.ChancePermille(s2, child), Is.EqualTo(50), "Elder Lv 20+ cũng tính");
            // Phước Lành Tinh Tú: rồng huyền thoại (dòng Sky_Astral) đã mở ô nội tại.
            s2.Dragons.Add(Adult("drg-astral", "celestia"));
            s2.PlayerProgress.Dragons["drg-astral"] = new DragonLevelState { Level = DragonSkillCatalog.UnlockLevel(DragonSkillSlot.SanctuaryPassive) };
            child.ParentIds = new[] { "drg-parent", "drg-astral" };
            Assert.That(RadiantRules.ChancePermille(s2, child), Is.EqualTo(70));

            // Trứng hướng dẫn không tung.
            var (s3, _) = NewGame();
            DragonState t = Adult(lucky, "emberling");
            s3.Dragons.Add(t);
            PlayerProgression.AfterCommand(s3, new List<DomainEvent> { new DragonHatched(lucky, t.SpeciesId, t.Mutation, t.Location, true) }, 0);
            Assert.That(RadiantRules.IsRadiant(s3, lucky), Is.False);

            // +10% HARVEST, HP/ATK/DEF/SPD và chỉ số trận giữ nguyên.
            DragonState d = s.FindDragon(near);
            s.PlayerProgress.Dragons[near] = new DragonLevelState { Level = 12 };
            DragonStatsSnapshot plain = DragonStatRules.Compute(s, d);
            BattleStats plainBattle = BattleStatRules.Compute(s, d);
            s.PlayerProgress.Radiant.Add(near);
            s.PlayerProgress.Radiant.Sort(System.StringComparer.Ordinal);
            DragonStatsSnapshot shiny = DragonStatRules.Compute(s, d);
            Assert.That(shiny.HarvestPerCycle, Is.EqualTo(plain.HarvestPerCycle * 110 / 100));
            Assert.That(shiny.HarvestPerCycle, Is.GreaterThan(plain.HarvestPerCycle));
            Assert.That((shiny.MaxHp, shiny.Attack, shiny.Defense, shiny.Speed), Is.EqualTo((plain.MaxHp, plain.Attack, plain.Defense, plain.Speed)));
            Assert.That(BattleStatRules.Compute(s, d), Is.EqualTo(plainBattle));

            // Rồng rời save thì mục Ánh Sắc cũng bỏ.
            s.Dragons.Remove(d);
            PlayerProgression.AfterCommand(s, new List<DomainEvent>(), 0);
            Assert.That(s.PlayerProgress.Radiant, Does.Not.Contain(near));
        }

        [Test]
        public void IslandProps_SnapToGridRotateBy45AndUnlockByProgress()
        {
            var (s, clock) = NewGame();
            s = Ok(s, new PlaceIslandPropCommand(Rid(), "DEC_StoneLantern", 1500, 0, -2000, 45), clock).State;
            Assert.That(s.PlayerProgress.IslandProps.Single(), Is.EqualTo(new IslandPropPlacement("DEC_StoneLantern", 1500, 0, -2000, 45)));
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_WoodSignpost", 1500, 0, -2000, 0), clock, DomainErrorCode.IslandPropCellTaken);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_WoodSignpost", 1250, 0, 0, 0), clock, DomainErrorCode.IslandPropBadPosition);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_WoodSignpost", 0, 0, 0, 30), clock, DomainErrorCode.IslandPropBadPosition);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_Nope", 0, 0, 0, 0), clock, DomainErrorCode.UnknownIslandProp);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_FlowerSwing", 0, 0, 0, 0), clock, DomainErrorCode.IslandPropLocked);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_CozyBench", 0, 0, 0, 0), clock, DomainErrorCode.IslandPropLocked);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_SakuraBush", 0, 0, 0, 0), clock, DomainErrorCode.IslandPropLocked);
            Fail(s, new PlaceIslandPropCommand(Rid(), "DEC_SkyWindChime", 0, 0, 0, 0), clock, DomainErrorCode.IslandPropLocked);

            s.PlayerProgress.AchievementStars["STAR_EGG_KEEPER"] = 1;
            s.PlayerProgress.ResearchDone.Add("R_ANCIENT_STREAM");
            s = Ok(s, new PlaceIslandPropCommand(Rid(), "DEC_FlowerSwing", 0, 0, 500, 315), clock).State;
            s = Ok(s, new PlaceIslandPropCommand(Rid(), "DEC_SakuraBush", -500, 0, 500, 90), clock).State;
            Assert.That(s.PlayerProgress.IslandProps.Select(p => p.PropId), Is.EqualTo(new[] { "DEC_StoneLantern", "DEC_FlowerSwing", "DEC_SakuraBush" }));

            DispatchResult r = Ok(s, new RemoveIslandPropCommand(Rid(), 0), clock);
            Assert.That(r.Events.OfType<IslandPropRemoved>().Single().PropId, Is.EqualTo("DEC_StoneLantern"));
            Fail(r.State, new RemoveIslandPropCommand(Rid(), 5), clock, DomainErrorCode.IslandPropMissing);
            Assert.That(IslandPropCatalog.All.Count, Is.EqualTo(8));
        }

        [Test]
        public void FocusSession_GivesFoodBasketAfter25Minutes_AndLeavingEarlyCostsNothing()
        {
            var (s, clock) = NewGame();
            long food0 = s.PlayerProgress.Food;
            s = Ok(s, new StartFocusSessionCommand(Rid()), clock).State;
            Fail(s, new StartFocusSessionCommand(Rid()), clock, DomainErrorCode.FocusRunning);
            clock.Advance(FocusRules.SessionMs - 1000);
            Fail(s, new ClaimFocusSessionCommand(Rid()), clock, DomainErrorCode.FocusNotFinished);
            // Thoát sớm: không mất gì.
            DispatchResult left = Ok(s, new CancelFocusSessionCommand(Rid()), clock);
            Assert.That((left.State.PlayerProgress.Food, FocusRules.IsRunning(left.State)), Is.EqualTo((food0, false)));
            Fail(left.State, new ClaimFocusSessionCommand(Rid()), clock, DomainErrorCode.FocusNotRunning);

            s = Ok(left.State, new StartFocusSessionCommand(Rid()), clock).State;
            clock.Advance(FocusRules.SessionMs);
            DispatchResult done = Ok(s, new ClaimFocusSessionCommand(Rid()), clock);
            var e = done.Events.OfType<FocusSessionCompleted>().Single();
            Assert.That((e.Food, e.FoodTotal, done.State.PlayerProgress.Food), Is.EqualTo((30L, food0 + 30, food0 + 30)));
            Assert.That(FocusRules.RewardsLeftToday(done.State, clock.NowMs()), Is.EqualTo(FocusRules.DailyRewardCap - 1));

            // Sau 8 giỏ trong ngày: phiên vẫn hoàn thành nhưng không thêm thức ăn.
            s = done.State;
            s.PlayerProgress.Focus.RewardedToday = FocusRules.DailyRewardCap;
            s = Ok(s, new StartFocusSessionCommand(Rid()), clock).State;
            clock.Advance(FocusRules.SessionMs);
            DispatchResult capped = Ok(s, new ClaimFocusSessionCommand(Rid()), clock);
            Assert.That((capped.Events.OfType<FocusSessionCompleted>().Single().Food, capped.State.PlayerProgress.Food), Is.EqualTo((0L, food0 + 30)));
            Assert.That(capped.State.PlayerProgress.Focus.Completed, Is.EqualTo(2));
        }

        [Test]
        public void VeilGate_IsRememberedOnce()
        {
            var (s, clock) = NewGame();
            Fail(s, new ClearVeilGateCommand(Rid(), "not_a_gate"), clock, DomainErrorCode.InvalidCommand);
            var r = Ok(s, new ClearVeilGateCommand(Rid(), "gate_Act2A_CoastalMangrove"), clock);
            Assert.That(r.Events.OfType<VeilGateCleared>().Single().GateId, Is.EqualTo("gate_Act2A_CoastalMangrove"));
            Assert.That(VeilGateRules.IsCleared(r.State, "gate_Act2A_CoastalMangrove"), Is.True);
            Fail(r.State, new ClearVeilGateCommand(Rid(), "gate_Act2A_CoastalMangrove"), clock, DomainErrorCode.VeilGateCleared);
            r = Ok(r.State, new ClearVeilGateCommand(Rid(), "gate_Act3_AbyssCrystal"), clock);
            Assert.That(r.State.PlayerProgress.ClearedVeils, Is.EqualTo(new[] { "gate_Act2A_CoastalMangrove", "gate_Act3_AbyssCrystal" }));
        }
    }
}
