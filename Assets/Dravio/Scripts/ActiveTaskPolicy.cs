using System;
using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Core;

namespace Dravio
{
    /// <summary>
    /// "Việc đang chạy" list under the top-left badge of <see cref="CornerHud"/>: every timer the save really holds
    /// (expedition, nest egg, active care case), one row each with a countdown, finished ones first.
    /// Presentation only: reads GameState, never sends commands; claim/hatch/review stay in their own modals,
    /// which re-validate through Domain at click time.
    /// </summary>
    public static class ActiveTaskPolicy
    {
        public enum Kind { Expedition, Egg, Care }

        public sealed class Row
        {
            public Kind Kind;
            /// <summary>Expedition / egg / care case id (stable across refreshes).</summary>
            public string Id;
            /// <summary>Dragon the camera frames on tap (null for the nest egg).</summary>
            public string FocusUid;
            public string Title,Status;
            public float Progress;
            public bool Ready;
            public long RemainingMs;
        }

        /// <summary>Most rows the corner shows; the rest are reachable from their modals.</summary>
        public const int MaxRows=4;

        public static List<Row> Rows(GameState s,long nowMs,bool vi)
        {
            var rows=new List<Row>();
            if(s==null)return rows;

            var job=s.Expedition;
            if(job!=null)
            {
                long duration=job.FinishAtMs-job.StartedAtMs;
                bool ready=job.Status==ExpeditionStatus.Ready || job.FinishAtMs<=nowMs;
                rows.Add(Make(Kind.Expedition,job.Id,job.DragonUid,
                    (vi?"Thám hiểm · ":"Expedition · ")+ExpeditionPresentation.RouteName(job.RouteId,vi),
                    ready,job.FinishAtMs-nowMs,duration,
                    ready?(vi?"Đã về · nhận thưởng":"Back · claim reward"):null,vi));
            }

            var egg=s.BreedingNest;
            if(egg!=null)
            {
                bool ready=egg.Status==EggStatus.Ready || egg.FinishAtMs<=nowMs;
                rows.Add(Make(Kind.Egg,egg.Id,null,NestPolicy.EggTitle(s,egg.SpeciesId,vi),
                    ready,egg.FinishAtMs-nowMs,egg.DurationMs,
                    ready?(vi?"Sẵn sàng nở":"Ready to hatch"):null,vi));
            }

            if(s.HealthCases!=null)
                foreach(var c in s.HealthCases)
                {
                    // Only cases whose care has started carry a timer; queued ones wait for a decision in Care.
                    if(c==null || c.Status!=CaseStatus.Active || c.StartedAtMs<=0 || c.FinishAtMs<=0)continue;
                    bool ready=c.FinishAtMs<=nowMs;
                    rows.Add(Make(Kind.Care,c.CaseId,c.DragonId,(vi?"Chăm sóc · ":"Care · ")+DragonName(s,c.DragonId),
                        ready,c.FinishAtMs-nowMs,c.DurationMs,
                        ready?(vi?"Xong · cần lượng giá":"Done · review"):null,vi));
                }

            // Finished first (they wait for the player), then the soonest; ties keep the fixed order above.
            var order=new List<(Row row,int index)>();
            for(int i=0;i<rows.Count;i++)order.Add((rows[i],i));
            order.Sort((a,b)=>
            {
                if(a.row.Ready!=b.row.Ready)return a.row.Ready?-1:1;
                if(!a.row.Ready && a.row.RemainingMs!=b.row.RemainingMs)return a.row.RemainingMs.CompareTo(b.row.RemainingMs);
                return a.index.CompareTo(b.index);
            });
            rows.Clear();
            for(int i=0;i<order.Count && i<MaxRows;i++)rows.Add(order[i].row);
            return rows;
        }

        /// <summary>Progress ring on the "Tổ ấp" plate in the world: the nest egg's progress, or full when an egg can hatch.</summary>
        public sealed class NestBadge{public float Progress;public bool Ready;public string Text;}

        /// <summary>null when the nest holds no egg (the plate then shows its name only).</summary>
        public static NestBadge Nest(GameState s,long nowMs,bool vi)
        {
            var eggs=NestPolicy.Eggs(s,nowMs,vi);
            if(eggs.Count==0)return null;
            foreach(var e in eggs)if(e.CanHatch)return new NestBadge{Progress=1f,Ready=true,Text=vi?"Nở được!":"Ready!"};
            var first=eggs[0];
            long left=s.BreedingNest!=null?Math.Max(0,s.BreedingNest.FinishAtMs-nowMs):0;
            return new NestBadge{Progress=first.Progress,Ready=false,Text=ExpeditionPresentation.Remaining(left)};
        }

        /// <summary>Text on the small header chip: "2 việc · 1 xong" / "2 tasks · 1 done".</summary>
        public static string Header(IReadOnlyList<Row> rows,bool vi)
        {
            int ready=0;foreach(var r in rows)if(r.Ready)ready++;
            string head=vi?rows.Count+" việc đang chạy":rows.Count+(rows.Count==1?" task":" tasks");
            return ready>0?head+(vi?" · "+ready+" xong":" · "+ready+" done"):head;
        }

        static Row Make(Kind kind,string id,string uid,string title,bool ready,long remainingMs,long durationMs,string readyText,bool vi)
        {
            long left=ready?0:Math.Max(0,remainingMs);
            float progress=ready||durationMs<=0?1f:Math.Max(0f,Math.Min(1f,1f-(float)left/durationMs));
            return new Row{Kind=kind,Id=id,FocusUid=uid,Title=title,Ready=ready,RemainingMs=left,Progress=progress,
                Status=ready?readyText:NestPolicy.Remaining(left,vi)};
        }

        static string DragonName(GameState s,string uid)
        {
            var d=uid!=null?s.FindDragon(uid):null;
            if(d==null)return "—";
            if(!string.IsNullOrEmpty(d.Nickname))return d.Nickname;
            string id=d.SpeciesId;
            return string.IsNullOrEmpty(id)?"—":char.ToUpperInvariant(id[0])+id.Substring(1);
        }
    }
}
