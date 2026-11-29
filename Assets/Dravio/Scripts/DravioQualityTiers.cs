using System;

namespace Dravio
{
    public enum DravioQualityTier { Low=0, Medium=1, High=2 }

    /// <summary>One row of Docs/DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md section 2.</summary>
    public readonly struct DravioQualityProfile
    {
        public readonly DravioQualityTier Tier;
        public readonly float RenderScale,ShadowDistance,Density;
        public readonly int Msaa,ShadowResolution,ShadowCascades,TargetFps,MaxBatches;
        /// <summary>0 = hard / low soft, 1 = medium soft, 2 = high soft.</summary>
        public readonly int SoftShadowQuality;
        public readonly bool BloomHighQuality;
        public readonly float BloomScatterCap;
        public DravioQualityProfile(DravioQualityTier tier,float renderScale,int msaa,int shadowRes,int soft,float shadowDistance,int cascades,
            bool bloomHq,float bloomScatterCap,float density,int fps,int batches)
        {
            Tier=tier;RenderScale=renderScale;Msaa=msaa;ShadowResolution=shadowRes;SoftShadowQuality=soft;ShadowDistance=shadowDistance;
            ShadowCascades=cascades;BloomHighQuality=bloomHq;BloomScatterCap=bloomScatterCap;Density=density;TargetFps=fps;MaxBatches=batches;
        }
    }

    /// <summary>Low / Medium / High tiers, the LOD rule and the density rule (pure, tested).</summary>
    public static class DravioQualityTiers
    {
        public const string PrefKey="Dravio.QualityTier";
        /// <summary>Phones under this much RAM start on Low (heat and battery); larger phones on Medium.</summary>
        public const int MobileMediumMinMemoryMb=6000;

        /// <summary>
        /// First-launch tier when the player has not picked one: desktop Medium (as before); phones Low, or Medium with
        /// 6 GB of RAM or more. The player can change it in Settings.
        /// </summary>
        public static DravioQualityTier DefaultFor(bool mobile,int systemMemoryMb)=>
            !mobile?DravioQualityTier.Medium:systemMemoryMb>=MobileMediumMinMemoryMb?DravioQualityTier.Medium:DravioQualityTier.Low;
        /// <summary>Spec 2: LOD1 holds about 45% of the triangles and takes over beyond 55 m.</summary>
        public const float Lod1Distance=55f,Lod1TriangleShare=.45f;
        /// <summary>Spec 5.1 cascade splits (High world spec) used by Medium and High; Low uses 2 cascades at 25%.</summary>
        public static readonly float[] FourCascadeSplits={.08f,.22f,.48f};
        public const float TwoCascadeSplit=.25f;

        public static readonly DravioQualityProfile Low=new DravioQualityProfile(DravioQualityTier.Low,.85f,1,1024,0,85f,2,false,.5f,.5f,30,100);
        public static readonly DravioQualityProfile Medium=new DravioQualityProfile(DravioQualityTier.Medium,1f,2,2048,1,120f,4,false,.65f,.75f,60,130);
        public static readonly DravioQualityProfile High=new DravioQualityProfile(DravioQualityTier.High,1f,4,4096,2,150f,4,true,.65f,1f,60,150);

        public static DravioQualityProfile Of(DravioQualityTier t)=>t switch{DravioQualityTier.Low=>Low,DravioQualityTier.High=>High,_=>Medium};

        public static string AssetName(DravioQualityTier t)=>"URP_Dravio_"+t;

        /// <summary>
        /// LODGroup screen-relative height at which an object of <paramref name="objectHeight"/> metres is
        /// <paramref name="distance"/> metres from a camera with vertical <paramref name="fovDegrees"/>.
        /// </summary>
        public static float ScreenRelativeHeight(float objectHeight,float distance,float fovDegrees)
        {
            if(distance<=0f)return 1f;
            double h=2.0*distance*Math.Tan(fovDegrees*Math.PI/360.0);
            return (float)Math.Min(1.0,objectHeight/h);
        }

        /// <summary>LOD0 → LOD1 switch for the diorama camera (FOV 28°): beyond 55 m.</summary>
        public static float Lod1Threshold(float objectHeight)=>ScreenRelativeHeight(objectHeight,Lod1Distance,DioramaCameraMath.Fov);

        /// <summary>Cull threshold: the object is smaller than about 4 pixels on a 1080p screen.</summary>
        public const float CullThreshold=.004f;

        /// <summary>How many of <paramref name="count"/> particles / cloud puffs to keep at a density (at least 1 when count &gt; 0).</summary>
        public static int Keep(int count,float density)
        {
            if(count<=0)return 0;
            density=density<0f?0f:density>1f?1f:density;
            return Math.Max(1,(int)Math.Ceiling(count*density));
        }

        /// <summary>Evenly spread choice of which items stay on: item i of n is kept when it is one of the Keep(n) picks.</summary>
        public static bool KeepIndex(int index,int count,float density)
        {
            int keep=Keep(count,density);
            if(keep>=count)return true;
            // Bresenham-style: keep index i when floor((i+1)*keep/count) > floor(i*keep/count).
            return (index+1)*keep/count>index*keep/count;
        }
    }
}

namespace Dravio
{
    /// <summary>The tier in use at runtime. <see cref="DravioQualityController"/> sets it; VFX and cloud groups listen.</summary>
    public static class DravioQualityRuntime
    {
        static DravioQualityTier current=DravioQualityTier.High;
        public static event Action<DravioQualityTier> Changed;
        public static DravioQualityTier Current
        {
            get=>current;
            set{if(current==value)return;current=value;Changed?.Invoke(value);}
        }
        /// <summary>Clouds and VFX density for the current tier (High = 1, before any controller runs).</summary>
        public static float Density=>DravioQualityTiers.Of(current).Density;
    }
}
