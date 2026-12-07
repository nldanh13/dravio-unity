using System;
using System.Collections.Generic;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;

namespace Dravio.Domain.Battle
{
    /// <summary>
    /// (battle) Tiến trình thi đấu PvE trong save. Khối JSON tùy chọn: chỉ ghi khi đã thắng ít nhất một trận, save cũ không có khối này vẫn hợp lệ
    /// (giống festivalStamps), nên không cần nâng Schema.
    /// </summary>
    public sealed class BattleProgress
    {
        /// <summary>(stars) Số sao tốt nhất 1–3 theo ID màn đã thắng.</summary>
        public SortedDictionary<string, int> Stars { get; set; } = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>(wins) Tổng số trận thắng đã nhận (kể cả đánh lại).</summary>
        public int Wins { get; set; }
        /// <summary>(replayDay) Ngày UTC của bộ đếm <see cref="ReplayRewards"/>; null = chưa đánh lại có thưởng lần nào.</summary>
        public string ReplayDay { get; set; }
        /// <summary>(replayRewards) Số trận đánh lại đã nhận vàng trong <see cref="ReplayDay"/> (0..<see cref="BattleRewardRules.ReplayRewardsPerDay"/>).</summary>
        public int ReplayRewards { get; set; }

        public bool IsEmpty => Stars.Count == 0 && Wins == 0 && ReplayDay == null && ReplayRewards == 0;

        public BattleProgress Clone()
        {
            var c = (BattleProgress)MemberwiseClone();
            c.Stars = new SortedDictionary<string, int>(Stars, StringComparer.Ordinal);
            return c;
        }

        public int StarsOf(string stageId) => Stars.TryGetValue(stageId, out int n) ? n : 0;
    }

    public static class BattleRewardRules
    {
        /// <summary>Đánh lại màn đã thắng: % vàng thắng lần đầu (làm tròn xuống, G nguyên).</summary>
        public const int ReplayPercent = 20;
        /// <summary>Số trận đánh lại có thưởng vàng mỗi ngày UTC (sau đó vẫn được đánh, chỉ nhận gắn bó).</summary>
        public const int ReplayRewardsPerDay = 5;
        /// <summary>Gắn bó cho mỗi rồng ra sân khi thắng (vẫn qua trần gắn bó / ngày của <see cref="BondRules"/>).</summary>
        public const int BondPerWin = 1;
        /// <summary>Sức khỏe tối thiểu để ra sân.</summary>
        public const int MinHealth = 60;

        /// <summary>3 sao nếu cả đội còn đứng, mỗi rồng rời sân trừ 1 sao, tối thiểu 1.</summary>
        public static int StarsFor(int teamSize, int standing) => Math.Max(1, 3 - (teamSize - standing));
    }

    /// <summary>Kết quả xem trước / ghi nhận thưởng.</summary>
    public readonly struct BattleReward
    {
        public BattleReward(long goldG, bool firstClear, bool replayCapped) { GoldG = goldG; FirstClear = firstClear; ReplayCapped = replayCapped; }
        public long GoldG { get; }
        public bool FirstClear { get; }
        /// <summary>Đã hết lượt đánh lại có thưởng hôm nay: không vàng.</summary>
        public bool ReplayCapped { get; }
    }

    /// <summary>Luật nhận kết quả trận PvE (lệnh <see cref="ClaimBattleCommand"/>). Mọi kiểm tra chạy trên state; trận được PHÁT LẠI trong domain.</summary>
    public static class BattleRules
    {
        public static BattleProgress ProgressOf(GameState s) => s.BattleProgress ?? new BattleProgress();

        /// <summary>Màn đầu luôn mở; màn sau mở khi đã thắng màn liền trước.</summary>
        public static bool IsUnlocked(GameState s, BattleStageDef stage)
        {
            BattleStageDef prev = BattleCampaign.Previous(stage);
            return prev == null || ProgressOf(s).StarsOf(prev.Id) > 0;
        }

        /// <summary>Lý do một rồng không ra sân được (null = được).</summary>
        public static DomainError DragonBlock(GameState s, DragonState d)
        {
            if (d.Location.Kind == LocationKind.Released) return new DomainError(DomainErrorCode.DragonUnavailable);
            if (d.Activity != DragonActivity.Idle || d.Location.Kind == LocationKind.Care || d.Location.Kind == LocationKind.Shelter)
                return new DomainError(DomainErrorCode.DragonBusy, d.Uid);
            if (s.OpenCaseOf(d.Uid) != null) return new DomainError(DomainErrorCode.DragonBusy, d.Uid + ": " + Health.HealthChecks.NoOpenCase);
            if (BattleLevels.LevelOf(s, d) < BattleStatRules.MinLevel) return new DomainError(DomainErrorCode.DragonUnsuited, d.Uid + ": level<" + BattleStatRules.MinLevel);
            if (d.Vitals == null || d.Vitals.Health < BattleRewardRules.MinHealth)
                return new DomainError(DomainErrorCode.VitalsBelowThreshold, d.Uid + ": health>=" + BattleRewardRules.MinHealth);
            return null;
        }

