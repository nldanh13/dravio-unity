using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Breeding;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;
using Dravio.Domain.Queries;
using Dravio.Domain.Progression;
using Dravio.Domain.World;

namespace Dravio
{
    /// <summary>Nest modal (Docs/DRAVIO_UI_UX_DESIGN_SPEC.md 3.2): the eggs the save really holds, their progress and the pack shop.</summary>
    public static class NestPolicy
    {
        public const int Slots=6;
        public enum EggKind { Nest, Pack }

        public sealed class Egg
        {
            public EggKind Kind;public string Id,SpeciesId,Title,Elements,Status;public Rarity Rarity;public ElementType MainElement;
            public float Progress;public bool CanTap,CanHatch;
        }

        static string Cap(string id)=>string.IsNullOrEmpty(id)?"?":char.ToUpperInvariant(id[0])+id.Substring(1);

        /// <summary>A species never hatched in this save stays a mystery egg (spec 3.2).</summary>
        public static string EggTitle(GameState s,string speciesId,bool vi)
        {
            foreach(var c in s.Codex)if(c.SpeciesId==speciesId && c.TotalHatched>0)return (vi?"Trứng ":"Egg: ")+Cap(speciesId);
            return vi?"Trứng bí ẩn":"Mystery egg";
        }

        static void Describe(Egg e,string speciesId,bool vi)
        {
            e.SpeciesId=speciesId;
            if(SpeciesCatalog.TryGet(speciesId,out var sp))
            {
                e.Rarity=sp.Rarity;e.MainElement=sp.Elements.Count>0?sp.Elements[0]:ElementType.Nature;
                var names=new List<string>();foreach(var x in sp.Elements)names.Add(PassportPolicy.Element(x,vi));
                e.Elements=string.Join(" / ",names);
            }
        }

        public static string Remaining(long ms,bool vi)
        {
            long sec=Math.Max(0,(ms+999)/1000);
            string t=sec>=3600?(sec/3600)+(vi?" giờ ":"h ")+(sec%3600/60)+(vi?" phút":"m"):sec>=60?(sec/60)+(vi?" phút ":"m ")+(sec%60)+"s":sec+"s";
            return (vi?"Còn ":"")+t+(vi?"":" left");
        }

        /// <summary>The eggs in the nest area, nest egg first. Empty when there is none.</summary>
        public static List<Egg> Eggs(GameState s,long nowMs,bool vi)
        {
            var list=new List<Egg>();
            if(s==null)return list;
            var nest=s.BreedingNest;
            if(nest!=null)
            {
                var e=new Egg{Kind=EggKind.Nest,Id=nest.Id,Title=EggTitle(s,nest.SpeciesId,vi)};
                Describe(e,nest.SpeciesId,vi);
                bool ready=nest.Status==EggStatus.Ready || nest.FinishAtMs<=nowMs;
                e.Progress=ready||nest.DurationMs<=0?1f:Math.Max(0f,Math.Min(1f,1f-(float)(nest.FinishAtMs-nowMs)/nest.DurationMs));
                e.CanTap=Hatchery.CheckTap(s,nowMs)==null;
                e.CanHatch=ready;
                e.Status=ready?(vi?"Sẵn sàng nở!":"Ready to hatch!"):Remaining(nest.FinishAtMs-nowMs,vi);
                list.Add(e);
            }
            if(s.PendingPack!=null)
            {
                var e=new Egg{Kind=EggKind.Pack,Id=s.PendingPack.Id,Title=EggTitle(s,s.PendingPack.SpeciesId,vi),Progress=1f,CanHatch=true,
                    Status=vi?"Trứng từ gói · nở được ngay":"Pack egg · hatches now"};
                Describe(e,s.PendingPack.SpeciesId,vi);
                list.Add(e);
            }
            return list;
        }

