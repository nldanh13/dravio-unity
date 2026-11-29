using System;
using System.Collections.Generic;

namespace Dravio
{
    public enum DioramaVfxShape { Box=0, Circle=1, Sphere=2, Cone=3 }
    public enum DioramaVfxMotion { Fall=0, Rise=1, Drift=2, Swirl=3, Ripple=4, Figure8=5, Ribbon=6, Spray=7 }
    public enum DioramaVfxSprite { Soft=0, Petal=1, Sparkle=2, Ring=3, Butterfly=4, Streak=5 }

    /// <summary>One standalone diorama VFX: everything <see cref="DioramaVfxEmitter"/> needs to build its ParticleSystem.</summary>
    public sealed class DioramaVfxPreset
    {
        public string Id,Prefab,NameVi,NameEn,Landmark;
        public DioramaAnchor Anchor;
        public int MaxParticles;
        public float Rate,LifeMin,LifeMax,SizeMin,SizeMax,SpeedMin,SpeedMax,Gravity,Noise;
        public DioramaVfxShape Shape;
        public float ShapeX,ShapeY,ShapeZ;
        public DioramaVfxMotion Motion;
        public DioramaVfxSprite Sprite;
        public bool Additive;
        public DravioPalette.Rgb ColourA,ColourB;
        public float AlphaPeak;
        /// <summary>Material colour multiplier; above 1 is HDR so Bloom picks it up (butterfly 2.0).</summary>
        public float Intensity=1f;
        /// <summary>Optional soft mist layer (child system) sharing the motion: particle cap, size range, alpha.</summary>
        public int MistParticles;
        public float MistSizeMin,MistSizeMax,MistAlpha;
        /// <summary>Other scene objects to place next to when <see cref="Landmark"/> is missing (name prefix match).</summary>
        public string[] AltTargets=Array.Empty<string>();
        /// <summary>Default local offset from the landmark centre (metres) when dropped next to it.</summary>
        public DioramaPoint LandmarkOffset;
    }

    /// <summary>
    /// The seven diorama VFX prefabs in Assets/Dravio/Art/VFX, named and tuned as DRAVIO_VISUAL_AND_WORLD_SPEC.md 8.1. Budgets are sized for mobile: every emitter is
    /// capped and the whole set stays under <see cref="TotalParticleBudget"/> even if all seven play at once.
    /// </summary>
    public static class DioramaVfxPresets
    {
        public const int TotalParticleBudget=640;
        static DravioPalette.Rgb C(byte r,byte g,byte b)=>new DravioPalette.Rgb(r,g,b);

