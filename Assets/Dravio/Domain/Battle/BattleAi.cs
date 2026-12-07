using System;
using System.Collections.Generic;
using Dravio.Domain.Core;

namespace Dravio.Domain.Battle
{
    /// <summary>Ba mức AI của đối thủ PvE (và sau này của đội phòng thủ khi đi raid).</summary>
    public enum BattleAiLevel
    {
        /// <summary>Chọn ngẫu nhiên một lựa chọn hợp lệ, ưu tiên đòn gây sát thương.</summary>
        Rookie,
        /// <summary>Tham lam: lựa chọn có điểm dự kiến cao nhất (sát thương, hồi, khiên, hiệu ứng).</summary>
        Adept,
        /// <summary>Như Adept, thêm ưu tiên hạ gục và chỉ tính phần sát thương thực sự gây được.</summary>
        Master,
    }

    /// <summary>AI tất định: cùng trạng thái + cùng RNG cho cùng lựa chọn. Chỉ đọc session.</summary>
    public static class BattleAi
    {
        /// <summary>Chỉ hồi / tạo khiên cho đồng đội dưới ngưỡng sức bền này (%).</summary>
        public const int SupportBelowPercent = 60;
        private const int KoBonus = 100_000;

        public static BattleChoice Choose(BattleSession s, BattleUnit u, BattleAiLevel level, IRng rng)
        {
            List<BattleChoice> legal = s.LegalChoices(u);
            if (level == BattleAiLevel.Rookie)
            {
                var attacks = new List<BattleChoice>();
                foreach (BattleChoice c in legal)
                    if (u.Spec.TryGetSkill(c.SkillId, out DragonSkillInstance k) && k.Definition.PowerPercent > 0) attacks.Add(c);
                if(s.Tactical&&u.Side==BattleSide.Enemy)
                {
                    var weighted=new List<BattleChoice>(attacks.Count>0?attacks:legal);
                    foreach(var choice in weighted.ToArray())
                        if(u.Spec.TryGetSkill(choice.SkillId,out var skill)&&skill.Definition.Slot==DragonSkillSlot.Basic&&
                           skill.Definition.TargetMode==SkillTargetMode.SingleEnemy&&choice.TargetSlot>=0&&s.Opponents(u)[choice.TargetSlot].Row==BattleRow.Frontline)
                            weighted.Add(choice);
                    return rng.PickUniform(weighted);
                }
                return rng.PickUniform(attacks.Count > 0 ? attacks : legal);
            }

            BattleChoice best = legal[0];
            long bestScore = long.MinValue;
            foreach (BattleChoice c in legal)
            {
                long score = Score(s, u, c, level == BattleAiLevel.Master);
                // Hòa điểm: giữ lựa chọn đầu tiên (thứ tự ô kỹ năng rồi ô mục tiêu) để tất định.
                if (score > bestScore) { bestScore = score; best = c; }
            }
            if(s.Tactical&&u.Side==BattleSide.Enemy&&u.Spec.TryGetSkill(best.SkillId,out var selected)&&selected.Definition.Slot==DragonSkillSlot.Basic&&selected.Definition.TargetMode==SkillTargetMode.SingleEnemy)
            {
                var target=s.Opponents(u)[best.TargetSlot];
                bool ko=level==BattleAiLevel.Master&&BattleSession.ExpectedDamage(u,selected,target)-target.ShieldAmount>=target.Stamina;
                if(!ko)foreach(var choice in legal)
                    if(choice.SkillId==best.SkillId&&choice.TargetSlot>=0&&s.Opponents(u)[choice.TargetSlot].Row==BattleRow.Frontline)return choice;
            }
            return best;
        }

        /// <summary>Điểm dự kiến của một lựa chọn, đơn vị ~ sức bền.</summary>
        internal static long Score(BattleSession s, BattleUnit u, BattleChoice c, bool master)
        {
            u.Spec.TryGetSkill(c.SkillId, out DragonSkillInstance skill);
            DragonSkillDefinition d = skill.Definition;
            long score = 0;
            if (d.PowerPercent > 0)
            {
                foreach (BattleUnit t in s.Opponents(u))
                {
                    if (!t.IsStanding || (d.TargetMode == SkillTargetMode.SingleEnemy && t.Slot != c.TargetSlot)) continue;
                    int dmg = BattleSession.ExpectedDamage(u, skill, t);
                    int effective = Math.Max(0, dmg - t.ShieldAmount);
                    if (master) score += Math.Min(effective, t.Stamina) + (effective >= t.Stamina ? KoBonus : 0);
                    else score += dmg;
                    if (d.EnemyStatus == StatusEffectType.WarmBurn) score += u.Attack * StatusRules.WarmBurnAttackPercent / 100 * StatusRules.DefaultDuration;
                    if (d.EnemyStatus == StatusEffectType.Undertow && !t.Has(StatusEffectType.Undertow)) score += t.Spec.Stats.Speed / 4;
                }
            }
            if (d.TargetMode == SkillTargetMode.SingleAlly)
            {
                BattleUnit t = s.Allies(u)[c.TargetSlot];
                bool low = t.Stamina * 100 < t.MaxStamina * SupportBelowPercent;
                if (d.TargetCleanse) foreach (ActiveStatus st in t.Statuses) if (StatusRules.IsDebuff(st.Type)) { score += 20; break; }
                if (d.TargetHealPercent > 0 && low) score += Math.Min(t.MaxStamina - t.Stamina, t.MaxStamina * d.TargetHealPercent / 100);
                if (d.TargetShieldPercent > 0 && low) score += Math.Max(0, u.MaxStamina * d.TargetShieldPercent / 100 - t.ShieldAmount);
            }
            foreach (BattleUnit a in s.Allies(u))
            {
                if (!a.IsStanding) continue;
                if (d.AllAlliesHealPercent > 0) score += Math.Min(a.MaxStamina - a.Stamina, a.MaxStamina * d.AllAlliesHealPercent / 100);
                if (d.AllAlliesStatus == StatusEffectType.Tailwind && !a.Has(StatusEffectType.Tailwind)) score += a.Spec.Stats.Defense / 3;
                if (d.AlliesCooldownReduce > 0 && !ReferenceEquals(a, u) && a.HasAnyCooldown) score += 15;
            }
            if (d.SelfStatus == StatusEffectType.EmberFocus && !u.Has(StatusEffectType.EmberFocus)) score += u.Spec.Stats.Attack * StatusRules.EmberFocusAttackPercent / 100;
            return score;
        }
    }
}
