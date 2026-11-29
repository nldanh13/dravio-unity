using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Docs/DRAVIO_COZY_EXTRAS_SPEC.md: island props (2), photo mode (3), zen mode (4).</summary>
    public sealed class CozyExtrasPolicyTests
    {
        const long T0=1_793_520_000_000;
        static GameState Fresh()=>InitialStateFactory.Create("cozy",T0,Rng.Create(13));

        [Test]
        public void DecorationPlacement_RejectsHabitatPlotOverlap()
        {
            foreach(var plot in DioramaPresentationConfig.Plots)
            {
                // Centre and every corner of each of the 12 plots (rotated squares), plus the prop margin outside the edge.
                Assert.That(IslandPropPlacementPolicy.Check(plot.Centre.X,plot.Centre.Y,plot.Centre.Z,true),Is.EqualTo(IslandPropPlacementPolicy.Block.HabitatPlot),plot.Id);
                double yaw=plot.Yaw*System.Math.PI/180;float h=plot.Size*.5f+.3f;
                foreach(var (lx,lz) in new[]{(h,h),(-h,h),(h,-h),(-h,-h)})
                {
                    float x=plot.Centre.X+(float)(lx*System.Math.Cos(yaw)+lz*System.Math.Sin(yaw)),z=plot.Centre.Z+(float)(-lx*System.Math.Sin(yaw)+lz*System.Math.Cos(yaw));
                    Assert.That(IslandPropPlacementPolicy.InPlot(plot,x,z),Is.True,plot.Id+" corner");
                }
                Assert.That(IslandPropPlacementPolicy.InPlot(plot,plot.Centre.X+plot.Size,plot.Centre.Z+plot.Size),Is.False,plot.Id+" well outside");
            }
            // Main path to the Sun Archway and water are blocked; aquatic props may go on water.
            Assert.That(IslandPropPlacementPolicy.Check(0f,0f,3.5f,false),Is.EqualTo(IslandPropPlacementPolicy.Block.MainPath));
            Assert.That(IslandPropPlacementPolicy.Check(9.5f,-.4f,-7.5f,false),Is.EqualTo(IslandPropPlacementPolicy.Block.Water));
            Assert.That(IslandPropPlacementPolicy.Check(9.5f,-.4f,-7.5f,true),Is.EqualTo(IslandPropPlacementPolicy.Block.None));
            // A free meadow spot is fine, and with the save: starter lantern OK, the swing still locked, a used cell taken.
            var s=Fresh();
            Assert.That(IslandPropPlacementPolicy.Check(s,"DEC_StoneLantern",-6f,0f,2f),Is.EqualTo(IslandPropPlacementPolicy.Block.None));
            Assert.That(IslandPropPlacementPolicy.Check(s,"DEC_FlowerSwing",-6f,0f,2f),Is.EqualTo(IslandPropPlacementPolicy.Block.Locked));
            var r=CommandDispatcher.Dispatch(s,new PlaceIslandPropCommand("p1","DEC_StoneLantern",IslandPropPlacementPolicy.SnapMm(-6.2f),0,IslandPropPlacementPolicy.SnapMm(2.1f),IslandPropPlacementPolicy.Rotate(0)),new FixedClock(T0));
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            Assert.That(r.State.PlayerProgress.IslandProps.Single(),Is.EqualTo(new IslandPropPlacement("DEC_StoneLantern",-6000,0,2000,45)));
            Assert.That(IslandPropPlacementPolicy.Check(r.State,"DEC_WoodSignpost",-6f,0f,2f),Is.EqualTo(IslandPropPlacementPolicy.Block.CellTaken));
            Assert.That(IslandPropPlacementPolicy.Rotate(315),Is.EqualTo(0));
            Assert.That(IslandPropPlacementPolicy.Tray(s,true).Take(2).All(t=>t.unlocked),Is.True,"unlocked props first");
        }

        [Test]
        public void PhotoAndZenMode_RestoreExactCameraBoundsOnExit()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow);
            rig.Limits=SanctuaryStageEvaluator.Limits(SanctuaryStage.Act1B_Greenhouse);
            rig.Pan(120f,-40f,1080f);
            for(int i=0;i<200;i++)rig.Step(1/60f);
            var before=new CozyViewSnapshot(rig.Limits,rig.Current,2,1,true,true,SanctuaryStage.Act1B_Greenhouse);
            var session=new CozyViewSession();

            foreach(var mode in new[]{CozyViewMode.Photo,CozyViewMode.Zen})
            {
                Assert.That(session.Enter(mode,before),Is.True);
                Assert.That(session.Enter(CozyViewMode.Photo,default),Is.False,"one mode at a time");
                var view=PhotoModePolicy.From(rig.Current);
                for(int i=0;i<300;i++)
                {
                    var rigPose=rig.Step(1/60f);
                    var shown=mode==CozyViewMode.Photo
                        ?PhotoModePolicy.Apply(rigPose,view=PhotoModePolicy.Drag(view,400f,900f,1080f))
                        :ZenModePolicy.Drift(rigPose,i*10f);
                    if(mode==CozyViewMode.Photo)
                    {
                        Assert.That(shown.Pitch,Is.InRange(PhotoModePolicy.MinPitch,PhotoModePolicy.MaxPitch));
                        Assert.That(shown.Yaw-rigPose.Yaw,Is.InRange(-PhotoModePolicy.MaxYawOffset,PhotoModePolicy.MaxYawOffset));
                        Assert.That(shown.Fov,Is.InRange(PhotoModePolicy.MinFov,PhotoModePolicy.MaxFov));
                    }
                }
                Assert.That(session.Exit(out var restore),Is.True);
                Assert.That(restore,Is.EqualTo(before),"weather, light, HUD and stage come back as they were");
                Assert.That(new CozyViewSnapshot(rig.Limits,rig.Current,2,1,true,true,SanctuaryStage.Act1B_Greenhouse),Is.EqualTo(before),mode+": rig pan bounds and pose untouched");
                Assert.That(session.Exit(out _),Is.False);
            }
            Assert.That(PhotoModePolicy.Clamp(new PhotoModePolicy.View(5f,-90f,60f,3f)).Fov,Is.EqualTo(36f));
        }

        [Test]
        public void Zen_widget_follows_the_domain_focus_session()
        {
            Assert.That(ZenModePolicy.PhaseOf(true,60_000,0,T0),Is.EqualTo(ZenModePolicy.Phase.Focus));
            Assert.That(ZenModePolicy.PhaseOf(true,0,0,T0),Is.EqualTo(ZenModePolicy.Phase.Ready));
            Assert.That(ZenModePolicy.PhaseOf(false,0,T0+1000,T0),Is.EqualTo(ZenModePolicy.Phase.Break));
            Assert.That(ZenModePolicy.Widget(ZenModePolicy.Phase.Focus,FocusRules.SessionMs,0,8,true),Is.EqualTo("Tập trung 25:00"));
            Assert.That(ZenModePolicy.Clock(61_001),Is.EqualTo("01:02"));
            Assert.That(PhotoModePolicy.FileName(new System.DateTime(2026,11,29,14,30,5)),Is.EqualTo("Dravio_20261129_143005.png"));
            Assert.That(PhotoModePolicy.PostcardTitle("  ",true),Is.EqualTo("Khu bảo tồn của tôi"));
        }
    }
}
