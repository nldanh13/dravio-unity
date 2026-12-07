using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Dravio.Domain;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Diorama 3D: anchor camera rig, presentation contract, shared palette and the seven VFX prefabs.</summary>
    public sealed class DioramaIntegrationTests
    {
        static string Root
        {
            get
            {
                var dir=new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
                while(dir!=null && !Directory.Exists(Path.Combine(dir.FullName,"Assets","Dravio")))dir=dir.Parent;
                Assert.That(dir,Is.Not.Null,"repository root");
                return dir!.FullName;
            }
        }
        static JsonElement Layout=>JsonDocument.Parse(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory,"LabMaps","Phase1Layout.json"))).RootElement;
        static float F(JsonElement e,string name)=>(float)e.GetProperty(name).GetDouble();

        // ---------- Camera ----------

        [Test] public void SceneResolvedLocalPitchSurvivesPanZoomAndResetsToLegacyPreset()
        {
            var rig=new DioramaCameraRig();
            rig.FocusAt(DioramaAnchor.AquaticAbyss,new DioramaPoint(-12,-3,-8),44f,0f,28f,38f);
            Assert.That(rig.Step(0f).Pitch,Is.EqualTo(38f));
            rig.Pan(12f,-8f,1080f);
            rig.ZoomBy(.85f);
            for(int i=0;i<120;i++)rig.Step(1f/60);
            Assert.That(rig.Current.Pitch,Is.EqualTo(38f));
            rig.Focus(DioramaAnchor.Meadow,0f);
            Assert.That(rig.Step(0f).Pitch,Is.EqualTo(DioramaCameraMath.Pitch));
        }

        [Test] public void CompoundOverviewFitsScenePointsAndKeepsItsOwnPitch()
        {
            var points=new[]{new DioramaPoint(-30,-9,-22),new DioramaPoint(34,20,26),
                new DioramaPoint(30,-8,-18),new DioramaPoint(-15,10,12)};
            var center=new DioramaPoint(2,4,2);
            float distance=DioramaCameraMath.FitScenePoints(points,center,16f/9f,26f,34f);
            var rig=new DioramaCameraRig();
            rig.FocusAt(DioramaAnchor.Overview,center,distance,0f,34f,26f);
            Assert.That(rig.Step(1f).Pitch,Is.EqualTo(26f));
            Assert.That(rig.Current.Distance,Is.EqualTo(distance).Within(.001f));
            double p=26*Math.PI/180,y=DioramaCameraMath.Yaw*Math.PI/180,s=Math.Tan(34*Math.PI/360);
            foreach(var v in points)
            {
                double x=v.X-rig.Current.Position.X,h=v.Y-rig.Current.Position.Y,z=v.Z-rig.Current.Position.Z;
                double f=(x*Math.Sin(y)+z*Math.Cos(y))*Math.Cos(p)-h*Math.Sin(p);
                double right=x*Math.Cos(y)-z*Math.Sin(y);
                double up=(x*Math.Sin(y)+z*Math.Cos(y))*Math.Sin(p)+h*Math.Cos(p);
                Assert.That(Math.Abs(right)/(2*f*s*16/9),Is.LessThanOrEqualTo(.441));
                Assert.That(Math.Abs(up)/(2*f*s),Is.LessThanOrEqualTo(.401));
            }
            rig.Focus(DioramaAnchor.Overview,0f);
            Assert.That(rig.Step(1f).Pitch,Is.EqualTo(DioramaCameraMath.OverviewPitch));
        }

        [Test] public void AnchorsMatchSpecSection4AndTheApprovedLayout()
        {
            var anchors=Layout.GetProperty("anchors").EnumerateArray().ToList();
            Assert.That(anchors.Select(a=>a.GetProperty("id").GetString()),Is.EqualTo(DioramaCameraMath.All.Select(a=>a.ToString())));
            foreach(var a in anchors)
            {
                Assert.That(DioramaCameraMath.TryParse(a.GetProperty("id").GetString(),out var id),Is.True);
                var t=a.GetProperty("target");var pose=DioramaCameraMath.PoseOf(id);
                Assert.That((pose.Target.X,pose.Target.Y,pose.Target.Z),Is.EqualTo((F(t,"x"),F(t,"y"),F(t,"z"))),id.ToString());
                Assert.That(pose.Distance,Is.EqualTo(F(a,"distance")),id.ToString());
                float specFov=id==DioramaAnchor.Overview?34f:id==DioramaAnchor.Meadow?26f:28f;
                Assert.That(pose.Pitch,Is.EqualTo(id==DioramaAnchor.Overview?F(a,"pitch"):F(Layout,"pitch")));
                Assert.That(pose.Fov,Is.EqualTo(specFov),$"{id} FOV (spec 4)");
                Assert.That(pose.Fov,Is.InRange(DioramaCameraMath.MinFov,DioramaCameraMath.MaxFov));
                Assert.That(DioramaCameraMath.InBounds(pose.Target),Is.True,$"{id} target inside pan bounds");
            }
            Assert.That(DioramaCameraMath.Pitch,Is.EqualTo(F(Layout,"pitch")));
            Assert.That(DioramaCameraMath.Yaw,Is.EqualTo(F(Layout,"yaw")));
            Assert.That(DioramaCameraMath.NearClip,Is.EqualTo(F(Layout,"nearClip")));
            Assert.That(DioramaCameraMath.FarClip,Is.EqualTo(F(Layout,"farClip")));
            // Spec 4 locked values.
            Assert.That((DioramaCameraMath.Fov,DioramaCameraMath.MinFov,DioramaCameraMath.MaxFov),Is.EqualTo((28f,20f,34f)));
            Assert.That((DioramaCameraMath.DefaultDistance,DioramaCameraMath.MinDistance,DioramaCameraMath.MaxDistance),Is.EqualTo((58f,26f,72f)));
            Assert.That((DioramaCameraMath.Pitch,DioramaCameraMath.PitchNear,DioramaCameraMath.Yaw),Is.EqualTo((35.5f,29f,-38f)));
            Assert.That((DioramaCameraMath.BoundsMinX,DioramaCameraMath.BoundsMaxX,DioramaCameraMath.BoundsMinZ,DioramaCameraMath.BoundsMaxZ),Is.EqualTo((-38f,44f,-26f,36f)));
            Assert.That(DioramaCameraMath.SmoothTime,Is.EqualTo(.14f));
        }

        [Test] public void Act6OverviewFramesLandmarksAndPlotsBetweenHudBars()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow)
                {Limits=SanctuaryStageEvaluator.Limits(SanctuaryStage.Act6_RuinsAndFullView)};
            rig.Focus(DioramaAnchor.Overview,0f);
            var pose=rig.Step(0f);
            double pitch=pose.Pitch*Math.PI/180, yaw=pose.Yaw*Math.PI/180;
            double slope=Math.Tan(pose.Fov*Math.PI/360);
            var layout=Layout;
            foreach(var entry in layout.GetProperty("landmarks").EnumerateArray().Concat(layout.GetProperty("plots").EnumerateArray()))
            {
                var position=entry.GetProperty("position");var size=entry.GetProperty("size");
                double rotation=F(entry,"yaw")*Math.PI/180;
                foreach(int side in new[]{-1,1})
                foreach(int top in new[]{0,1})
                foreach(int end in new[]{-1,1})
                {
                    double dx=side*F(size,"x")/2,dz=end*F(size,"z")/2;
                    double x=F(position,"x")+dx*Math.Cos(rotation)+dz*Math.Sin(rotation)-pose.Position.X;
                    double y=F(position,"y")+top*F(size,"y")-pose.Position.Y;
                    double z=F(position,"z")-dx*Math.Sin(rotation)+dz*Math.Cos(rotation)-pose.Position.Z;
                    double forwardXZ=x*Math.Sin(yaw)+z*Math.Cos(yaw);
                    double depth=forwardXZ*Math.Cos(pitch)-y*Math.Sin(pitch);
                    double screenX=.5+(x*Math.Cos(yaw)-z*Math.Sin(yaw))/(2*depth*slope*16/9);
                    double screenY=.5+(forwardXZ*Math.Sin(pitch)+y*Math.Cos(pitch))/(2*depth*slope);
                    var id=entry.GetProperty("id").GetString();
                    Assert.That(depth,Is.InRange((double)DioramaCameraMath.NearClip,(double)DioramaCameraMath.FarClip),id);
                    Assert.That(screenX,Is.InRange(.05,.95),id);
                    Assert.That(screenY,Is.InRange(.12,.85),id);
                }
            }
        }

        [Test] public void ScenicOverviewPitchPersistsAfterFocusPanAndZoom()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow);
            rig.Focus(DioramaAnchor.Overview,0f);
            Assert.That(rig.Step(0f).Pitch,Is.EqualTo(23.5f));
            Assert.That(rig.Current.Distance,Is.EqualTo(148f));
            rig.Pan(70,30,1080);rig.ZoomBy(.9f);
            for(int i=0;i<120;i++)rig.Step(1f/60f);
            Assert.That(rig.Current.Pitch,Is.EqualTo(23.5f));
            rig.Focus(DioramaAnchor.Meadow,0f);
            Assert.That(rig.Step(0f).Pitch,Is.EqualTo(35.5f));
        }

        [Test] public void PoseLooksAtTheTargetFromTheAnchorDistance()
        {
            foreach(var id in DioramaCameraMath.All)
            {
                var pose=DioramaCameraMath.PoseOf(id);var p=pose.Position;var f=pose.Forward;
                float dx=pose.Target.X-p.X,dy=pose.Target.Y-p.Y,dz=pose.Target.Z-p.Z;
                Assert.That(Math.Sqrt(dx*dx+dy*dy+dz*dz),Is.EqualTo(pose.Distance).Within(1e-3));
                Assert.That(p.Y,Is.GreaterThan(pose.Target.Y),"camera sits above and looks down");
                Assert.That(f.X*f.X+f.Y*f.Y+f.Z*f.Z,Is.EqualTo(1f).Within(1e-5f));
            }
        }

        [Test] public void ScenicCameraEaseAndInterpolationStayWithinEndpointBounds()
        {
            var a=DioramaCameraMath.PoseOf(DioramaAnchor.Overview);
            var b=DioramaCameraMath.PoseOf(DioramaAnchor.SkyAstral);
            for(int i=0;i<=10000;i++)
            {
                float u=DioramaCameraMath.Ease(i/10000f);
                Assert.That(u,Is.InRange(0f,1f));
                Assert.That(DioramaCameraPose.Lerp(a,b,u).Fov,Is.InRange(28f,34f));
            }
            Assert.That(DioramaCameraPose.Lerp(a,b,1f).Fov,Is.EqualTo(b.Fov));
            Assert.That(DioramaCameraPose.Lerp(a,b,1f).Pitch,Is.EqualTo(b.Pitch));
        }

        [Test] public void FocusTravelsSmoothlyAndSettlesExactlyOnTheAnchor()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Overview);
            rig.Focus(DioramaAnchor.SkyAstral);
            Assert.That(rig.Travelling,Is.True);
            var start=DioramaCameraMath.PoseOf(DioramaAnchor.Overview).Position;
            var end=DioramaCameraMath.PoseOf(DioramaAnchor.SkyAstral).Position;
            double total=Dist(start,end),prev=0,maxStep=0;
            for(int i=0;i<200 && rig.Travelling;i++)
            {
                var pose=rig.Step(1f/60f);
                Assert.That(pose.Fov,Is.InRange(28f,34f),"FOV blends 34° → 28°");
                double travelled=Dist(start,pose.Position);
                Assert.That(travelled,Is.GreaterThanOrEqualTo(prev-1e-3),"monotonic, no overshoot");
                maxStep=Math.Max(maxStep,travelled-prev);prev=travelled;
            }
            Assert.That(rig.Travelling,Is.False,"arrives within the transition time");
            Assert.That(Dist(rig.Current.Position,end),Is.LessThan(1e-3));
            Assert.That(maxStep,Is.LessThan(total*.04),"no frame jumps more than 4% of the trip at 60 fps");
            Assert.That(DioramaCameraMath.Ease(0f),Is.EqualTo(0f));Assert.That(DioramaCameraMath.Ease(1f),Is.EqualTo(1f));
            Assert.That(DioramaCameraMath.Ease(.01f),Is.LessThan(.001f),"eases in");
        }

        [Test] public void RuinsFocusUsesTranslatedSceneBoundsAndResetsPanAndZoom()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Overview);
            // Representative bounds after the Zone 4 reframe, including the taller gate.
            var lo=new DioramaPoint(35,-9,-16);var hi=new DioramaPoint(55,7,2);
            var center=rig.Limits.Clamp(new DioramaPoint(45,-1,-7));
            float fov=DioramaCameraMath.RuinsFitFov(lo,hi,center,16f/9f);
            float d=DioramaCameraMath.RuinsFitDistance(lo,hi,center,16f/9f,fov);
            Assert.That(fov,Is.EqualTo(34f));
            Assert.That(d,Is.InRange(80f,83f));
            Assert.That(rig.Limits.ClampDistance(d,DioramaAnchor.RuinedPlateau),Is.EqualTo(d));
            Assert.That(SanctuaryStageEvaluator.Limits(SanctuaryStage.Act6_RuinsAndFullView).ClampDistance(d,DioramaAnchor.RuinedPlateau),Is.EqualTo(d));
            Assert.That(SanctuaryStageEvaluator.Limits(SanctuaryStage.Act0_FirstEgg).ClampDistance(d,DioramaAnchor.RuinedPlateau),Is.EqualTo(28f));
            rig.FocusAt(DioramaAnchor.RuinedPlateau,center,d,0f,fov);
            var pose=rig.Step(0f);
            Assert.That(Dist(pose.Target,center),Is.LessThan(1e-3));
            Assert.That(pose.Target.Z,Is.EqualTo(-7f));
            Assert.That(pose.Distance,Is.EqualTo(d).Within(1e-3));
            double pitch=pose.Pitch*Math.PI/180,yaw=pose.Yaw*Math.PI/180,slope=Math.Tan(pose.Fov*Math.PI/360);
            foreach(float xx in new[]{lo.X,hi.X})foreach(float yy in new[]{lo.Y,hi.Y})foreach(float zz in new[]{lo.Z,hi.Z})
            {
                double x=xx-pose.Position.X,y=yy-pose.Position.Y,z=zz-pose.Position.Z;
                double forwardXZ=x*Math.Sin(yaw)+z*Math.Cos(yaw);
                double depth=forwardXZ*Math.Cos(pitch)-y*Math.Sin(pitch);
                double sx=.5+(x*Math.Cos(yaw)-z*Math.Sin(yaw))/(2*depth*slope*16/9);
                double sy=.5+(forwardXZ*Math.Sin(pitch)+y*Math.Cos(pitch))/(2*depth*slope);
                Assert.That(sx,Is.InRange(.0999,.9001));
                Assert.That(sy,Is.InRange(.1799,.8201));
            }
            rig.Pan(160,20,1080);rig.ZoomBy(.8f);
            rig.FocusAt(DioramaAnchor.RuinedPlateau,center,d,0f,fov);
            Assert.That(Dist(rig.Step(0f).Target,center),Is.LessThan(1e-3));
            Assert.That(rig.Zoom,Is.EqualTo(1f));
            rig.Focus(DioramaAnchor.Meadow,0f);
            Assert.That(Dist(rig.Step(0f).Target,DioramaCameraMath.TargetOf(DioramaAnchor.Meadow)),Is.LessThan(1e-3));
        }

        [Test] public void RefocusMidFlightStartsFromTheCurrentPose()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow);
            rig.Focus(DioramaAnchor.AquaticAbyss);
            for(int i=0;i<20;i++)rig.Step(1f/60f);
            var mid=rig.Current.Position;
            rig.Focus(DioramaAnchor.RuinedPlateau);
            var next=rig.Step(1f/60f).Position;
            Assert.That(Dist(mid,next),Is.LessThan(.5),"no snap when the player taps another anchor mid-flight");
            for(int i=0;i<120;i++)rig.Step(1f/60f);
            Assert.That(rig.Anchor,Is.EqualTo(DioramaAnchor.RuinedPlateau));
            Assert.That(Dist(rig.Current.Target,DioramaCameraMath.TargetOf(DioramaAnchor.RuinedPlateau)),Is.LessThan(1e-3));
        }

        [Test] public void PanFollowsTheFingerAndNeverLeavesTheBounds()
        {
            var t=DioramaCameraMath.TargetOf(DioramaAnchor.Meadow);
            var right=DioramaCameraMath.Pan(t,100,0,1080,36f);
            // Camera right vector at yaw -38° is (cos, 0, -sin) = (0.79, 0, 0.62); dragging right moves the target against it.
            double along=(right.X-t.X)*Math.Cos(-38*Math.PI/180)+(right.Z-t.Z)*-Math.Sin(-38*Math.PI/180);
            Assert.That(along,Is.LessThan(0),"dragging right moves the view left");
            Assert.That(right.Y,Is.EqualTo(t.Y),"pan stays on the anchor height");
            var rig=new DioramaCameraRig(DioramaAnchor.SkyAstral);
            for(int i=0;i<400;i++){rig.Pan(-300,-300,1080);rig.Step(1/60f);}
            Assert.That(DioramaCameraMath.InBounds(rig.Current.Target),Is.True);
            for(int i=0;i<400;i++){rig.Pan(300,300,1080);rig.Step(1/60f);}
            Assert.That(DioramaCameraMath.InBounds(rig.Current.Target),Is.True);
            Assert.That(rig.Current.Target.X,Is.EqualTo(DioramaCameraMath.BoundsMinX).Or.EqualTo(DioramaCameraMath.BoundsMaxX).Or.InRange(DioramaCameraMath.BoundsMinX,DioramaCameraMath.BoundsMaxX));
        }

        [Test] public void EveryLandmarkAndPlotCanBeFramed()
        {
            // The target is clamped to the spec bounds; landmarks just past them (the Astral Portal) stay within 6 m.
            foreach(var group in new[]{"landmarks","plots"})
                foreach(var e in Layout.GetProperty(group).EnumerateArray())
                {
                    var p=e.GetProperty("position");
                    var at=new DioramaPoint(F(p,"x"),F(p,"y"),F(p,"z"));
                    Assert.That(Dist(at,DioramaCameraMath.ClampTarget(at)),Is.LessThanOrEqualTo(6.0),e.GetProperty("id").GetString());
                }
        }

        [Test] public void ZoomIsClampedToSpecDistancesAndIgnoredWhileTravelling()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow);
            for(int i=0;i<50;i++)rig.ZoomBy(1.2f);
            Assert.That(rig.GoalDistance,Is.EqualTo(DioramaCameraMath.MaxDistance));
            for(int i=0;i<120;i++)rig.Step(1/60f);
            Assert.That(rig.Current.Distance,Is.EqualTo(72f).Within(.01f),"SmoothDamp settles on the goal");
            Assert.That(rig.Current.Pitch,Is.EqualTo(35.5f));
            Assert.That(rig.Current.Fov,Is.InRange(26f,34f));
            for(int i=0;i<50;i++)rig.ZoomBy(.8f);
            Assert.That(rig.GoalDistance,Is.EqualTo(DioramaCameraMath.MinDistance));
            for(int i=0;i<120;i++)rig.Step(1/60f);
            Assert.That(rig.Current.Distance,Is.EqualTo(26f).Within(.01f));
            Assert.That(rig.Current.Pitch,Is.EqualTo(29f).Within(.01f),"pitch lowers to 29° when close");
            Assert.That(rig.Current.Fov,Is.InRange(20f,26f));
            rig.Focus(DioramaAnchor.Overview);
            Assert.That(rig.Zoom,Is.EqualTo(1f),"focus resets zoom");
            rig.ZoomBy(.5f);rig.Pan(500,0,1080);
            Assert.That(rig.Zoom,Is.EqualTo(1f));
        }

        [Test] public void PanIsDampedOverAbout014Seconds()
        {
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow);
            rig.Pan(-200,0,1080);
            var goal=rig.GoalTarget;var start=DioramaCameraMath.TargetOf(DioramaAnchor.Meadow);
            double total=Dist(start,goal);
            rig.Step(1/60f);
            Assert.That(Dist(start,rig.Current.Target),Is.GreaterThan(0).And.LessThan(total*.5),"first frame moves part of the way");
            for(int i=0;i<30;i++)rig.Step(1/60f); // 0.5 s
            Assert.That(Dist(goal,rig.Current.Target),Is.LessThan(total*.02),"settles within half a second");
            float v=0f;
            Assert.That(DioramaCameraMath.SmoothDamp(0f,1f,ref v,.14f,10f),Is.EqualTo(1f).Within(1e-3f));
        }

        static double Dist(DioramaPoint a,DioramaPoint b)=>Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Y-b.Y)*(a.Y-b.Y)+(a.Z-b.Z)*(a.Z-b.Z));

        // ---------- Presentation contract ----------

        [Test] public void PresentationModesAreMutuallyExclusive()
        {
            Assert.That(DioramaPresentationConfig.Resolve(WorldPresentationPreference.Auto,false),Is.EqualTo(WorldPresentationMode.Legacy2D),"orthographic gameplay unchanged");
            Assert.That(DioramaPresentationConfig.Resolve(WorldPresentationPreference.Auto,true),Is.EqualTo(WorldPresentationMode.Diorama3D));
            Assert.That(DioramaPresentationConfig.Resolve(WorldPresentationPreference.ForceLegacy2D,true),Is.EqualTo(WorldPresentationMode.Legacy2D));
            Assert.That(DioramaPresentationConfig.Resolve(WorldPresentationPreference.ForceDiorama3D,false),Is.EqualTo(WorldPresentationMode.Diorama3D));
            Assert.That(DioramaPresentationConfig.Preference,Is.EqualTo(WorldPresentationPreference.Auto),"default follows the camera");
            foreach(WorldPresentationMode m in Enum.GetValues(typeof(WorldPresentationMode)))
            {
                Assert.That(DioramaPresentationConfig.ShowRealmVista(m),Is.Not.EqualTo(DioramaPresentationConfig.UseAnchorCamera(m)),"RealmVista sprites never overlap the 3D diorama");
                Assert.That(DioramaPresentationConfig.DrawLegacyPlotExtras(m),Is.EqualTo(DioramaPresentationConfig.ShowRealmVista(m)));
            }
        }

        [Test] public void PlotSlotsMirrorTheLayoutAndEveryHabitatHasItsOwnSlotInItsZone()
        {
            var plots=Layout.GetProperty("plots").EnumerateArray().ToList();
            Assert.That(DioramaPresentationConfig.Plots.Count,Is.EqualTo(plots.Count));
            foreach(var e in plots)
            {
                Assert.That(DioramaPresentationConfig.TryGetPlot(e.GetProperty("id").GetString(),out var slot),Is.True);
                var p=e.GetProperty("position");
                Assert.That((slot.Centre.X,slot.Centre.Y,slot.Centre.Z,slot.Size,slot.Yaw,slot.Zone),
                    Is.EqualTo((F(p,"x"),F(p,"y"),F(p,"z"),F(e.GetProperty("size"),"x"),F(e,"yaw"),e.GetProperty("zone").GetInt32())),slot.Id);
            }
            var habitats=new List<(string zone,string id)>();
            foreach(var file in new[]{"OriginSanctuaryLocations.json","OceanLocations.json","SkyLocations.json"})
            {
                var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory,"LabMaps",file))).RootElement;
                string zone=doc.GetProperty("zoneId").GetString()!;
                foreach(var h in doc.GetProperty("habitats").EnumerateArray())habitats.Add((zone,h.GetProperty("id").GetString()!));
            }
            Assert.That(habitats.Select(h=>h.id),Is.EquivalentTo(DioramaPresentationConfig.HabitatPlot.Keys),"every sanctuary habitat is mapped, nothing stale");
            foreach(var (zone,id) in habitats)
            {
                Assert.That(DioramaPresentationConfig.TryGetHabitatSlot(id,out var slot),Is.True,id);
                Assert.That(slot.Zone,Is.EqualTo(DioramaPresentationConfig.ZoneIndex(zone)),$"{id} sits in its own zone");
            }
            Assert.That(DioramaPresentationConfig.HabitatPlot.Values.Distinct().Count(),Is.EqualTo(DioramaPresentationConfig.HabitatPlot.Count),"one habitat per slot");
        }

        [Test] public void ZonesMapToTheirAnchors()
        {
            Assert.That(DioramaPresentationConfig.AnchorForZone("origin"),Is.EqualTo(DioramaAnchor.Meadow));
            Assert.That(DioramaPresentationConfig.AnchorForZone("ocean"),Is.EqualTo(DioramaAnchor.AquaticAbyss));
            Assert.That(DioramaPresentationConfig.AnchorForZone("sky"),Is.EqualTo(DioramaAnchor.SkyAstral));
            Assert.That(DioramaPresentationConfig.AnchorForZone("ruins"),Is.EqualTo(DioramaAnchor.RuinedPlateau));
            Assert.That(DioramaPresentationConfig.AnchorForZone("unknown"),Is.EqualTo(DioramaAnchor.Overview));
        }

        [Test] public void PlotOutlineIsTheRotatedSquareOfTheSlot()
        {
            DioramaPresentationConfig.TryGetPlot("PLOT_S04",out var slot);
            var xz=DioramaPresentationConfig.Outline(slot);
            Assert.That(xz.Length,Is.EqualTo(8));
            double area=0;
            for(int i=0;i<4;i++){int j=(i+1)%4;area+=xz[2*i]*xz[2*j+1]-xz[2*j]*xz[2*i+1];}
            Assert.That(Math.Abs(area)*.5,Is.EqualTo(slot.Size*slot.Size).Within(1e-2));
            Assert.That(xz.Where((_,i)=>i%2==0).Average(),Is.EqualTo(slot.Centre.X).Within(1e-4));
            Assert.That(xz.Where((_,i)=>i%2==1).Average(),Is.EqualTo(slot.Centre.Z).Within(1e-4));
            var inner=DioramaPresentationConfig.Outline(slot,.32f);
            Assert.That(Math.Abs(inner[0]-slot.Centre.X),Is.LessThan(Math.Abs(xz[0]-slot.Centre.X)));
        }

        // ---------- Palette ----------

        static readonly string[] Frames={"primary","secondary","reward","danger","panel","header","card","notice","slot","slot_rare","progress_frame"};

        [Test] public void FrameTextMeetsWcagAaOnBothGradientEnds()
        {
            foreach(var kind in Frames)
            {
                DravioPalette.FrameFill(kind,out var low,out var high);
                var text=DravioPalette.TextOn(kind);
                Assert.That(DravioPalette.Contrast(text,low),Is.GreaterThanOrEqualTo(4.5),$"{kind} bottom {low}");
                Assert.That(DravioPalette.Contrast(text,high),Is.GreaterThanOrEqualTo(4.5),$"{kind} top {high}");
            }
        }

        [Test] public void PaletteIsWarmParchmentWoodAndAntiqueGold()
        {
            foreach(var c in new[]{DravioPalette.ParchmentLight,DravioPalette.Parchment,DravioPalette.ParchmentShadow,
                DravioPalette.WoodLight,DravioPalette.Wood,DravioPalette.WoodDark,DravioPalette.WoodDeep,
                DravioPalette.GoldLight,DravioPalette.Gold,DravioPalette.GoldDark})
                Assert.That(c.R>=c.G && c.G>=c.B,Is.True,$"{c} is warm (R ≥ G ≥ B)");
            Assert.That(DravioPalette.Luminance(DravioPalette.ParchmentLight),Is.GreaterThan(DravioPalette.Luminance(DravioPalette.Parchment)));
            Assert.That(DravioPalette.Luminance(DravioPalette.Wood),Is.GreaterThan(DravioPalette.Luminance(DravioPalette.WoodDeep)));
            foreach(var kind in Frames.Where(k=>k!="reward" && k!="danger"))
            {
                DravioPalette.FrameFill(kind,out var low,out var high);
                Assert.That(low.R>=low.B && high.R>=high.B,Is.True,$"{kind} fill is wood, not the old teal");
            }
        }

        [Test] public void SkinAndPlotsReadTheSharedPalette()
        {
            string skin=File.ReadAllText(Path.Combine(Root,"Assets/Dravio/Scripts/DravioVectorSkin.cs"));
            Assert.That(skin,Does.Contain("DravioPalette.FrameFill"));
            Assert.That(Regex.Matches(skin,@"static readonly Color32 \w+ = new Color32").Count,Is.Zero,"no hard-coded skin palette left");
            foreach(ElementType e in Enum.GetValues(typeof(ElementType)))
            {
                DioramaPresentationConfig.PlotColours(e.ToString(),true,out var rim,out var fill,out _,out float a);
                Assert.That(rim.ToString(),Is.EqualTo(DravioPalette.Gold.ToString()),"antique gold rim");
                Assert.That(a,Is.GreaterThan(0f));
                DioramaPresentationConfig.PlotColours(e.ToString(),false,out _,out _,out _,out float locked);
                Assert.That(locked,Is.Zero,"locked plots have no tint");
            }
            DioramaPresentationConfig.PlotColours("Fire",true,out _,out var fire,out _,out _);
            DioramaPresentationConfig.PlotColours("Water",true,out _,out var water,out _,out _);
            Assert.That(fire.R,Is.GreaterThan(water.R),"elements stay distinguishable");
        }

        [Test] public void PaletteUsesSpecSection9HexAndBuildGlow()
        {
            Assert.That(DravioPalette.ParchmentLight.ToString(),Is.EqualTo("#F7EBD2"));
            Assert.That(DravioPalette.Wood.ToString(),Is.EqualTo("#6E472B"));
            Assert.That(DravioPalette.Gold.ToString(),Is.EqualTo("#D9A74A"));
            Assert.That(DravioPalette.BuildGlowFor(DioramaAnchor.Meadow).ToString(),Is.EqualTo("#FFE37D"));
            Assert.That(DravioPalette.BuildGlowFor(DioramaAnchor.AquaticAbyss).ToString(),Is.EqualTo("#3AF2FF"));
            Assert.That(DravioPalette.BuildGlowFor(DioramaAnchor.SkyAstral).ToString(),Is.EqualTo("#FFE37D"));
            Assert.That(DioramaPresentationConfig.PlotHasDecoration("ocean_estuary",new List<string>{"crystal_pond"}),Is.True);
            Assert.That(DioramaPresentationConfig.PlotHasDecoration("ocean_estuary",new List<string>()),Is.False);
            Assert.That(DioramaPresentationConfig.PlotHasDecoration("origin_meadow",new List<string>{"crystal_pond"}),Is.False);
        }

        // ---------- VFX ----------

        [Test] public void SevenStandaloneVfxPresetsWithinTheMobileBudget()
        {
            var all=DioramaVfxPresets.All;
            Assert.That(all.Select(p=>p.Id),Is.EquivalentTo(new[]{"waterfall_foam","cherry_petals","abyss_spores","astral_vortex","pond_ripples","golden_butterfly","sky_wind"}));
            // Spec 8.1 prefab names.
            Assert.That(all.Select(p=>p.Prefab),Is.EquivalentTo(new[]{"VFX_WaterfallFoam","VFX_CherryPetals","VFX_AbyssSpores","VFX_SkyWindRibbons","VFX_AstralStarVortex","VFX_PondRipples","VFX_GoldenButterfly"}));
            Assert.That(DioramaVfxPresets.TotalParticles(),Is.LessThanOrEqualTo(DioramaVfxPresets.TotalParticleBudget));
            var landmarks=Layout.GetProperty("landmarks").EnumerateArray().Select(l=>l.GetProperty("id").GetString()).ToHashSet();
            foreach(var p in all)
            {
                Assert.That(p.MaxParticles,Is.InRange(1,150),p.Id);
                Assert.That(p.LifeMin,Is.GreaterThan(0f).And.LessThanOrEqualTo(p.LifeMax),p.Id);
                Assert.That(p.SizeMin,Is.GreaterThan(0f).And.LessThanOrEqualTo(p.SizeMax),p.Id);
                Assert.That(p.AlphaPeak,Is.InRange(.1f,1f),p.Id);
                if(p.AltTargets.Length==0)Assert.That(landmarks,Does.Contain(p.Landmark),p.Id);
                Assert.That(!string.IsNullOrWhiteSpace(p.NameVi) && !string.IsNullOrWhiteSpace(p.NameEn),Is.True,p.Id);
                // Steady state: rate × mean lifetime must fit in the cap, otherwise particles pop.
                if(p.Rate>0)Assert.That(p.Rate*(p.LifeMin+p.LifeMax)*.5f,Is.LessThanOrEqualTo(p.MaxParticles*1.05f),p.Id);
            }
        }

        [Test] public void VfxMatchSpecSection8Values()
        {
            DioramaVfxPreset P(string id){Assert.That(DioramaVfxPresets.TryGet(id,out var p),Is.True,id);return p;}
            string Hex(DravioPalette.Rgb c)=>$"#{c.R:X2}{c.G:X2}{c.B:X2}";
            var foam=P("waterfall_foam");
            Assert.That((Hex(foam.ColourA),foam.LifeMin,foam.LifeMax,foam.Rate),Is.EqualTo(("#F2FDFF",1.2f,1.2f,18f)));
            var petals=P("cherry_petals");
            Assert.That((Hex(petals.ColourA),petals.Gravity,petals.Noise,petals.Shape,petals.ShapeX*.5f),Is.EqualTo(("#FFE6F2",.08f,.6f,DioramaVfxShape.Sphere,5f)));
            var spores=P("abyss_spores");
            Assert.That((Hex(spores.ColourA),Hex(spores.ColourB),spores.LifeMin,spores.LifeMax,spores.SizeMin,spores.SizeMax),Is.EqualTo(("#22F2FF","#9E7BFF",4f,6f,.08f,.18f)));
            Assert.That(spores.Landmark,Is.EqualTo("LM_CrystalShrine"));
            var vortex=P("astral_vortex");
            Assert.That(vortex.Landmark,Is.EqualTo("LM_AstralPortal"));
            Assert.That(vortex.LandmarkOffset.Y,Is.LessThan(0f),"under the portal island");
            Assert.That(vortex.MistParticles,Is.GreaterThan(0),"violet-blue mist layer");
            var bfly=P("golden_butterfly");
            Assert.That((Hex(bfly.ColourA),bfly.Intensity,bfly.Motion),Is.EqualTo(("#FFF08A",2f,DioramaVfxMotion.Figure8)));
            Assert.That(bfly.MaxParticles,Is.InRange(1,2));
            Assert.That(bfly.Landmark,Is.EqualTo("SK_Dragon_AzureBaby"));
            Assert.That(P("pond_ripples").Landmark,Is.EqualTo("LM_LotusPond"));
            // Old ids still resolve, so scenes saved with the first prefab set keep working.
            Assert.That(P("crystal_dust").Id,Is.EqualTo("abyss_spores"));
            Assert.That(P("golden_butterflies").Id,Is.EqualTo("golden_butterfly"));
        }

        [Test] public void WindRibbonsFollowTheSpecLandmarkSpline()
        {
            var lm=Layout.GetProperty("landmarks").EnumerateArray().ToDictionary(l=>l.GetProperty("id").GetString()!,l=>l.GetProperty("position"));
            var ids=new[]{"LM_SunArchway","LM_WindmillOutpost","LM_TwinSkyIslands","LM_AstralPortal"};
            var path=DioramaVfxPresets.WindPath;
            Assert.That(path.Length,Is.EqualTo(4));
            for(int i=0;i<4;i++)
            {
                var p=lm[ids[i]];
                Assert.That(Dist(new DioramaPoint(path[i].X,path[i].Y-DioramaVfxPresets.WindPathHeight,path[i].Z),new DioramaPoint(F(p,"x"),F(p,"y"),F(p,"z"))),Is.LessThan(1e-4),ids[i]);
            }
            Assert.That(Dist(DioramaVfxPresets.Spline(path,0),path[0]),Is.LessThan(1e-4));
            Assert.That(Dist(DioramaVfxPresets.Spline(path,1),path[3]),Is.LessThan(1e-4));
            Assert.That(Dist(DioramaVfxPresets.Spline(path,1/3.0),path[1]),Is.LessThan(1e-3),"passes through every landmark");
            double prev=-1;
            for(int i=0;i<=100;i++){var q=DioramaVfxPresets.Spline(path,i/100.0);Assert.That(q.X,Is.GreaterThan(prev),"moves steadily toward the portal");prev=q.X;}
        }

        [Test] public void ButterfliesFlyAClosedFigureEight()
        {
            const float W=6f,D=3f,H=1.2f;
            var start=DioramaVfxPresets.Figure8(0,W,D,H);var loop=DioramaVfxPresets.Figure8(Math.PI*2,W,D,H);
            Assert.That(Dist(start,loop),Is.LessThan(1e-4),"closed loop");
            int crossings=0;double prevX=DioramaVfxPresets.Figure8(.001,W,D,H).X;
            for(int i=1;i<=720;i++)
            {
                var p=DioramaVfxPresets.Figure8(.001+i*Math.PI*2/720,W,D,H);
                Assert.That(Math.Abs(p.X),Is.LessThanOrEqualTo(W*.5f+1e-4f));
                Assert.That(Math.Abs(p.Z),Is.LessThanOrEqualTo(D*.5f+1e-4f));
                Assert.That(Math.Abs(p.Y),Is.LessThanOrEqualTo(H*.5f+1e-4f));
                if(Math.Sign(p.X)!=Math.Sign(prevX))crossings++;
                prevX=p.X;
            }
            Assert.That(crossings,Is.EqualTo(2),"two lobes cross the centre twice per loop");
            var right=DioramaVfxPresets.Figure8(Math.PI*.25,W,D,H);var left=DioramaVfxPresets.Figure8(Math.PI*1.25,W,D,H);
            Assert.That(Math.Sign(right.Z),Is.EqualTo(Math.Sign(left.Z)),"lobes swap side, so the path is an 8 not an O");
            for(int i=0;i<200;i++)Assert.That(DioramaVfxPresets.Flap(i*.013,i%6),Is.InRange(.55f,1f));
        }

        [Test] public void EachVfxPrefabIsStandaloneAndPointsAtTheEmitter()
        {
            string vfx=Path.Combine(Root,"Assets/Dravio/Art/VFX");
            string meta=File.ReadAllText(Path.Combine(Root,"Assets/Dravio/Scripts/DioramaVfxEmitter.cs.meta"));
            string guid=Regex.Match(meta,@"guid:\s*([0-9a-f]{32})").Groups[1].Value;
            Assert.That(guid,Has.Length.EqualTo(32));
            var prefabGuids=new HashSet<string>();
            foreach(var p in DioramaVfxPresets.All)
            {
                string path=Path.Combine(vfx,p.Prefab+".prefab");
                Assert.That(File.Exists(path),Is.True,p.Prefab);
                string yaml=File.ReadAllText(path);
                Assert.That(yaml,Does.Contain($"m_Name: {p.Prefab}"));
                Assert.That(yaml,Does.Contain($"guid: {guid}, type: 3"),"uses DioramaVfxEmitter");
                Assert.That(yaml,Does.Contain($"presetId: {p.Id}"));
                var refs=Regex.Matches(yaml,@"guid: ([0-9a-f]{32})").Select(m=>m.Groups[1].Value).Distinct().ToList();
                Assert.That(refs,Is.EqualTo(new[]{guid}),"no texture/material/mesh dependencies");
                // every fileID referenced inside the prefab is declared in it
                var declared=Regex.Matches(yaml,@"--- !u!\d+ &(\d+)").Select(m=>m.Groups[1].Value).ToHashSet();
                foreach(Match m in Regex.Matches(yaml,@"\{fileID: (\d+)\}"))
                    if(m.Groups[1].Value!="0")Assert.That(declared,Does.Contain(m.Groups[1].Value),p.Prefab);
                string pm=File.ReadAllText(path+".meta");
                Assert.That(prefabGuids.Add(Regex.Match(pm,@"guid:\s*([0-9a-f]{32})").Groups[1].Value),Is.True,"unique prefab GUID");
            }
            Assert.That(Directory.GetFiles(vfx,"*.prefab").Length,Is.EqualTo(7));
        }

        [Test] public void ProtectedFoldersAreNotReferencedForWriting()
        {
            // The diorama integration reads WorldDiorama data only through mirrored constants and never touches Domain.
            foreach(var file in new[]{"DioramaCameraMath.cs","DioramaPresentationConfig.cs","DioramaVfxPresets.cs","DioramaVfxEmitter.cs","DravioPalette.cs"})
            {
                string src=File.ReadAllText(Path.Combine(Root,"Assets/Dravio/Scripts",file));
                Assert.That(src,Does.Not.Contain("using Dravio.Domain"),file);
                Assert.That(src,Does.Not.Contain("File.Write"),file);
            }
        }
    }
}
