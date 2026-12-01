using System;
using System.Linq;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    public sealed class LivingRelicTests
    {
        static LabDragon Dragon(ElementType element,LabRelic relic=LabRelic.None,LabMobility mobility=LabMobility.Walk)
            =>new LabDragon(element.ToString(),new[]{element},mobility).WithRelic(relic);
        static LabAction Move(int unit,int cell)=>new LabAction(unit,LabActionKind.Move,cell);
        static LabAction Cast(int unit,int cell,ElementType e)=>new LabAction(unit,LabActionKind.Cast,cell,e);
        static LabAction Bond(int unit,int partner,int cell)=>new LabAction(unit,LabActionKind.Bond,cell,partner:partner);
        static string Snapshot(LabBoard b)=>b.Round+"|"+b.Outcome+"|"+b.UsedBondMask+"|"+b.PracticedPairMask+"|"+
            string.Join(";",b.Units.Select(u=>u.Id+":"+u.Cell+":"+u.Hp+":"+u.Shield+":"+u.RelicUses+":"+u.Actions+":"+u.DamageDealt))+"|"+
            string.Join(";",Enumerable.Range(0,25).Select(i=>b.Surface(i)+":"+b.Remaining(i)))+"|"+string.Join(";",b.Log);

        [Test]
        public void RelicLoadoutIsImmutableAndRetainsEquippedCircuit()
        {
            var p=GeneCircuitProfile.From(SpeciesCatalog.Get("emberling"),1);
            var original=LabDragon.WithCircuit("test",p,p.Default());
            var equipped=original.WithRelic(LabRelic.AstralMirror);
            Assert.That(original.Relic,Is.EqualTo(LabRelic.None));
            Assert.That(equipped.Relic,Is.EqualTo(LabRelic.AstralMirror));
            Assert.That(equipped.Circuits,Is.EqualTo(original.Circuits));
            Assert.That(equipped.Affinities,Is.EqualTo(original.Affinities));
            Assert.That(equipped.Mobility,Is.EqualTo(original.Mobility));
            Assert.That(equipped.WithRelic(LabRelic.None).Relic,Is.EqualTo(LabRelic.None));
            Assert.Throws<ArgumentException>(()=>original.WithRelic((LabRelic)99));
        }

        [Test]
        public void CompassIsSingleUseAndUndoRestoresCharge()
        {
            var lab=new TacticalLab(new[]{Dragon(ElementType.Fire,LabRelic.WindCompass)});
            Assert.That(lab.TryPlan(Move(0,7)),Is.True);
            Assert.That(lab.Draft.Units[0].RelicUses,Is.EqualTo(1));
            Assert.That(lab.Current.Units[0].RelicUses,Is.Zero);
            Assert.That(lab.Undo(),Is.True);
            Assert.That(lab.Draft.Units[0].RelicUses,Is.Zero);
            Assert.That(lab.TryPlan(Move(0,7)),Is.True);
            string forecast=Snapshot(lab.Preview());
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(forecast));
            Assert.That(lab.TryPlan(Move(0,5)),Is.False);
            Assert.That(lab.Current.Units[0].RelicUses,Is.EqualTo(1));
        }

        [Test]
        public void CompassRespectsWaterAndOccupiedIntermediateAndDoesNotSpendNaturalMove()
        {
            var river=new TacticalLab(new[]{Dragon(ElementType.Fire,LabRelic.WindCompass)},LabScenario.RiverCrossing);
            Assert.That(river.TryPlan(Move(0,7)),Is.False);
            var blocked=new TacticalLab(new[]{Dragon(ElementType.Fire,LabRelic.WindCompass),Dragon(ElementType.Water),Dragon(ElementType.Sky)});
            // Cell 15 is occupied; moving via occupied 10 cannot grant a two-step path either.
            Assert.That(blocked.TryPlan(Move(0,15)),Is.False);
            var flyer=new TacticalLab(new[]{Dragon(ElementType.Sky,LabRelic.WindCompass,LabMobility.Fly)},LabScenario.RiverCrossing);
            Assert.That(flyer.TryPlan(Move(0,7)),Is.True);
            Assert.That(flyer.Draft.Units[0].RelicUses,Is.Zero);
        }

        [Test]
        public void SeedExtendsGrowthWithoutChangingImmediateHealing()
        {
            var normal=new TacticalLab(new[]{Dragon(ElementType.Nature)});
            var relic=new TacticalLab(new[]{Dragon(ElementType.Nature,LabRelic.AncientSeed)});
            Assert.That(normal.TryPlan(Cast(0,11,ElementType.Nature)),Is.True);
            Assert.That(relic.TryPlan(Cast(0,11,ElementType.Nature)),Is.True);
            Assert.That(normal.Draft.Surface(11),Is.EqualTo(LabSurface.Growth));
            Assert.That(relic.Draft.Surface(11),Is.EqualTo(LabSurface.Growth));
            Assert.That(normal.Draft.Remaining(11),Is.EqualTo(2));
            Assert.That(relic.Draft.Remaining(11),Is.EqualTo(3));
            Assert.That(relic.Draft.Units[0].RelicUses,Is.EqualTo(1));
            Assert.That(relic.Preview().Units[0].HealingReceived,Is.EqualTo(normal.Preview().Units[0].HealingReceived));
            Assert.That(relic.Commit(),Is.True);
            Assert.That(relic.Current.Remaining(11),Is.EqualTo(2));
        }

        [Test]
        public void CrystalReachesSecondWetTileWithoutChangingDirectHit()
        {
            TacticalLab Create(LabRelic relic)=>new TacticalLab(new[]{Dragon(ElementType.Fire),Dragon(ElementType.Sky,relic)});
            var normal=Create(LabRelic.None);var crystal=Create(LabRelic.ResonanceCrystal);
            foreach(var lab in new[]{normal,crystal})
            {
                Assert.That(lab.TryPlan(Cast(0,10,ElementType.Fire)),Is.True);
                Assert.That(lab.TryPlan(Cast(1,10,ElementType.Sky)),Is.True);
                Assert.That(lab.Draft.Surface(10),Is.EqualTo(LabSurface.Lightning));
            }
            // Wet cells 11 and 12 were already present at round start. 12 is two cells away.
            Assert.That(crystal.Draft.Units[1].RelicUses,Is.EqualTo(1));
            Assert.That(normal.Draft.Units[1].RelicUses,Is.Zero);
            Assert.That(crystal.Draft.Units[1].DamageDealt,Is.EqualTo(normal.Draft.Units[1].DamageDealt));
            Assert.That(crystal.Current.Units[1].RelicUses,Is.Zero);
            Assert.That(crystal.Commit(),Is.True);
            Assert.That(crystal.Current.Units[1].RelicUses,Is.EqualTo(1));
        }

        [Test]
        public void CrystalDamagesOccupiedSecondWetTileExactlyOnce()
        {
            TacticalLab Run(LabRelic relic)
            {
                var lab=new TacticalLab(new[]{Dragon(ElementType.Fire),Dragon(ElementType.Water),Dragon(ElementType.Sky,relic)});
                Assert.That(lab.TryPlan(Move(0,6)),Is.True);
                Assert.That(lab.TryPlan(Move(1,11)),Is.True);
                Assert.That(lab.TryPlan(Move(2,16)),Is.True);
                Assert.That(lab.Commit(),Is.True);
                Assert.That(lab.Current.At(18).Enemy,Is.True);
                Assert.That(lab.TryPlan(Cast(0,16,ElementType.Fire)),Is.True);
                Assert.That(lab.TryPlan(new LabAction(1,LabActionKind.Cast,18,ElementType.Water,LabForm.Bolt,LabEffect.Ward)),Is.True);
                Assert.That(lab.Draft.Surface(18),Is.EqualTo(LabSurface.Water));
                Assert.That(lab.TryPlan(Cast(2,16,ElementType.Sky)),Is.True);
                Assert.That(lab.Draft.Surface(16),Is.EqualTo(LabSurface.Lightning));
                return lab;
            }
            var normal=Run(LabRelic.None);var crystal=Run(LabRelic.ResonanceCrystal);
            Assert.That(normal.Draft.At(18).Hp,Is.EqualTo(20));
            Assert.That(crystal.Draft.At(18).Hp,Is.EqualTo(16));
            Assert.That(normal.Draft.Units[2].DamageDealt,Is.Zero);
            Assert.That(crystal.Draft.Units[2].DamageDealt,Is.EqualTo(4));
            Assert.That(crystal.Draft.Units[2].RelicUses,Is.EqualTo(1));
            string expected=Snapshot(crystal.Preview());
            Assert.That(crystal.Commit(),Is.True);
            Assert.That(Snapshot(crystal.Current),Is.EqualTo(expected));
        }

        [Test]
        public void MirrorPaintsEnemyTileWithoutDirectHitAndCannotPaintOffBoard()
        {
            var lab=new TacticalLab(new[]{Dragon(ElementType.Fire,LabRelic.AstralMirror)});
            Assert.That(lab.TryPlan(Cast(0,8,ElementType.Fire)),Is.True);
            Assert.That(lab.Draft.Surface(8),Is.EqualTo(LabSurface.Fire));
            Assert.That(lab.Draft.Surface(9),Is.EqualTo(LabSurface.Fire));
            Assert.That(lab.Draft.At(9).Hp,Is.EqualTo(30));
            Assert.That(lab.Draft.Units[0].DamageDealt,Is.Zero);
            Assert.That(lab.Draft.Units[0].RelicUses,Is.EqualTo(1));
            Assert.That(lab.Undo(),Is.True);
            Assert.That(lab.TryPlan(Cast(0,0,ElementType.Fire)),Is.True);
            Assert.That(lab.Draft.Units[0].RelicUses,Is.Zero);
        }

        [Test]
        public void PendantExtendsPairRangeButConsumesBothActionsOnlyOnce()
        {
            TacticalLab Create(LabRelic relic)=>new TacticalLab(new[]{Dragon(ElementType.Fire,relic),Dragon(ElementType.Water)},bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard)});
            var normal=Create(LabRelic.None);var equipped=Create(LabRelic.CompanionPendant);
            foreach(var lab in new[]{normal,equipped})
            {
                Assert.That(lab.TryPlan(Move(0,6)),Is.True);
                Assert.That(lab.TryPlan(Move(1,15)),Is.True);
                Assert.That(lab.Commit(),Is.True);
            }
            Assert.That(normal.TryPlan(Bond(0,1,15)),Is.False);
            Assert.That(equipped.TryPlan(Bond(0,1,15)),Is.True);
            Assert.That(equipped.Draft.Units[0].RelicUses,Is.EqualTo(1));
            Assert.That(equipped.Draft.Units[1].RelicUses,Is.Zero);
            Assert.That(equipped.HasActed(0)&&equipped.HasActed(1),Is.True);
            Assert.That(equipped.TryPlan(Move(1,16)),Is.False);
            Assert.That(equipped.Commit(),Is.True);
            Assert.That(equipped.TryPlan(Bond(0,1,15)),Is.False);
        }

        [Test]
        public void AIUsesSameRelicRulesAndForecastRemainsDetached()
        {
            var lab=new TacticalLab(new[]{Dragon(ElementType.Fire,LabRelic.WindCompass)},LabScenario.ShrineGuard);
            string before=Snapshot(lab.Current);
            Assert.That(BattleInstinct.TrySuggest(lab,0,new[]{new InstinctProfile(InstinctFocus.Objective)},out var pick),Is.True);
            Assert.That(lab.CanPlan(pick.Action),Is.True);
            Assert.That(lab.TryForecast(pick.Action,out var forecast),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(before));
            Assert.That(lab.TryPlan(pick.Action),Is.True);
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(Snapshot(forecast)));
        }
    }
}
