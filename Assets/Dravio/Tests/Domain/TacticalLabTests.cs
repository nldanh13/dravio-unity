using System;
using System.Linq;
using Dravio.Domain.Battle;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    public sealed class TacticalLabTests
    {
        static TacticalLab Lab()=>new TacticalLab(new[]{LabDragon.Sample("emberling"),LabDragon.Sample("droplet"),LabDragon.Sample("zephyr")});
        static string Snapshot(LabBoard b)=>b.Round+"|"+b.Outcome+"|"+b.Scenario+"|"+b.ObjectiveProgress+"|"+b.UsedBondMask+"|"+b.PracticedPairMask+"|"+string.Join(";",b.Units.Select(u=>u.Id+":"+u.Cell+":"+u.Hp+":"+u.Shield+":"+u.Weakened))+"|"+string.Join(";",Enumerable.Range(0,25).Select(i=>b.Terrain(i)+":"+b.Surface(i)+":"+b.Remaining(i)))+"|"+string.Join(";",b.Log);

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

        static LabDragon Flyer()=>new LabDragon("flyer",new[]{ElementType.Sky},LabMobility.Fly);
        static void MoveAndCommit(TacticalLab lab,int cell)
        {
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,cell)),Is.True);
            string forecast=Snapshot(lab.Preview());
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(forecast));
        }

        [Test]
        public void AdvancedMapUsesAnatomyRatherThanInheritedAffinity()
        {
            var walker=new LabDragon("walker",new[]{ElementType.Fire,ElementType.Sky},LabMobility.Walk);
            var swimmer=new LabDragon("swimmer",new[]{ElementType.Fire},LabMobility.Swim);
            var ground=new TacticalLab(new[]{walker},LabScenario.RiverCrossing);
            var air=new TacticalLab(new[]{Flyer()},LabScenario.RiverCrossing);
            var water=new TacticalLab(new[]{swimmer},LabScenario.RiverCrossing);
            Assert.That(ground.TryPlan(new LabAction(0,LabActionKind.Move,7)),Is.False);
            Assert.That(water.TryPlan(new LabAction(0,LabActionKind.Move,7)),Is.False,"two steps are allowed only via a wet intermediate cell");
            Assert.That(air.TryPlan(new LabAction(0,LabActionKind.Move,1)),Is.False,"rock cannot be landed on");
            Assert.That(air.TryPlan(new LabAction(0,LabActionKind.Move,7)),Is.True);
            Assert.That(air.Draft.Terrain(7),Is.EqualTo(LabTerrain.DeepWater));
            MoveAndCommit(water,6);
            Assert.That(water.TryPlan(new LabAction(0,LabActionKind.Move,7)),Is.True);
        }

        [Test]
        public void TerrainPersistsThroughElementalReactionsAndUndo()
        {
            var lab=new TacticalLab(new[]{new LabDragon("test",new[]{ElementType.Fire},LabMobility.Walk)},LabScenario.RiverCrossing);
            Assert.That(lab.Current.Terrain(7),Is.EqualTo(LabTerrain.DeepWater));
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,7,ElementType.Fire)),Is.True);
            Assert.That(lab.Draft.Surface(7),Is.EqualTo(LabSurface.Fire));
            Assert.That(lab.Draft.Terrain(7),Is.EqualTo(LabTerrain.DeepWater));
            Assert.That(lab.Undo(),Is.True);
            Assert.That(lab.Draft.Terrain(7),Is.EqualTo(LabTerrain.DeepWater));
            Assert.That(lab.Draft.Surface(7),Is.EqualTo(LabSurface.Clear));
        }

        [Test]
        public void ShrineCountsConsecutiveCompletedRoundsNotDrafts()
        {
            var lab=new TacticalLab(new[]{Flyer()},LabScenario.ShrineGuard);
            MoveAndCommit(lab,11);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,12)),Is.True);
            Assert.That(lab.Draft.ObjectiveProgress,Is.Zero);
            Assert.That(lab.Preview().ObjectiveProgress,Is.EqualTo(1));
            Assert.That(lab.Current.ObjectiveProgress,Is.Zero);
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.ObjectiveProgress,Is.EqualTo(1));
            MoveAndCommit(lab,10);
            Assert.That(lab.Current.ObjectiveProgress,Is.Zero);
            Assert.That(lab.Current.Outcome,Is.EqualTo(LabOutcome.Ongoing));
        }

        [Test]
        public void RiverCrossingWinsWithLivingOpponentsAndMatchesForecast()
        {
            var lab=new TacticalLab(new[]{Flyer()},LabScenario.RiverCrossing);
            MoveAndCommit(lab,7);
            MoveAndCommit(lab,3);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,4)),Is.True);
            Assert.That(lab.Draft.Outcome,Is.EqualTo(LabOutcome.Ongoing));
            Assert.That(lab.Preview().Outcome,Is.EqualTo(LabOutcome.Won));
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.Outcome,Is.EqualTo(LabOutcome.Won));
            Assert.That(lab.Current.Units.Any(u=>u.Enemy&&u.Alive),Is.True);
            Assert.That(lab.Commit(),Is.False);
        }

        [Test]
        public void ObjectiveMissionCannotWinByWaitingOutsideObjective()
        {
            var lab=new TacticalLab(new[]{Flyer()},LabScenario.ShrineGuard);
            int turns=0;
            while(lab.Current.Outcome==LabOutcome.Ongoing&&turns++<TacticalLab.MaxRounds)
            {
                Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Wait,lab.Current.Units[0].Cell)),Is.True);
                Assert.That(lab.Commit(),Is.True);
            }
            Assert.That(lab.Current.Outcome,Is.EqualTo(LabOutcome.Lost));
            Assert.That(lab.Current.ObjectiveProgress,Is.Zero);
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
