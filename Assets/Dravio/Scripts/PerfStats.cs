using System;
using System.Collections.Generic;
using System.Globalization;

namespace Dravio
{
    /// <summary>
    /// Rolling frame-time meter for the in-game FPS box: average FPS over the last window, the slowest frame and the
    /// "1% low" FPS (average of the slowest 1% of frames, at least one). Pure, so it is testable outside Unity.
    /// </summary>
    public sealed class FpsMeter
    {
        readonly float[] ring;
        int count,head;

        public FpsMeter(int capacity=240){ring=new float[Math.Max(8,capacity)];}

        public int Count=>count;

        public void Push(float seconds)
        {
            if(!(seconds>0f) || float.IsInfinity(seconds))return;
            ring[head]=seconds;head=(head+1)%ring.Length;if(count<ring.Length)count++;
        }

        public void Clear(){count=0;head=0;}

        float Sum(){float s=0f;for(int i=0;i<count;i++)s+=ring[i];return s;}

        public float AverageFps=>count==0?0f:count/Sum();
        public float AverageMs=>count==0?0f:Sum()/count*1000f;

        public float WorstMs
        {
            get{float w=0f;for(int i=0;i<count;i++)w=Math.Max(w,ring[i]);return w*1000f;}
        }

        public float OnePercentLowFps
        {
            get
            {
                if(count==0)return 0f;
                var list=new List<float>(count);for(int i=0;i<count;i++)list.Add(ring[i]);
                list.Sort((a,b)=>b.CompareTo(a));
                int n=Math.Max(1,count/100);float s=0f;for(int i=0;i<n;i++)s+=list[i];
                return n/s;
            }
        }
    }

    /// <summary>
    /// Budgets for the scene performance report and the FPS box, per target. Mobile mid-range is the main target
    /// (landscape phone, the Low/Medium quality tiers); numbers are conservative starting points, not engine limits.
    /// </summary>
    public static class PerfBudgetPolicy
    {
        public enum Target { MobileLow, MobileMid, Pc }

        public sealed class Budget
        {
            public long Triangles;
            public int Batches,ShadowCasters,ParticleSystems,Lights;
            public long TextureMemoryMb;
            public float TargetFps;
        }

        public static Budget For(Target t)=>t switch
        {
            Target.MobileLow=>new Budget{Triangles=250_000,Batches=100,ShadowCasters=40,ParticleSystems=20,Lights=2,TextureMemoryMb=256,TargetFps=30f},
            Target.MobileMid=>new Budget{Triangles=500_000,Batches=150,ShadowCasters=80,ParticleSystems=35,Lights=3,TextureMemoryMb=512,TargetFps=30f},
            _=>new Budget{Triangles=2_000_000,Batches=600,ShadowCasters=300,ParticleSystems=80,Lights=8,TextureMemoryMb=2048,TargetFps=60f},
        };

        public static string TargetName(Target t,bool vi)=>t switch
        {
            Target.MobileLow=>vi?"Điện thoại yếu":"Low-end phone",
            Target.MobileMid=>vi?"Điện thoại tầm trung":"Mid-range phone",
            _=>"PC",
        };

        public enum Verdict { Ok, Near, Over }

        /// <summary>Ok below 80% of the budget, Near up to 100%, Over beyond.</summary>
        public static Verdict Check(double value,double budget)=>budget<=0?Verdict.Ok:value>budget?Verdict.Over:value>budget*.8?Verdict.Near:Verdict.Ok;

        public static string Mark(Verdict v)=>v switch{Verdict.Over=>"VƯỢT",Verdict.Near=>"sát",_=>"ổn"};

        /// <summary>FPS box colour band: good at or above the target, warn down to 2/3 of it, bad below.</summary>
        public static Verdict FpsVerdict(float fps,float target)=>fps>=target?Verdict.Ok:fps>=target*2f/3f?Verdict.Near:Verdict.Over;

        /// <summary>
        /// Draw calls after static batching, roughly: every material slot of a dynamic renderer is a draw; static
        /// (batched) renderers sharing a material merge into one draw per material.
        /// </summary>
        public static int DrawsAfterStaticBatching(IEnumerable<(bool isStatic,IReadOnlyList<int> materials)> renderers)
        {
            int dynamicDraws=0;var staticMaterials=new HashSet<int>();
            if(renderers==null)return 0;
            foreach(var (isStatic,mats) in renderers)
            {
                int n=mats==null?0:mats.Count;
                if(!isStatic){dynamicDraws+=Math.Max(1,n);continue;}
                if(n==0)staticMaterials.Add(int.MinValue);else foreach(int m in mats)staticMaterials.Add(m);
            }
            return dynamicDraws+staticMaterials.Count;
        }

        public static string Compact(long n)=>n>=1_000_000?(n/1_000_000.0).ToString("0.##",CultureInfo.InvariantCulture)+"M"
            :n>=10_000?(n/1000.0).ToString("0.#",CultureInfo.InvariantCulture)+"k":n.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Which extra (non-sun) lights stay on per quality tier: Low none, Medium the 2 nearest to the camera, High all.
    /// The sun (main directional light) is never touched. Pure; the runtime part is DravioLightBudget.
    /// </summary>
    public static class LightBudgetPolicy
    {
        public static int MaxExtra(DravioQualityTier tier)=>tier switch{DravioQualityTier.Low=>0,DravioQualityTier.Medium=>2,_=>int.MaxValue};

        /// <summary>Indices (into <paramref name="distances"/>) of the extra lights to keep on, nearest first.</summary>
        public static HashSet<int> Keep(IReadOnlyList<float> distances,DravioQualityTier tier)
        {
            var keep=new HashSet<int>();
            int max=MaxExtra(tier);
            if(distances==null || max<=0)return keep;
            var order=new List<int>();for(int i=0;i<distances.Count;i++)order.Add(i);
            order.Sort((a,b)=>distances[a]!=distances[b]?distances[a].CompareTo(distances[b]):a.CompareTo(b));
            for(int i=0;i<order.Count && keep.Count<max;i++)keep.Add(order[i]);
            return keep;
        }
    }
}
