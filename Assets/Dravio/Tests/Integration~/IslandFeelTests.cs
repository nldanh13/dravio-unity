using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Catalog;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>U6.3: island camera bounds, dragon bubbles, gold popups and the bottom dock.</summary>
    public sealed class IslandFeelTests
    {
        const long Now=1795000000000;
        static GameState New(string id)=>InitialStateFactory.Create(id,Now,Rng.Create(5));
        // Fitted overview: free area = left 60% (drawer on the right), a little top/bottom margin.
        const float X0=.03f,X1=.6f,Y0=.05f,Y1=.94f,HalfW=6f*16f/9f,HalfH=6f;

        [Test] public void ZoomedViewStaysOverTheBuildMap()
        {
            for(float z=IslandViewMath.MinZoom;z<=IslandViewMath.MaxZoom;z+=.05f)
            {
                float ox=1000,oy=-1000;
                IslandViewMath.Clamp(ref ox,ref oy,z,X0,X1,Y0,Y1,HalfW,HalfH);
                // free area of the zoomed view, in camera-plane units of the fitted view
                Assert.That(ox+(2*X1-1)*HalfW*z,Is.LessThanOrEqualTo((2*X1-1)*HalfW+IslandViewMath.ExtraX+1e-3f));
                Assert.That(oy+(2*Y0-1)*HalfH*z,Is.GreaterThanOrEqualTo((2*Y0-1)*HalfH-IslandViewMath.ExtraDown-1e-3f));
            }
            IslandViewMath.Centre(IslandViewMath.DefaultZoom,X0,X1,Y0,Y1,HalfW,HalfH,out var dx,out var dy);
            float kx=dx,ky=dy;IslandViewMath.Clamp(ref kx,ref ky,IslandViewMath.DefaultZoom,X0,X1,Y0,Y1,HalfW,HalfH);
            Assert.That((kx,ky),Is.EqualTo((dx,dy)),"default pose is inside the bounds");
        }

        [Test] public void PinchKeepsThePointUnderTheFingersAndDragFollowsTheFinger()
        {
            IslandViewMath.Centre(.9f,X0,X1,Y0,Y1,HalfW,HalfH,out var ox,out var oy);
            float vx=.3f,vy=.5f,before=ox+(2*vx-1)*HalfW*.9f;
            IslandViewMath.ZoomAt(ref ox,ref oy,.9f,.6f,vx,vy,X0,X1,Y0,Y1,HalfW,HalfH);
            Assert.That(ox+(2*vx-1)*HalfW*.6f,Is.EqualTo(before).Within(1e-3f));
            float px=ox;IslandViewMath.Drag(ref ox,ref oy,100,0,1080,.6f,HalfH);
            Assert.That(ox,Is.LessThan(px),"dragging right moves the camera left");
            Assert.That(IslandViewMath.ClampZoom(.1f),Is.EqualTo(IslandViewMath.MinZoom));
        }

        [Test] public void BubbleShowsNameGrowthAndNextStep()
        {
            var s=New("bubble");var d=s.Dragons[0];
            var b=IslandBubble.For(s,d.Uid,d.Uid);
            Assert.That(b.Name,Is.EqualTo(PlayerJourneyPlanner.SpeciesName(d.SpeciesId)));
            Assert.That(b.Stage(true),Is.Not.Empty);
            Assert.That(b.Attention,Is.EqualTo(BubbleAttention.NextStep));
            Assert.That(IslandBubble.For(s,d.Uid,null).Attention,Is.EqualTo(BubbleAttention.None));
            Assert.That(IslandBubble.For(s,"nope",null),Is.Null);
        }

        [Test] public void GoldPopupsAddUpToTheRealOnlineGold()
        {
            var ledger=new GoldPopupLedger{MinGapSec=0};
            var producers=new List<KeyValuePair<string,long>>{new("a",300),new("b",100),new("c",33)};
            long earned=0;
            for(int i=0;i<50;i++){ledger.Earn(777_777,producers);earned+=777_777;}
            long popped=ledger.Due(10,new[]{"a","b","c"}).Sum(p=>p.Value)*1_000_000;
            Assert.That(popped+ledger.TotalOwedMicro,Is.EqualTo(earned));
            Assert.That(ledger.OwedMicro("a"),Is.LessThan(1_000_000));
            var gap=new GoldPopupLedger{MinGapSec=5};gap.Earn(5_000_000,producers);
            Assert.That(gap.Due(0,new[]{"a"}).Count,Is.EqualTo(1));
            gap.Earn(5_000_000,producers);
            Assert.That(gap.Due(1,new[]{"a"}),Is.Empty,"one popup per dragon per gap");
        }

        [Test] public void LedgerFollowsDomainProduction()
        {
            var s=New("gold");var clock=new FixedClock(Now);
            var producers=GoldPopupLedger.Producers(s);
            clock.Advance(120_000);
            var r=CommandDispatcher.Dispatch(s,new AdvanceTimeCommand("gold-1",AdvanceMode.Online),clock);
            var t=r.Events.OfType<TimeAdvanced>().Single();
            var ledger=new GoldPopupLedger();ledger.Earn(t.GoldMicro,producers);
            Assert.That(ledger.TotalOwedMicro,Is.EqualTo(producers.Count>0?t.GoldMicro:0));
            Assert.That(producers.All(p=>s.FindDragon(p.Key)!=null),Is.True);
        }

        [Test] public void DockCoversEveryDrawerPageOnce()
        {
            Assert.That(IslandDock.Items.Select(i=>i.Page).OrderBy(p=>p),Is.EqualTo(System.Enum.GetValues(typeof(HudPage)).Cast<HudPage>().OrderBy(p=>p)));
            Assert.That(IslandDock.TapCloses(true,(int)HudPage.Eggs,HudPage.Eggs),Is.True);
            Assert.That(IslandDock.TapCloses(false,(int)HudPage.Eggs,HudPage.Eggs),Is.False);
        }

        [Test] public void HabitatElementsComeFromTheDomainProfile()
        {
            ElementType E(string id){HabitatCatalog.TryGet(id,out var h);return HabitatLook.ElementOf(h);}
            Assert.That(E("origin_meadow"),Is.EqualTo(ElementType.Nature));
            Assert.That(E("origin_pondbank"),Is.EqualTo(ElementType.Water));
            Assert.That(E("origin_warm_rocks"),Is.EqualTo(ElementType.Fire));
            Assert.That(E("ocean_reef"),Is.EqualTo(ElementType.Water),"ocean realm before temperature");
            Assert.That(E("sky_low_island"),Is.EqualTo(ElementType.Sky));
        }

        static double Area(float[] v,List<int> t)
        {
            double a=0;
            for(int i=0;i<t.Count;i+=3)
            {
                int p=t[i],q=t[i+1],r=t[i+2];
                a+=System.Math.Abs((v[2*q]-v[2*p])*(v[2*r+1]-v[2*p+1])-(v[2*q+1]-v[2*p+1])*(v[2*r]-v[2*p]))/2;
            }
            return a;
        }

        [Test] public void PlotFillCoversConcavePolygonsInEitherWinding()
        {
            var l=new float[]{0,0, 4,0, 4,1, 1,1, 1,3, 0,3}; // L shape, area 6
            var t=HabitatLook.Triangulate(l);
            Assert.That(t.Count,Is.EqualTo(12));
            Assert.That(Area(l,t),Is.EqualTo(6).Within(1e-4));
            var cw=new float[l.Length];for(int i=0;i<6;i++){cw[2*i]=l[2*(5-i)];cw[2*i+1]=l[2*(5-i)+1];}
            Assert.That(Area(cw,HabitatLook.Triangulate(cw)),Is.EqualTo(6).Within(1e-4));
        }

        [Test] public void PlotBorderInsetMovesInward()
        {
            var sq=new float[]{0,0, 2,0, 2,2, 0,2};
            var a=HabitatLook.Inset(sq,.2f);
            Assert.That(a,Is.EqualTo(new[]{.2f,.2f, 1.8f,.2f, 1.8f,1.8f, .2f,1.8f}).Within(1e-4f));
            var rev=new float[]{0,2, 2,2, 2,0, 0,0};
            Assert.That(HabitatLook.Inset(rev,.2f)[0],Is.EqualTo(.2f).Within(1e-4f),"clockwise input also shrinks");
        }
    
        // Origin flat rect (layout.FLAT_RECT): every gameplay position is inside it.
        const float FX0=-8.6f,FZ0=-7f,FX1=8.6f,FZ1=7.4f;

        [Test] public void IslandOutlineHoldsTheWholeGameplayArea()
        {
            foreach(var (x,z) in new[]{(FX0,FZ0),(FX1,FZ0),(FX0,FZ1),(FX1,FZ1)})
            {
                Assert.That(IslandShape.OnGrid(x,z),Is.True,$"flat rect corner {x},{z} is on the build grid");
                Assert.That(IslandShape.InHabitatCorner(x,z,.01f),Is.True);
            }
            for(int i=0;i<64;i++)
            {
                IslandShape.Edge(i*System.Math.PI/32,out float ex,out float ez);
                Assert.That(IslandShape.Level(ex,ez),Is.InRange(.5f,1.8f),"grass edge = outline with an organic wobble");
                Assert.That(IslandShape.OnGrid(ex,ez),Is.False,"the grid ends before the shore");
            }
            Assert.That(IslandShape.Inside(0f,-50f),Is.False,"the sea starts in front of the island");
            IslandShape.ToGrid(3f,-4f,out float u,out float v);IslandShape.ToWorld(u,v,out float bx,out float bz);
            Assert.That((bx,bz),Is.EqualTo((3f,-4f)).Within(1e-4f));
        }

        [Test] public void HatcheryStaysInTheEggNestAndTheRestStartOnTheGrid()
        {
            var items=IslandBuildings.Items;
            Assert.That(items.Select(b=>b.Page).Distinct().Count(),Is.EqualTo(items.Length));
            var l=IslandLayout.Default();
            foreach(var b in items)
            {
                Assert.That(b.Label(true),Is.Not.Empty);Assert.That(b.Label(false),Is.Not.Empty);
                if(b.Fixed)
                {
                    foreach(var (x,z) in IslandLayout.Cells(b,l.Of(b)))
                        Assert.That(IslandShape.InFixedCorner(x,z),Is.True,b.Id+" sits in the egg nest");
                    var c=l.Of(b);l.Set(b,(c.x-6,c.z-6));
                    Assert.That(l.Of(b),Is.EqualTo(c),"a fixed building cannot be moved");
                    Assert.That(l.CanPlace(b,(c.x-6,c.z-6),null),Is.False);
                }
                else
                    foreach(var (x,z) in IslandLayout.Cells(b,l.Of(b)))
                        Assert.That(IslandShape.InFixedCorner(x,z),Is.False,b.Id+" starts on the open grid");
                foreach(var o in items)
                    if(o!=b)Assert.That(System.Math.Sqrt((b.X-o.X)*(b.X-o.X)+(b.Z-o.Z)*(b.Z-o.Z)),Is.GreaterThan(2.4),b.Id+"/"+o.Id);
            }
            Assert.That(items.Single(b=>b.Fixed).Id,Is.EqualTo("hatchery"));
            var nest=items.Single(b=>b.Fixed);
            Assert.That(IslandLayout.Buildable(nest.X,nest.Z,null),Is.False,"no build grid in the egg nest");
            foreach(var (x,z) in new[]{(FX0,FZ0),(FX1,FZ0),(FX0,FZ1),(FX1,FZ1)})
            {
                Assert.That(IslandShape.InFixedCorner(x,z),Is.False,"the nest stays clear of the habitats");
                Assert.That(IslandLayout.Buildable(x,z,null),Is.True,"the habitat area is on the grid (habitats block their own cells)");
            }
        }

        [Test] public void TheWholeBuildMapCanBeReached()
        {
            Assert.That(IslandViewMath.ClampZoom(5f),Is.EqualTo(IslandViewMath.MaxZoom));
            Assert.That(IslandViewMath.WheelNotches(120f),Is.EqualTo(1f),"Windows-style delta");
            Assert.That(IslandViewMath.WheelNotches(-1f),Is.EqualTo(-1f),"uniform delta (Unity 6 default)");
            // Fitted overview looks at about z = 3.8 (anchor 15.27 m up, 32 degrees down); camera-plane y = dz * sin 32.
            const float Look=3.8f,Sin=.53f;
            float front=IslandShape.Cz-IslandShape.GridHalf*1.4142f,back=IslandShape.Cz+IslandShape.GridHalf*1.4142f;
            float side=IslandShape.GridHalf*1.4142f;
            foreach(float z in new[]{IslandViewMath.DefaultZoom,1f,IslandViewMath.MaxZoom})
            {
                float ox=-1000,oy=-1000;IslandViewMath.Clamp(ref ox,ref oy,z,X0,X1,Y0,Y1,HalfW,HalfH);
                Assert.That(oy+(2*Y0-1)*HalfH*z,Is.LessThanOrEqualTo((front-Look)*Sin),"front corner of the grid");
                Assert.That(ox+(2*X0-1)*HalfW*z,Is.LessThanOrEqualTo(-side),"left corner of the grid");
                ox=1000;oy=1000;IslandViewMath.Clamp(ref ox,ref oy,z,X0,X1,Y0,Y1,HalfW,HalfH);
                Assert.That(oy+(2*Y1-1)*HalfH*z,Is.GreaterThanOrEqualTo((back-Look)*Sin),"back corner of the grid");
            }
        }

        [Test] public void DefaultLayoutIsValidAndSnapsNearTheDesignSpots()
        {
            var l=IslandLayout.Default();
            foreach(var b in IslandBuildings.Items)
            {
                Assert.That(l.CanPlace(b,l.Of(b),null),Is.True,b.Id);
                IslandLayout.Centre(b,l.Of(b),out float x,out float z);
                Assert.That(System.Math.Sqrt((x-b.X)*(x-b.X)+(z-b.Z)*(z-b.Z)),Is.LessThanOrEqualTo(.71f),b.Id);
                Assert.That(b.Yaw,Is.EqualTo(45f),"buildings face along the diagonal grid");
            }
        }

        [Test] public void BuildingsCannotOverlapLeaveTheIslandOrEnterAHabitat()
        {
            var l=IslandLayout.Default();
            var a=IslandBuildings.Items[3];var b=IslandBuildings.Items[1];
            Assert.That(l.CanPlace(b,l.Of(a),null),Is.False,"on top of another building");
            Assert.That(l.CanPlace(b,(30,0),null),Is.False,"in the sea");
            Assert.That(l.CanPlace(b,(IslandShape.GridHalf-1,-12),null),Is.False,"past the grid edge (forest)");
            Assert.That(l.CanPlace(b,(IslandShape.GridHalf-2,-IslandShape.GridHalf),null),Is.True,"last cells of the grid");
            Assert.That(l.CanPlace(b,(15,15),null),Is.False,"in the egg nest");
            IslandShape.ToWorld(-9f,-9f,out float hx,out float hz);
            System.Func<float,float,bool> habitat=(x,z)=>System.Math.Abs(x-hx)<1.5 && System.Math.Abs(z-hz)<1.5;
            Assert.That(l.CanPlace(b,(-10,-10),habitat),Is.False,"inside a habitat");
            Assert.That(l.CanPlace(b,(-10,-10),null),Is.True,"same cells without the habitat");
            l.Set(b,(-10,-10));
            Assert.That(l.CanPlace(a,(-11,-11),null),Is.False,"footprints overlap by one cell");
            Assert.That(l.CanPlace(a,(-12,-10),null),Is.True,"touching edges is fine");
        }

        [Test] public void HybridPlacementRepairsInvalidCellsWithoutMutatingOrOverlapping()
        {
            var l=IslandLayout.Default();var b=IslandBuildings.Items[1];var previous=l.Of(b);
            var preferred=l.Of(IslandBuildings.Items[3]);
            Assert.That(l.TryFindPlacement(b,preferred,null,out var cell),Is.True);
            Assert.That(l.CanPlace(b,cell,null),Is.True);
            Assert.That(l.Of(b),Is.EqualTo(previous));
            Assert.That(l.TryFindPlacement(b,(int.MaxValue,int.MinValue),null,out var corrupt),Is.True);
            Assert.That(l.CanPlace(b,corrupt,null),Is.True);
            Assert.That(l.TryFindPlacement(b,preferred,(x,z)=>true,out _),Is.False);
            Assert.That(l.TryFindPlacement(b,preferred,null,out var again),Is.True);
            Assert.That(again,Is.EqualTo(cell));
        }

        [Test] public void LayoutRoundTripsAndIgnoresBadText()
        {
            var l=IslandLayout.Default();
            var b=IslandBuildings.Items[2];
            l.Set(b,(4,-3));
            var back=IslandLayout.Parse(l.Serialize());
            Assert.That(back.Of(b),Is.EqualTo((4,-3)));
            Assert.That(back.Serialize(),Is.EqualTo(l.Serialize()));
            var junk=IslandLayout.Parse("nope;codex:1;store:a,b;ghost:1,2;"+b.Id+":7,1");
            Assert.That(junk.Of(b),Is.EqualTo((7,1)));
            Assert.That(junk.Serialize(),Is.EqualTo(IslandLayout.Parse(b.Id+":7,1").Serialize()));
            IslandLayout.CellCentre(0,0,out float cx,out float cz);
            Assert.That(IslandLayout.Snap(b,cx,cz),Is.EqualTo((0,0)),"1x1 footprint centred on its cell");
        }
    }
}
