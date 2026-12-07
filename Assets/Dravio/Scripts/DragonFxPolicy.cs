using System;
using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Core;

namespace Dravio
{
    /// <summary>
    /// What particles each dragon shows (pure, testable): a soft element aura around it, and short bursts for
    /// moments (petted, eating, level-up, take-off / landing). Particle sprites reuse the procedural VFX sprites
    /// (<see cref="DioramaVfxSprite"/>), so no texture ships. Budgets follow the quality tier: Low keeps only
    /// small bursts, Medium fewer and dimmer auras, High everything.
    /// </summary>
    public static class DragonFxPolicy
    {
        public enum Burst { Pet, Feed, LevelUp, TakeOff, Land }

        public struct Rgba{public float R,G,B,A;public Rgba(float r,float g,float b,float a){R=r;G=g;B=b;A=a;}}

        public sealed class Aura
        {
            public DioramaVfxSprite Sprite;
            public Rgba ColourA,ColourB;
            public float Rate,Lifetime,Size,Rise,Radius;
            public bool Additive;
        }

        public sealed class BurstSpec
        {
            public DioramaVfxSprite Sprite;
            public Rgba Colour;
            public int Count;
            public float Lifetime,Size,Speed,Rise;
            public bool Additive;
        }

        public sealed class Budget
        {
            /// <summary>Most dragons with an aura at once (nearest to the camera first).</summary>
            public int MaxAuras;
            public float AuraRateScale,BurstScale;
        }

        static Rgba Hex(int rgb,float a=1f)=>new Rgba(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);

        /// <summary>Aura of the dragon's main element.</summary>
        public static Aura AuraFor(ElementType element)=>element switch
        {
            // Embers drifting up.
            ElementType.Fire=>new Aura{Sprite=DioramaVfxSprite.Soft,ColourA=Hex(0xFFB347),ColourB=Hex(0xFF6A3D),Rate=3f,Lifetime=1.6f,Size=.07f,Rise=.35f,Radius=.28f,Additive=true},
            // Glints like droplets.
            ElementType.Water=>new Aura{Sprite=DioramaVfxSprite.Sparkle,ColourA=Hex(0x9EE7FF),ColourB=Hex(0x4FC3F7),Rate=2f,Lifetime=1.4f,Size=.08f,Rise=.05f,Radius=.32f,Additive=true},
            // Leaves and petals falling.
            ElementType.Nature=>new Aura{Sprite=DioramaVfxSprite.Petal,ColourA=Hex(0x8BD17C),ColourB=Hex(0xF5A3C7),Rate=1.5f,Lifetime=2.2f,Size=.09f,Rise=-.12f,Radius=.35f,Additive=false},
            // Light wind streaks.
            ElementType.Sky=>new Aura{Sprite=DioramaVfxSprite.Streak,ColourA=Hex(0xFFFFFF,.8f),ColourB=Hex(0xCFE8FF,.7f),Rate=1.5f,Lifetime=1.1f,Size=.14f,Rise=.08f,Radius=.38f,Additive=true},
            // Star dust.
            _=>new Aura{Sprite=DioramaVfxSprite.Sparkle,ColourA=Hex(0xD7B8FF),ColourB=Hex(0xFFF2A8),Rate=2.5f,Lifetime=1.8f,Size=.07f,Rise=.12f,Radius=.33f,Additive=true},
        };

        public static BurstSpec BurstFor(Burst kind)=>kind switch
        {
            Burst.Pet=>new BurstSpec{Sprite=DioramaVfxSprite.Sparkle,Colour=Hex(0xFF9EC8),Count=10,Lifetime=.9f,Size=.09f,Speed=.45f,Rise=.4f,Additive=true},
            Burst.Feed=>new BurstSpec{Sprite=DioramaVfxSprite.Soft,Colour=Hex(0xFFD27A),Count=8,Lifetime=.7f,Size=.06f,Speed=.35f,Rise=.2f,Additive=false},
            Burst.LevelUp=>new BurstSpec{Sprite=DioramaVfxSprite.Sparkle,Colour=Hex(0xFFE27A),Count=18,Lifetime=1.3f,Size=.11f,Speed=.7f,Rise=.8f,Additive=true},
            Burst.TakeOff=>new BurstSpec{Sprite=DioramaVfxSprite.Soft,Colour=Hex(0xCDB38A,.8f),Count=10,Lifetime=.8f,Size=.12f,Speed=.6f,Rise=.05f,Additive=false},
            _=>new BurstSpec{Sprite=DioramaVfxSprite.Soft,Colour=Hex(0xCDB38A,.8f),Count=8,Lifetime=.7f,Size=.11f,Speed=.5f,Rise=.03f,Additive=false},
        };

        public static Budget BudgetFor(DravioQualityTier tier)=>tier switch
        {
            DravioQualityTier.Low=>new Budget{MaxAuras=0,AuraRateScale=0f,BurstScale=.5f},
            DravioQualityTier.Medium=>new Budget{MaxAuras=4,AuraRateScale=.6f,BurstScale=.75f},
            _=>new Budget{MaxAuras=8,AuraRateScale=1f,BurstScale=1f},
        };

        /// <summary>Particles a burst emits under a budget (at least 1 when the burst is allowed at all).</summary>
        public static int BurstCount(Burst kind,Budget budget)=>
            budget==null || budget.BurstScale<=0f?0:Math.Max(1,(int)Math.Round(BurstFor(kind).Count*budget.BurstScale));

        /// <summary>Which dragons keep an aura: the nearest to the camera, up to the budget.</summary>
        public static HashSet<string> AuraHolders(IEnumerable<KeyValuePair<string,float>> distances,Budget budget)
        {
            var list=new List<KeyValuePair<string,float>>(distances);
            list.Sort((a,b)=>a.Value!=b.Value?a.Value.CompareTo(b.Value):string.CompareOrdinal(a.Key,b.Key));
            var keep=new HashSet<string>(StringComparer.Ordinal);
            int max=budget?.MaxAuras??0;
            for(int i=0;i<list.Count && keep.Count<max;i++)keep.Add(list[i].Key);
            return keep;
        }

        /// <summary>Moments read from Domain events (never sent by presentation): petted, ate, levelled up.</summary>
        public static IEnumerable<(string uid,Burst burst)> FromEvents(IReadOnlyList<DomainEvent> events)
        {
            if(events==null)yield break;
            foreach(var e in events)
            {
                if(e is DragonPetted p && p.DragonUid!=null)yield return (p.DragonUid,Burst.Pet);
                else if(e is FoodConsumed f && f.DragonUid!=null)yield return (f.DragonUid,Burst.Feed);
                else if(e is DragonFeedStep step && step.LeveledUp && step.DragonUid!=null)yield return (step.DragonUid,Burst.LevelUp);
                else if(e is StageChanged st && st.DragonUid!=null)yield return (st.DragonUid,Burst.LevelUp);
            }
        }
    }
}
