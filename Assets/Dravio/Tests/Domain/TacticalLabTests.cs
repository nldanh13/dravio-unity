using System;
using System.Linq;
using Dravio.Domain.Battle;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    public sealed class TacticalLabTests
    {
        static TacticalLab Lab()=>new TacticalLab(new[]{LabDragon.Sample("emberling"),LabDragon.Sample("droplet"),LabDragon.Sample("zephyr")});
        static string Snapshot(LabBoard b)=>b.Round+"|"+b.Outcome+"|"+string.Join(";",b.Units.Select(u=>u.Id+":"+u.Cell+":"+u.Hp+":"+u.Shield+":"+u.Weakened))+"|"+string.Join(";",Enumerable.Range(0,25).Select(i=>b.Surface(i)+":"+b.Remaining(i)))+"|"+string.Join(";",b.Log);

        [TestCase(LabSurface.Fire,ElementType.Water,LabSurface.Steam)]
        [TestCase(LabSurface.Water,ElementType.Fire,LabSurface.Steam)]
        [TestCase(LabSurface.Water,ElementType.Sky,LabSurface.Ice)]
        [TestCase(LabSurface.Sky,ElementType.Water,LabSurface.Ice)]
        [TestCase(LabSurface.Fire,ElementType.Sky,LabSurface.Lightning)]
        [TestCase(LabSurface.Sky,ElementType.Fire,LabSurface.Lightning)]
        [TestCase(LabSurface.Water,ElementType.Nature,LabSurface.Growth)]
        [TestCase(LabSurface.Nature,ElementType.Water,LabSurface.Growth)]
        [TestCase(LabSurface.Fire,ElementType.Nature,LabSurface.Ash)]
        [TestCase(LabSurface.Nature,ElementType.Fire,LabSurface.Ash)]
        [TestCase(LabSurface.Nature,ElementType.Sky,LabSurface.Spores)]
        [TestCase(LabSurface.Sky,ElementType.Nature,LabSurface.Spores)]
        public void ReactionPairsAreSymmetric(LabSurface surface,ElementType e,LabSurface expected)
            =>Assert.That(TacticalLab.React(surface,e),Is.EqualTo(expected));

        [Test]
        public void PreviewDoesNotMutateAndUndoRestoresDraft()
        {
            var lab=Lab();string before=Snapshot(lab.Current);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Fire,LabForm.Bolt,LabEffect.Ward)),Is.True);
            Assert.That(lab.Draft.Surface(11),Is.EqualTo(LabSurface.Steam));
            Assert.That(lab.Draft.Units[0].Shield,Is.EqualTo(4));
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Wait,5)),Is.False);
            Assert.That(lab.Commit(),Is.False);
            Assert.That(Snapshot(lab.Preview()),Is.EqualTo(Snapshot(lab.Preview())));
            Assert.That(Snapshot(lab.Current),Is.EqualTo(before));
            Assert.That(lab.Undo(),Is.True);
            Assert.That(Snapshot(lab.Draft),Is.EqualTo(before));
        }

        [Test]
        public void ForecastExactlyMatchesCommittedRound()
        {
            var lab=Lab();
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,6)),Is.True);
            Assert.That(lab.TryPlan(new LabAction(1,LabActionKind.Cast,12,ElementType.Water)),Is.True);
            Assert.That(lab.TryPlan(new LabAction(2,LabActionKind.Cast,12,ElementType.Sky,LabForm.Bolt,LabEffect.Ward)),Is.True);
            Assert.That(lab.Draft.Surface(12),Is.EqualTo(LabSurface.Ice));
            Assert.That(lab.Ready,Is.True);
            string forecast=Snapshot(lab.Preview());
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(forecast));
            Assert.That(lab.Plan.Count,Is.Zero);
            Assert.That(lab.Current.Round,Is.EqualTo(2));
            Assert.That(lab.Current.Remaining(12),Is.EqualTo(1));
        }

        [Test]
        public void InvalidActionNeverMutatesPlanOrBoard()
        {
            var lab=Lab();string before=Snapshot(lab.Current);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Water)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,10)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,24)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(99,LabActionKind.Wait,0)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(3,LabActionKind.Cast,5,ElementType.Nature)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,-1)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,24)),Is.False);
            Assert.That(lab.Plan.Count,Is.Zero);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(before));
        }

        [Test]
        public void IceBlocksOrdinaryDragonButNotSkyAffinity()
        {
            var lab=Lab();
            Assert.That(lab.TryPlan(new LabAction(2,LabActionKind.Cast,11,ElementType.Sky)),Is.True);
            Assert.That(lab.Draft.Surface(11),Is.EqualTo(LabSurface.Ice));
            Assert.That(lab.TryPlan(new LabAction(1,LabActionKind.Move,11)),Is.False);
            lab=new TacticalLab(new[]{LabDragon.Sample("droplet"),LabDragon.Sample("zephyr"),LabDragon.Sample("zephyr")});
            Assert.That(lab.TryPlan(new LabAction(2,LabActionKind.Cast,11,ElementType.Sky)),Is.True);
            Assert.That(lab.TryPlan(new LabAction(1,LabActionKind.Move,11)),Is.True);
        }

        [Test]
        public void NoActionAfterTerminalRoundAndBoundedPractice()
        {
            var lab=Lab();int turns=0;
            while(lab.Current.Outcome==LabOutcome.Ongoing&&turns++<TacticalLab.MaxRounds)
            {
                foreach(var u in lab.Current.Units)if(u.Alive&&!u.Enemy)
                    Assert.That(lab.TryPlan(new LabAction(u.Id,LabActionKind.Wait,u.Cell)),Is.True);
                Assert.That(lab.Commit(),Is.True);
            }
            Assert.That(lab.Current.Outcome,Is.Not.EqualTo(LabOutcome.Ongoing));
            Assert.That(lab.Commit(),Is.False);
            Assert.That(Snapshot(lab.Preview()),Is.EqualTo(Snapshot(lab.Current)));
        }
    }
}