        /// <summary>Kiểm màn và đội (1–3 rồng khác nhau, đều ra sân được). Dùng cho UI trước khi vào trận.</summary>
        public static DomainError CheckStart(GameState s, string stageId, IReadOnlyList<string> uids)
        {
            if (!BattleCampaign.TryGet(stageId, out BattleStageDef stage)) return new DomainError(DomainErrorCode.UnknownBattleStage);
            if (!IsUnlocked(s, stage)) return new DomainError(DomainErrorCode.BattleStageLocked);
            if (uids == null || uids.Count < 1 || uids.Count > BattleSession.MaxTeamSize) return new DomainError(DomainErrorCode.BattleTeamInvalid, "size");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string uid in uids)
            {
                if (!seen.Add(uid)) return new DomainError(DomainErrorCode.BattleTeamInvalid, "duplicate");
                DragonState d = s.FindDragon(uid);
                if (d == null) return new DomainError(DomainErrorCode.UnknownDragon);
                DomainError e = DragonBlock(s, d);
                if (e != null) return e;
            }
            return null;
        }

        /// <summary>Đội của người chơi, theo thứ tự ô đã chọn. Gọi sau <see cref="CheckStart"/>.</summary>
        public static IReadOnlyList<BattleUnitSpec> TeamSpecs(GameState s, IReadOnlyList<string> uids)
        {
            var o = new BattleUnitSpec[uids.Count];
            for (int i = 0; i < o.Length; i++) o[i] = BattleUnitSpec.FromDragon(s, s.FindDragon(uids[i]));
            return o;
        }

        /// <summary>Mở một trận cho UI. Kết quả được nhận bằng <see cref="ClaimBattleCommand"/> với cùng màn, đội, seed và <see cref="BattleSession.PlayerChoices"/>.</summary>
        public static BattleSession CreateSession(GameState s, string stageId, IReadOnlyList<string> uids, uint seed,bool tactical=false,bool multiElement=false)
        {
            DomainError e = CheckStart(s, stageId, uids);
            if (e != null) throw new InvalidOperationException("cannot start battle: " + e);
            BattleCampaign.TryGet(stageId, out BattleStageDef stage);
            return new BattleSession(TeamSpecs(s, uids), stage.OpponentSpecs(), seed, stage.Ai,tactical:tactical,boss:stage.Boss,multiElement:multiElement);
        }

        /// <summary>Thưởng vàng nếu thắng màn này lúc <paramref name="nowMs"/> (không đổi state).</summary>
        public static BattleReward PreviewReward(GameState s, BattleStageDef stage, long nowMs)
        {
            BattleProgress p = ProgressOf(s);
            if (p.StarsOf(stage.Id) == 0) return new BattleReward(stage.FirstClearG, true, false);
            string today = JsCompat.UtcDay(nowMs);
            int used = p.ReplayDay == today ? p.ReplayRewards : 0;
            if (used >= BattleRewardRules.ReplayRewardsPerDay) return new BattleReward(0, false, true);
            return new BattleReward(stage.FirstClearG * BattleRewardRules.ReplayPercent / 100, false, false);
        }

        /// <summary>Áp dụng lệnh trên state làm việc (dispatcher đã quyết toán thời gian). Bị từ chối thì dispatcher bỏ bản sao.</summary>
        internal static DomainError Apply(GameState s, ClaimBattleCommand c, long nowMs, List<DomainEvent> events)
        {
            DomainError pre = CheckStart(s, c.StageId, c.DragonUids);
            if (pre != null) return pre;
            BattleCampaign.TryGet(c.StageId, out BattleStageDef stage);
            BattleSession session = BattleSession.Replay(TeamSpecs(s, c.DragonUids), stage.OpponentSpecs(), c.Seed, stage.Ai, c.Choices, out string why,tactical:c.Tactical,boss:stage.Boss,multiElement:c.MultiElement);
            if (session == null) return new DomainError(DomainErrorCode.BattleReplayInvalid, why);
            if (session.Outcome != BattleOutcome.PlayerWon) return new DomainError(DomainErrorCode.BattleNotWon, session.Outcome.ToString());

            BattleReward reward = PreviewReward(s, stage, nowMs);
            int stars = BattleRewardRules.StarsFor(c.DragonUids.Count, session.StandingCount(BattleSide.Player));
            BattleProgress p = s.BattleProgress ?? (s.BattleProgress = new BattleProgress());
            if (!reward.FirstClear && !reward.ReplayCapped)
            {
                string today = JsCompat.UtcDay(nowMs);
                p.ReplayRewards = (p.ReplayDay == today ? p.ReplayRewards : 0) + 1;
                p.ReplayDay = today;
            }
            p.Stars[stage.Id] = Math.Max(p.StarsOf(stage.Id), stars);
            p.Wins++;
            if (reward.GoldG > 0) s.Player.Gold = s.Player.Gold + MicroGold.FromWholeGold(reward.GoldG);

            var bond = new List<KeyValuePair<string, int>>();
            foreach (string uid in c.DragonUids)
            {
                DragonState d = s.FindDragon(uid);
                int gained = 0;
                for (int i = 0; i < BattleRewardRules.BondPerWin; i++) gained += BondRules.GainBond(s, d, nowMs, BondGainKind.Battle);
                bond.Add(new KeyValuePair<string, int>(uid, gained));
            }
            events.Add(new BattleWon(stage.Id, stars, reward.FirstClear, MicroGold.FromWholeGold(reward.GoldG).Micro, session.Round, bond.AsReadOnly()));
            return null;
        }
    }
}