        public static Egg CurrentEgg(GameState s,Egg shown,long nowMs,bool vi)
        {
            if(shown==null||string.IsNullOrEmpty(shown.Id))return null;
            foreach(var e in Eggs(s,nowMs,vi))if(e.Kind==shown.Kind&&e.Id==shown.Id)return e;
            return null;
        }
        public static DomainErrorCode? CheckClaim(GameState s,Egg shown,MoveTarget target,long nowMs)
        {
            if(CurrentEgg(s,shown,nowMs,false)==null)return shown?.Kind==EggKind.Nest?DomainErrorCode.NoEgg:DomainErrorCode.NoPendingPack;
            return shown.Kind==EggKind.Nest?Hatchery.CheckClaimBreed(s,target,nowMs):StarterPack.CheckClaim(s,target,nowMs);
        }
        public static bool TryChooseHatchTarget(GameState s,Egg shown,long nowMs,out MoveTarget target,out DomainErrorCode? reason)
        {
            target=MoveTarget.Zone("origin","origin_meadow");reason=CheckClaim(s,shown,target,nowMs);
            if(reason==null)return true;
            if(InitialStateFactory.HasFirstEgg(s)&&shown?.Kind==EggKind.Pack)return false;
            if(reason!=DomainErrorCode.ZoneFull&&reason!=DomainErrorCode.HabitatUnsuitable&&reason!=DomainErrorCode.HabitatLocked&&reason!=DomainErrorCode.ZoneLocked)return false;
            if(s!=null)foreach(var zone in s.Zones)
            {
                if(zone==null||!zone.Unlocked)continue;
                foreach(var habitat in zone.UnlockedHabitatIds)
                {
                    var candidate=MoveTarget.Zone(zone.Id,habitat);
                    if(CheckClaim(s,shown,candidate,nowMs)==null){target=candidate;reason=null;return true;}
                }
            }
            target=MoveTarget.Storage;reason=CheckClaim(s,shown,target,nowMs);return reason==null;
        }
        public static string PackName(string id,bool vi)=>id switch
        {
            "starter"=>vi?"Khởi đầu":"Starter",
            "elemental"=>vi?"Nguyên tố":"Elemental",
            "mystic"=>vi?"Huyền bí":"Mystic",
            "astral"=>vi?"Tinh tú":"Astral",
            _=>id,
        };

        public static List<(string id,string label,bool canBuy)> Shop(GameState s,bool vi)
        {
            var list=new List<(string,string,bool)>();
            foreach(var p in PackCatalog.All)
                list.Add((p.Id,PackName(p.Id,vi)+" · "+CornerHudPolicy.Compact(p.PriceG)+" G",s!=null && Hatchery.CheckBuyPack(s,p.Id)==null));
            return list;
        }

        static readonly string[] Names={"Mochi","Ember","Lumi","Sora","Pip","Nami","Kiri","Bao","Mây","Sương","Nắng","Taro"};
        /// <summary>Name suggestions for the welcome card, cycled by index.</summary>
        public static string SuggestName(int index)=>Names[((index%Names.Length)+Names.Length)%Names.Length];
    }

    /// <summary>Greenhouse modal (spec 3.3): named research cards and the breeding pedestals.</summary>
    public static class GreenhousePolicy
    {
        public enum ResearchState { Done, Ready, NeedLevel, Locked, NeedGold }

        public sealed class Card
        {
            public ResearchDef Def;public ResearchState State;public string Name,Status,Cost,Unlock,Branch;
        }

        public static string BranchName(string branch,bool vi)=>branch switch
        {
            "meadow"=>vi?"Nhánh Đồng Cỏ":"Meadow branch",
            "aquatic"=>vi?"Nhánh Thủy Vực":"Aquatic branch",
            _=>vi?"Nhánh Gió & Tinh Tú":"Wind & Astral branch",
        };

