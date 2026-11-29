using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;

namespace Dravio
{
    /// <summary>
    /// Reads a <see cref="SanctuaryProgressSnapshot"/> out of the Domain GameState without changing it. Fields the save
    /// does not track yet are reported in <see cref="Untracked"/> and read as "not met", so the strict chain waits there;
    /// <see cref="SanctuaryStageEvaluator.ClampToWorld"/> still shows every world the Domain has opened.
    /// </summary>
    public static class SanctuaryProgressSource
    {
        /// <summary>
        /// Script inputs with no Domain data yet: named research (R_ANCIENT_STREAM, R_SUN_GATE,
        /// R_ASTRAL_CHART), resolved health events (discharged cases leave the save), saved gate clears.
        /// </summary>
        public static readonly string[] Untracked={"ResolvedHealthEvents","ClearedGateIds (saved in playerProgress.clearedVeils)"};

        public static SanctuaryProgressSnapshot FromState(GameState s,IEnumerable<string> clearedGates=null)
        {
            var b=new SanctuaryProgressSnapshot.Builder();
            if(s==null)return b.Build();
            var species=new HashSet<string>();
            var adultElements=new HashSet<ElementType>();
            foreach(var d in s.Dragons)
            {
                if(d==null)continue;
                b.TotalDragons++;
                if(d.SpeciesId!=null)species.Add(d.SpeciesId);
                if(!SpeciesCatalog.TryGet(d.SpeciesId,out var sp))continue;
                bool water=false,sky=false;
                foreach(var e in sp.Elements){if(e==ElementType.Water)water=true;if(e==ElementType.Sky)sky=true;}
                if(water)b.WaterDragons++;
                if(sky)b.SkyDragons++;
                if(sp.Rarity>=Rarity.Rare || sp.Elements.Count>1)b.RareOrHybridDragons++;
                if(Lifecycle.StageOf(d)==GrowthStage.Adult)
                {
                    b.AdultDragons++;
                    if(sp.Elements.Count>0)adultElements.Add(sp.Elements[0]);
                }
            }
            b.UniqueSpeciesCount=species.Count;
            b.AdultElementVariety=adultElements.Count;
            var stats=s.Player?.Stats;
            b.HatchedDragons=stats!=null?(int)System.Math.Min(int.MaxValue,stats.TotalHatched):0;
            if(b.HatchedDragons<b.TotalDragons)b.HatchedDragons=b.TotalDragons; // starter dragons count as hatched
            b.FeedActions=stats!=null?(int)System.Math.Min(int.MaxValue,stats.TotalFeedClicks):0;
            // A habitat the Domain has opened counts as its diorama plot being built.
            var built=new List<string>();
            foreach(var z in s.Zones)
            {
                if(z==null || !z.Unlocked || z.UnlockedHabitatIds==null)continue;
                foreach(var h in z.UnlockedHabitatIds)
                    if(h!=null && DioramaPresentationConfig.HabitatPlot.TryGetValue(h,out var plot))built.Add(plot);
            }
            b.BuiltPlotIds=built;
            b.ClearedGateIds=clearedGates;
            // U8.3: named greenhouse research lives in playerProgress.
            b.CompletedResearchIds=s.PlayerProgress?.ResearchDone;
            // U8.1 player level is the sanctuary level of the progression script.
            b.SanctuaryLevel=Dravio.Domain.Progression.PlayerLevels.LevelOf(s);
            return b.Build();
        }

        public static bool WorldUnlocked(GameState s,string zoneId)=>s?.FindZone(zoneId)?.Unlocked==true;

        /// <summary>The stage the diorama should show for this save: strict chain, then kept in line with the Domain worlds.</summary>
        public static SanctuaryStage StageOf(GameState s,IEnumerable<string> clearedGates=null)
        {
            var stage=SanctuaryStageEvaluator.EvaluateHighestUnlockedStage(FromState(s,clearedGates));
            return SanctuaryStageEvaluator.ClampToWorld(stage,WorldUnlocked(s,"ocean"),WorldUnlocked(s,"sky"));
        }
    }
}
