using System;
using System.Collections.Generic;
using Dravio.Domain.Battle;

namespace Dravio.Domain.Core
{
    // U7.1: thi đấu giao hữu theo lượt (PvE). Lệnh mới, không đổi lệnh cũ.

    /// <summary>
    /// Nhận kết quả một trận PvE đã chơi trên <see cref="BattleSession"/>. Domain PHÁT LẠI trận với cùng màn, đội, seed và chuỗi lựa chọn;
    /// chỉ trận thắng mới được ghi (sao, vàng, gắn bó). Trận thua không cần gửi lệnh: không có gì thay đổi.
    /// </summary>
    public sealed class ClaimBattleCommand : GameCommand
    {
        /// <summary>Giới hạn độ dài chuỗi lựa chọn (3 rồng × 30 vòng).</summary>
        public const int MaxChoices = BattleSession.MaxTeamSize * BattleSession.DefaultMaxRounds;

        public ClaimBattleCommand(string requestId, string stageId, IReadOnlyList<string> dragonUids, uint seed, IReadOnlyList<BattleChoice> choices, bool tactical=false,bool multiElement=false) : base(requestId)
        {
            StageId = stageId;
            DragonUids = dragonUids == null ? null : Array.AsReadOnly(new List<string>(dragonUids).ToArray());
            Seed = seed; Tactical=tactical;MultiElement=multiElement;
            Choices = choices == null ? null : Array.AsReadOnly(new List<BattleChoice>(choices).ToArray());
        }

        public string StageId { get; }
        public IReadOnlyList<string> DragonUids { get; }
        public uint Seed { get; }
        public bool Tactical {get;}
        public bool MultiElement {get;}
        public IReadOnlyList<BattleChoice> Choices { get; }
        public override string Type => "claimBattle";

        internal override bool IsWellFormed()
        {
            if (!IsId(StageId) || DragonUids == null || DragonUids.Count < 1 || DragonUids.Count > BattleSession.MaxTeamSize) return false;
            foreach (string u in DragonUids) if (!IsId(u)) return false;
            if (Choices == null || Choices.Count > MaxChoices) return false;
            foreach (BattleChoice c in Choices) if (!IsId(c.SkillId) || c.TargetSlot < -1 || c.TargetSlot >= BattleSession.MaxTeamSize) return false;
            return true;
        }
    }
}
