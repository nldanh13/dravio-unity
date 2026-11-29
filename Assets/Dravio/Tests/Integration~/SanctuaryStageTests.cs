using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Prerequisite-driven visual stages (Docs/DRAVIO_PROGRESSION_AND_STORY_SCRIPT.md).</summary>
    public sealed class SanctuaryStageTests
    {
        static SanctuaryProgressSnapshot.Builder Fresh()=>new SanctuaryProgressSnapshot.Builder();

        /// <summary>Everything needed for <paramref name="stage"/> and every stage before it, gates included.</summary>
        static SanctuaryProgressSnapshot.Builder Through(SanctuaryStage stage)
        {
            var b=Fresh();var plots=new List<string>();var research=new List<string>();var gates=new List<string>();
            void Need(SanctuaryStage s,Action a){if(stage>=s)a();}
            Need(SanctuaryStage.Act0B_FirstHome,()=>{b.HatchedDragons=1;b.FeedActions=1;b.TotalDragons=1;plots.Add("PLOT_M01");});
            Need(SanctuaryStage.Act1A_MeadowCompanion,()=>{b.SanctuaryLevel=2;b.TotalDragons=2;plots.Add("PLOT_M02");});
            Need(SanctuaryStage.Act1B_Greenhouse,()=>{b.SanctuaryLevel=3;b.AdultDragons=2;plots.Add("PLOT_M03");});
            Need(SanctuaryStage.Act2A_CoastalMangrove,()=>{b.SanctuaryLevel=4;research.Add(SanctuaryStageEvaluator.ResearchAncientStream);});
            Need(SanctuaryStage.Act2B_CoralReef,()=>{b.SanctuaryLevel=5;b.WaterDragons=1;plots.Add("PLOT_A01");});
            Need(SanctuaryStage.Act3_AbyssCrystal,()=>{b.SanctuaryLevel=7;b.WaterDragons=2;b.ResolvedHealthEvents=1;plots.Add("PLOT_A02");plots.Add("PLOT_A03");});
            Need(SanctuaryStage.Act4A_SunGateWindmill,()=>{b.SanctuaryLevel=9;b.UniqueSpeciesCount=4;plots.Add("PLOT_A04");research.Add(SanctuaryStageEvaluator.ResearchSunGate);});
            Need(SanctuaryStage.Act4B_TwinSkyIslands,()=>{b.SanctuaryLevel=11;b.SkyDragons=1;plots.Add("PLOT_S01");});
            Need(SanctuaryStage.Act5_AstralPortal,()=>{b.SanctuaryLevel=13;b.SkyDragons=2;b.RareOrHybridDragons=1;plots.Add("PLOT_S02");plots.Add("PLOT_S03");research.Add(SanctuaryStageEvaluator.ResearchAstralChart);});
            Need(SanctuaryStage.Act6_RuinsAndFullView,()=>{b.SanctuaryLevel=15;b.AdultElementVariety=3;plots.Add("PLOT_M04");});
            foreach(var s in SanctuaryStageEvaluator.All)if(s<=stage && SanctuaryStageEvaluator.RequiresGate(s))gates.Add(SanctuaryStageEvaluator.GateId(s));
            b.BuiltPlotIds=plots;b.CompletedResearchIds=research;b.ClearedGateIds=gates;
            return b;
        }

        [Test] public void EveryStageIsReachedByExactlyItsPrerequisites()
        {
            Assert.That(SanctuaryStageEvaluator.EvaluateHighestUnlockedStage(Fresh().Build()),Is.EqualTo(SanctuaryStage.Act0_FirstEgg),"new save");
            foreach(var stage in SanctuaryStageEvaluator.All)
                Assert.That(SanctuaryStageEvaluator.EvaluateHighestUnlockedStage(Through(stage).Build()),Is.EqualTo(stage),stage.ToString());
            Assert.That(SanctuaryStageEvaluator.Requirements(SanctuaryStage.Act6_RuinsAndFullView,Through(SanctuaryStage.Act6_RuinsAndFullView).Build()).Single(r=>r.Id=="total_plots").Current,Is.GreaterThanOrEqualTo(10));
        }

        [Test] public void StrictChainNeverSkipsAStage()
        {
            // Everything for the sky, but only one meadow plot built: Act1A needs two, so it stops at Act0B.
            var b=Through(SanctuaryStage.Act5_AstralPortal);
            b.BuiltPlotIds=b.BuiltPlotIds.Where(p=>p!="PLOT_M02" && p!="PLOT_M03").ToList();
            Assert.That(SanctuaryStageEvaluator.EvaluateHighestUnlockedStage(b.Build()),Is.EqualTo(SanctuaryStage.Act0B_FirstHome));
            // Feeding is part of Act0B; without it nothing past the first egg opens.
            b=Through(SanctuaryStage.Act6_RuinsAndFullView);b.FeedActions=0;
            Assert.That(SanctuaryStageEvaluator.EvaluateHighestUnlockedStage(b.Build()),Is.EqualTo(SanctuaryStage.Act0_FirstEgg));
        }

        [Test] public void BigZonesWaitForThePlayerToClearTheVeil()
        {
            var b=Through(SanctuaryStage.Act2A_CoastalMangrove);
            b.ClearedGateIds=Array.Empty<string>();
            var s=b.Build();
            Assert.That(SanctuaryStageEvaluator.EvaluateHighestUnlockedStage(s),Is.EqualTo(SanctuaryStage.Act1B_Greenhouse));
            Assert.That(SanctuaryStageEvaluator.CanUnlockNext(s,out var next),Is.True);
            Assert.That(next,Is.EqualTo(SanctuaryStage.Act2A_CoastalMangrove));
            Assert.That(SanctuaryStageEvaluator.VeilOfGate(next),Is.EqualTo("Veil_Zone2_Upper"));
            Assert.That(SanctuaryStageEvaluator.CanUnlockNext(Through(SanctuaryStage.Act2A_CoastalMangrove).Build(),out _),Is.False,"Act2B has no gate and is not met yet");
            Assert.That(SanctuaryStageEvaluator.All.Where(SanctuaryStageEvaluator.RequiresGate),Is.EqualTo(new[]{
                SanctuaryStage.Act2A_CoastalMangrove,SanctuaryStage.Act3_AbyssCrystal,SanctuaryStage.Act4A_SunGateWindmill,SanctuaryStage.Act5_AstralPortal,SanctuaryStage.Act6_RuinsAndFullView}));
        }

        [Test] public void LockedVeilChecklistMatchesTheScriptExample()
        {
            // Script section 4: at Act1B with level 4 but the research not done.
            var b=Through(SanctuaryStage.Act1B_Greenhouse);b.SanctuaryLevel=4;
            var list=SanctuaryStageEvaluator.Requirements(SanctuaryStage.Act2A_CoastalMangrove,b.Build());
            Assert.That(list.Select(r=>r.ToString()),Is.EqualTo(new[]{"[x] Sanctuary level 4/4","[ ] Research complete: Ancient Stream 0/1"}));
            Assert.That(list[1].Label(true),Is.EqualTo("Hoàn thành nghiên cứu: Dòng Chảy Cổ Đại"));
            foreach(var stage in SanctuaryStageEvaluator.All.Skip(1))
                Assert.That(SanctuaryStageEvaluator.Requirements(stage,Fresh().Build()),Is.Not.Empty,stage.ToString());
        }

        [Test] public void CameraLimitsWidenStageByStageUpToSpecSection4()
        {
            DioramaStageLimits? prev=null;
            foreach(var stage in SanctuaryStageEvaluator.All)
            {
                var l=SanctuaryStageEvaluator.Limits(stage);
                if(prev is DioramaStageLimits p)
                {
                    Assert.That(l.MinX,Is.LessThanOrEqualTo(p.MinX),stage.ToString());Assert.That(l.MaxX,Is.GreaterThanOrEqualTo(p.MaxX),stage.ToString());
                    Assert.That(l.MinZ,Is.LessThanOrEqualTo(p.MinZ),stage.ToString());Assert.That(l.MaxZ,Is.GreaterThanOrEqualTo(p.MaxZ),stage.ToString());
                    Assert.That(l.MaxDistance,Is.GreaterThanOrEqualTo(p.MaxDistance),stage.ToString());
                }
                Assert.That(l.MinX,Is.GreaterThanOrEqualTo(DioramaCameraMath.BoundsMinX));Assert.That(l.MaxX,Is.LessThanOrEqualTo(DioramaCameraMath.BoundsMaxX));
                Assert.That(l.MinZ,Is.GreaterThanOrEqualTo(DioramaCameraMath.BoundsMinZ));Assert.That(l.MaxZ,Is.LessThanOrEqualTo(DioramaCameraMath.BoundsMaxZ));
                foreach(var a in DioramaCameraMath.All)
                    if(SanctuaryStageEvaluator.AnchorUnlocked(a,stage) && a!=DioramaAnchor.SkyAstral)
                        Assert.That(DioramaCameraMath.TargetOf(a).X,Is.InRange(l.MinX,l.MaxX),$"{a} framed at {stage}");
                prev=l;
            }
            var act0=SanctuaryStageEvaluator.Limits(SanctuaryStage.Act0_FirstEgg);
            Assert.That((act0.MaxX-act0.MinX,act0.MaxDistance),Is.EqualTo((20f,28f)),"Meadow_Intro: pan ±10 m, 28 m");
            var act6=SanctuaryStageEvaluator.Limits(SanctuaryStage.Act6_RuinsAndFullView);
            Assert.That((act6.MinX,act6.MaxX,act6.MinZ,act6.MaxZ,act6.MaxDistance),Is.EqualTo((-38f,44f,-26f,36f,70f)));
            Assert.That(SanctuaryStageEvaluator.AnchorUnlocked(DioramaAnchor.Overview,SanctuaryStage.Act5_AstralPortal),Is.False,"Overview opens last");
            Assert.That(SanctuaryStageEvaluator.AnchorUnlocked(DioramaAnchor.Overview,SanctuaryStage.Act6_RuinsAndFullView),Is.True);
        }

        [Test] public void IntroCameraIsTheCloseMeadowView()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow){Limits=SanctuaryStageEvaluator.Limits(SanctuaryStage.Act0_FirstEgg)};
            rig.Focus(DioramaAnchor.Meadow,0f);
            var pose=rig.Step(0f);
            Assert.That(pose.Distance,Is.EqualTo(28f));
            Assert.That(pose.Fov,Is.EqualTo(26f).Within(1e-4f));
            for(int i=0;i<300;i++){rig.Pan(400,-400,1080);rig.Step(1/60f);}
            Assert.That(rig.Current.Target.X,Is.InRange(-10f,10f));Assert.That(rig.Current.Target.Z,Is.InRange(-9f,11f));
            for(int i=0;i<40;i++)rig.ZoomBy(1.3f);
            Assert.That(rig.GoalDistance,Is.EqualTo(28f),"no zoom-out past the intro view");
            rig.Limits=SanctuaryStageEvaluator.Limits(SanctuaryStage.Act6_RuinsAndFullView);
            for(int i=0;i<40;i++)rig.ZoomBy(1.3f);
            Assert.That(rig.GoalDistance,Is.EqualTo(70f));
        }

        [Test] public void PlotsAndVeilsOpenWithTheirStages()
        {
            var empty=Fresh().Build();
            Assert.That(SanctuaryStageEvaluator.OpenPlots(SanctuaryStage.Act0_FirstEgg,empty),Is.EqualTo(new[]{"PLOT_M01"}));
            var all=SanctuaryStageEvaluator.OpenPlots(SanctuaryStage.Act6_RuinsAndFullView,empty);
            Assert.That(all,Is.EquivalentTo(DioramaPresentationConfig.Plots.Select(p=>p.Id)),"all 12 plots of spec 2.3");
            Assert.That(SanctuaryStageEvaluator.OpenPlots(SanctuaryStage.Act2B_CoralReef,empty),Does.Not.Contain("PLOT_A03"));
            var withA02=Fresh();withA02.BuiltPlotIds=new[]{"PLOT_A02"};
            Assert.That(SanctuaryStageEvaluator.OpenPlots(SanctuaryStage.Act2B_CoralReef,withA02.Build()),Does.Contain("PLOT_A03"),"building A02 opens A03");
            foreach(var veil in SanctuaryStageEvaluator.Veils)
            {
                float prev=2f;
                foreach(var stage in SanctuaryStageEvaluator.All)
                {
                    float c=SanctuaryStageEvaluator.VeilCoverage(veil,stage);
                    Assert.That(c,Is.LessThanOrEqualTo(prev),$"{veil} never closes again at {stage}");prev=c;
                }
                Assert.That(SanctuaryStageEvaluator.VeilCoverage(veil,SanctuaryStage.Act0_FirstEgg),Is.EqualTo(1f));
                Assert.That(SanctuaryStageEvaluator.VeilCoverage(veil,SanctuaryStage.Act6_RuinsAndFullView),Is.EqualTo(0f));
            }
            Assert.That(SanctuaryStageEvaluator.VeilCoverage("Veil_Zone2_Upper",SanctuaryStage.Act1B_Greenhouse),Is.EqualTo(.7f),"thins 30%");
            Assert.That(SanctuaryStageEvaluator.AstralMask(SanctuaryStage.Act4A_SunGateWindmill),Is.EqualTo(.15f));
            Assert.That(SanctuaryStageEvaluator.AstralMask(SanctuaryStage.Act4B_TwinSkyIslands),Is.EqualTo(.35f));
            Assert.That(SanctuaryStageEvaluator.AstralMask(SanctuaryStage.Act5_AstralPortal),Is.EqualTo(1f));
        }

        [Test] public void VeilRevealSlidesEightMetresAndFadesOver22Seconds()
        {
            SanctuaryStageEvaluator.VeilReveal(0f,out float s0,out float a0);
            SanctuaryStageEvaluator.VeilReveal(SanctuaryStageEvaluator.VeilRevealSeconds,out float s1,out float a1);
            Assert.That((s0,a0,s1,a1),Is.EqualTo((0f,1f,8f,0f)));
            Assert.That(SanctuaryStageEvaluator.EaseInOutCubic(.5f),Is.EqualTo(.5f).Within(1e-6f));
            Assert.That(SanctuaryStageEvaluator.EaseInOutCubic(.1f),Is.LessThan(.01f),"eases in");
        }

        [Test] public void VisualsNeverContradictTheDomainWorlds()
        {
            Assert.That(SanctuaryStageEvaluator.ClampToWorld(SanctuaryStage.Act6_RuinsAndFullView,false,false),Is.EqualTo(SanctuaryStage.Act1B_Greenhouse));
            Assert.That(SanctuaryStageEvaluator.ClampToWorld(SanctuaryStage.Act6_RuinsAndFullView,true,false),Is.EqualTo(SanctuaryStage.Act3_AbyssCrystal));
            Assert.That(SanctuaryStageEvaluator.ClampToWorld(SanctuaryStage.Act0_FirstEgg,true,false),Is.EqualTo(SanctuaryStage.Act2A_CoastalMangrove));
            Assert.That(SanctuaryStageEvaluator.ClampToWorld(SanctuaryStage.Act0_FirstEgg,true,true),Is.EqualTo(SanctuaryStage.Act4A_SunGateWindmill));
            Assert.That(SanctuaryStageEvaluator.ClampToWorld(SanctuaryStage.Act5_AstralPortal,true,true),Is.EqualTo(SanctuaryStage.Act5_AstralPortal));
        }

        [Test] public void SnapshotFromANewSaveStartsAtTheFirstEgg()
        {
            var s=InitialStateFactory.Create("stage-new",1795000000000,Rng.Create(3));
            var snap=SanctuaryProgressSource.FromState(s);
            Assert.That(snap.TotalDragons,Is.EqualTo(s.Dragons.Count));
            Assert.That(snap.SanctuaryLevel,Is.EqualTo(1),"U8.1 player level 1 on a new save");
            var stage=SanctuaryProgressSource.StageOf(s);
            Assert.That(stage,Is.LessThanOrEqualTo(SanctuaryStage.Act0B_FirstHome));
            // Once the Domain opens the ocean the diorama shows it, whatever the visual chain says.
            s.FindZone("ocean").Unlocked=true;
            Assert.That(SanctuaryProgressSource.StageOf(s),Is.EqualTo(SanctuaryStage.Act2A_CoastalMangrove));
            Assert.That(SanctuaryProgressSource.Untracked,Does.Not.Contain("SanctuaryLevel"),"read from the U8.1 player level");
        }
    }
}