        public static readonly IReadOnlyList<DioramaVfxPreset> All=new[]
        {
            // Spec 8.1 #1: soft spheres #F2FDFF at every waterfall foot, lifetime 1.2 s, 18/s.
            new DioramaVfxPreset{Id="waterfall_foam",Prefab="VFX_WaterfallFoam",NameVi="Bọt thác",NameEn="Waterfall foam",
                Landmark="LM_CoralSanctuary",Anchor=DioramaAnchor.AquaticAbyss,MaxParticles=32,Rate=18,LifeMin=1.2f,LifeMax=1.2f,
                SizeMin=.35f,SizeMax=.9f,SpeedMin=1.2f,SpeedMax=2.4f,Gravity=.35f,Noise=.25f,Shape=DioramaVfxShape.Box,ShapeX=2.4f,ShapeY=.1f,ShapeZ=.5f,
                Motion=DioramaVfxMotion.Spray,Sprite=DioramaVfxSprite.Soft,ColourA=C(0xF2,0xFD,0xFF),ColourB=C(0xD8,0xEE,0xF4),AlphaPeak=.75f,
                LandmarkOffset=new DioramaPoint(0f,0f,4f)},
            // #2: radius 5 m around the cherry crown, pink #FFE6F2, gravity 0.08, noise 0.6, falling across the wind.
            new DioramaVfxPreset{Id="cherry_petals",Prefab="VFX_CherryPetals",NameVi="Cánh hoa anh đào rơi",NameEn="Falling cherry petals",
                Landmark="LM_CherryBlossom",Anchor=DioramaAnchor.Meadow,MaxParticles=60,Rate=12,LifeMin=3.5f,LifeMax=5f,
                SizeMin=.14f,SizeMax=.26f,SpeedMin=0f,SpeedMax=.1f,Gravity=.08f,Noise=.6f,Shape=DioramaVfxShape.Sphere,ShapeX=10f,ShapeY=10f,ShapeZ=10f,
                Motion=DioramaVfxMotion.Fall,Sprite=DioramaVfxSprite.Petal,ColourA=C(0xFF,0xE6,0xF2),ColourB=C(0xF8,0xC8,0xDE),AlphaPeak=.95f,
                LandmarkOffset=new DioramaPoint(0f,8f,0f)},
            // #3: cyan #22F2FF and violet #9E7BFF motes rising around the Crystal Shrine, 4–6 s, 0.08–0.18 m.
            new DioramaVfxPreset{Id="abyss_spores",Prefab="VFX_AbyssSpores",NameVi="Bào tử sáng vực sâu",NameEn="Abyss spores",
                Landmark="LM_CrystalShrine",Anchor=DioramaAnchor.AquaticAbyss,MaxParticles=72,Rate=12,LifeMin=4f,LifeMax=6f,
                SizeMin=.08f,SizeMax=.18f,SpeedMin=.05f,SpeedMax=.25f,Gravity=-.02f,Noise=.35f,Shape=DioramaVfxShape.Sphere,ShapeX=8f,ShapeY=8f,ShapeZ=8f,
                Motion=DioramaVfxMotion.Rise,Sprite=DioramaVfxSprite.Sparkle,Additive=true,ColourA=C(0x22,0xF2,0xFF),ColourB=C(0x9E,0x7B,0xFF),AlphaPeak=.9f,
                LandmarkOffset=new DioramaPoint(0f,2.5f,0f)},
            // #4: ribbons along the spline Sun Archway → Windmill Outpost → Twin Sky Islands → Astral Portal (WindPath).
            new DioramaVfxPreset{Id="sky_wind",Prefab="VFX_SkyWindRibbons",NameVi="Dải gió trời",NameEn="Sky wind ribbons",
                Landmark="LM_TwinSkyIslands",Anchor=DioramaAnchor.SkyAstral,MaxParticles=24,Rate=4,LifeMin=4f,LifeMax=6f,
                SizeMin=.3f,SizeMax=.55f,SpeedMin=0f,SpeedMax=0f,Gravity=0f,Noise=0f,Shape=DioramaVfxShape.Box,ShapeX=3f,ShapeY=1.5f,ShapeZ=3f,
                Motion=DioramaVfxMotion.Ribbon,Sprite=DioramaVfxSprite.Streak,ColourA=C(250,246,234),ColourB=C(214,226,240),AlphaPeak=.5f,
                LandmarkOffset=new DioramaPoint(0f,0f,0f)},
            // #5: violet-blue mist plus slow stars swirling under the Astral Portal island.
            new DioramaVfxPreset{Id="astral_vortex",Prefab="VFX_AstralStarVortex",NameVi="Xoáy sao tinh tú",NameEn="Astral star vortex",
                Landmark="LM_AstralPortal",Anchor=DioramaAnchor.SkyAstral,MaxParticles=90,Rate=20,LifeMin=3f,LifeMax=4.5f,
                SizeMin=.1f,SizeMax=.28f,SpeedMin=.1f,SpeedMax=.3f,Gravity=0f,Noise=.1f,Shape=DioramaVfxShape.Circle,ShapeX=4.5f,ShapeY=0f,ShapeZ=0f,
                Motion=DioramaVfxMotion.Swirl,Sprite=DioramaVfxSprite.Sparkle,Additive=true,ColourA=C(0xB8,0xA6,0xFF),ColourB=C(0x7F,0xB6,0xFF),AlphaPeak=1f,
                MistParticles=18,MistSizeMin=1.6f,MistSizeMax=3.2f,MistAlpha=.22f,
                LandmarkOffset=new DioramaPoint(0f,-3.5f,0f)},
            // #6: very thin white rings around the bridge foot and the lotus leaves.
            new DioramaVfxPreset{Id="pond_ripples",Prefab="VFX_PondRipples",NameVi="Gợn sóng hồ sen",NameEn="Pond ripples",
                Landmark="LM_LotusPond",Anchor=DioramaAnchor.Meadow,MaxParticles=24,Rate=2.4f,LifeMin=2.4f,LifeMax=3.2f,
                SizeMin=.6f,SizeMax=1.1f,SpeedMin=0f,SpeedMax=0f,Gravity=0f,Noise=0f,Shape=DioramaVfxShape.Circle,ShapeX=4.5f,ShapeY=0f,ShapeZ=0f,
                Motion=DioramaVfxMotion.Ripple,Sprite=DioramaVfxSprite.Ring,ColourA=C(255,255,255),ColourB=C(236,246,248),AlphaPeak=.55f,
                LandmarkOffset=new DioramaPoint(0f,.78f,0f)},
            // #7: 1–2 glowing butterflies #FFF08A (HDR 2.0) flying a figure 8 in front of the azure hatchling.
            new DioramaVfxPreset{Id="golden_butterfly",Prefab="VFX_GoldenButterfly",NameVi="Bướm vàng bay số 8",NameEn="Golden butterfly (figure 8)",
                Landmark="SK_Dragon_AzureBaby",AltTargets=new[]{"DRG_droplet"},Anchor=DioramaAnchor.Meadow,MaxParticles=2,Rate=0,LifeMin=1e5f,LifeMax=1e5f,
                SizeMin=.3f,SizeMax=.36f,SpeedMin=0f,SpeedMax=0f,Gravity=0f,Noise=0f,Shape=DioramaVfxShape.Box,ShapeX=2.6f,ShapeY=.6f,ShapeZ=1.3f,
                Motion=DioramaVfxMotion.Figure8,Sprite=DioramaVfxSprite.Butterfly,Additive=true,ColourA=C(0xFF,0xF0,0x8A),ColourB=C(0xFF,0xF0,0x8A),AlphaPeak=1f,
                Intensity=2f,
                // toward the camera (yaw -38°) and up, so the 8 reads in front of the dragon
                LandmarkOffset=new DioramaPoint(.9f,1.1f,-1.2f)},
        };

