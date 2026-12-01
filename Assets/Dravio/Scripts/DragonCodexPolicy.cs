using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Progression;

namespace Dravio
{
    /// <summary>
    /// "Đồ giám rồng": one card per catalog species, grouped by main element, with the three growth stages
    /// (seen ones from the Codex, others as silhouettes) and the real chance of that species from each egg pack.
    /// Pack chance = rarity odds of the pack ÷ number of pack-eligible species of that rarity, exactly as
    /// <see cref="Dravio.Domain.Economy.PackRolls.RollSpecies"/> rolls (rarity by weight, then uniform species).
    /// Read-only; undiscovered species keep their name hidden like the collection screen.
    /// </summary>
    public static class DragonCodexPolicy
    {
        public static readonly GrowthStage[] Stages={GrowthStage.Baby,GrowthStage.Juvenile,GrowthStage.Adult};

        public sealed class PackChance{public string PackId,Name;public double Percent;public string Text;}

        public sealed class Card
        {
            public string SpeciesId,Name,Elements,How;
            public Rarity Rarity;
            public ElementType MainElement;
            public bool Discovered;
            public int Owned,Stars;
            /// <summary>Seen stages, in <see cref="Stages"/> order.</summary>
            public bool[] Seen=new bool[3];
            public List<PackChance> Packs=new List<PackChance>();
        }

        /// <summary>Tabs: null = all, then each element that has at least one species, in enum order.</summary>
        public static List<ElementType?> Tabs()
        {
            var tabs=new List<ElementType?>{null};
            foreach(ElementType e in Enum.GetValues(typeof(ElementType)))
                if(SpeciesCatalog.All.Any(sp=>sp.Elements.Count>0 && sp.Elements[0]==e))tabs.Add(e);
            return tabs;
        }

        public static string TabName(ElementType? e,bool vi)=>e==null?(vi?"Tất cả":"All"):PassportPolicy.Element(e.Value,vi);

        /// <summary>Chance (percent) that one egg of <paramref name="pack"/> is this species; 0 when it cannot come from packs.</summary>
        public static double PackPercent(PackDef pack,DragonSpecies sp)
        {
            if(pack==null || sp==null || !sp.PackEligible)return 0;
            int pool=SpeciesCatalog.All.Count(x=>x.PackEligible && x.Rarity==sp.Rarity);
            if(pool==0)return 0;
            int total=0;foreach(Rarity r in Enum.GetValues(typeof(Rarity)))total+=PackCatalog.Odds(pack,r);
            if(total<=0)return 0;
            return 100.0*PackCatalog.Odds(pack,sp.Rarity)/total/pool;
        }

        public static string Percent(double p)=>p>=10?Math.Round(p).ToString(CultureInfo.InvariantCulture)+"%"
            :p>=1?p.ToString("0.#",CultureInfo.InvariantCulture)+"%":p.ToString("0.##",CultureInfo.InvariantCulture)+"%";

        public static List<Card> Cards(GameState s,ElementType? tab,bool vi)
        {
            var list=new List<Card>();
            if(s==null)return list;
            var how=SanctuaryCollection.Build(s).ToDictionary(e=>e.SpeciesId,e=>e.How(vi));
            foreach(var sp in SpeciesCatalog.All)
            {
                var main=sp.Elements.Count>0?sp.Elements[0]:ElementType.Nature;
                if(tab!=null && main!=tab.Value)continue;
                var codex=Codex.Find(s,sp.Id);
                var c=new Card
                {
                    SpeciesId=sp.Id,Rarity=sp.Rarity,MainElement=main,Discovered=codex!=null,Stars=(int)sp.Rarity+1,
                    Name=codex!=null?PlayerJourneyPlanner.SpeciesName(sp.Id):(vi?"Loài chưa khám phá":"Undiscovered species"),
                    Elements=string.Join(" / ",sp.Elements.Select(x=>PassportPolicy.Element(x,vi))),
                    Owned=s.Dragons.Count(d=>d.SpeciesId==sp.Id && d.Location.Kind!=LocationKind.Released),
                    How=how.TryGetValue(sp.Id,out var h)?h:"",
                };
                if(codex?.ObservedStages!=null)
                    for(int i=0;i<Stages.Length;i++)c.Seen[i]=codex.ObservedStages.Contains(Stages[i]);
                foreach(var pack in PackCatalog.All)
                {
                    double p=PackPercent(pack,sp);
                    if(p>0)c.Packs.Add(new PackChance{PackId=pack.Id,Name=PlayerJourneyPlanner.SpeciesName(pack.Id),Percent=p,Text=Percent(p)});
                }
                list.Add(c);
            }
            return list;
        }

        public static string StageName(GrowthStage g,bool vi)=>ResearchDiscoveryView.StageLabel(g,vi);

        public static string Progress(GameState s,bool vi)
        {
            int found=SanctuaryCollection.DiscoveredCount(s),total=SpeciesCatalog.All.Count;
            int stages=SpeciesCatalog.All.Sum(sp=>Codex.Find(s,sp.Id)?.ObservedStages?.Count(Stages.Contains)??0);
            return vi?"Đã gặp "+found+"/"+total+" loài · "+stages+"/"+total*Stages.Length+" giai đoạn"
                :"Met "+found+"/"+total+" species · "+stages+"/"+total*Stages.Length+" stages";
        }
    }
}
