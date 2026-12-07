using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Domain;
using Dravio.Domain.Battle;
using Dravio.Domain.Core;

namespace Dravio
{
    /// <summary>
    /// Text and rules of the PvE arena modal (Docs/U7.1_TURN_BASED_BATTLE.md): stage list, team pick, turn buttons and the
    /// battle log. Plain C# over the Domain: the battle runs in a <see cref="BattleSession"/> from
    /// <see cref="BattleRules.CreateSession"/>, and the result is claimed with <see cref="ClaimBattleCommand"/> (stage, team,
    /// seed, <see cref="BattleSession.PlayerChoices"/>), which the Domain replays before paying.
    /// </summary>
    public static class BattleUiPolicy
    {
        public sealed class StageCard
        {
            public BattleStageDef Def; public bool Unlocked; public int Stars;
            public string Title, Opponents, Reward;
        }

        public sealed class Candidate
        {
            public string Uid, Name, Info, Blocked; public bool CanFight => Blocked == null;
        }

        public static string ChapterName(string id, bool vi) => id switch
        {
            "meadow" => vi ? "Đồng Cỏ" : "Meadow",
            "ocean" => vi ? "Thủy Vực" : "Ocean",
            _ => vi ? "Bầu Trời" : "Sky",
        };

        static string Cap(string id) => string.IsNullOrEmpty(id) ? "?" : char.ToUpperInvariant(id[0]) + id.Substring(1);

        public static List<StageCard> Stages(GameState s, long nowMs, bool vi)
        {
            var list = new List<StageCard>();
            var progress = BattleRules.ProgressOf(s);
            int perChapter = 0;
            string chapter = null;
            foreach (var def in BattleCampaign.All)
            {
                if (def.ChapterId != chapter) { chapter = def.ChapterId; perChapter = 0; }
                perChapter++;
                var c = new StageCard { Def = def, Unlocked = BattleRules.IsUnlocked(s, def), Stars = progress.StarsOf(def.Id) };
                c.Title = ChapterName(def.ChapterId, vi) + " " + perChapter + (def.Boss ? (vi ? " · Trùm" : " · Boss") : "");
                var opp = new List<string>();
                foreach (var o in def.Opponents) opp.Add(Cap(o.SpeciesId) + " Lv " + o.Level);
                c.Opponents = string.Join(", ", opp);
                var reward = BattleRules.PreviewReward(s, def, nowMs);
                c.Reward = reward.GoldG > 0 ? "+" + reward.GoldG.ToString(CultureInfo.InvariantCulture) + " G" + (reward.FirstClear ? (vi ? " (lần đầu)" : " (first clear)") : "")
                    : (vi ? "Hết lượt thưởng hôm nay" : "No reward left today");
                list.Add(c);
            }
            return list;
        }

        public static string StarText(int stars) => stars <= 0 ? "☆☆☆" : new string('★', Math.Min(3, stars)) + new string('☆', 3 - Math.Min(3, stars));

        /// <summary>Every dragon in the sanctuary, fighters first; a blocked one says why (level, busy, health).</summary>
        public static List<Candidate> Candidates(GameState s, bool vi)
        {
            var list = new List<Candidate>();
            if (s == null) return list;
            foreach (var d in s.Dragons)
            {
                if (d.Location.Kind == LocationKind.Released) continue;
                var err = BattleRules.DragonBlock(s, d);
                int lv = BattleLevels.LevelOf(s, d);
                list.Add(new Candidate
                {
                    Uid = d.Uid, Name = PassportPolicy.NameOf(d), Info = "Lv " + lv+" · "+PassportPolicy.ElementList(BattleElements.Affinities(s,d),vi),
                    Blocked = err == null ? null : err.Code == DomainErrorCode.DragonBusy ? BusyReason(s, d, vi) : Reason(err.Code, vi),
                });
            }
            list.Sort((a, b) => a.CanFight == b.CanFight ? string.CompareOrdinal(a.Uid,b.Uid) : a.CanFight ? -1 : 1);
            return list;
        }

        /// <summary>Why a busy dragon cannot join: which activity holds it, so the player knows where to look.</summary>
        public static string BusyReason(GameState s, DragonState d, bool vi)
        {
            if (d.Activity == DragonActivity.Expedition)
                return vi ? "Đang thám hiểm, chưa thể ra trận" : "On an expedition";
            if (d.Activity == DragonActivity.Care || d.Location.Kind == LocationKind.Care || s.OpenCaseOf(d.Uid) != null)
                return vi ? "Đang được chăm sóc" : "In care";
            if (d.Activity == DragonActivity.Breeding)
                return vi ? "Đang lai tạo" : "Breeding";
            return Reason(DomainErrorCode.DragonBusy, vi);
        }

