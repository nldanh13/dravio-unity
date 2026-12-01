using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Queries;

namespace Dravio
{
    /// <summary>
    /// Texts and choices for the corner-HUD expedition modal: route cards (picture, duration, possible materials,
    /// status, one action) and the departure panel (dragon chips, expected range before leaving, duration on the button,
    /// "pick a suitable dragon"). Presentation only: eligibility always comes from <see cref="Ecosystem"/>, the modal
    /// re-checks <see cref="ExpeditionPresentation.CanStart"/> right before sending, and no reward is invented
    /// (only the catalog range is shown before departure; the committed rewards only after the dragon is back).
    /// </summary>
    public static class ExpeditionPlannerPolicy
    {
        public const int MaxChips=6;

        public sealed class RouteCard
        {
            public string RouteId,Title,Zone,Duration,Requirement,Materials,Status;
            public bool Available;
            public long DurationMs;
        }

        public sealed class DragonChip
        {
            public string Uid,Name,Stage,Reason;
            public bool Eligible;
            public int Health,Energy;
        }

        public sealed class Trip
        {
            public string Title,Dragon,Status,Rewards;
            public float Progress;
            public bool Ready,CanClaim;
        }

        public static string ZoneName(string id,bool vi)=>id switch
        {
            "origin"=>vi?"Khởi Nguyên":"Origin",
            "ocean"=>vi?"Thủy Vực":"Ocean",
            "sky"=>vi?"Thiên Giới":"Sky",
            _=>id??"—"
        };

        public static string RequirementName(ExpeditionRequirement r,bool vi)=>r switch
        {
            ExpeditionRequirement.Swimmer=>vi?"Rồng biết bơi":"Swimmer",
            ExpeditionRequirement.Flyer=>vi?"Rồng biết bay":"Flyer",
            _=>vi?"Rồng đi trên cạn":"Land dweller"
        };

        /// <summary>"Gỗ, Hạt giống · tổng 2–4": the catalog range, never a promised amount.</summary>
        public static string Expected(ExpeditionOption route,bool vi)
        {
            if(route==null || route.Materials==null || route.Materials.Count==0)
                return vi?"Bảng thưởng chưa hoạt động":"Reward table unavailable";
            return string.Join(", ",route.Materials.Select(m=>ExpeditionPresentation.MaterialName(m,vi)))+
                (vi?" · tổng ":" · total ")+route.MinQty+"–"+route.MaxQty;
        }

        public static string DepartLabel(ExpeditionOption route,bool vi)=>
            (vi?"Khởi hành · ":"Depart · ")+(route==null?"—":ExpeditionPresentation.Remaining(route.DurationMs));

        public static List<RouteCard> Routes(GameState s,bool vi)
        {
            var list=new List<RouteCard>();
            if(s==null)return list;
            foreach(var r in Ecosystem.ExpeditionOptions(s))
            {
                bool someone=r.Candidates.Any(c=>c.Blocked==null);
                string status=r.Blocked.HasValue?ExpeditionPresentation.Reason(r.Blocked.Value.ToWire(),vi)
                    :someone?(vi?"Sẵn sàng khởi hành":"Ready to depart")
                    :(vi?"Chưa có rồng phù hợp":"No suitable dragon yet");
                list.Add(new RouteCard
                {
                    RouteId=r.RouteId,Title=ExpeditionPresentation.RouteName(r.RouteId,vi),Zone=ZoneName(r.ZoneId,vi),
                    DurationMs=r.DurationMs,Duration=ExpeditionPresentation.Remaining(r.DurationMs),
                    Requirement=RequirementName(r.Requirement,vi),Materials=Expected(r,vi),
                    Available=!r.Blocked.HasValue && someone,Status=status,
                });
            }
            return list;
        }

        /// <summary>The route to show first: the requested one when it exists, else the first available, else the first.</summary>
        public static string DefaultRoute(IReadOnlyList<RouteCard> cards,string wanted)
        {
            if(cards==null || cards.Count==0)return null;
            foreach(var c in cards)if(c.RouteId==wanted)return wanted;
            foreach(var c in cards)if(c.Available)return c.RouteId;
            return cards[0].RouteId;
        }