        /// <summary>Old ids from the first prefab set, so scenes saved before the spec rename keep working.</summary>
        static readonly Dictionary<string,string> Legacy=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            {"crystal_dust","abyss_spores"},{"astral_swirl","astral_vortex"},{"lotus_ripples","pond_ripples"},{"golden_butterflies","golden_butterfly"},
        };

        /// <summary>World-space wind path for VFX_SkyWindRibbons: the four landmarks of spec 8.1 #4, 3 m above each.</summary>
        public static readonly DioramaPoint[] WindPath=
        {
            new DioramaPoint(4f,3.2f,11f),      // LM_SunArchway (4, 0.2, 11)
            new DioramaPoint(19f,14.5f,20f),    // LM_WindmillOutpost (19, 11.5, 20)
            new DioramaPoint(32f,19.5f,28f),    // LM_TwinSkyIslands (32, 16.5, 28)
            new DioramaPoint(48f,27.5f,38f),    // LM_AstralPortal (48, 24.5, 38)
        };
        public const float WindPathHeight=3f;

        /// <summary>Uniform Catmull-Rom through <paramref name="pts"/>, t in [0,1] over the whole path.</summary>
        public static DioramaPoint Spline(IReadOnlyList<DioramaPoint> pts,double t)
        {
            int n=pts.Count;
            if(n==0)return default;
            if(n==1)return pts[0];
            t=t<0?0:t>1?1:t;
            double f=t*(n-1);int i=(int)Math.Min(n-2,Math.Floor(f));double u=f-i;
            var p0=pts[Math.Max(0,i-1)];var p1=pts[i];var p2=pts[i+1];var p3=pts[Math.Min(n-1,i+2)];
            double u2=u*u,u3=u2*u;
            float C1(float a,float b,float c,float d)=>(float)(.5*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u2+(-a+3*b-3*c+d)*u3));
            return new DioramaPoint(C1(p0.X,p1.X,p2.X,p3.X),C1(p0.Y,p1.Y,p2.Y,p3.Y),C1(p0.Z,p1.Z,p2.Z,p3.Z));
        }

        public static int TotalParticles(){int n=0;foreach(var p in All)n+=p.MaxParticles+p.MistParticles;return n;}

        public static bool TryGet(string id,out DioramaVfxPreset preset)
        {
            if(id!=null && Legacy.TryGetValue(id,out var renamed))id=renamed;
            foreach(var p in All)if(string.Equals(p.Id,id,StringComparison.Ordinal)){preset=p;return true;}
            preset=null;return false;
        }

        /// <summary>
        /// Lemniscate of Gerono (a horizontal figure 8) used for the butterflies. phase in radians; one loop per 2π.
        /// x = w·sin φ, z = d·sin φ·cos φ, y = h·sin(2φ + 0.6)·0.5 for a gentle bob. Crosses the origin twice per loop.
        /// </summary>
        public static DioramaPoint Figure8(double phase,float width,float depth,float height)
        {
            double s=Math.Sin(phase),c=Math.Cos(phase);
            return new DioramaPoint((float)(width*.5*s),(float)(height*.5*Math.Sin(2*phase+.6)),(float)(depth*s*c));
        }

        /// <summary>Wing flap 0..1 (1 = open). Fast enough to read as fluttering, never fully closed.</summary>
        public static float Flap(double seconds,int index)=>(float)(.55+.45*Math.Abs(Math.Sin(seconds*11.0+index*1.7)));
    }
}