        public static List<Card> Research(GameState s,bool vi)
        {
            var list=new List<Card>();
            foreach(var def in ResearchCatalog.All)
            {
                var err=ResearchCatalog.Check(s,def.Id);
                var st=err==null?ResearchState.Ready:err==DomainErrorCode.ResearchDone?ResearchState.Done:err==DomainErrorCode.ResearchLocked?ResearchState.Locked
                    :err==DomainErrorCode.PlayerLevelTooLow?ResearchState.NeedLevel:ResearchState.NeedGold;
                string status=st switch
                {
                    ResearchState.Done=>vi?"Đã xong":"Done",
                    ResearchState.Ready=>vi?"Sẵn sàng":"Ready",
                    ResearchState.Locked=>vi?"Cần xong nghiên cứu trước":"Needs the previous research",
                    ResearchState.NeedLevel=>(vi?"Cần cấp ":"Needs level ")+def.MinLevel,
                    _=>vi?"Chưa đủ vàng":"Not enough gold",
                };
                list.Add(new Card{Def=def,State=st,Name=vi?def.NameVi:def.NameEn,Status=status,Cost=CornerHudPolicy.Compact(def.CostG)+" G",
                    Unlock=vi?def.UnlockVi:def.UnlockEn,Branch=BranchName(def.Branch,vi)});
            }
            return list;
        }

        /// <summary>Breeding candidates: adult, idle, still in the sanctuary (the Domain checks health, kinship and fees).</summary>
        public static List<string> Parents(GameState s)
        {
            var list=new List<string>();
            if(s==null)return list;
            foreach(var d in s.Dragons)
                if(d.Location.Kind!=LocationKind.Released && d.Activity==DragonActivity.Idle && Lifecycle.StageOf(d)==GrowthStage.Adult)list.Add(d.Uid);
            return list;
        }

        public static string Reason(DomainErrorCode code,bool vi)=>code switch
        {
            DomainErrorCode.NotEnoughGold=>vi?"Chưa đủ vàng":"Not enough gold",
            DomainErrorCode.PlayerLevelTooLow=>vi?"Cấp người chơi chưa đủ":"Player level too low",
            _=>(vi?"Chưa lai được: ":"Cannot breed: ")+code.ToWire(),
        };

        /// <summary>Forecast text: up to four possible species with % and the fee, or why the pair cannot breed.</summary>
        public static string Forecast(GameState s,string a,string b,long nowMs,bool vi)
        {
            if(a==null || b==null)return vi?"Chọn hai rồng trưởng thành để xem dự báo.":"Pick two adult dragons to see the forecast.";
            if(a==b)return vi?"Hãy chọn hai rồng khác nhau.":"Pick two different dragons.";
            var preview=Hatchery.Preview(s,a,b,nowMs,out var err);
            if(preview==null)return err.HasValue?Reason(err.Value,vi):(vi?"Không có dự báo.":"No forecast.");
            var lines=new List<string>();
            var items=new List<KeyValuePair<string,double>>(preview.Species);
            items.Sort((x,y)=>y.Value.CompareTo(x.Value));
            for(int i=0;i<items.Count && i<4;i++)
                lines.Add(char.ToUpperInvariant(items[i].Key[0])+items[i].Key.Substring(1)+"  "+Math.Round(items[i].Value*100).ToString(CultureInfo.InvariantCulture)+"%");
            lines.Add((vi?"Phí lai tạo: ":"Breeding fee: ")+CornerHudPolicy.Compact(preview.FeeG)+" G");
            if(err.HasValue)lines.Add(Reason(err.Value,vi));
            return string.Join("\n",lines);
        }
    }

    /// <summary>Build hub reads approved restoration economics and never invents prices or bonuses.</summary>
    public static class BuildingProgressPolicy
    {
        // Presentation milestones only: 4 / 8 of the eight named Origin restoration projects.
        public static int HallAppearance(int projectsBuilt)=>projectsBuilt>=8?3:projectsBuilt>=4?2:1;
        public static SanctuaryEconomyDto Quote(GameState s,long nowMs)=>s==null?null:ProgressionQueries.SanctuaryEconomy(s,nowMs);
        public static bool SameProjectQuote(SanctuaryEconomyDto a,SanctuaryEconomyDto b)
        {
            if(a==null||b==null||a.NextProject==null||b.NextProject==null||a.ProjectsBuilt!=b.ProjectsBuilt||a.NextProject.Id!=b.NextProject.Id||a.NextProjectCostGoldMicro!=b.NextProjectCostGoldMicro||a.NextProjectMaterialEach!=b.NextProjectMaterialEach||a.NextProjectMaterialZoneId!=b.NextProjectMaterialZoneId)return false;
            if(a.NextProjectMaterialIds.Count!=b.NextProjectMaterialIds.Count)return false;
            for(int i=0;i<a.NextProjectMaterialIds.Count;i++)if(a.NextProjectMaterialIds[i]!=b.NextProjectMaterialIds[i])return false;
            return true;
        }
    }

