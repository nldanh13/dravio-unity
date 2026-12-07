using System.Collections.Generic;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class PerfStatsTests
    {
        [Test]
        public void Meter_reports_average_worst_and_one_percent_low()
        {
            var m=new FpsMeter(200);
            Assert.That(m.AverageFps,Is.EqualTo(0f));
            for(int i=0;i<198;i++)m.Push(1f/60f);
            m.Push(.1f);m.Push(.05f);
            Assert.That(m.Count,Is.EqualTo(200));
            Assert.That(m.WorstMs,Is.EqualTo(100f).Within(.01f));
            Assert.That(m.OnePercentLowFps,Is.EqualTo(2f/.15f).Within(.01f),"slowest 1% = two frames");
            Assert.That(m.AverageFps,Is.LessThan(60f).And.GreaterThan(50f));
            m.Push(-1f);m.Push(0f);m.Push(float.PositiveInfinity);
            Assert.That(m.Count,Is.EqualTo(200),"bad samples ignored");
            for(int i=0;i<400;i++)m.Push(1f/30f);
            Assert.That(m.AverageFps,Is.EqualTo(30f).Within(.01f),"old frames roll out");
            m.Clear();Assert.That(m.Count,Is.EqualTo(0));
        }

        [Test]
        public void Extra_lights_follow_the_quality_tier()
        {
            var d=new[]{9f,2f,5f,1f};
            Assert.That(LightBudgetPolicy.Keep(d,DravioQualityTier.Low),Is.Empty);
            Assert.That(LightBudgetPolicy.Keep(d,DravioQualityTier.Medium),Is.EquivalentTo(new[]{3,1}));
            Assert.That(LightBudgetPolicy.Keep(d,DravioQualityTier.High).Count,Is.EqualTo(4));
            Assert.That(LightBudgetPolicy.Keep(null,DravioQualityTier.High),Is.Empty);
        }

        [Test]
        public void Static_renderers_merge_per_material()
        {
            var r=new List<(bool,IReadOnlyList<int>)>
            {
                (false,new[]{1,2}),      // dynamic, two materials: 2 draws
                (false,new int[0]),      // dynamic, no material: still 1
                (true,new[]{5}),(true,new[]{5}),(true,new[]{5,6}), // static: materials 5 and 6 → 2 draws
            };
            Assert.That(PerfBudgetPolicy.DrawsAfterStaticBatching(r),Is.EqualTo(5));
            Assert.That(PerfBudgetPolicy.DrawsAfterStaticBatching(null),Is.EqualTo(0));
        }

        [Test]
        public void Budgets_and_verdicts()
        {
            var mid=PerfBudgetPolicy.For(PerfBudgetPolicy.Target.MobileMid);
            Assert.That(mid.Triangles,Is.EqualTo(500_000));
            Assert.That(PerfBudgetPolicy.Check(300_000,mid.Triangles),Is.EqualTo(PerfBudgetPolicy.Verdict.Ok));
            Assert.That(PerfBudgetPolicy.Check(450_000,mid.Triangles),Is.EqualTo(PerfBudgetPolicy.Verdict.Near));
            Assert.That(PerfBudgetPolicy.Check(600_000,mid.Triangles),Is.EqualTo(PerfBudgetPolicy.Verdict.Over));
            Assert.That(PerfBudgetPolicy.FpsVerdict(31,30),Is.EqualTo(PerfBudgetPolicy.Verdict.Ok));
            Assert.That(PerfBudgetPolicy.FpsVerdict(22,30),Is.EqualTo(PerfBudgetPolicy.Verdict.Near));
            Assert.That(PerfBudgetPolicy.FpsVerdict(15,30),Is.EqualTo(PerfBudgetPolicy.Verdict.Over));
            Assert.That(PerfBudgetPolicy.Compact(1_250_000),Is.EqualTo("1.25M"));
            Assert.That(PerfBudgetPolicy.Compact(97_164),Is.EqualTo("97.2k"));
            Assert.That(PerfBudgetPolicy.For(PerfBudgetPolicy.Target.MobileLow).Triangles,Is.LessThan(mid.Triangles));
        }
    }
}
