using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;

namespace Dravio
{
    /// <summary>
    /// Cozy mailbox: everything waiting for the player in one list, with a "Nhận tất cả" button.
    /// Claimable rows map to one existing Domain command each (expedition, chapter milestone, achievement star, daily task,
    /// daily chest); rows that need a choice (a gift to pick, an egg needs a habitat) open their own modal.
    /// Presentation only: <see cref="NextClaim"/> mirrors the Domain checks, and the Domain re-checks every command.
    /// </summary>
    public static class InboxPolicy
    {
        public enum Kind { Choice, Expedition, Story, Achievement, Daily, DailyChest, Egg }

        public sealed class Item
        {
            public Kind Kind;
            public string Id,Title,Detail,Reward;
            /// <summary>One command claims it; false = open <see cref="Kind"/>'s modal instead.</summary>
            public bool Claimable;
            public Func<string,GameCommand> Claim;
        }

        /// <summary>Safety bound for "claim all" (each claim can unlock the next one: chapter → chapter, tasks → chest).</summary>
        public const int MaxClaimAll=64;

        public static List<Item> Items(GameState s,long nowMs,bool vi)
        {
            var list=new List<Item>();
            if(s==null)return list;

            // Gifts waiting for a pick come first: they need the player, "claim all" leaves them.
            foreach(var key in RewardChoiceRules.Pending(s))
                list.Add(new Item{Kind=Kind.Choice,Id=key,Title=ChoiceTitle(s,key,vi),
                    Detail=vi?"Chọn 1 trong 3 món quà":"Pick one of three gifts",Reward=ChoiceSummary(key,vi)});

            if(ExpeditionPresentation.CanClaim(s))
            {
                var job=s.Expedition;
                list.Add(new Item{Kind=Kind.Expedition,Id=job.Id,Claimable=true,
                    Title=(vi?"Rồng đã về · ":"Dragon back · ")+ExpeditionPresentation.RouteName(job.RouteId,vi),
                    Detail=vi?"Chuyến thám hiểm đã xong":"Expedition finished",
                    Reward=ExpeditionPlannerPolicy.Current(s,nowMs,vi)?.Rewards,
                    Claim=id=>new ClaimExpeditionCommand(id)});
            }

            var p=s.PlayerProgress;
            var story=StoryMilestones.Current(s);
            if(story!=null && (p==null || !p.StoryClaimed.Contains(story.Id)) && story.IsMet(s))
            {
                string sid=story.Id;
                list.Add(new Item{Kind=Kind.Story,Id=sid,Claimable=true,Title=(vi?"Chương · ":"Chapter · ")+story.TitleVi,
                    Detail=vi?"Nhiệm vụ chương đã hoàn thành":"Chapter milestone complete",Reward="+"+story.Xp+" XP",
                    Claim=id=>new ClaimStoryMilestoneCommand(id,sid)});
            }

            foreach(var a in StarAchievements.All)
            {
                if(!StarAchievements.CanClaimNext(s,a))continue;
                int next=StarAchievements.StarsOf(s,a.Id)+1;
                string aid=a.Id;
                list.Add(new Item{Kind=Kind.Achievement,Id=aid,Claimable=true,Title=(vi?"Thành tựu · ":"Achievement · ")+(vi?a.NameVi:a.NameEn),
                    Detail=BattleUiPolicy.StarText(next),Reward="+"+StarAchievements.StarXp[next-1]+" XP",
                    Claim=id=>new ClaimStarAchievementCommand(id,aid)});
            }

            var daily=p?.Daily;
            if(daily!=null && daily.TaskIds!=null)
            {
                foreach(var tid in daily.TaskIds)
                {
                    var def=DailyTasks.Get(tid);
                    if(def==null || daily.Claimed.Contains(tid) || DailyTasks.ProgressOf(s,def)<def.Target)continue;
                    string task=tid;
                    list.Add(new Item{Kind=Kind.Daily,Id=task,Claimable=true,Title=(vi?"Việc hôm nay · ":"Today · ")+def.TitleVi,
                        Detail=def.Target+"/"+def.Target,Reward="+"+PlayerXpRewards.DailyTask+" XP",
                        Claim=id=>new ClaimDailyTaskCommand(id,task)});
                }
                if(!daily.ChestClaimed && daily.TaskIds.Count>0 && daily.Claimed.Count>=daily.TaskIds.Count)
                    list.Add(new Item{Kind=Kind.DailyChest,Id=ClaimDailyTaskCommand.ChestId,Claimable=true,
                        Title=vi?"Rương hôm nay":"Today's chest",Detail=vi?"Đã xong mọi việc hôm nay":"All of today's tasks done",
                        Reward="+"+PlayerXpRewards.DailyChest+" XP",Claim=id=>new ClaimDailyTaskCommand(id,ClaimDailyTaskCommand.ChestId)});
            }

            // Eggs need a habitat choice: shown, not claimed from here.
            foreach(var e in NestPolicy.Eggs(s,nowMs,vi))
                if(e.CanHatch)list.Add(new Item{Kind=Kind.Egg,Id=e.Id,Title=e.Title,Detail=e.Status,
                    Reward=vi?"Mở Tổ trứng để chọn chỗ ở":"Open the Nest to pick a home"});
            if(s.RewardQueue!=null && s.RewardQueue.Count>0)
                list.Add(new Item{Kind=Kind.Egg,Id="reward-queue",Title=(vi?"Trứng thưởng đang chờ: ":"Reward eggs waiting: ")+s.RewardQueue.Count,
                    Detail=vi?"Giải phóng ô trứng hoặc kho để nhận":"Free the egg slot or storage to receive them"});
            return list;
        }

