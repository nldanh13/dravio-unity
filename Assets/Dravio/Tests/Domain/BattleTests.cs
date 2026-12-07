using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.Battle;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;
using Dravio.Domain.World;
using NUnit.Framework;
using static Dravio.Domain.Tests.Support.Fixtures;

namespace Dravio.Domain.Tests
{
    /// <summary>
    /// U7.1 thi đấu giao hữu theo lượt + U7.2 kỹ năng rồng (DRAVIO_DRAGON_SKILLS_SPEC): ô kỹ năng theo cấp, công thức số nguyên, 6 hiệu ứng,
    /// bậc kỹ năng, thừa kế Ô 2 khi lai, nội tại đảo, AI, chiến dịch, lệnh claimBattle và cân bằng.
    /// </summary>
    public sealed class BattleTests
    {
        private const long G = 1_000_000;

        /// <summary>Rồng người chơi ở cấp <paramref name="level"/> (U8.2: chỉ số trận theo cấp rồng 1–30).</summary>
        private static BattleUnitSpec Spec(string species, int level = 10, Personality p = Personality.Calm, MutationType m = MutationType.Normal,
            DragonSkillState skills = null) =>
            new BattleUnitSpec(species, "u-" + species, BattleStatRules.Compute(SpeciesCatalog.Get(species), level, m, p), level, skills);

        /// <summary>Cấp mặc định của đội thử nghiệm: đủ ra sân và đủ mở Ô 3.</summary>
        private const int TeamLevel = 10;

        /// <summary>Rồng thử nghiệm với chỉ số tự đặt (để tính tay công thức).</summary>
        private static BattleUnitSpec Raw(string species, int hp, int atk, int def, int spd, int level = 10, DragonSkillState skills = null) =>
            new BattleUnitSpec(species, null, new BattleStats(hp, atk, def, spd), level, skills);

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
            for (int i = 0; i < species.Length; i++)
            {
                s.Dragons.Add(Adult("d" + i, species[i]));
                s.PlayerProgress.Dragons["d" + i] = new Dravio.Domain.Progression.DragonLevelState { Level = TeamLevel };
            }
            // Player Lv 4 cho trần cấp rồng 10.
            s.PlayerProgress.TotalXp = Dravio.Domain.Progression.PlayerLevels.TotalXpForLevel(4);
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

        /// <summary>Đưa trận tới lượt rồng của người chơi ở ô <paramref name="slot"/>, các rồng khác đánh thường vào ô địch đầu tiên còn đứng.</summary>
        private static void PlayUntil(BattleSession s, int slot)
        {
            while (!s.IsOver && s.Active.Slot != slot)
                s.Submit(new BattleChoice(s.Active.Spec.Skills[0].SkillId, s.EnemyTeam.First(e => e.IsStanding).Slot));
        }

        // ---------------- v22 multi-element pilot ----------------

        [Test]
        public void AffinitiesAreUniqueAndNeverExceedFour()
        {
            var celestial=SpeciesCatalog.Get("celestia");
            var extra=new DragonSkillState{InheritedElemental="crystal_shield"};
            Assert.That(BattleElements.Affinities(celestial,extra),Is.EqualTo(new[]{ElementType.Fire,ElementType.Sky,ElementType.Astral,ElementType.Water}));
            Assert.That(BattleElements.Of(celestial),Is.EqualTo(new[]{ElementType.Fire,ElementType.Sky,ElementType.Astral}));
            Assert.That(BattleElements.Affinities(celestial,new DragonSkillState{InheritedElemental="gentle_breeze"}).Count,Is.EqualTo(3));
            Assert.That(BattleElements.Affinities(celestial,new DragonSkillState{InheritedElemental="jade_wave"}).Count,Is.EqualTo(3),"only the inherited elemental slot contributes");
            foreach(var species in SpeciesCatalog.All)
                foreach(var element in new[]{ElementType.Fire,ElementType.Water,ElementType.Nature,ElementType.Sky,ElementType.Astral})
                {
                    var affinities=BattleElements.Affinities(species,new DragonSkillState{InheritedElemental=DragonSkillCatalog.Of(element,DragonSkillSlot.Elemental).SkillId});
                    Assert.That(affinities.Count,Is.InRange(1,4));
                    Assert.That(affinities.Distinct().Count(),Is.EqualTo(affinities.Count));
                }
        }

        [Test]
        public void CelestialCrossCanTransmitFourthAffinityWithExistingInheritanceRoll()
        {
            (GameState s,_)=Team("solaris","aurorawing");
            Assert.That(Dravio.Domain.Breeding.BreedingRules.CandidateSpecies(
                SpeciesCatalog.Get("solaris"),SpeciesCatalog.Get("aurorawing")).Any(x=>x.Id=="celestia"),Is.True);
            var ids=new[]{"d0","d1"};
            var rolls=Enumerable.Range(0,400).Select(i=>SkillInheritance.Roll(s,"four-affinity-"+i,"celestia",ids)).ToArray();
            var again=Enumerable.Range(0,400).Select(i=>SkillInheritance.Roll(s,"four-affinity-"+i,"celestia",ids)).ToArray();
            Assert.That(rolls.Select(x=>x?.skill.SkillId),Is.EqualTo(again.Select(x=>x?.skill.SkillId)));
            var inherited=rolls.Where(x=>x.HasValue).ToArray();
            Assert.That(inherited.Length,Is.InRange(100,180));
            Assert.That(inherited.All(x=>x.Value.skill.SkillId=="crystal_shield"&&x.Value.fromParent=="d1"),Is.True);
        }

