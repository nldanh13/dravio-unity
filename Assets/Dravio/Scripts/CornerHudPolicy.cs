using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Economy;
using Dravio.Domain.Progression;

namespace Dravio
{
    /// <summary>
    /// Data and rules of the four-corner HUD (Docs/DRAVIO_UI_UX_DESIGN_SPEC.md 3.1) and the quick care bar (3.4 level 1).
    /// Plain C#, read-only: numbers come from the Domain, visibility from <see cref="SanctuaryStageEvaluator"/> stages
    /// (progressive disclosure). <see cref="CornerHud"/> only draws what this returns.
    /// </summary>
    public static class CornerHudPolicy
    {
        // ---------- progressive disclosure (spec 1, 3.1) ----------
        public static bool ShowPassport(SanctuaryStage s)=>s>=SanctuaryStage.Act1A_MeadowCompanion;
        public static bool ShowGreenhouse(SanctuaryStage s)=>s>=SanctuaryStage.Act1B_Greenhouse;
        public static bool ShowRealmBar(SanctuaryStage s)=>s>=SanctuaryStage.Act2A_CoastalMangrove;
        public static bool ShowExpedition(SanctuaryStage s)=>s>=SanctuaryStage.Act6_RuinsAndFullView;

        /// <summary>Bottom-left realm pills, in spec order. Locked ones are drawn dim with a cloud mark.</summary>
        public static readonly IReadOnlyList<(DioramaAnchor anchor,string vi,string en)> Realms=new[]
        {
            (DioramaAnchor.Overview,"Toàn cảnh","Overview"),
            (DioramaAnchor.Meadow,"Đồng Cỏ","Meadow"),
            (DioramaAnchor.AquaticAbyss,"Thủy Vực","Aquatic"),
            (DioramaAnchor.SkyAstral,"Đảo Gió","Sky Isles"),
            (DioramaAnchor.RuinedPlateau,"Phế Tích","Ruins"),
        };

        public static bool RealmOpen(DioramaAnchor a,SanctuaryStage s)=>SanctuaryStageEvaluator.AnchorUnlocked(a,s);

        // ---------- top-left: sanctuary level ----------
        public static int Level(GameState s)=>PlayerLevels.LevelOf(s);

        /// <summary>0..1 progress inside the current level (the EXP arc of the badge).</summary>
        public static float LevelProgress(GameState s)
        {
            long total=s?.PlayerProgress?.TotalXp??0;
            int lv=PlayerLevels.LevelForXp(total);
            long need=PlayerLevels.XpToNext(lv);
            if(need<=0)return 1f;
            return Math.Max(0f,Math.Min(1f,(float)PlayerLevels.XpIntoLevel(total)/need));
        }

        // ---------- top-right: resources ----------
        /// <summary>Spec economy 1: short whole numbers, never decimals of a coin: 125, 1.4K, 12.8K, 3.1M (rounded down).</summary>
        public static string Compact(long whole)
        {
            if(whole<0)return "-"+Compact(-whole);
            if(whole<1000)return whole.ToString(CultureInfo.InvariantCulture);
            if(whole<1_000_000)return (Math.Floor(whole/100.0)/10).ToString("0.#",CultureInfo.InvariantCulture)+"K";
            return (Math.Floor(whole/100_000.0)/10).ToString("0.#",CultureInfo.InvariantCulture)+"M";
        }

        public static string Gold(GameState s)=>Compact(s==null?0:s.Player.Gold.Micro/1_000_000);
        public static string Food(GameState s)=>Compact(FoodRules.FoodOf(s));

        /// <summary>Dragons living in habitats / room in the unlocked realms (habitat tiers included).</summary>
        public static (int used,int capacity) Dragons(GameState s)
        {
            if(s==null)return (0,0);
            int used=0,cap=0;
            foreach(ZoneState z in s.Zones)
            {
                if(z==null || !z.Unlocked)continue;
                cap+=HabitatTiers.ZoneCapacity(s,z);
                foreach(DragonState d in s.Dragons)if(d.Location.Kind==LocationKind.Zone && d.Location.ZoneId==z.Id)used++;
            }
            return (used,cap);
        }

        // ---------- quick care bar ----------
        public static string StageName(DragonLevelStage st,bool vi)=>st switch
        {
            DragonLevelStage.Baby=>vi?"Nhỏ":"Baby",
            DragonLevelStage.Juvenile=>vi?"Thiếu niên":"Juvenile",
            DragonLevelStage.Adult=>vi?"Trưởng thành":"Adult",
            _=>vi?"Lão luyện":"Elder",
        };

        /// <summary>
        /// The one growth-stage label shown everywhere (island name bubble, quick care bar, passport): the Domain growth
        /// stage (time-based, the one breeding checks), "Elder" for an adult that reached dragon Lv 20. The feeding level
        /// is shown next to it as "Lv N", never as a second stage name.
        /// </summary>
        public static string GrowthLabel(GameState s,DragonState d,bool vi,bool withPercent=false)
        {
            if(d==null || !SpeciesCatalog.TryGet(d.SpeciesId,out var sp))return "";
            var stage=EconomyRates.GrowthStageOf(d.XpSec,sp);
            int pct=sp.GrowthTimeSec<=0?100:(int)Math.Floor(Math.Min(1.0,Math.Max(0.0,d.XpSec/sp.GrowthTimeSec))*100);
            string tail=withPercent?" "+pct+"%":"";
            switch(stage)
            {
                case GrowthStage.Baby:return (vi?"Rồng non":"Baby")+tail;
                case GrowthStage.Juvenile:return (vi?"Đang lớn":"Growing")+tail;
                default:return DragonLevels.LevelOf(s,d.Uid)>=DragonLevels.ElderLevel?(vi?"Lão luyện":"Elder"):(vi?"Trưởng thành":"Adult");
            }
        }

        public static string Title(GameState s,DragonState d,bool vi)
        {
            if(d==null)return "";
            string name=string.IsNullOrEmpty(d.Nickname)?SpeciesName(d.SpeciesId):d.Nickname;
            int lv=DragonLevels.LevelOf(s,d.Uid);
            return name+" · Lv "+lv+" · "+GrowthLabel(s,d,vi);
        }

        static string SpeciesName(string id)=>string.IsNullOrEmpty(id)?"":char.ToUpperInvariant(id[0])+id.Substring(1);

        /// <summary>Three mini bars (0..1): energy, comfort (mood), health. Missing vitals read as full.</summary>
        public static IReadOnlyList<(string vi,string en,float value)> Bars(DragonState d)
        {
            Vitals v=d?.Vitals;
            float F(int x)=>Math.Max(0f,Math.Min(1f,x/(float)HealthCatalog.VitalMax));
            return new[]
            {
                ("Năng lượng","Energy",v==null?1f:F(v.Energy)),
                ("Vui vẻ","Mood",v==null?1f:F(v.Comfort)),
                ("Sức khỏe","Health",v==null?1f:F(v.Health)),
            };
        }

        public static string FeedLabel(GameState s,bool vi)=>(vi?"Cho ăn · ":"Feed · ")+Food(s);
    }
}
