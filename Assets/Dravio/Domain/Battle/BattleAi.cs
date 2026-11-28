using System.Collections.Generic;
using Dravio.Domain.Core;

namespace Dravio.Domain.Battle
{
    /// <summary>Ba mức AI của đối thủ PvE (và sau này của đội phòng thủ khi đi raid).</summary>
    public enum BattleAiLevel
    {
        /// <summary>Chọn ngẫu nhiên một đòn tấn công hợp lệ.</summary>
        Rookie,
        /// <summary>Tham lam: đòn có sát thương dự kiến cao nhất (tự biết chọn hệ khắc).</summary>
        Adept,
        /// <summary>Như Adept, thêm: ưu tiên hạ gục, tự hồi khi sắp gục, che chắn khi đồng đội yếu.</summary>
        Master,
    }

    /// <summary>AI tất định: cùng trạng thái + cùng RNG cho cùng lựa chọn. Chỉ đọc session.</summary>
    public static class BattleAi
    {
        /// <summary>Master tự hồi khi sức bền dưới ngưỡng này (%).</summary>
        public const int SelfHealBelowPercent = 35;
        /// <summary>Master che chắn khi ít nhất 2 rồng cùng đội còn sức và có rồng dưới ngưỡng này (%).</summary>
        public const int ShieldAllyBelowPercent = 50;
        private const int KoBonus = 100_000;

        public static BattleChoice Choose(BattleSession s, BattleUnit u, BattleAiLevel level, IRng rng)
        {
            List<BattleChoice> legal = s.LegalChoices(u);
            if (level == BattleAiLevel.Rookie)
            {
                var attacks = new List<BattleChoice>();
                foreach (BattleChoice c in legal)
                {
                    BattleSkills.TryGet(c.SkillId, out BattleSkill sk);
                    if (sk.Effect == SkillEffect.Damage) attacks.Add(c);
                }
                return rng.PickUniform(attacks.Count > 0 ? attacks : legal);
            }

            if (level == BattleAiLevel.Master)
            {
                if (u.Stamina * 100 < u.MaxStamina * SelfHealBelowPercent && u.CooldownOf(BattleSkills.Curl.Id) == 0 && Has(legal, BattleSkills.Curl.Id))
                    return new BattleChoice(BattleSkills.Curl.Id);
                if (Has(legal, BattleSkills.Bulwark.Id))
                {
                    int standing = 0; bool weak = false;
                    foreach (BattleUnit a in s.Team(u.Side))
                    {
                        if (!a.IsStanding) continue;
                        standing++;
                        if (a.Stamina * 100 < a.MaxStamina * ShieldAllyBelowPercent) weak = true;
                    }
                    if (standing >= 2 && weak) return new BattleChoice(BattleSkills.Bulwark.Id);
                }
            }

            BattleChoice best = default;
            long bestScore = -1;
            foreach (BattleChoice c in legal)
            {
                BattleSkills.TryGet(c.SkillId, out BattleSkill sk);
                if (sk.Effect != SkillEffect.Damage) continue;
                long score = 0;
                foreach (BattleUnit t in s.Opponents(u))
                {
                    if (!t.IsStanding || (sk.Target == SkillTarget.OneEnemy && t.Slot != c.TargetSlot)) continue;
                    int dmg = BattleSession.ExpectedDamage(u, sk, t);
                    if (level == BattleAiLevel.Master)
                    {
                        // Chỉ tính phần sát thương thực sự gây được, cộng thưởng lớn nếu hạ gục.
                        score += System.Math.Min(dmg, t.Stamina) + (dmg >= t.Stamina ? KoBonus : 0);
                    }
                    else score += dmg;
                }
                // Hòa điểm: giữ lựa chọn đầu tiên (thứ tự kỹ năng rồi ô) để tất định.
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return bestScore >= 0 ? best : legal[0];
        }

        private static bool Has(List<BattleChoice> legal, string skillId)
        {
            foreach (BattleChoice c in legal) if (c.SkillId == skillId) return true;
            return false;
        }
    }
}