        /// <summary>Formation label of a picked dragon: slot 1 holds the front row in tactical fights (BattleRow), the rest the back row.</summary>
        public static string SlotLabel(int slot, bool tactical, bool vi) =>
            slot < 0 ? "" : !tactical ? "#" + (slot + 1) : slot == 0 ? (vi ? "Trước" : "Front") : (vi ? "Sau" : "Back");

        public static string Reason(DomainErrorCode code, bool vi) => code switch
        {
            DomainErrorCode.DragonUnsuited => (vi ? "Cần Lv " : "Needs Lv ") + BattleStatRules.MinLevel,
            DomainErrorCode.DragonBusy => vi ? "Đang bận" : "Busy",
            DomainErrorCode.VitalsBelowThreshold => vi ? "Cần nghỉ cho khỏe" : "Needs rest",
            DomainErrorCode.BattleStageLocked => vi ? "Thắng màn trước để mở" : "Win the previous stage first",
            DomainErrorCode.BattleTeamInvalid => vi ? "Chọn 1–3 rồng" : "Pick 1–3 dragons",
            _ => code.ToWire(),
        };

        /// <summary>Seed of one fight: deterministic from the save, the stage and the start time (the Domain replays with it).</summary>
        public static uint Seed(GameState s, string stageId, long nowMs) => Rng.HashSeed("battle-ui", s?.SaveId ?? "", stageId ?? "", nowMs.ToString(CultureInfo.InvariantCulture));

        // Player AI is independent of the battle RNG. Only its legal choices are recorded,
        // so existing claim replay, reward checks and deterministic enemy AI stay unchanged.
        public static bool AutoStep(BattleSession session,uint seed)
        {
            if(session==null||!session.AwaitingPlayer||session.LegalChoices().Count==0)return false;
            var rng=Rng.Create(Rng.HashSeed("player-auto",seed.ToString(CultureInfo.InvariantCulture),session.PlayerChoices.Count.ToString(CultureInfo.InvariantCulture)));
            var choice=BattleAi.Choose(session,session.Active,BattleAiLevel.Master,rng);
            if(!session.IsLegal(choice))return false;
            session.Submit(choice);return true;
        }

        public static int PageCount(int count,int size)=>Math.Max(1,(Math.Max(0,count)+Math.Max(1,size)-1)/Math.Max(1,size));
        public static bool SameBattleSave(GameState state,string saveId)=>state!=null&&!string.IsNullOrEmpty(saveId)&&state.SaveId==saveId;
        public static string UnitName(BattleUnit u) => Cap(u.Spec.SpeciesId);

        /// <summary>Button text: skill name, target, expected damage before shields.</summary>
        public static string ChoiceLabel(BattleSession b, BattleChoice c, bool vi)
        {
            var actor = b.Active;
            if (actor == null || !actor.Spec.TryGetSkill(c.SkillId, out var skill)) return c.ToString();
            string name = PassportPolicy.SkillName(c.SkillId, vi)+" ["+PassportPolicy.Element(skill.Definition.Element,vi)+"]";
            if (c.TargetSlot < 0) return name;
            var targets = skill.Definition.TargetMode == SkillTargetMode.SingleAlly ? b.Allies(actor) : b.Opponents(actor);
            if (c.TargetSlot >= targets.Count) return name;
            var target = targets[c.TargetSlot];
            string line = name + " → " + UnitName(target) + " #" + (target.Slot+1);
            if (skill.Definition.TargetMode == SkillTargetMode.SingleEnemy)
                line += " (~" + BattleSession.ExpectedDamage(actor, skill, target).ToString(CultureInfo.InvariantCulture) + ")";
            int cd = actor.CooldownOf(c.SkillId);
            return cd > 0 ? line + " · CD " + cd : line;
        }

        public static string StatusName(StatusEffectType t, bool vi) => t switch
        {
            StatusEffectType.WarmBurn => vi ? "Bỏng ấm" : "Warm burn",
            StatusEffectType.CrystalShield => vi ? "Khiên pha lê" : "Crystal shield",
            StatusEffectType.Tailwind => vi ? "Gió xuôi" : "Tailwind",
            StatusEffectType.Undertow => vi ? "Sóng ngầm" : "Undertow",
            StatusEffectType.SteamWeakness => vi ? "Sương hơi nước" : "Steam weakness",
            StatusEffectType.EmberFocus => vi ? "Tập trung lửa" : "Ember focus",
            _ => vi ? "Thanh tẩy" : "Cleanse",
        };

