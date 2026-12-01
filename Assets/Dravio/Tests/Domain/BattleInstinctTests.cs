using System;
using System.Linq;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    public sealed class BattleInstinctTests
    {
        static LabDragon[] Team()=>new[]{LabDragon.Sample("emberling"),LabDragon.Sample("droplet"),LabDragon.Sample("zephyr")};
        static InstinctProfile P(InstinctFocus focus,InstinctBond bond=InstinctBond.Never)=>new InstinctProfile(focus,bond);
        static string ActionKey(LabAction a)=>a.Unit+":"+a.Kind+":"+a.Cell+":"+a.Element+":"+a.Form+":"+a.Effect+":"+a.Partner;
        static string Snapshot(LabBoard b)=>b.Round+"|"+b.Outcome+"|"+b.ObjectiveProgress+"|"+b.UsedBondMask+"|"+b.PracticedPairMask+"|"+
            string.Join(";",b.Units.Select(u=>u.Id+":"+u.Cell+":"+u.Hp+":"+u.Shield+":"+u.Weakened+":"+u.DamageDealt+":"+u.DamageTaken+":"+u.ShieldAbsorbed+":"+u.HealingReceived+":"+u.Reactions+":"+u.Actions+":"+u.BondActions+":"+u.RelicUses))+"|"+
            string.Join(";",Enumerable.Range(0,25).Select(i=>b.Terrain(i)+":"+b.Surface(i)+":"+b.Remaining(i)))+"|"+string.Join(";",b.Log);

        [Test]
        public void SuggestionIsDeterministicLegalAndHasNoSideEffects()
        {
            var lab=new TacticalLab(Team());var profiles=new[]{P(InstinctFocus.Elemental),P(InstinctFocus.Survival),P(InstinctFocus.Assault)};
            string before=Snapshot(lab.Current);
            Assert.That(BattleInstinct.TrySuggest(lab,0,profiles,out var first),Is.True);
            Assert.That(BattleInstinct.TrySuggest(lab,0,profiles,out var again),Is.True);
            Assert.That(ActionKey(again.Action),Is.EqualTo(ActionKey(first.Action)));
            Assert.That(again.Score,Is.EqualTo(first.Score));
            Assert.That(lab.CanPlan(first.Action),Is.True);
            Assert.That(lab.Plan.Count,Is.Zero);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(before));
            Assert.That(BattleInstinct.TrySuggest(lab,3,profiles,out _),Is.False);
        }

        [Test]
        public void FillPreservesManualPlanAndDoesNotConfirm()
        {
            var lab=new TacticalLab(Team(),LabScenario.ShrineGuard);var profiles=new[]{P(InstinctFocus.Objective),P(InstinctFocus.Survival),P(InstinctFocus.Elemental)};
            var manual=new LabAction(1,LabActionKind.Wait,10);
            Assert.That(lab.TryPlan(manual),Is.True);
            string before=Snapshot(lab.Current);
            Assert.That(BattleInstinct.FillPlan(lab,profiles),Is.EqualTo(2));
            Assert.That(ActionKey(lab.Plan[0]),Is.EqualTo(ActionKey(manual)));
            Assert.That(lab.Ready,Is.True);
            Assert.That(lab.Plan.Select(a=>a.Unit).Distinct().Count(),Is.EqualTo(3));
            Assert.That(Snapshot(lab.Current),Is.EqualTo(before));
            Assert.That(BattleInstinct.FillPlan(lab,profiles),Is.Zero);
            var expected=Snapshot(lab.Preview());
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(expected));
        }

        [Test]
        public void CandidateForecastMatchesActualPlanAndAllCounters()
        {
            var lab=new TacticalLab(Team(),bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard)});
            var action=new LabAction(0,LabActionKind.Bond,10,partner:1);
            Assert.That(lab.TryForecast(action,out var predicted),Is.True);
            Assert.That(lab.Plan.Count,Is.Zero);
            Assert.That(lab.Current.Units[0].Actions,Is.Zero);
            Assert.That(lab.TryPlan(action),Is.True);
            Assert.That(Snapshot(lab.Preview()),Is.EqualTo(Snapshot(predicted)));
            Assert.That(lab.Draft.Units[0].BondActions,Is.EqualTo(1));
            Assert.That(lab.Draft.Units[1].BondActions,Is.EqualTo(1));
            Assert.That(lab.Undo(),Is.True);
            Assert.That(lab.Draft.Units[0].Actions,Is.Zero);
            Assert.That(lab.TryForecast(new LabAction(0,LabActionKind.Move,24),out _),Is.False);
        }

        [Test]
        public void PlannerRespectsEquippedCircuitAndAnatomy()
        {
            var profile=GeneCircuitProfile.From(SpeciesCatalog.Get("emberling"),1);
            var selected=new GeneCircuit(ElementType.Fire,LabForm.Bolt,LabEffect.Push);
            var dragon=LabDragon.WithCircuit("test",profile,new[]{selected});
            var lab=new TacticalLab(new[]{dragon},LabScenario.RiverCrossing);
            Assert.That(BattleInstinct.TrySuggest(lab,0,new[]{P(InstinctFocus.Elemental)},out var pick),Is.True);
            Assert.That(lab.CanPlan(pick.Action),Is.True);
            if(pick.Action.Kind==LabActionKind.Cast)
                Assert.That(new GeneCircuit(pick.Action.Element,pick.Action.Form,pick.Action.Effect),Is.EqualTo(selected));
            if(pick.Action.Kind==LabActionKind.Move)
                Assert.That(lab.Current.Terrain(pick.Action.Cell),Is.Not.EqualTo(LabTerrain.DeepWater));
        }

        [Test]
        public void BondPolicyRequiresBothParticipantsAndReservesEmergency()
        {
            var never=P(InstinctFocus.Balanced,InstinctBond.Never);
            var emergency=P(InstinctFocus.Survival,InstinctBond.Emergency);
            var allowed=P(InstinctFocus.Assault,InstinctBond.Allowed);
            Assert.That(BattleInstinct.AllowsBond(never,allowed,1,1,0,0),Is.False);
            Assert.That(BattleInstinct.AllowsBond(allowed,never,1,1,0,0),Is.False);
            Assert.That(BattleInstinct.AllowsBond(emergency,allowed,30,30,20,20),Is.False);
            Assert.That(BattleInstinct.AllowsBond(emergency,allowed,30,30,12,30),Is.True);
            Assert.That(BattleInstinct.AllowsBond(allowed,emergency,11,30,11,30),Is.True);
            Assert.That(BattleInstinct.AllowsBond(allowed,allowed,30,30,30,30),Is.True);
            var lab=new TacticalLab(Team(),bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard)});
            BattleInstinct.FillPlan(lab,new[]{never,allowed,allowed});
            Assert.That(lab.Plan.Any(a=>a.Kind==LabActionKind.Bond),Is.False);
        }

        [Test]
        public void MatchCountersTrackActualDamageWithoutPreviewDoubleCounting()
        {
            var lab=new TacticalLab(new[]{LabDragon.Sample("emberling")});
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,6)),Is.True);
            Assert.That(lab.Commit(),Is.True);
            var b=lab.Current;var actor=b.Units[0];
            var target=b.Units.First(u=>u.Enemy&&u.Alive&&TacticalLab.Distance(actor.Cell,u.Cell)<=3);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,target.Cell,ElementType.Fire,LabForm.Bolt,LabEffect.Ward)),Is.True);
            Assert.That(lab.Draft.Units[0].DamageDealt,Is.EqualTo(target.Hp-lab.Draft.Units[target.Id].Hp));
            Assert.That(lab.Draft.Units[0].DamageDealt,Is.GreaterThan(0));
            string before=Snapshot(lab.Current);string expected=Snapshot(lab.Preview());
            Assert.That(Snapshot(lab.Preview()),Is.EqualTo(expected));
            Assert.That(Snapshot(lab.Current),Is.EqualTo(before));
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(expected));
            Assert.That(lab.Current.Units[0].Actions,Is.EqualTo(2));
        }

        [Test]
        public void CachedForecastInvalidatesOnEveryPlanEditAndCommit()
        {
            var lab=new TacticalLab(Team());
            var initialDraft=lab.Draft;var initialForecast=lab.Preview();
            string original=Snapshot(initialDraft),expected=Snapshot(initialForecast);
            Assert.That(lab.Draft,Is.Not.SameAs(initialDraft));
            Assert.That(lab.Preview(),Is.Not.SameAs(initialForecast));
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Fire)),Is.True);
            Assert.That(lab.Draft.Surface(11),Is.EqualTo(LabSurface.Steam));
            Assert.That(Snapshot(lab.Preview()),Is.Not.EqualTo(expected));
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Wait,5)),Is.False);
            Assert.That(lab.Undo(),Is.True);
            Assert.That(Snapshot(lab.Draft),Is.EqualTo(original));
            Assert.That(Snapshot(lab.Preview()),Is.EqualTo(expected));
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,6)),Is.True);
            Assert.That(lab.TryPlan(new LabAction(1,LabActionKind.Wait,10)),Is.True);
            lab.ClearPlan();
            Assert.That(Snapshot(lab.Draft),Is.EqualTo(original));
            Assert.That(Snapshot(lab.Preview()),Is.EqualTo(expected));
            Assert.That(BattleInstinct.FillPlan(lab,new[]{P(InstinctFocus.Assault),P(InstinctFocus.Survival),P(InstinctFocus.Elemental)}),Is.EqualTo(3));
            var forecast=lab.Preview();
            Assert.That(lab.Commit(),Is.True);
            Assert.That(Snapshot(lab.Current),Is.EqualTo(Snapshot(forecast)));
            Assert.That(Snapshot(lab.Draft),Is.EqualTo(Snapshot(lab.Current)));
            Assert.That(lab.Plan.Count,Is.Zero);
            Assert.That(Snapshot(initialDraft),Is.EqualTo(original));
            Assert.That(Snapshot(initialForecast),Is.EqualTo(expected));
            Assert.That(lab.Preview().Round,Is.GreaterThan(lab.Current.Round));
        }

        [Test]
        public void PlainForecastReportsBothBondParticipantsAndActualReactionCounts()
        {
            var lab=new TacticalLab(Team(),bonds:new[]{new LabBondLink(0,1,LabBondKind.Guard)});
            var initial=LabForecastSummary.For(lab);
            Assert.That(initial.PlannedAllies,Is.Zero);
            Assert.That(initial.LivingAllies,Is.EqualTo(3));
            Assert.That(initial.Complete,Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Bond,10,partner:1)),Is.True);
            Assert.That(LabForecastSummary.For(lab).PlannedAllies,Is.EqualTo(2));
            Assert.That(lab.Undo(),Is.True);
            Assert.That(LabForecastSummary.For(lab).PlannedAllies,Is.Zero);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Fire)),Is.True);
            Assert.That(LabForecastSummary.For(lab).Reactions,Is.EqualTo(1));
            Assert.That(lab.TryPlan(new LabAction(1,LabActionKind.Wait,10)),Is.True);
            Assert.That(lab.TryPlan(new LabAction(2,LabActionKind.Wait,15)),Is.True);
            var summary=LabForecastSummary.For(lab);
            Assert.That(summary.Complete,Is.True);
            Assert.That(summary.PlannedAllies,Is.EqualTo(3));
            Assert.That(summary.Reactions,Is.EqualTo(1));
            Assert.That(lab.Current.Units.Sum(u=>u.Reactions),Is.Zero);
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.Units.Where(u=>!u.Enemy).Sum(u=>u.Reactions),Is.EqualTo(summary.Reactions));
        }

        [Test]
        public void PlainForecastUsesActualHpLossAndDoesNotCountUncommittedActions()
        {
            var lab=new TacticalLab(new[]{LabDragon.Sample("emberling")});
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Move,6)),Is.True);
            Assert.That(lab.Commit(),Is.True);
            var before=lab.Current;
            var actor=before.Units[0];
            var target=before.Units.First(u=>u.Enemy&&u.Alive&&TacticalLab.Distance(actor.Cell,u.Cell)<=3);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,target.Cell,ElementType.Fire,LabForm.Bolt,LabEffect.Ward)),Is.True);
            var forecast=lab.Preview();var summary=LabForecastSummary.For(lab);
            Assert.That(summary.EnemyHpLost,Is.EqualTo(forecast.Units.Where(u=>u.Enemy).Sum(u=>u.DamageTaken)-before.Units.Where(u=>u.Enemy).Sum(u=>u.DamageTaken)));
            Assert.That(summary.AllyHpLost,Is.EqualTo(forecast.Units[0].DamageTaken-before.Units[0].DamageTaken));
            Assert.That(summary.AllyHealing,Is.EqualTo(forecast.Units[0].HealingReceived-before.Units[0].HealingReceived));
            Assert.That(summary.EnemyHpLost,Is.GreaterThan(0));
            Assert.That(Snapshot(lab.Current),Is.EqualTo(Snapshot(before)));
        }

        [Test]
        public void FullSuggestedMatchIsBoundedAndRepeatable()
        {
            string Run()
            {
                var lab=new TacticalLab(Team(),LabScenario.RiverCrossing);
                var profiles=new[]{P(InstinctFocus.Objective),P(InstinctFocus.Survival),P(InstinctFocus.Elemental)};
                int rounds=0;
                while(lab.Current.Outcome==LabOutcome.Ongoing&&rounds++<TacticalLab.MaxRounds)
                {
                    BattleInstinct.FillPlan(lab,profiles);
                    Assert.That(lab.Ready,Is.True);
                    Assert.That(lab.Commit(),Is.True);
                }
                Assert.That(lab.Current.Outcome,Is.Not.EqualTo(LabOutcome.Ongoing));
                Assert.That(BattleInstinct.FillPlan(lab,profiles),Is.Zero);
                return Snapshot(lab.Current);
            }
            Assert.That(Run(),Is.EqualTo(Run()));
        }
    }
}