        [Test]
        public void FourAffinitiesGiveFourBasicAttacksOnlyWhenOptedIn()
        {
            var team=new[]{Raw("celestia",500,500,0,200,skills:new DragonSkillState{InheritedElemental="crystal_shield"})};
            var foes=new[]{Raw("sprout",20,1,0,1,level:1)};
            var classic=new BattleSession(team,foes,77,BattleAiLevel.Rookie);
            var multi=new BattleSession(team,foes,77,BattleAiLevel.Rookie,multiElement:true);
            Assert.That(classic.IsLegal(new BattleChoice("jade_wave",0)),Is.False);
            Assert.That(multi.Active.Spec.Skills.Where(k=>k.Slot==DragonSkillSlot.Basic).Select(k=>k.Definition.Element).Distinct().Count(),Is.EqualTo(4));
            Assert.That(multi.Active.Spec.Elements,Is.EqualTo(classic.Active.Spec.Elements),"inherited attack is not a defensive element");
            Assert.That(multi.IsLegal(new BattleChoice("crystal_shield",0)),Is.True,"original inherited skill remains usable");
            multi.Submit(new BattleChoice("jade_wave",0));
            Assert.That(multi.Outcome,Is.EqualTo(BattleOutcome.PlayerWon));
            var replay=BattleSession.Replay(team,foes,77,BattleAiLevel.Rookie,multi.PlayerChoices,out var why,multiElement:true);
            Assert.That(why,Is.Null);
            Assert.That(replay.Outcome,Is.EqualTo(multi.Outcome));
            Assert.That(BattleSession.Replay(team,foes,77,BattleAiLevel.Rookie,multi.PlayerChoices,out why),Is.Null);
            Assert.That(why,Does.StartWith("illegal-choice"));
        }

        // ---------------- v22 tactical pilot ----------------

        [Test]
        public void Battle3v3_FrontlineReducesIncomingDamageBy15Percent()
        {
            var me=Raw("emberling",5000,100,0,300);
            var enemies=new[]{Raw("sprout",5000,1,0,1,level:1),Raw("sprout",5000,1,0,1,level:1)};
            var s=new BattleSession(new[]{me},enemies,7,BattleAiLevel.Rookie,tactical:true);
            var skill=me.Skills[1];
            int back=BattleSession.ExpectedDamage(s.Active,skill,s.EnemyTeam[1]);
            Assert.That(BattleSession.ExpectedDamage(s.Active,skill,s.EnemyTeam[0]),Is.EqualTo(back*85/100));
            Assert.That(s.EnemyTeam[0].Row,Is.EqualTo(BattleRow.Frontline));
            var classic=new BattleSession(new[]{me},enemies,7,BattleAiLevel.Rookie);
            Assert.That(BattleSession.ExpectedDamage(classic.Active,skill,classic.EnemyTeam[0]),Is.EqualTo(back));
        }

        [Test]
        public void TacticalPromotionChoosesHighestStaminaAndKeepsReplaySlots()
        {
            var s=new BattleSession(new[]{Raw("emberling",5000,300,0,300)},new[]{
                Raw("sprout",1,1,0,1,level:1),Raw("sprout",300,1,0,1,level:1),Raw("sprout",600,1,0,1,level:1)},11,BattleAiLevel.Rookie,tactical:true);
            s.Submit(new BattleChoice("ember_breath",0));
            Assert.That(s.EnemyTeam[0].IsStanding,Is.False);
            Assert.That(s.EnemyTeam[2].Row,Is.EqualTo(BattleRow.Frontline));
            Assert.That(s.EnemyTeam[2].Slot,Is.EqualTo(2));
            Assert.That(s.Log.Count(e=>e.SkillId=="promote"),Is.EqualTo(1));
        }

        [Test]
        public void ElementalCombo_BurnPlusWind_SpreadsBurnAndDealsBonusDamage()
        {
            var team=new[]{Raw("emberling",5000,100,0,300),Raw("zephyr",5000,100,0,200)};
            var foes=new[]{Raw("sprout",5000,1,0,1,level:1),Raw("sprout",5000,1,0,1,level:1)};
            var s=new BattleSession(team,foes,9,BattleAiLevel.Rookie,tactical:true);
            s.Submit(new BattleChoice("ember_breath",0));
            int direct=BattleSession.ExpectedDamage(s.Active,team[1].Skills[2],s.EnemyTeam[0]);
            s.Submit(new BattleChoice("petal_storm"));
            var log=s.Log.Single(e=>e.SkillId=="petal_storm");
            Assert.That(log.Hits.Single(h=>h.Side==BattleSide.Enemy&&h.Slot==0).Combo,Is.EqualTo("firestorm"));
            Assert.That(log.Hits.Single(h=>h.Side==BattleSide.Enemy&&h.Slot==0).Damage,Is.EqualTo(direct+25*85/100));
            Assert.That(s.EnemyTeam[1].Has(StatusEffectType.WarmBurn),Is.True);
            Assert.That(log.Hits.Count(h=>h.Combo=="firestorm"),Is.EqualTo(1),"spread cannot chain inside the same action");
        }

        [Test]
        public void TacticalSteamConsumesWaterUndertowAndAddsDamage()
        {
            var team=new[]{Raw("droplet",5000,100,0,300),Raw("emberling",5000,100,0,200),Raw("zephyr",5000,100,0,100)};
            var s=new BattleSession(team,new[]{Raw("sprout",5000,100,0,1,level:1)},15,BattleAiLevel.Rookie,tactical:true);
            s.Submit(new BattleChoice("glow_tide"));
            int direct=BattleSession.ExpectedDamage(s.Active,team[1].Skills[1],s.EnemyTeam[0]);
            s.Submit(new BattleChoice("ember_breath",0));
            var h=s.Log.Single(e=>e.SkillId=="ember_breath").Hits.Single();
            Assert.That(h.Combo,Is.EqualTo("steam"));
            Assert.That(h.Damage,Is.EqualTo(direct+20*85/100));
            Assert.That(s.EnemyTeam[0].Has(StatusEffectType.Undertow),Is.False);
            Assert.That(s.EnemyTeam[0].Attack,Is.EqualTo(80));
            s.Submit(new BattleChoice("wing_flap",0));
            Assert.That(s.EnemyTeam[0].Attack,Is.EqualTo(100),"one target turn");
        }