        /// <summary>Dragons for the route: eligible first, healthiest first, capped to <see cref="MaxChips"/>.</summary>
        public static List<DragonChip> Chips(GameState s,string routeId,bool vi)
        {
            var list=new List<DragonChip>();
            var route=ExpeditionPresentation.Route(s,routeId);
            if(route==null)return list;
            foreach(var c in route.Candidates)
            {
                var d=s.FindDragon(c.DragonUid);
                if(d==null)continue;
                string code=c.Blocked.HasValue?c.Blocked.Value.ToWire()+(string.IsNullOrEmpty(c.Detail)?"":" · "+c.Detail):null;
                list.Add(new DragonChip
                {
                    Uid=d.Uid,Name=string.IsNullOrEmpty(d.Nickname)?Cap(d.SpeciesId):d.Nickname,
                    Stage=ResearchDiscoveryView.StageLabel(Lifecycle.StageOf(d),vi),
                    Eligible=c.Blocked==null,Reason=ExpeditionPresentation.Reason(code,vi),
                    Health=d.Vitals?.Health??0,Energy=d.Vitals?.Energy??0,
                });
            }
            return list.OrderBy(x=>x.Eligible?0:1).ThenByDescending(x=>x.Health).ThenByDescending(x=>x.Energy)
                .ThenBy(x=>x.Uid,StringComparer.Ordinal).Take(MaxChips).ToList();
        }

        /// <summary>"Chọn rồng phù hợp": the healthiest eligible dragon, or null. Only a suggestion; departure still needs a tap.</summary>
        public static string AutoPick(GameState s,string routeId)
        {
            var best=Chips(s,routeId,true).FirstOrDefault();
            return best!=null && best.Eligible?best.Uid:null;
        }

        /// <summary>The selection kept across refreshes: the wanted dragon if it is still a candidate, else the suggestion.</summary>
        public static string KeepOrPick(GameState s,string routeId,string wanted)
        {
            var chips=Chips(s,routeId,true);
            if(wanted!=null && chips.Any(c=>c.Uid==wanted))return wanted;
            return AutoPick(s,routeId)??chips.FirstOrDefault()?.Uid;
        }

        /// <summary>The trip in progress (one slot), with the committed rewards only once it is back.</summary>
        public static Trip Current(GameState s,long nowMs,bool vi)
        {
            var job=s?.Expedition;
            if(job==null)return null;
            bool ready=job.Status==ExpeditionStatus.Ready || job.FinishAtMs<=nowMs;
            long duration=Math.Max(1,job.FinishAtMs-job.StartedAtMs);
            long left=Math.Max(0,job.FinishAtMs-nowMs);
            var d=s.FindDragon(job.DragonUid);
            var t=new Trip
            {
                Title=(vi?"Đang thám hiểm · ":"On expedition · ")+ExpeditionPresentation.RouteName(job.RouteId,vi),
                Dragon=d==null?"—":string.IsNullOrEmpty(d.Nickname)?Cap(d.SpeciesId):d.Nickname,
                Ready=ready,Progress=ready?1f:Math.Max(0f,Math.Min(1f,1f-(float)left/duration)),
                CanClaim=ExpeditionPresentation.CanClaim(s),
            };
            t.Status=ready?(vi?"Đã về":"Back"):(vi?"Còn ":"")+ExpeditionPresentation.Remaining(left)+(vi?"":" left");
            if(job.Status==ExpeditionStatus.Ready && job.Rewards!=null && job.Rewards.Count>0)
                t.Rewards=string.Join(", ",job.Rewards.Select(r=>ExpeditionPresentation.MaterialName(r.Key,vi)+" ×"+r.Value));
            return t;
        }

        static string Cap(string id)=>string.IsNullOrEmpty(id)?"—":char.ToUpperInvariant(id[0])+id.Substring(1);
    }
}
