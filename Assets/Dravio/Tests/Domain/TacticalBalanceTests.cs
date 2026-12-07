using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    // Fixed practice scenarios, not estimates of human win rates.
    public sealed class TacticalBalanceTests
    {
        static readonly LabScenario[] Maps={LabScenario.MeadowDuel,LabScenario.ShrineGuard,LabScenario.RiverCrossing};
        static readonly InstinctFocus[] Focuses={InstinctFocus.Balanced,InstinctFocus.Assault,InstinctFocus.Survival,InstinctFocus.Elemental,InstinctFocus.Objective};
        static readonly string[][] Teams={
            new[]{"emberling","droplet","zephyr"},
            new[]{"emberling","sprout","droplet"},
            new[]{"steamdrake","mossback","sparkwing"},
            new[]{"celestia","aurorawing","gaia"}
        };
        static readonly string[] Names={"common-mixed","common-ground","rare-mixed","celestial-mixed"};

        static LabDragon[] Build(string[] ids,int level=10,LabRelic relic=LabRelic.None,int slot=0,bool inherited=false)
        {
            var team=new LabDragon[ids.Length];
            for(int i=0;i<ids.Length;i++)
            {
                var p=GeneCircuitProfile.From(SpeciesCatalog.Get(ids[i]),level,
                    inherited&&ids[i]=="celestia"?new DragonSkillState{InheritedElemental="crystal_shield"}:null);
                team[i]=LabDragon.WithCircuit(ids[i],p,p.Default()).WithRelic(i==slot?relic:LabRelic.None);
            }
            return team;
        }
        sealed class Trial
        {
            public LabOutcome Outcome;
            public int Rounds,Commands,Evaluated,Peak,Hp,Damage,Reactions,RelicUses,Survivors,Bonds;
            public string Signature;
        }
        static string Signature(LabBoard b)=>b.Round+"|"+b.Outcome+"|"+b.ObjectiveProgress+"|"+b.UsedBondMask+"|"+b.PracticedPairMask+"|"+
            string.Join(";",b.Units.Select(u=>u.Id+":"+u.Cell+":"+u.Hp+":"+u.Shield+":"+u.Weakened+":"+u.DamageDealt+":"+u.DamageTaken+":"+u.HealingReceived+":"+u.ShieldAbsorbed+":"+u.Reactions+":"+u.Actions+":"+u.BondActions+":"+u.RelicUses))+"|"+
            string.Join(";",Enumerable.Range(0,25).Select(i=>b.Terrain(i)+":"+b.Surface(i)+":"+b.Remaining(i)));
        static Trial Run(LabDragon[] team,LabScenario map,InstinctFocus focus,LabBondLink[] links=null)
        {
            var lab=new TacticalLab(team,map,links);
            var profile=new InstinctProfile(focus,links==null?InstinctBond.Never:InstinctBond.Allowed);
            var profiles=Enumerable.Repeat(profile,team.Length).ToArray();
            var row=new Trial();
            while(lab.Current.Outcome==LabOutcome.Ongoing&&row.Rounds<TacticalLab.MaxRounds)
            {
                for(int actor=0;actor<team.Length;actor++)
                {
                    var draft=lab.Draft;
                    if(!draft.Units[actor].Alive||lab.HasActed(actor))continue;
                    Assert.That(BattleInstinct.TrySuggest(lab,actor,profiles,out var choice),Is.True);
                    Assert.That(choice.Evaluated,Is.InRange(1,126));
                    row.Evaluated+=choice.Evaluated;row.Peak=Math.Max(row.Peak,choice.Evaluated);
                    Assert.That(lab.TryPlan(choice.Action),Is.True);
                    row.Commands++;
                }
                Assert.That(lab.Ready,Is.True);
                var forecast=lab.Preview();
                Assert.That(lab.Commit(),Is.True);
                Assert.That(Signature(lab.Current),Is.EqualTo(Signature(forecast)));
                row.Rounds++;
            }
            var end=lab.Current;
            Assert.That(end.Outcome,Is.Not.EqualTo(LabOutcome.Ongoing));
            Assert.That(row.Rounds,Is.InRange(1,TacticalLab.MaxRounds));
            Assert.That(row.Commands,Is.LessThanOrEqualTo(team.Length*row.Rounds));
            row.Outcome=end.Outcome;
            foreach(var u in end.Units.Where(u=>!u.Enemy))
            {
                row.Hp+=u.Hp;row.Damage+=u.DamageDealt;row.Reactions+=u.Reactions;
                row.RelicUses+=u.RelicUses;row.Bonds+=u.BondActions;if(u.Alive)row.Survivors++;
            }
            row.Signature=Signature(end)+"|"+row.Rounds+"|"+row.Commands+"|"+row.Evaluated+"|"+row.Peak;
            return row;
        }
        static void Print(string suite,string team,LabScenario map,InstinctFocus focus,string variant,Trial r)
        {
            TestContext.Progress.WriteLine(string.Join(",",new object[]{"DRAVIO_BALANCE",suite,team,map,focus,variant,r.Outcome,r.Rounds,r.Commands,r.Evaluated,r.Peak,r.Hp,r.Survivors,r.Damage,r.Reactions,r.RelicUses,r.Bonds}));
        }
        static void Summary(string suite,List<Trial> rows,Stopwatch timer)
        {
            TestContext.Progress.WriteLine("DRAVIO_BALANCE_SUMMARY,"+suite+",matches="+rows.Count+
                ",wins="+rows.Count(r=>r.Outcome==LabOutcome.Won)+",losses="+rows.Count(r=>r.Outcome==LabOutcome.Lost)+
                ",draws="+rows.Count(r=>r.Outcome==LabOutcome.Draw)+",mean_rounds="+rows.Average(r=>r.Rounds).ToString("F2",CultureInfo.InvariantCulture)+
                ",peak_candidates="+rows.Max(r=>r.Peak)+",elapsed_ms="+timer.ElapsedMilliseconds);
        }
        [Test]
        public void FixedTeamMapAndFocusMatrix()
        {
            var timer=Stopwatch.StartNew();var rows=new List<Trial>();
            for(int t=0;t<Teams.Length;t++)foreach(var map in Maps)foreach(var focus in Focuses)
            {
                var r=Run(Build(Teams[t]),map,focus);rows.Add(r);
                Print("team-focus",Names[t],map,focus,"default-circuits",r);
            }
            Assert.That(rows.Count,Is.EqualTo(60));Summary("team-focus",rows,timer);
        }
        [Test]
        public void RelicPairsKeepTeamMapFocusAndEquipmentSlotFixed()
        {
            var timer=Stopwatch.StartNew();var rows=new List<Trial>();
            foreach(var map in Maps)foreach(var relic in (LabRelic[])Enum.GetValues(typeof(LabRelic)))
            {
                var r=Run(Build(Teams[0],relic:relic,slot:2),map,InstinctFocus.Balanced);
                rows.Add(r);Print("relic","common-mixed",map,InstinctFocus.Balanced,relic.ToString(),r);
                if(relic==LabRelic.None)Assert.That(r.RelicUses,Is.Zero);
            }
            Assert.That(rows.Count,Is.EqualTo(18));Summary("relic",rows,timer);
        }
        [Test]
        public void StartingOrderSensitivityAndEarlyGameAccess()
        {
            var timer=Stopwatch.StartNew();var rows=new List<Trial>();
            int[][] orders={new[]{0,1,2},new[]{0,2,1},new[]{1,0,2},new[]{1,2,0},new[]{2,0,1},new[]{2,1,0}};
            foreach(var map in Maps)foreach(var order in orders)
            {
                var ids=order.Select(i=>Teams[0][i]).ToArray();
                var r=Run(Build(ids,1),map,InstinctFocus.Balanced);rows.Add(r);
                Print("order-lv1","common-mixed",map,InstinctFocus.Balanced,string.Join("-",order),r);
            }
            Assert.That(rows.Count,Is.EqualTo(18));Summary("order-lv1",rows,timer);
        }
        [Test]
        public void InheritanceAndBondPairedComparisons()
        {
            var timer=Stopwatch.StartNew();var rows=new List<Trial>();
            foreach(var map in Maps)
            {
                foreach(bool inherited in new[]{false,true})
                {
                    var r=Run(Build(Teams[3],inherited:inherited),map,InstinctFocus.Balanced);
                    rows.Add(r);Print("inheritance","celestial-mixed",map,InstinctFocus.Balanced,inherited?"inherited-water":"native",r);
                }
                foreach(bool bonded in new[]{false,true})
                {
                    var r=Run(Build(Teams[0]),map,InstinctFocus.Survival,bonded?new[]{new LabBondLink(0,1,LabBondKind.Guard)}:null);
                    rows.Add(r);Print("bond","common-mixed",map,InstinctFocus.Survival,bonded?"guard":"none",r);
                    if(!bonded)Assert.That(r.Bonds,Is.Zero);
                }
            }
            Assert.That(rows.Count,Is.EqualTo(12));Summary("paired",rows,timer);
        }
        [Test]
        public void RiverCommonBalancedBaselineDoesNotRegress()
        {
            // The recorded T06.6 baseline lost both level-10 Common Balanced trials at round 12.
            // Require at least one actual objective victory; log both for review.
            var rows=new List<Trial>();
            for(int i=0;i<2;i++)
            {
                var r=Run(Build(Teams[i]),LabScenario.RiverCrossing,InstinctFocus.Balanced);
                rows.Add(r);
                TestContext.Progress.WriteLine("DRAVIO_RIVER_REGRESSION,"+Names[i]+","+r.Outcome+","+r.Rounds+","+r.Peak);
            }
            Assert.That(rows.Count(r=>r.Outcome==LabOutcome.Won),Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void SameConfigurationRepeatsExactlyAndSandboxHasBoundedSearch()
        {
            var team=Build(Teams[0]);var a=Run(team,LabScenario.MeadowDuel,InstinctFocus.Balanced);
            var b=Run(team,LabScenario.MeadowDuel,InstinctFocus.Balanced);
            Assert.That(a.Signature,Is.EqualTo(b.Signature));
            var lab=new TacticalLab(new[]{new LabDragon("four",new[]{ElementType.Fire,ElementType.Water,ElementType.Nature,ElementType.Sky})});
            Assert.That(BattleInstinct.TrySuggest(lab,0,null,out var suggestion),Is.True);
            Assert.That(suggestion.Evaluated,Is.InRange(1,976));
            Assert.That(lab.CanPlan(suggestion.Action),Is.True);
            TestContext.Progress.WriteLine("DRAVIO_BALANCE_SANDBOX,legal_candidates="+suggestion.Evaluated);
        }
    }
}