        public static string UnitLine(BattleUnit u, bool vi,bool multiElement=false)
        {
            var parts = new List<string> { "#"+(u.Slot+1)+" "+UnitName(u) + " Lv " + u.Spec.Level, u.Stamina + "/" + u.MaxStamina };
            if(multiElement)parts.Add(PassportPolicy.ElementList(u.Spec.Affinities,vi));
            if(u.Tactical)parts.Add(u.Row==BattleRow.Frontline?(vi?"Hàng trước":"Front"):(vi?"Hàng sau":"Back"));
            if(u.Broken)parts.Add(vi?"PHÁ CHIÊU":"BREAK");
            if(u.Charging.HasValue)parts.Add((vi?"Tụ lực: ":"Charging: ")+string.Join("/",u.Weaknesses));
            foreach (var st in u.Statuses) parts.Add(StatusName(st.Type, vi) + " " + st.Remaining);
            if (u.ShieldAmount > 0) parts.Add((vi ? "khiên " : "shield ") + u.ShieldAmount);
            return string.Join(" · ", parts);
        }

        /// <summary>One line per log entry: who used what, damage / heal per target.</summary>
        public static string LogLine(BattleSession b, BattleLogEntry e, bool vi)
        {
            var team = b.Team(e.ActorSide);
            string who = e.ActorSlot < team.Count ? UnitName(team[e.ActorSlot]) : "?";
            string side = e.ActorSide == BattleSide.Player ? "" : (vi ? "Địch " : "Foe ");
            if(e.SkillId=="promote")return who+(vi?" tiến lên hàng trước":" moves to the front");
            if(e.SkillId=="charge")return who+(vi?" đang tụ lực":" is charging");
            if(e.SkillId=="break_skip")return who+(vi?" bị phá chiêu, mất lượt":" is broken, skips turn");
            string what = e.IsStatusTick ? StatusName(StatusEffectType.WarmBurn, vi) : PassportPolicy.SkillName(e.SkillId, vi);
            var hits = new List<string>();
            foreach (var h in e.Hits)
            {
                var t = b.Team(h.Side);
                string tn = h.Slot < t.Count ? UnitName(t[h.Slot]) : "?";
                if(h.Combo=="firestorm")hits.Add(vi?"Bão Lửa Ấm":"Firestorm");
                if(h.Combo=="steam")hits.Add(vi?"Sương Hơi Nước":"Steam");
                if(h.BrokeCharge)hits.Add(vi?"PHÁ CHIÊU!":"BREAK!");
                if (h.Damage > 0) hits.Add(tn + " -" + h.Damage + (h.Fainted ? (vi ? " (gục)" : " (down)") : ""));
                if (h.Healed > 0) hits.Add(tn + " +" + h.Healed);
                if (h.ShieldGranted > 0) hits.Add(tn + (vi ? " khiên " : " shield ") + h.ShieldGranted);
                if (h.StatusApplied.HasValue) hits.Add(tn + ": " + StatusName(h.StatusApplied.Value, vi));
            }
            return (vi ? "V" : "R") + e.Round + " · " + side + who + " · " + what + (hits.Count > 0 ? ": " + string.Join(", ", hits) : "");
        }

        public static int Stars(BattleSession b) => BattleRewardRules.StarsFor(b.PlayerTeam.Count, b.StandingCount(BattleSide.Player));

        public static string Result(BattleSession b, bool vi) => b.Outcome switch
        {
            BattleOutcome.PlayerWon => (vi ? "Chiến thắng! " : "Victory! ") + StarText(Stars(b)),
            BattleOutcome.TimedOut => vi ? "Hết giờ — tính là thua. Thử lại nhé!" : "Out of time — counts as a loss. Try again!",
            BattleOutcome.PlayerLost => vi ? "Đội rồng cần nghỉ ngơi. Lên cấp rồi thử lại nhé!" : "Your team needs rest. Level up and try again!",
            _ => "",
        };

        /// <summary>The claim command for a won fight (same stage, team, seed and choices as the session).</summary>
        public static ClaimBattleCommand Claim(string requestId, string stageId, IReadOnlyList<string> team, uint seed, BattleSession b) =>
            new ClaimBattleCommand(requestId, stageId, team, seed, b.PlayerChoices,b.Tactical,b.MultiElement);
    }
}
