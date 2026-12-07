using System;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Ambient flight loop: lands where it took off, climbs and descends smoothly, seeded and bounded.</summary>
    public sealed class AmbientFlightPolicyTests
    {
        [Test]
        public void Loop_starts_and_ends_on_the_take_off_spot()
        {
            for(int seed=0;seed<50;seed++)
            {
                var p=AmbientFlightPolicy.PlanFor(seed);
                Assert.That(p.Duration,Is.InRange(10f,14f));
                Assert.That(p.Radius,Is.InRange(2.4f,3.6f));
                Assert.That(p.Height,Is.InRange(1.8f,2.6f));
                var start=AmbientFlightPolicy.At(p,0f);
                Assert.That(Math.Abs(start.X)+Math.Abs(start.Y)+Math.Abs(start.Z),Is.LessThan(1e-3),"starts on the spot");
                var end=AmbientFlightPolicy.At(p,p.Duration-1e-3f);
                Assert.That(Math.Abs(end.X)+Math.Abs(end.Y)+Math.Abs(end.Z),Is.LessThan(.02),"lands on the spot");
                Assert.That(AmbientFlightPolicy.At(p,p.Duration).Phase,Is.EqualTo(AmbientFlightPolicy.Phase.Done));
                var mid=AmbientFlightPolicy.At(p,p.Duration*.5f);
                Assert.That(mid.Y,Is.EqualTo(p.Height).Within(1e-4));
                Assert.That(Math.Sqrt(mid.X*mid.X+mid.Z*mid.Z),Is.EqualTo(2*p.Radius).Within(1e-3),"half way round = opposite side");
            }
        }

        [Test]
        public void Phases_climb_cruise_descend_and_hurry_skips_to_descent()
        {
            var p=AmbientFlightPolicy.PlanFor(7);
            var climb=AmbientFlightPolicy.At(p,p.Duration*.1f);
            Assert.That((climb.Phase,climb.Gliding),Is.EqualTo((AmbientFlightPolicy.Phase.Climb,false)));
            Assert.That(climb.Vertical,Is.GreaterThan(0));
            var down=AmbientFlightPolicy.At(p,p.Duration*.9f);
            Assert.That((down.Phase,down.Gliding),Is.EqualTo((AmbientFlightPolicy.Phase.Descend,true)));
            Assert.That(down.Vertical,Is.LessThan(0));
            float t=AmbientFlightPolicy.Hurry(p,1f);
            Assert.That(AmbientFlightPolicy.At(p,t).Phase,Is.EqualTo(AmbientFlightPolicy.Phase.Descend));
            Assert.That(AmbientFlightPolicy.Hurry(p,p.Duration),Is.GreaterThanOrEqualTo(p.Duration),"never goes back in time");
            Assert.That(AmbientFlightPolicy.NextWait(3),Is.InRange(AmbientFlightPolicy.MinWait,AmbientFlightPolicy.MaxWait));
            Assert.That(AmbientFlightPolicy.MayTakeOff(true,true,false,false,false),Is.True);
            Assert.That(AmbientFlightPolicy.MayTakeOff(true,true,true,false,false),Is.False,"selected stays");
            Assert.That(AmbientFlightPolicy.MayTakeOff(false,true,false,false,false),Is.False,"no wings");
        }
    }
}