        [Test]
        public void ElementalBreak_HittingBothWeaknesses_StunsEnemyAndAdds35PercentDamage()
        {
            var team=new[]{Raw("droplet",5000,100,0,200),Raw("celestia",5000,100,0,150),Raw("emberling",5000,100,0,100)};
            var foes=new[]{Raw("emberling",5000,100,0,300)};
            var s=new BattleSession(team,foes,21,BattleAiLevel.Master,tactical:true,boss:true);
            var boss=s.EnemyTeam[0];
            Assert.That(boss.Charging.HasValue,Is.True);
            Assert.That(boss.Weaknesses,Is.EqualTo(new[]{ElementType.Water,ElementType.Astral}));
            s.Submit(new BattleChoice("jade_wave",0));
            Assert.That(boss.Charging.HasValue,Is.True);
            s.Submit(new BattleChoice("meteor_ray",0));
            Assert.That(boss.Broken,Is.True);
            Assert.That(boss.Charging.HasValue,Is.False);
            Assert.That(BattleSession.TacticalDamage(boss,100),Is.EqualTo(135*85/100));
            Assert.That(s.Log.SelectMany(e=>e.Hits).Count(h=>h.BrokeCharge),Is.EqualTo(1));
            s.Submit(new BattleChoice("ember_spark",0));
            Assert.That(s.Log.Count(e=>e.SkillId=="break_skip"),Is.EqualTo(1));
            Assert.That(boss.Broken,Is.False);
        }

        [Test]
        public void TacticalReplayUsesSameRulesAndChoices()
        {
            var team=new[]{Raw("emberling",500,100,30,200),Raw("zephyr",500,100,30,150)};
            var enemies=new[]{Raw("sprout",600,10,20,100,level:1),Raw("droplet",300,10,20,50,level:1)};
            var live=AutoPlay(new BattleSession(team,enemies,44,BattleAiLevel.Master,tactical:true,boss:true));
            var replay=BattleSession.Replay(team,enemies,44,BattleAiLevel.Master,live.PlayerChoices,out var error,tactical:true,boss:true);
            Assert.That(error,Is.Null);
            Assert.That(replay.Outcome,Is.EqualTo(live.Outcome));
            Assert.That(replay.Log.Select(e=>e.SkillId),Is.EqualTo(live.Log.Select(e=>e.SkillId)));
            Assert.That(replay.Log.SelectMany(e=>e.Hits).Select(h=>(h.Damage,h.Combo,h.BrokeCharge)),
                Is.EqualTo(live.Log.SelectMany(e=>e.Hits).Select(h=>(h.Damage,h.Combo,h.BrokeCharge))));
        }

        // ---------------- Khắc hệ ----------------

        [Test]
        public void Element_cycle_is_fire_nature_over_sky_over_water_over_fire_nature_with_astral_at_110()
        {
            ElementType Fi = ElementType.Fire, Na = ElementType.Nature, Sk = ElementType.Sky, Wa = ElementType.Water, As = ElementType.Astral;
            Assert.That(new[] { ElementChart.PercentVs(Fi, Sk), ElementChart.PercentVs(Na, Sk), ElementChart.PercentVs(Sk, Wa), ElementChart.PercentVs(Wa, Fi), ElementChart.PercentVs(Wa, Na) },
                Is.EqualTo(new[] { 120, 120, 120, 120, 120 }));
            Assert.That(new[] { ElementChart.PercentVs(Sk, Fi), ElementChart.PercentVs(Wa, Sk), ElementChart.PercentVs(Fi, Wa) }, Is.EqualTo(new[] { 85, 85, 85 }));
            Assert.That(new[] { ElementChart.PercentVs(Fi, Na), ElementChart.PercentVs(Fi, Fi), ElementChart.PercentVs(Sk, Sk) }, Is.EqualTo(new[] { 100, 100, 100 }), "cùng nhóm Đồng Cỏ/Lửa trung tính");
            // Tinh Tú: gây 110 % lên mọi hệ, nhận 110 % từ mọi hệ.
            foreach (ElementType d in new[] { Fi, Na, Sk, Wa }) Assert.That(ElementChart.Apply(1000, As, new[] { d }), Is.EqualTo(1100), "Astral → " + d);
            Assert.That(ElementChart.Apply(1000, Wa, new[] { Fi, Sk, As }), Is.EqualTo(1000 * 120 / 100 * 85 / 100 * 110 / 100), "Celestia Lửa/Trời/Tinh Tú bị đòn Nước");
            Assert.That(ElementChart.Apply(1000, As, new[] { As }), Is.EqualTo(1210));
            // Hai hệ: nhân lần lượt, chia nguyên mỗi lần: 1000 × 120 / 100 × 85 / 100 = 1020.
            Assert.That(ElementChart.Apply(1000, Wa, new[] { Fi, Sk }), Is.EqualTo(1020));
            Assert.That(ElementChart.Effectiveness(Wa, new[] { Fi, Sk }), Is.EqualTo(1));
            Assert.That(BattleElements.Of(SpeciesCatalog.Get("celestia")), Is.EqualTo(new[] { Fi, Sk, As }));
            Assert.That(SpeciesCatalog.Get("celestia").Elements, Is.EqualTo(new[] { Fi, Sk }), "hệ gốc (luật lai) không đổi");
            Assert.That(SpeciesCatalog.All.All(sp => !sp.Elements.Contains(As)), Is.True);
        }

        // ---------------- Chỉ số ----------------

        [Test]
        public void Stats_come_from_dragon_level_rarity_mutation_and_personality()
        {
            // Emberling Lv 10 (Common, dòng Emberling_Red): HP 120+9×14, ATK 26+9×4, DEF 16+9×2 (Calm +5 %), SPD 18+9×2.
            BattleStats lv10 = Spec("emberling").Stats;
            Assert.That(lv10, Is.EqualTo(new BattleStats(246, 62, 35, 36)));
            DragonStatsSnapshot six = DragonStatRules.Compute(SpeciesCatalog.Get("emberling"), 10, 0, 0);
            Assert.That((lv10.Stamina, lv10.Attack, lv10.Speed), Is.EqualTo((six.MaxHp, six.Attack, six.Speed)), "sức bền = HP của 6 chỉ số");
            Assert.That(Spec("emberling", 5).Stats.Stamina, Is.EqualTo(120 + 4 * 14));
            Assert.That(Spec("emberling", 20).Stats.Attack, Is.GreaterThan(lv10.Attack));
            // Độ hiếm nhân phần tăng theo cấp: Legendary > Epic > Rare > Common ở cùng cấp và dòng.
            Assert.That(Spec("leviathan").Stats.Stamina, Is.GreaterThan(Spec("mossback").Stats.Stamina), "cùng dòng Nước: Epic > Rare");
            Assert.That(Spec("mossback").Stats.Stamina, Is.GreaterThan(Spec("droplet").Stats.Stamina), "Rare > Common");
            Assert.That(Spec("gaia").Stats.Attack, Is.GreaterThan(Spec("leviathan").Stats.Attack), "Huyền thoại dùng dòng Tinh Tú (công cao)");
            Assert.That(Spec("emberling", m: MutationType.Prismatic).Stats.Attack, Is.EqualTo(62 * 112 / 100));
            Assert.That(Spec("emberling", m: MutationType.Golden).Stats.Attack, Is.EqualTo(62 * 108 / 100));
            Assert.That(Spec("emberling", p: Personality.Playful).Stats.Speed, Is.EqualTo(36 * 105 / 100));
            Assert.Throws<DomainInvariantException>(() => Spec("emberling", BattleStatRules.MinLevel - 1));
        }

