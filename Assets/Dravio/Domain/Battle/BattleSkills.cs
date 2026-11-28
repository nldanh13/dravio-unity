using System;
using System.Collections.Generic;

namespace Dravio.Domain.Battle
{
    /// <summary>Mục tiêu của kỹ năng.</summary>
    public enum SkillTarget
    {
        /// <summary>Một rồng đối thủ còn sức.</summary>
        OneEnemy,
        /// <summary>Mọi rồng đối thủ còn sức.</summary>
        AllEnemies,
        /// <summary>Bản thân.</summary>
        Self,
        /// <summary>Mọi rồng cùng đội còn sức (kể cả bản thân).</summary>
        AllAllies,
    }

    /// <summary>Tác dụng chính của kỹ năng.</summary>
    public enum SkillEffect { Damage, Heal, Guard, TeamShield }

    /// <summary>Hệ của đòn: hệ đầu hay hệ cuối của loài (rồng một hệ: như nhau).</summary>
    public enum SkillElementSlot { Primary, Secondary }

    /// <summary>Một kỹ năng (bất biến). ID ổn định để ghi replay; tên hiển thị là khóa i18n <c>battle.skill.&lt;id&gt;</c>.</summary>
    public sealed class BattleSkill
    {
        internal BattleSkill(string id, SkillTarget target, SkillEffect effect, int power, int cooldown, SkillElementSlot element = SkillElementSlot.Primary, int defenseIgnorePercent = 0)
        {
            Id = id; Target = target; Effect = effect; Power = power; Cooldown = cooldown; Element = element; DefenseIgnorePercent = defenseIgnorePercent;
        }

        public string Id { get; }
        public SkillTarget Target { get; }
        public SkillEffect Effect { get; }
        /// <summary>Damage: % Công. Heal: % sức bền tối đa hồi lại. Guard / TeamShield: không dùng.</summary>
        public int Power { get; }
        /// <summary>Số lượt của chính rồng đó phải chờ sau khi dùng (0 = dùng mỗi lượt).</summary>
        public int Cooldown { get; }
        public SkillElementSlot Element { get; }
        /// <summary>% Thủ của mục tiêu bị bỏ qua.</summary>
        public int DefenseIgnorePercent { get; }
        public string NameKey => "battle.skill." + Id;
    }

    /// <summary>
    /// Bộ kỹ năng: mỗi rồng có Đòn thường, Tuyệt kỹ hệ, một kỹ năng theo dáng và Phòng thủ (thứ tự này cố định trong UI).
    /// </summary>
    public static class BattleSkills
    {
        /// <summary>Giảm sát thương khi được che chắn (Guard hoặc TeamShield; không cộng dồn): × 1/2.</summary>
        public const int ProtectedNum = 1, ProtectedDen = 2;

        public static readonly BattleSkill Basic = new BattleSkill("basic", SkillTarget.OneEnemy, SkillEffect.Damage, 100, 0);
        /// <summary>Đánh bằng hệ thứ hai nếu rồng có hai hệ — lý do để lai rồng hai hệ.</summary>
        public static readonly BattleSkill Burst = new BattleSkill("burst", SkillTarget.OneEnemy, SkillEffect.Damage, 150, 2, SkillElementSlot.Secondary);
        public static readonly BattleSkill Guard = new BattleSkill("guard", SkillTarget.Self, SkillEffect.Guard, 0, 0);
        /// <summary>Dáng tròn: cuộn tròn hồi 30 % sức bền tối đa.</summary>
        public static readonly BattleSkill Curl = new BattleSkill("curl", SkillTarget.Self, SkillEffect.Heal, 30, 3);
        /// <summary>Dáng rắn: quét cả đội đối thủ.</summary>
        public static readonly BattleSkill Sweep = new BattleSkill("sweep", SkillTarget.AllEnemies, SkillEffect.Damage, 60, 3);
        /// <summary>Dáng có cánh: lướt gió, bỏ qua một nửa Thủ.</summary>
        public static readonly BattleSkill Glide = new BattleSkill("glide", SkillTarget.OneEnemy, SkillEffect.Damage, 100, 2, SkillElementSlot.Secondary, defenseIgnorePercent: 50);
        /// <summary>Dáng có sừng: che chắn cả đội tới lượt kế tiếp của từng rồng.</summary>
        public static readonly BattleSkill Bulwark = new BattleSkill("bulwark", SkillTarget.AllAllies, SkillEffect.TeamShield, 0, 3);

        public static readonly IReadOnlyList<BattleSkill> All = Array.AsReadOnly(new[] { Basic, Burst, Curl, Sweep, Glide, Bulwark, Guard });

        public static BattleSkill BodySkill(BodyStyle body)
        {
            switch (body)
            {
                case BodyStyle.Round: return Curl;
                case BodyStyle.Serpent: return Sweep;
                case BodyStyle.Winged: return Glide;
                default: return Bulwark;
            }
        }

        /// <summary>Bốn kỹ năng của một dáng, đúng thứ tự hiển thị.</summary>
        public static IReadOnlyList<BattleSkill> Loadout(BodyStyle body) => Array.AsReadOnly(new[] { Basic, Burst, BodySkill(body), Guard });

        public static bool TryGet(string id, out BattleSkill skill)
        {
            foreach (BattleSkill s in All) if (s.Id == id) { skill = s; return true; }
            skill = null;
            return false;
        }
    }
}
