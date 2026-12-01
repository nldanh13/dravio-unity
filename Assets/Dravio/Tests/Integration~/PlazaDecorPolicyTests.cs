using System;
using System.Linq;
using NUnit.Framework;
using P=Dravio.PlazaDecorPolicy;

namespace Dravio.Tests
{
    public sealed class PlazaDecorPolicyTests
    {
        // The four Origin meadow plots of DioramaPresentationConfig (PLOT_M01..M04).
        static readonly P.Plot[] Meadow=
        {
            new P.Plot{Id="PLOT_M01",X=-14f,Z=.5f,Size=6.5f,YawDeg=12f},
            new P.Plot{Id="PLOT_M02",X=-19.5f,Z=7f,Size=6f,YawDeg=18f},
            new P.Plot{Id="PLOT_M03",X=20.5f,Z=-3f,Size=6.5f,YawDeg=-10f},
            new P.Plot{Id="PLOT_M04",X=13.5f,Z=1f,Size=6f,YawDeg=-8f},
        };

        [Test]
        public void Fences_surround_each_plot_with_an_opening_toward_the_plaza()
        {
            var all=P.Layout(Meadow,0f,1.4f,1.5f,1);
            foreach(var p in Meadow)
            {
                var fences=all.Where(x=>x.Kind==P.Kind.Fence && x.Near==p.Id).ToList();
                double perimeter=4*(p.Size+2*P.FenceOffset);
                double covered=fences.Sum(f=>f.Length);
                Assert.That(covered,Is.LessThan(perimeter).And.GreaterThan(perimeter-P.GapWidth-2*1.8),p.Id+": closed except one opening");
                Assert.That(fences.All(f=>!P.Inside(p,f.X,f.Z)),Is.True,"fences outside the plot");
                // The opening (no fence) is on the side nearest the plaza centre.
                var k=P.Corners(p,P.FenceOffset);int door=P.EntranceEdge(p,0f,1.4f);
                float mx=(k[door].x+k[(door+1)%4].x)*.5f,mz=(k[door].z+k[(door+1)%4].z)*.5f;
                Assert.That(fences.Min(f=>Math.Sqrt((f.X-mx)*(f.X-mx)+(f.Z-mz)*(f.Z-mz))),Is.GreaterThan(P.GapWidth*.4),p.Id+": opening kept");
                Assert.That(Math.Sqrt(mx*mx+(mz-1.4)*(mz-1.4)),Is.LessThan(Math.Sqrt(p.X*p.X+(p.Z-1.4)*(p.Z-1.4))),"opening faces the plaza");
                Assert.That(all.Count(x=>x.Kind==P.Kind.Lantern && x.Near==p.Id),Is.EqualTo(2));
            }
        }

        [Test]
        public void Decor_never_lands_inside_a_plot_and_is_seeded()
        {
            var a=P.Layout(Meadow,0f,1.4f,1.5f,7);
            var b=P.Layout(Meadow,0f,1.4f,1.5f,7);
            Assert.That(a.Select(x=>(x.Kind,x.X,x.Z,x.Variant)),Is.EqualTo(b.Select(x=>(x.Kind,x.X,x.Z,x.Variant))));
            Assert.That(a.Where(x=>x.Kind!=P.Kind.Fence).All(x=>Meadow.All(p=>!P.Inside(p,x.X,x.Z))),Is.True);
            Assert.That(a.Count(x=>x.Kind==P.Kind.Flower),Is.GreaterThan(20));
            Assert.That(a.Count(x=>x.Near=="plaza" && x.Kind==P.Kind.Lantern),Is.InRange(3,P.PlazaLanterns));
            Assert.That(a.Where(x=>x.Kind==P.Kind.Flower).All(x=>x.Variant>=0 && x.Variant<3),Is.True);
            Assert.That(P.Layout(null,0,0,1.5f,1),Is.Empty);
            Assert.That(P.Layout(Meadow,0,0,0f,1),Is.Empty);
        }
    }
}