        // ---------------- Spec §5.3 bộ 5 test bắt buộc ----------------

        [Test]
        public void SkillUnlock_MatchesDragonLevelThresholds()
        {
            DragonSpecies ember = SpeciesCatalog.Get("emberling");
            int Open(int level) => DragonSkillCatalog.Loadout(ember, level, null).Count(x => x.HasValue);
            Assert.That(new[] { Open(1), Open(4), Open(5), Open(9), Open(10), Open(14), Open(15), Open(30) }, Is.EqualTo(new[] { 1, 1, 2, 2, 3, 3, 4, 4 }));
            Assert.That(DragonSkillCatalog.Loadout(ember, 15, null).Select(x => x.Value.SkillId), Is.EqualTo(new[] { "ember_spark", "ember_breath", "flame_dance", "nest_warmth" }));
            // Trong trận chỉ có 3 ô chủ động; Ô 4 là nội tại đảo.
            Assert.That(Spec("emberling", level: 15).Skills.Select(k => k.SkillId), Is.EqualTo(new[] { "ember_spark", "ember_breath", "flame_dance" }));
            Assert.That(Spec("emberling", 5).Skills.Count, Is.EqualTo(2), "Lv 5: Ô 1 + Ô 2");
            (GameState s, _) = Team("emberling");
            s.PlayerProgress.Dragons["d0"].Level = 7;
            Assert.That(BattleLevels.LevelOf(s, s.Dragons[0]), Is.EqualTo(7), "cấp trận = cấp rồng U8.1");
        }

        [Test]
        public void SkillCooldown_LocksAndDecaysDeterministically()
        {
            // crystal_shield CD 3: khóa đúng 3 lượt kế tiếp, dùng lại ở lượt thứ 4.
            var s = new BattleSession(new[] { Spec("droplet") }, new[] { Raw("gaia", 9999, 1, 999, 1, level: 1) }, 5, BattleAiLevel.Rookie);
            Assert.That(s.IsLegal(new BattleChoice("crystal_shield", 0)), Is.True);
            s.Submit(new BattleChoice("crystal_shield", 0));
            for (int turn = 1; turn <= 3; turn++)
            {
                Assert.That(s.IsLegal(new BattleChoice("crystal_shield", 0)), Is.False, "lượt kế tiếp thứ " + turn);
                s.Submit(new BattleChoice("jade_wave", 0));
            }
            Assert.That(s.IsLegal(new BattleChoice("crystal_shield", 0)), Is.True, "lượt thứ 4");
        }

        [Test]
        public void SkillRankAndAffinity_IntegerDamageIsExact()
        {
            // Raw = 157 × 150 / 100 × 148 / 100 = 235 × 148 / 100 = 347; hệ Lửa vs Trời 120 % → 416; Thủ 63 → 416 × 100 / 163 = 255.
            var rank5 = new DragonSkillState { Ranks = new[] { 1, 5, 1, 1 } };
            BattleUnitSpec me = Raw("emberling", 500, 157, 50, 200, skills: rank5);
            BattleUnitSpec foe = Raw("zephyr", 5000, 1, 63, 1, level: 1);
            Assert.That(me.Skills[1].RankMultPercent, Is.EqualTo(148));
            var s = new BattleSession(new[] { me }, new[] { foe }, 1, BattleAiLevel.Rookie);
            Assert.That(BattleSession.ExpectedDamage(s.PlayerTeam[0], me.Skills[1], s.EnemyTeam[0]), Is.EqualTo(255));
            s.Submit(new BattleChoice("ember_breath", 0));
            Assert.That(s.Log.First(e => e.SkillId == "ember_breath").Hits.Single().Damage, Is.EqualTo(255), "Ô 2 không dao động");
            Assert.That(new[] { 1, 2, 3, 4, 5 }.Select(DragonSkillCatalog.RankMultPercent), Is.EqualTo(new[] { 100, 112, 124, 136, 148 }));
            Assert.That(new[] { 1, 2, 3, 4, 5 }.Select(DragonSkillCatalog.RankRequiredLevel), Is.EqualTo(new[] { 1, 8, 14, 20, 26 }));
            // Ô 1 dao động 95–105 %.
            BattleUnitSpec basic = Raw("emberling", 500, 200, 50, 200);
            for (uint seed = 1; seed <= 30; seed++)
            {
                var b = new BattleSession(new[] { basic }, new[] { Raw("emberling", 9999, 1, 100, 1, level: 1) }, seed, BattleAiLevel.Rookie);
                b.Submit(new BattleChoice("ember_spark", 0));
                int dmg = b.Log.First(e => e.SkillId == "ember_spark").Hits.Single().Damage;
                Assert.That(dmg, Is.InRange(95, 105));
            }
        }

