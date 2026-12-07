using System;
using System.Linq;
using Dravio.Domain.Battle;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    public sealed class LabBondTests
    {
        static LabDragon[] Team()=>new[]{LabDragon.Sample("emberling"),LabDragon.Sample("droplet")};
        static LabAction Bond(int unit,int partner,int cell)=>new LabAction(unit,LabActionKind.Bond,cell,partner:partner);
        static LabAction Wait(int unit,int cell)=>new LabAction(unit,LabActionKind.Wait,cell);

        [Test]
        public void ReadinessIsPairSpecificAndCaretakerTrustAloneDoesNotUnlock()
        {
            var a=new DragonState{Uid="a",Bond=40,Location=DragonLocation.Zone("origin","origin_meadow")};
            var b=new DragonState{Uid="b",Bond=39,Location=DragonLocation.Zone("origin","origin_meadow")};
            Assert.That(LabBondRules.Ready(a,b,false),Is.False);
            b.Bond=40;Assert.That(LabBondRules.Ready(a,b,false),Is.True);
            Assert.That(LabBondRules.Ready(b,a,false),Is.True);
            b.Location=DragonLocation.Zone("origin","other_habitat");
            Assert.That(LabBondRules.Ready(a,b,false),Is.False);
            Assert.That(LabBondRules.Ready(a,b,true),Is.True);
            b.Location=DragonLocation.Storage;
            Assert.That(LabBondRules.Ready(a,b,true),Is.True);
            Assert.That(LabBondRules.Ready(a,a,true),Is.False);
            b.Location=DragonLocation.Released;
            Assert.That(LabBondRules.Ready(a,b,true),Is.False);
            Assert.That(LabBondRules.PairMask(0,2),Is.EqualTo(LabBondRules.PairMask(2,0)));
            Assert.That(new[]{LabBondRules.PairMask(0,1),LabBondRules.PairMask(0,2),LabBondRules.PairMask(1,2)}.Distinct().Count(),Is.EqualTo(3));
        }

        [Test]
        public void PairPersonalityAndAffinitiesChooseActualTechnique()
        {
            var team=Team();
            Assert.That(LabBondRules.Describe(0,1,Personality.Calm,Personality.Calm,team[0].Affinities,team[1].Affinities).Kind,Is.EqualTo(LabBondKind.Guard));
            var confluence=LabBondRules.Describe(0,1,Personality.Calm,Personality.Curious,team[0].Affinities,team[1].Affinities);
            Assert.That(confluence.Kind,Is.EqualTo(LabBondKind.Confluence));
            Assert.That(confluence.Surface,Is.EqualTo(LabSurface.Steam));
            Assert.That(LabBondRules.Describe(0,1,Personality.Calm,Personality.Curious,team[0].Affinities,LabDragon.Sample("zephyr").Affinities).Kind,Is.EqualTo(LabBondKind.Relay));
            Assert.Throws<ArgumentException>(()=>new TacticalLab(team,bonds:new[]{new LabBondLink(0,1,LabBondKind.Confluence,LabSurface.Growth)}));
            Assert.Throws<ArgumentException>(()=>new TacticalLab(team,bonds:new[]{new LabBondLink(0,2,LabBondKind.Guard)}));
            Assert.Throws<ArgumentException>(()=>new TacticalLab(team,bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard),new LabBondLink(0,1,LabBondKind.Relay)}));
        }

        [Test]
        public void GuardConsumesBothActionsAndUndoRestoresBoth()
        {
            var lab=new TacticalLab(Team(),bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard)});
            Assert.That(lab.TryPlan(Bond(0,1,10)),Is.True);
            Assert.That(lab.HasActed(0)&&lab.HasActed(1),Is.True);
            Assert.That(lab.TryPlan(Wait(1,10)),Is.False);
            Assert.That(lab.Ready,Is.True);
            Assert.That(lab.Draft.Units[0].Shield,Is.EqualTo(7));
            Assert.That(lab.Draft.Units[1].Shield,Is.EqualTo(7));
            Assert.That(lab.Current.UsedBondMask,Is.Zero);
            Assert.That(lab.Preview().PracticedPairMask,Is.EqualTo(1));
            Assert.That(lab.Current.PracticedPairMask,Is.Zero);
            Assert.That(lab.Undo(),Is.True);
            Assert.That(lab.HasActed(0)||lab.HasActed(1),Is.False);
            Assert.That(lab.Draft.UsedBondMask,Is.Zero);
            Assert.That(lab.TryPlan(Bond(1,0,5)),Is.True);
            var forecast=lab.Preview();
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.UsedBondMask,Is.EqualTo(forecast.UsedBondMask));
            Assert.That(lab.Current.PracticedPairMask,Is.EqualTo(forecast.PracticedPairMask));
            Assert.That(lab.Current.Units[0].Shield,Is.EqualTo(forecast.Units[0].Shield));
            Assert.That(lab.TryPlan(Bond(0,1,10)),Is.False);
        }

        [Test]
        public void RelaySwapsBothLegalCellsAndCannotTargetEnemy()
        {
            var lab=new TacticalLab(Team(),bonds:new[]{new LabBondLink(0,1,LabBondKind.Relay)});
            Assert.That(lab.TryPlan(Bond(0,2,9)),Is.False);
            Assert.That(lab.TryPlan(Bond(0,0,5)),Is.False);
            Assert.That(lab.TryPlan(Bond(0,1,11)),Is.False);
            Assert.That(lab.TryPlan(Bond(0,1,10)),Is.True);
            Assert.That(lab.Draft.Units[0].Cell,Is.EqualTo(10));
            Assert.That(lab.Draft.Units[1].Cell,Is.EqualTo(5));
            Assert.That(lab.Draft.Units[0].Shield,Is.EqualTo(4));
            Assert.That(lab.Current.Units[0].Cell,Is.EqualTo(5));
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.Units[0].Cell,Is.EqualTo(10));
        }

        [Test]
        public void ConfluenceNeedsCommonRangeAndUsesNoDirectDamage()
        {
            var lab=new TacticalLab(Team(),bonds:new[]{new LabBondLink(0,1,LabBondKind.Confluence,LabSurface.Steam)});
            Assert.That(lab.TryPlan(Bond(0,1,13)),Is.False);
            Assert.That(lab.TryPlan(Bond(0,1,11)),Is.True);
            Assert.That(lab.Draft.Surface(11),Is.EqualTo(LabSurface.Steam));
            Assert.That(lab.Draft.Remaining(11),Is.EqualTo(3));
            Assert.That(lab.Draft.Units.All(u=>u.Hp==30),Is.True);
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.Remaining(11),Is.EqualTo(2));
        }

        [Test]
        public void NoUnlearnedBondOrWaitOnlyPracticeCredit()
        {
            var lab=new TacticalLab(Team());
            Assert.That(lab.TryPlan(Bond(0,1,10)),Is.False);
            Assert.That(lab.TryPlan(Wait(0,5)),Is.True);
            Assert.That(lab.TryPlan(Wait(1,10)),Is.True);
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.PracticedPairMask,Is.Zero);
            var active=new TacticalLab(Team());
            Assert.That(active.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Fire)),Is.True);
            Assert.That(active.TryPlan(new LabAction(1,LabActionKind.Cast,11,ElementType.Water)),Is.True);
            Assert.That(active.Preview().PracticedPairMask,Is.EqualTo(1));
            Assert.That(active.Current.PracticedPairMask,Is.Zero);
            Assert.That(active.Commit(),Is.True);
            Assert.That(active.Current.PracticedPairMask,Is.EqualTo(1));
        }

        [Test]
        public void CannotSpendPartnerAlreadyActedOrSharePartnerAcrossTwoLinks()
        {
            var team=new[]{LabDragon.Sample("emberling"),LabDragon.Sample("droplet"),LabDragon.Sample("zephyr")};
            var lab=new TacticalLab(team,bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard),new LabBondLink(1,2,LabBondKind.Guard)});
            Assert.That(lab.TryPlan(Bond(0,1,10)),Is.True);
            Assert.That(lab.TryPlan(Bond(2,1,10)),Is.False);
            Assert.That(lab.Ready,Is.False);
            Assert.That(lab.TryPlan(Wait(2,15)),Is.True);
            Assert.That(lab.Ready,Is.True);
        }
    }
}