    /// <summary>Build tray (spec 3.6): one card per diorama habitat plot of an open realm, with the next action.</summary>
    public static class BuildTrayPolicy
    {
        public enum Action { None, Survey, Unlock, Upgrade }

        public sealed class Card
        {
            public string HabitatId,Name,Element,Info,ActionText;public Action Action;public bool Enabled;public ElementType ElementType;
            public int Tier,Residents,RealmCapacity,RealmUsed;
        }

        public static List<Card> Cards(GameState s,bool vi)
        {
            var list=new List<Card>();
            if(s==null)return list;
            foreach(var kv in DioramaPresentationConfig.HabitatPlot)
            {
                string id=kv.Key;
                var zone=s.FindZone(HabitatCatalog.ZoneOf(id));
                if(zone==null || !zone.Unlocked || !HabitatCatalog.TryGet(id,out var h))continue;
                var e=HabitatLook.ElementOf(h);
                var c=new Card{HabitatId=id,Name=ResearchDiscoveryView.HabitatName(id,vi),ElementType=e,Element=HabitatLook.ElementName(e,vi)};
                c.RealmCapacity=HabitatTiers.ZoneCapacity(s,zone);c.RealmUsed=Zones.ZoneOccupancy(s,zone.Id);
                foreach(var d in s.Dragons)if(d.Location.Kind==LocationKind.Zone&&d.Location.ZoneId==zone.Id&&d.Location.HabitatId==id)c.Residents++;
                if(zone.UnlockedHabitatIds.Contains(id))
                {
                    int tier=s.PlayerProgress?.HabitatTierOf(id)??1;c.Tier=tier;
                    c.Info=(vi?"Bậc ":"Tier ")+tier+" · "+(vi?"Rồng ":"Dragons ")+c.Residents+" · "+(vi?"Vàng ":"Gold ")+HabitatTiers.GoldPercent(tier)+"%";
                    c.Info+="\n"+(vi?"Vùng ":"Realm ")+c.RealmUsed+"/"+c.RealmCapacity+" · "+(vi?"Nâng bậc miễn phí":"Free tier upgrade");
                    if(tier>=HabitatTiers.MaxTier){c.Action=Action.None;c.ActionText=vi?"Bậc tối đa":"Max tier";}
                    else
                    {
                        int need=HabitatTiers.RequiredPlayerLevel(tier+1);
                        c.Action=Action.Upgrade;c.Enabled=PlayerLevels.LevelOf(s)>=need;
                        c.ActionText=(vi?"Nâng bậc ":"Upgrade to tier ")+(tier+1)+(c.Enabled?"":(vi?" (cần cấp ":" (level ")+need+")");
                    }
                }
                else if(Zones.CheckUnlock(s,id)==null){c.Action=Action.Unlock;c.Enabled=true;c.ActionText=vi?"Xây habitat":"Build habitat";c.Info=vi?"Miễn phí":"Free";}
                else if(Survey.Check(s,id)==null){c.Action=Action.Survey;c.Enabled=true;c.ActionText=vi?"Khảo sát & xây":"Survey & build";c.Info=vi?"Cần khảo sát trước":"Survey first";}
                else{c.Action=Action.None;c.ActionText=vi?"Chưa đủ điều kiện":"Not ready yet";c.Info=vi?"Hoàn thành nhiệm vụ để mở":"Complete quests to open";}
                list.Add(c);
            }
            return list;
        }
    }
}