        [Test]
        public void Breeding_InheritedElementalSkill_DeterministicWithSeed()
        {
            (GameState s, _) = Team("emberling", "droplet");
            var parents = new[] { "d0", "d1" };
            var first = Enumerable.Range(0, 400).Select(i => SkillInheritance.Roll(s, "egg-" + i, "emberling", parents)).ToList();
            var again = Enumerable.Range(0, 400).Select(i => SkillInheritance.Roll(s, "egg-" + i, "emberling", parents)).ToList();
            Assert.That(again.Select(r => r?.skill.SkillId), Is.EqualTo(first.Select(r => r?.skill.SkillId)));
            int hits = first.Count(r => r != null);
            Assert.That(hits, Is.InRange(400 * 30 / 100, 400 * 40 / 100), "≈35 %");
            Assert.That(first.Where(r => r != null).All(r => r.Value.skill.SkillId == "crystal_shield" && r.Value.fromParent == "d1"), Is.True, "chỉ Ô 2 khác hệ của mẹ Nước");
            // Gắn bó ≥ 80 → 50 %.
            s.Dragons[1].Bond = 80;
            int boosted = Enumerable.Range(0, 400).Count(i => SkillInheritance.Roll(s, "egg-" + i, "emberling", parents) != null);
            Assert.That(boosted, Is.InRange(400 * 45 / 100, 400 * 55 / 100));
            Assert.That(SkillInheritance.ChancePercent(s, s.Dragons), Is.EqualTo(50));
            // Cùng loài: không thừa kế.
            (GameState same, _) = Team("emberling", "emberling");
            Assert.That(Enumerable.Range(0, 50).All(i => SkillInheritance.Roll(same, "egg-" + i, "emberling", parents) == null), Is.True);
        }

        [Test]
        public void SanctuaryPassive_AppliesCorrectBonusByStage()
        {
            DragonSkillDefinition water = DragonSkillCatalog.Of(ElementType.Water, DragonSkillSlot.SanctuaryPassive);
            DragonSkillDefinition fire = DragonSkillCatalog.Of(ElementType.Fire, DragonSkillSlot.SanctuaryPassive);
            DragonSkillDefinition sky = DragonSkillCatalog.Of(ElementType.Astral, DragonSkillSlot.SanctuaryPassive);
            Assert.That((water.PassiveTarget, DragonSkillCatalog.PassiveBonusAt(water, 14), DragonSkillCatalog.PassiveBonusAt(water, 15), DragonSkillCatalog.PassiveBonusAt(water, 20)),
                Is.EqualTo(("harvest", 0, 15, 25)));
            Assert.That((fire.PassiveTarget, DragonSkillCatalog.PassiveBonusAt(fire, 15), DragonSkillCatalog.PassiveBonusAt(fire, 20)), Is.EqualTo(("nest-steps", 15, 25)));
            Assert.That((sky.PassiveTarget, DragonSkillCatalog.PassiveBonusAt(sky, 19), DragonSkillCatalog.PassiveBonusAt(sky, 26)), Is.EqualTo(("breeding-rare", 10, 18)));
            Assert.That(DragonSkillCatalog.PassiveBonusAt(DragonSkillCatalog.Get("ember_spark"), 30), Is.EqualTo(0), "không phải ô nội tại");
        }

        // ---------------- Bộ kỹ năng ----------------

        [Test]
        public void Each_element_has_one_skill_per_slot_and_dual_element_dragons_take_slot_two_from_their_second_element()
        {
            foreach (ElementType e in Enum.GetValues(typeof(ElementType)))
                foreach (DragonSkillSlot slot in Enum.GetValues(typeof(DragonSkillSlot)))
                    Assert.That(DragonSkillCatalog.All.Count(d => d.Element == e && d.Slot == slot), Is.EqualTo(1), e + "/" + slot);
            Assert.That(DragonSkillCatalog.All.Select(d => d.SkillId).Distinct().Count(), Is.EqualTo(20));
            Assert.That(DragonSkillCatalog.Loadout(SpeciesCatalog.Get("celestia"), 15, null).Select(x => x.Value.SkillId),
                Is.EqualTo(new[] { "meteor_ray", "astral_vortex", "star_rain", "astral_blessing" }), "loài thiên thể mang trọn bộ Tinh Tú");
            Assert.That(Spec("zephyr").Skills.Select(k => k.SkillId), Is.EqualTo(new[] { "wing_flap", "gentle_breeze", "petal_storm" }), "Trời (Gió) = Azure_Baby");
            Assert.That(Spec("steamdrake").Skills.Select(k => k.SkillId), Is.EqualTo(new[] { "ember_spark", "crystal_shield", "flame_dance" }), "Lửa/Nước");
            Assert.That(Spec("blossom").Skills.Select(k => k.SkillId), Is.EqualTo(new[] { "vine_lash", "gentle_breeze", "verdant_bloom" }), "Thiên nhiên/Trời");
            BattleUnitSpec inh = Spec("emberling", skills: new DragonSkillState { InheritedElemental = "crystal_shield" });
            Assert.That(inh.Skills[1].SkillId, Is.EqualTo("crystal_shield"));
            Assert.That(inh.Skills[1].IsInherited, Is.True);
            Assert.That(inh.Skills[0].IsInherited || inh.Skills[2].IsInherited, Is.False);
        }

        // ---------------- Lượt, hiệu ứng ----------------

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
            var s = new BattleSession(new[] { Spec("emberling") }, new[] { Spec("zephyr") }, 3, BattleAiLevel.Adept);
            Assert.That(s.Log.Count, Is.EqualTo(1));
            Assert.That(s.Log[0].ActorSide, Is.EqualTo(BattleSide.Enemy));
            Assert.That(s.PlayerTeam[0].Stamina, Is.LessThan(s.PlayerTeam[0].MaxStamina));
            Assert.That(s.AwaitingPlayer, Is.True);
        }

