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
        /// <summary>Default local offset from the landmark centre (metres) when dropped next to it.</summary>
        public DioramaPoint LandmarkOffset;
    }

    /// <summary>
    /// The seven diorama VFX prefabs in Assets/Dravio/Art/VFX. Budgets are sized for mobile: every emitter is
    /// capped and the whole set stays under <see cref="TotalParticleBudget"/> even if all seven play at once.
    /// </summary>
    public static class DioramaVfxPresets
    {
        public const int TotalParticleBudget=640;
        static DravioPalette.Rgb C(byte r,byte g,byte b)=>new DravioPalette.Rgb(r,g,b);

        public static readonly IReadOnlyList<DioramaVfxPreset> All=new[]
        {
            new DioramaVfxPreset{Id="waterfall_foam",Prefab="VFX_WaterfallFoam",NameVi="Bọt thác",NameEn="Waterfall foam",
                Landmark="LM_CoralSanctuary",Anchor=DioramaAnchor.AquaticAbyss,MaxParticles=120,Rate=48,LifeMin=.8f,LifeMax=1.4f,
                SizeMin=.35f,SizeMax=.9f,SpeedMin=1.2f,SpeedMax=2.4f,Gravity=.35f,Noise=.25f,Shape=DioramaVfxShape.Box,ShapeX=2.4f,ShapeY=.1f,ShapeZ=.5f,
                Motion=DioramaVfxMotion.Spray,Sprite=DioramaVfxSprite.Soft,ColourA=C(240,248,246),ColourB=C(176,222,226),AlphaPeak=.75f,
                LandmarkOffset=new DioramaPoint(0f,0f,4f)},
            new DioramaVfxPreset{Id="cherry_petals",Prefab="VFX_CherryPetals",NameVi="Cánh hoa anh đào rơi",NameEn="Falling cherry petals",
                Landmark="LM_CherryBlossom",Anchor=DioramaAnchor.Meadow,MaxParticles=90,Rate=9,LifeMin=5f,LifeMax=8f,
                SizeMin=.14f,SizeMax=.26f,SpeedMin=.2f,SpeedMax=.5f,Gravity=.04f,Noise=.6f,Shape=DioramaVfxShape.Box,ShapeX=9f,ShapeY=1f,ShapeZ=8f,
                Motion=DioramaVfxMotion.Fall,Sprite=DioramaVfxSprite.Petal,ColourA=C(248,196,206),ColourB=C(236,160,178),AlphaPeak=.95f,
                LandmarkOffset=new DioramaPoint(0f,8f,0f)},
            new DioramaVfxPreset{Id="crystal_dust",Prefab="VFX_CrystalAbyssDust",NameVi="Bụi sáng vực pha lê",NameEn="Crystal abyss motes",
                Landmark="LM_CrystalShrine",Anchor=DioramaAnchor.AquaticAbyss,MaxParticles=80,Rate=12,LifeMin=3.5f,LifeMax=6f,
                SizeMin=.08f,SizeMax=.22f,SpeedMin=.05f,SpeedMax=.25f,Gravity=-.02f,Noise=.35f,Shape=DioramaVfxShape.Sphere,ShapeX=5f,ShapeY=5f,ShapeZ=5f,
                Motion=DioramaVfxMotion.Rise,Sprite=DioramaVfxSprite.Sparkle,Additive=true,ColourA=C(150,232,236),ColourB=C(190,170,240),AlphaPeak=.9f,
                LandmarkOffset=new DioramaPoint(0f,2.5f,0f)},
            new DioramaVfxPreset{Id="astral_swirl",Prefab="VFX_AstralStarSwirl",NameVi="Xoáy sao tinh tú",NameEn="Astral star swirl",
                Landmark="LM_AstralPortal",Anchor=DioramaAnchor.SkyAstral,MaxParticles=110,Rate=22,LifeMin=3f,LifeMax=4.5f,
                SizeMin=.1f,SizeMax=.3f,SpeedMin=.1f,SpeedMax=.3f,Gravity=0f,Noise=.1f,Shape=DioramaVfxShape.Circle,ShapeX=4.5f,ShapeY=0f,ShapeZ=0f,
                Motion=DioramaVfxMotion.Swirl,Sprite=DioramaVfxSprite.Sparkle,Additive=true,ColourA=C(255,232,170),ColourB=C(176,160,255),AlphaPeak=1f,
                LandmarkOffset=new DioramaPoint(0f,5.5f,0f)},
            new DioramaVfxPreset{Id="lotus_ripples",Prefab="VFX_LotusPondRipples",NameVi="Gợn sóng hồ sen",NameEn="Lotus pond ripples",
                Landmark="LM_LotusPond",Anchor=DioramaAnchor.Meadow,MaxParticles=24,Rate=2.2f,LifeMin=2.4f,LifeMax=3.2f,
                SizeMin=.6f,SizeMax=1.1f,SpeedMin=0f,SpeedMax=0f,Gravity=0f,Noise=0f,Shape=DioramaVfxShape.Circle,ShapeX=4.5f,ShapeY=0f,ShapeZ=0f,
                Motion=DioramaVfxMotion.Ripple,Sprite=DioramaVfxSprite.Ring,ColourA=C(236,244,236),ColourB=C(196,226,220),AlphaPeak=.6f,
                LandmarkOffset=new DioramaPoint(0f,.78f,0f)},
            new DioramaVfxPreset{Id="golden_butterflies",Prefab="VFX_GoldenButterflies",NameVi="Bướm vàng bay số 8",NameEn="Golden butterflies (figure 8)",
                Landmark="LM_SunArchway",Anchor=DioramaAnchor.Meadow,MaxParticles=6,Rate=0,LifeMin=1e5f,LifeMax=1e5f,
                SizeMin=.28f,SizeMax=.36f,SpeedMin=0f,SpeedMax=0f,Gravity=0f,Noise=0f,Shape=DioramaVfxShape.Box,ShapeX=6f,ShapeY=1.2f,ShapeZ=3f,
                Motion=DioramaVfxMotion.Figure8,Sprite=DioramaVfxSprite.Butterfly,ColourA=C(246,206,96),ColourB=C(226,164,64),AlphaPeak=1f,
                LandmarkOffset=new DioramaPoint(0f,2.4f,-2.5f)},
            new DioramaVfxPreset{Id="sky_wind",Prefab="VFX_SkyWindRibbons",NameVi="Dải gió trời",NameEn="Sky wind ribbons",
                Landmark="LM_TwinSkyIslands",Anchor=DioramaAnchor.SkyAstral,MaxParticles=24,Rate=3,LifeMin=2.5f,LifeMax=4f,
                SizeMin=.35f,SizeMax=.6f,SpeedMin=4f,SpeedMax=6.5f,Gravity=0f,Noise=.5f,Shape=DioramaVfxShape.Box,ShapeX=14f,ShapeY=6f,ShapeZ=2f,
                Motion=DioramaVfxMotion.Ribbon,Sprite=DioramaVfxSprite.Streak,ColourA=C(250,246,234),ColourB=C(214,226,240),AlphaPeak=.45f,
                LandmarkOffset=new DioramaPoint(-12f,2f,0f)},
        };

        public static bool TryGet(string id,out DioramaVfxPreset preset)
        {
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