        public sealed class ChoiceOption{public string Option,Label,Icon;public bool ItemIcon;}

        public static string ChoiceTitle(GameState s,string key,bool vi)
        {
            if(key!=null && key.StartsWith(RewardChoiceRules.StoryPrefix,StringComparison.Ordinal))
            {
                var def=StoryMilestones.Get(key.Substring(RewardChoiceRules.StoryPrefix.Length));
                return (vi?"Quà chương · ":"Chapter gift · ")+(def!=null?def.TitleVi:key);
            }
            return vi?"Quà rương hôm nay":"Today's chest gift";
        }

        /// <summary>The three gifts of a key, with the amounts the Domain will grant.</summary>
        public static List<ChoiceOption> ChoiceOptions(string key,bool vi)
        {
            var list=new List<ChoiceOption>();
            foreach(var o in RewardChoiceRules.Options)
            {
                var (food,gold,each)=RewardChoiceRules.Amounts(key,o);
                string label=o==RewardChoiceRules.Food?food+(vi?" thức ăn":" food")
                    :o==RewardChoiceRules.Gold?gold+(vi?" vàng":" gold")
                    :string.Join(" + ",RewardChoiceRules.MaterialIds.Select(m=>each+" "+BagPolicy.ItemName(m,vi)));
                list.Add(new ChoiceOption{Option=o,Label=label,ItemIcon=true,
                    Icon=o==RewardChoiceRules.Food?"fruit":o==RewardChoiceRules.Gold?"gold":"wood"});
            }
            return list;
        }

        static string ChoiceSummary(string key,bool vi)=>string.Join(vi?" / ":" / ",ChoiceOptions(key,vi).Select(o=>o.Label));

        /// <summary>Count on the mailbox bubble: everything that needs the player (claims and gifts to pick).</summary>
        public static int AttentionCount(GameState s,long nowMs)
        {
            int n=0;foreach(var i in Items(s,nowMs,true))if(i.Claimable || i.Kind==Kind.Choice)n++;return n;
        }

        public static int ClaimableCount(GameState s,long nowMs)
        {
            int n=0;foreach(var i in Items(s,nowMs,true))if(i.Claimable)n++;return n;
        }

        /// <summary>The next one-command claim, in list order, or null when nothing is left.</summary>
        public static Item NextClaim(GameState s,long nowMs,bool vi)
        {
            foreach(var i in Items(s,nowMs,vi))if(i.Claimable)return i;
            return null;
        }

        public static string Summary(int claimed,bool vi)=>claimed<=0
            ?(vi?"Không có gì để nhận":"Nothing to claim")
            :(vi?"Đã nhận "+claimed+" phần thưởng":"Claimed "+claimed+(claimed==1?" reward":" rewards"));
    }
}