        [Test]
        public void Warm_burn_ticks_at_the_start_of_the_targets_turn_for_two_turns_and_stacks_to_two()
        {
            // Địch chậm, gần như không gây sát thương; ta nhanh.
            var s = new BattleSession(new[] { Raw("emberling", 500, 100, 50, 200) }, new[] { Raw("zephyr", 5000, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            BattleUnit foe = s.EnemyTeam[0];
            s.Submit(new BattleChoice("ember_breath", 0));
            // Đầu lượt địch: đốt 15 % × 100 Công = 15.
            BattleLogEntry tick = s.Log.First(e => e.IsStatusTick);
            Assert.That((tick.ActorSide, tick.SkillId, tick.Hits.Single().Damage), Is.EqualTo((BattleSide.Enemy, "warm_burn", 15)));
            Assert.That(foe.Find(StatusEffectType.WarmBurn).Remaining, Is.EqualTo(1));
            s.Submit(new BattleChoice("ember_spark", 0));
            Assert.That(s.Log.Count(e => e.IsStatusTick), Is.EqualTo(2));
            Assert.That(foe.Has(StatusEffectType.WarmBurn), Is.False, "hết sau 2 lượt của địch");
            // Cộng dồn tối đa 2 tầng.
            var t = new BattleSession(new[] { Raw("emberling", 500, 100, 50, 200) }, new[] { Raw("zephyr", 5000, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            t.Submit(new BattleChoice("ember_breath", 0));
            t.Submit(new BattleChoice("ember_spark", 0));
            t.Submit(new BattleChoice("ember_spark", 0));
            t.Submit(new BattleChoice("ember_breath", 0));
            Assert.That(t.EnemyTeam[0].Find(StatusEffectType.WarmBurn).Stacks, Is.EqualTo(1), "tầng cũ đã hết trước khi gắn lại");
            var u = new BattleSession(new[] { Raw("emberling", 500, 100, 50, 200), Raw("emberling", 500, 100, 50, 150) }, new[] { Raw("zephyr", 5000, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            u.Submit(new BattleChoice("ember_breath", 0));
            u.Submit(new BattleChoice("ember_breath", 0));
            Assert.That(u.EnemyTeam[0].Find(StatusEffectType.WarmBurn).Stacks, Is.EqualTo(2));
            int before = u.EnemyTeam[0].Stamina;
            Assert.That(u.Log.Last(e => e.IsStatusTick).Hits.Single().Damage, Is.EqualTo(30), "2 tầng × 15");
            Assert.That(before, Is.LessThan(5000));
        }

        [Test]
        public void Crystal_shield_absorbs_damage_and_is_only_replaced_by_a_bigger_shield()
        {
            var s = new BattleSession(new[] { Raw("droplet", 1000, 10, 0, 200), Raw("emberling", 400, 10, 0, 150) }, new[] { Raw("magma", 5000, 300, 0, 1) }, 1, BattleAiLevel.Adept);
            s.Submit(new BattleChoice("crystal_shield", 1));
            BattleUnit ember = s.PlayerTeam[1];
            Assert.That(ember.ShieldAmount, Is.EqualTo(350), "35 % sức bền tối đa của người tạo khiên (1000)");
            s.Submit(new BattleChoice("ember_spark", 0));
            BattleLogEntry enemyHit = s.Log.First(e => e.ActorSide == BattleSide.Enemy);
            BattleHit h = enemyHit.Hits.First(x => x.Side == BattleSide.Player);
            Assert.That(h.Absorbed + h.Damage, Is.GreaterThan(0));
            if (h.Slot == 1) Assert.That(h.Absorbed, Is.GreaterThan(0));
            // Khiên nhỏ hơn không thay khiên lớn.
            var t = new BattleSession(new[] { Raw("droplet", 1000, 10, 0, 200), Raw("droplet", 100, 10, 0, 150) }, new[] { Raw("magma", 5000, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            t.Submit(new BattleChoice("crystal_shield", 0));
            t.Submit(new BattleChoice("crystal_shield", 0));
            Assert.That(t.PlayerTeam[0].ShieldAmount, Is.EqualTo(350));
            Assert.That(t.Log.Last(e => e.SkillId == "crystal_shield").Hits.Single().StatusApplied, Is.Null);
        }

        [Test]
        public void Tailwind_ember_focus_and_undertow_change_speed_defense_and_attack()
        {
            var s = new BattleSession(new[] { Raw("zephyr", 1000, 100, 100, 100) }, new[] { Raw("droplet", 5000, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            s.Submit(new BattleChoice("petal_storm"));
            BattleUnit me = s.PlayerTeam[0];
            Assert.That((me.Speed, me.Defense), Is.EqualTo((125, 115)));
            var f = new BattleSession(new[] { Raw("emberling", 1000, 100, 100, 100) }, new[] { Raw("droplet", 5000, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            f.Submit(new BattleChoice("flame_dance"));
            Assert.That(f.PlayerTeam[0].Attack, Is.EqualTo(120));
            f.Submit(new BattleChoice("ember_spark", 0));
            Assert.That(f.PlayerTeam[0].Has(StatusEffectType.EmberFocus), Is.True, "tự gắn: còn hiệu lực ở lượt kế tiếp");
            f.Submit(new BattleChoice("ember_spark", 0));
            Assert.That(f.PlayerTeam[0].Has(StatusEffectType.EmberFocus), Is.False, "hết sau 2 lượt");
            var w = new BattleSession(new[] { Raw("droplet", 1000, 100, 100, 100) }, new[] { Raw("zephyr", 5000, 1, 0, 100, level: 1) }, 1, BattleAiLevel.Rookie);
            w.Submit(new BattleChoice("glow_tide"));
            Assert.That(w.EnemyTeam[0].Speed, Is.EqualTo(80));
        }

        [Test]
        public void Gentle_breeze_cleanses_the_latest_debuff_before_healing()
        {
            var s = new BattleSession(new[] { Raw("zephyr", 1000, 10, 100, 100) }, new[] { Raw("emberling", 5000, 300, 0, 200), Raw("droplet", 5000, 300, 0, 150) }, 4, BattleAiLevel.Adept);
            BattleUnit me = s.PlayerTeam[0];
            Assume.That(me.Has(StatusEffectType.WarmBurn) || me.Has(StatusEffectType.Undertow) || me.Stamina < me.MaxStamina, "địch đã đánh trúng");
            int before = me.Stamina;
            StatusEffectType? latest = me.Statuses.Where(x => StatusRules.IsDebuff(x.Type)).OrderBy(x => x.Sequence).LastOrDefault()?.Type;
            s.Submit(new BattleChoice("gentle_breeze", 0));
            BattleHit h = s.Log.Last(e => e.SkillId == "gentle_breeze").Hits.Single();
            Assert.That(h.Cleansed, Is.EqualTo(latest));
            Assert.That(h.Healed, Is.EqualTo(Math.Min(me.MaxStamina - before, 300)));
        }

        [Test]
        public void Astral_vortex_hits_harder_when_faster_and_star_rain_reduces_ally_cooldowns()
        {
            var fast = new BattleSession(new[] { Raw("celestia", 1000, 100, 0, 200) }, new[] { Raw("zephyr", 9999, 1, 0, 100, level: 1) }, 1, BattleAiLevel.Rookie);
            var slow = new BattleSession(new[] { Raw("celestia", 1000, 100, 0, 50) }, new[] { Raw("zephyr", 9999, 1, 0, 100, level: 1) }, 1, BattleAiLevel.Rookie);
            int f = BattleSession.ExpectedDamage(fast.PlayerTeam[0], fast.PlayerTeam[0].Spec.Skills[1], fast.EnemyTeam[0]);
            int sl = BattleSession.ExpectedDamage(slow.PlayerTeam[0], slow.PlayerTeam[0].Spec.Skills[1], slow.EnemyTeam[0]);
            Assert.That((f, sl), Is.EqualTo((217, 181)), "165 % × 120 % (nhanh hơn) × 110 % (Tinh Tú)");
            var s = new BattleSession(new[] { Raw("emberling", 1000, 100, 0, 200), Raw("celestia", 1000, 100, 0, 150) }, new[] { Raw("droplet", 9999, 1, 0, 1, level: 1) }, 1, BattleAiLevel.Rookie);
            s.Submit(new BattleChoice("ember_breath", 0));
            Assert.That(s.PlayerTeam[0].CooldownOf("ember_breath"), Is.EqualTo(2));
            s.Submit(new BattleChoice("star_rain"));
            Assert.That(s.PlayerTeam[0].CooldownOf("ember_breath"), Is.EqualTo(1));
        }

        [Test]
        public void Battle_times_out_as_a_loss_after_max_rounds()
        {
            var s = new BattleSession(new[] { Raw("droplet", 9999, 1, 999, 10, level: 1) }, new[] { Raw("droplet", 9999, 1, 999, 1, level: 1) }, 1, BattleAiLevel.Rookie, maxRounds: 2);
            while (!s.IsOver) s.Submit(new BattleChoice("jade_wave", 0));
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
            string Sig(BattleSession x) => string.Join("|", x.Log.Select(e => e.SkillId + ":" + string.Join(",", e.Hits.Select(h => h.Damage + "/" + h.Healed + "/" + h.Absorbed))));
            Assert.That(Sig(b), Is.EqualTo(Sig(a)));
            BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, a.PlayerChoices.Take(a.PlayerChoices.Count - 1).ToList(), out err);
            Assert.That(err, Is.EqualTo("incomplete"));
            BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, a.PlayerChoices.Concat(new[] { new BattleChoice("jade_wave", 0) }).ToList(), out err);
            Assert.That(err, Is.EqualTo("extra-choices"));
            BattleSession.Replay(team, st.OpponentSpecs(), 42, st.Ai, new[] { new BattleChoice("flame_dance") }, out err);
            Assert.That(err, Is.EqualTo("illegal-choice-0"));
        }

        [Test]
        public void Smarter_ai_levels_win_more_often()
        {
            BattleStageDef st = BattleCampaign.All[7];
            int Lv = BattleCampaign.OpponentLevel(st.Index);
            int Wins(BattleAiLevel level)
            {
                int w = 0;
                for (uint seed = 1; seed <= 20; seed++)
                    if (AutoPlay(new BattleSession(new[] { Spec("mossback", Lv), Spec("frostfin", Lv), Spec("magma", Lv) }, st.OpponentSpecs(), seed, st.Ai), seed, level).Outcome == BattleOutcome.PlayerWon) w++;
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
                Assert.That(stages.Select(s => s.FirstClearG), Is.Ordered, ch);
            }
        }

        /// <summary>Đường cong độ khó (AI Master điều khiển người chơi, 20 seed): đội đúng tầm thắng, đội yếu hơn thua. Khóa cân bằng hiện tại.</summary>
        [TestCase("meadow_1", new[] { "emberling@j" }, 20, 20)]
        [TestCase("meadow_2", new[] { "emberling@j", "droplet@j", "zephyr@j" }, 18, 20)]
        [TestCase("meadow_4", new[] { "emberling", "droplet", "zephyr" }, 18, 20)]
        [TestCase("meadow_5", new[] { "emberling", "droplet", "zephyr" }, 0, 2)]
        [TestCase("meadow_5", new[] { "steamdrake", "magma", "sparkwing" }, 18, 20)]
        [TestCase("ocean_3", new[] { "mossback", "frostfin", "magma" }, 18, 20)]
        [TestCase("ocean_3", new[] { "steamdrake", "magma", "sparkwing" }, 0, 2)]
        [TestCase("ocean_5", new[] { "mossback", "frostfin", "magma" }, 0, 2)]
        [TestCase("ocean_5", new[] { "leviathan", "amberhorn", "aurorawing" }, 18, 20)]
        [TestCase("ocean_5", new[] { "droplet", "sprout", "zephyr" }, 0, 2)]
        [TestCase("sky_3", new[] { "solaris", "leviathan", "amberhorn" }, 18, 20)]
        [TestCase("sky_5", new[] { "solaris", "leviathan", "aurorawing" }, 0, 2)]
        [TestCase("sky_5", new[] { "celestia", "gaia", "aurorawing" }, 15, 20)]
        public void Difficulty_curve(string stageId, string[] team, int minWins, int maxWins)
        {
            BattleCampaign.TryGet(stageId, out BattleStageDef st);
            // Đội đúng tầm cùng cấp với đối thủ của màn; "@j" = rồng mới ra sân (Lv 5).
            var specs = team.Select(t => t.EndsWith("@j") ? Spec(t.Substring(0, t.Length - 2), BattleStatRules.MinLevel) : Spec(t, BattleCampaign.OpponentLevel(st.Index))).ToArray();
            int wins = 0;
            for (uint seed = 1; seed <= 20; seed++)
                if (AutoPlay(new BattleSession(specs, st.OpponentSpecs(), seed, st.Ai), seed ^ 0xABCDu).Outcome == BattleOutcome.PlayerWon) wins++;
            Assert.That(wins, Is.InRange(minWins, maxWins));
        }

        // ---------------- Thừa kế khi nở từ tổ ----------------

        [Test]
        public void Claiming_a_cross_species_egg_can_record_an_inherited_elemental_skill()
        {
            int inherited = 0;
            for (int i = 0; i < 20; i++)
            {
                var clock = new FixedClock(T0);
                GameState s = InitialStateFactory.Create("save-" + i, T0, Rng.Create(101));
                s.Player.Gold = MicroGold.FromWholeGold(10_000);
                s.Dragons.Add(Adult("pa", "emberling"));
                s.Dragons.Add(Adult("pb", "sprout"));
                s = Ok(s, new StartBreedCommand(Rid(), "pa", "pb"), clock).State;
                clock.Set(s.BreedingNest.FinishAtMs);
                string eggId = s.BreedingNest.Id;
                DispatchResult r = Ok(s, new ClaimBreedCommand(Rid(), MoveTarget.Storage), clock);
                DragonState child = r.State.Dragons.Last();
                var expected = SkillInheritance.Roll(s, eggId, child.SpeciesId, new[] { "pa", "pb" });
                ElementalSkillInherited ev = r.Events.OfType<ElementalSkillInherited>().SingleOrDefault();
                Assert.That(ev?.SkillId, Is.EqualTo(expected?.skill.SkillId));
                Assert.That(DragonSkillProgress.Of(r.State, child.Uid)?.InheritedElemental, Is.EqualTo(expected?.skill.SkillId));
                if (ev != null)
                {
                    inherited++;
                    Assert.That(DragonSkillProgress.LoadoutOf(r.State, child)[1], Is.Null, "Baby: Ô 2 chưa mở");
                }
            }
            Assert.That(inherited, Is.InRange(1, 19));
        }

        [Test]
        public void Skill_data_of_a_sold_dragon_is_pruned()
        {
            (GameState s, FixedClock clock) = Team("emberling", "droplet");
            s.DragonSkills["d0"] = new DragonSkillState { InheritedElemental = "crystal_shield" };
            DispatchResult r = Ok(s, new SellDragonCommand(Rid(), "d0"), clock);
            Assert.That(r.State.DragonSkills.ContainsKey("d0"), Is.False);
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
            // Rồng mới ra sân (Lv 5) để trận meadow_1 đủ dài cho phép thử phát lại sai đội.
            foreach (var lv in s.PlayerProgress.Dragons.Values) lv.Level = BattleStatRules.MinLevel;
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

            // Thua (đội Common gặp trùm meadow_5): không ghi gì.
            foreach (BattleStageDef st in BattleCampaign.All.Take(4)) s.BattleProgress.Stars[st.Id] = 1;
            s.BattleProgress.Wins = 4;
            BattleSession lose = AutoPlay(BattleRules.CreateSession(s, "meadow_5", uids, 9));
            Assert.That(lose.Outcome, Is.Not.EqualTo(BattleOutcome.PlayerWon));
            Fail(s, new ClaimBattleCommand(Rid(), "meadow_5", uids, 9, lose.PlayerChoices), clock, DomainErrorCode.BattleNotWon);
        }

        [Test]
        public void Low_level_busy_and_unwell_dragons_cannot_battle()
        {
            (GameState s, FixedClock clock) = Team("emberling", "droplet", "zephyr");
            s.PlayerProgress.Dragons["d0"].Level = BattleStatRules.MinLevel - 1;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d0" }).Code, Is.EqualTo(DomainErrorCode.DragonUnsuited));
            s.Dragons[1].Vitals.Health = BattleRewardRules.MinHealth - 1;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d1" }).Code, Is.EqualTo(DomainErrorCode.VitalsBelowThreshold));
            s.Dragons[2].Activity = DragonActivity.Breeding;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d2" }).Code, Is.EqualTo(DomainErrorCode.DragonBusy));
            Assert.Throws<InvalidOperationException>(() => BattleRules.CreateSession(s, "meadow_1", new[] { "d0" }, 1));
        }

        [Test]
        public void A_dragon_fed_up_to_level_5_can_battle()
        {
            (GameState s, FixedClock clock) = Team("emberling");
            s.PlayerProgress.Dragons["d0"] = new Dravio.Domain.Progression.DragonLevelState { Level = 4, FeedStep = 3 };
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d0" }).Code, Is.EqualTo(DomainErrorCode.DragonUnsuited));
            // Thời gian không làm lên cấp (khác U7.1): chỉ cho ăn.
            clock.Set(clock.NowMs() + 10 * 60 * 1000);
            s = Ok(s, Online(), clock).State;
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d0" }), Is.Not.Null);
            s.Dragons[0].Location = DragonLocation.Zone("origin", "origin_meadow");
            s.Dragons[0].LastFeedXpAtMs = null;
            s = Ok(s, Feed(), clock).State;
            s = Ok(s, new ConsumeFoodCommand(Rid(), s.Food.Drops[s.Food.Drops.Count - 1].Id, "d0"), clock).State;
            Assert.That(Dravio.Domain.Biology.DragonLevels.LevelOf(s, "d0"), Is.EqualTo(5));
            Assert.That(BattleRules.CheckStart(s, "meadow_1", new[] { "d0" }), Is.Null);
            DispatchResult r = Ok(s, Claim(s, "meadow_1", new[] { "d0" }), clock);
            Assert.That(r.State.BattleProgress.StarsOf("meadow_1"), Is.GreaterThan(0));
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

        [Test]
        public void Validator_rejects_corrupt_dragon_skill_data()
        {
            (GameState s, _) = Team("emberling");
            s.DragonSkills["d0"] = new DragonSkillState { InheritedElemental = "crystal_shield" };
            Assert.That(GameStateValidator.Validate(s).IsValid, Is.True);
            s.DragonSkills["d0"] = new DragonSkillState { InheritedElemental = "ember_breath" };
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("dragonSkills.inheritedElemental: invalid"), "kỹ năng gốc không phải thừa kế");
            s.DragonSkills["d0"] = new DragonSkillState { InheritedElemental = "flame_dance" };
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("dragonSkills.inheritedElemental: invalid"), "chỉ Ô 2 được thừa kế");
            s.DragonSkills["d0"] = new DragonSkillState { Ranks = new[] { 1, 6, 1, 1 } };
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("dragonSkills.ranks: invalid"));
            s.DragonSkills.Clear();
            s.DragonSkills["ghost"] = new DragonSkillState { InheritedElemental = "crystal_shield" };
            Assert.That(GameStateValidator.Validate(s).Errors, Has.Member("dragonSkills: invalid"));
        }
    }
}
