using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;

namespace Dravio.Domain.Battle
{
    public enum BattleSide { Player, Enemy }

    public enum BattleOutcome
    {
        Ongoing,
        PlayerWon,
        /// <summary>Đội người chơi hết sức bền.</summary>
        PlayerLost,
        /// <summary>Hết <see cref="BattleSession.MaxRounds"/> vòng mà chưa phân thắng bại: tính là thua.</summary>
        TimedOut,
    }

    /// <summary>
    /// Một rồng ra sân (bất biến): chỉ số dẫn xuất, hệ, cấp và kỹ năng chủ động đã mở (Ô 1–3). Uid null với rồng đối thủ PvE.
    /// </summary>
    public sealed class BattleUnitSpec
    {
        public BattleUnitSpec(string speciesId, string uid, BattleStats stats, int level, DragonSkillState skills = null)
        {
            DragonSpecies sp = SpeciesCatalog.Get(speciesId);
            SpeciesId = speciesId; Uid = uid; Stats = stats; Elements = BattleElements.Of(sp); Level = level;
            var active = new List<DragonSkillInstance>();
            foreach (DragonSkillInstance? s in DragonSkillCatalog.Loadout(sp, level, skills))
                if (s.HasValue && s.Value.Definition.IsActive) active.Add(s.Value);
            if (active.Count == 0) throw new DomainInvariantException("battle unit without an active skill");
            Skills = active.AsReadOnly();
        }

        public string SpeciesId { get; }
        public string Uid { get; }
        public BattleStats Stats { get; }
        public IReadOnlyList<ElementType> Elements { get; }
        public int Level { get; }
        /// <summary>Kỹ năng chủ động đã mở, theo thứ tự ô (Cơ bản, Nguyên tố, Tuyệt chiêu).</summary>
        public IReadOnlyList<DragonSkillInstance> Skills { get; }

        public bool TryGetSkill(string id, out DragonSkillInstance skill)
        {
            foreach (DragonSkillInstance s in Skills) if (s.SkillId == id) { skill = s; return true; }
            skill = default;
            return false;
        }

        public static BattleUnitSpec FromDragon(GameState s, DragonState d) =>
            new BattleUnitSpec(d.SpeciesId, d.Uid, BattleStatRules.Compute(s, d), BattleLevels.LevelOf(s, d), DragonSkillProgress.Of(s, d.Uid));
    }

    /// <summary>Một hiệu ứng đang có trên rồng. Thời lượng đếm theo lượt của chính rồng mang hiệu ứng.</summary>
    public sealed class ActiveStatus
    {
        internal ActiveStatus(StatusEffectType type, int remaining, int value, int stacks)
        {
            Type = type; Remaining = remaining; Value = value; Stacks = stacks;
        }
        public StatusEffectType Type { get; }
        /// <summary>Số lượt còn lại của rồng mang hiệu ứng.</summary>
        public int Remaining { get; internal set; }
        /// <summary>WarmBurn: sát thương mỗi tầng. CrystalShield: lượng khiên còn lại. Khác: 0.</summary>
        public int Value { get; internal set; }
        /// <summary>WarmBurn: 1–2 tầng. Khác: 1.</summary>
        public int Stacks { get; internal set; }
        /// <summary>Gắn trong chính lượt của rồng mang nó: lượt đó không bị trừ thời lượng.</summary>
        internal bool AppliedThisTurn { get; set; }
        internal int Sequence { get; set; }
    }

    /// <summary>Trạng thái một rồng trong trận. Chỉ session đổi được.</summary>
    public sealed class BattleUnit
    {
        private readonly Dictionary<string, int> _cooldowns = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<ActiveStatus> _statuses = new List<ActiveStatus>();

        internal BattleUnit(BattleSide side, int slot, BattleUnitSpec spec)
        {
            Side = side; Slot = slot; Spec = spec; Stamina = spec.Stats.Stamina;
        }

        public BattleSide Side { get; }
        public int Slot { get; }
        public BattleUnitSpec Spec { get; }
        public int Stamina { get; internal set; }
        public int MaxStamina => Spec.Stats.Stamina;
        public bool IsStanding => Stamina > 0;
        /// <summary>Hiệu ứng đang có, theo thứ tự được gắn.</summary>
        public IReadOnlyList<ActiveStatus> Statuses => _statuses;

        public bool Has(StatusEffectType t) => Find(t) != null;

        public ActiveStatus Find(StatusEffectType t)
        {
            foreach (ActiveStatus s in _statuses) if (s.Type == t) return s;
            return null;
        }

        /// <summary>Công hiện tại (EmberFocus +20 %).</summary>
        public int Attack => Has(StatusEffectType.EmberFocus) ? Spec.Stats.Attack * (100 + StatusRules.EmberFocusAttackPercent) / 100 : Spec.Stats.Attack;
        /// <summary>Thủ hiện tại (Tailwind +15 %).</summary>
        public int Defense => Has(StatusEffectType.Tailwind) ? Spec.Stats.Defense * (100 + StatusRules.TailwindDefensePercent) / 100 : Spec.Stats.Defense;
        /// <summary>Tốc hiện tại (Tailwind +25 %, Undertow −20 %).</summary>
        public int Speed
        {
            get
            {
                int v = Spec.Stats.Speed;
                if (Has(StatusEffectType.Tailwind)) v = v * (100 + StatusRules.TailwindSpeedPercent) / 100;
                if (Has(StatusEffectType.Undertow)) v = v * (100 - StatusRules.UndertowSpeedPercent) / 100;
                return v;
            }
        }
        public int ShieldAmount => Find(StatusEffectType.CrystalShield)?.Value ?? 0;

        /// <summary>Số lượt của rồng này còn phải chờ trước khi dùng lại kỹ năng (0 = sẵn sàng).</summary>
        public int CooldownOf(string skillId) => _cooldowns.TryGetValue(skillId, out int n) ? n : 0;

        internal void SetCooldown(string skillId, int n) { if (n > 0) _cooldowns[skillId] = n; else _cooldowns.Remove(skillId); }

        internal bool HasAnyCooldown => _cooldowns.Count > 0;

        internal void TickCooldowns(string except, int by = 1)
        {
            var keys = new List<string>(_cooldowns.Keys);
            foreach (string k in keys) if (k != except) SetCooldown(k, _cooldowns[k] - by);
        }

        internal List<ActiveStatus> MutableStatuses => _statuses;
    }

    /// <summary>Lựa chọn của một lượt. TargetSlot = ô địch (SingleEnemy), ô đồng đội (SingleAlly) hoặc -1.</summary>
    public readonly struct BattleChoice : IEquatable<BattleChoice>
    {
        public BattleChoice(string skillId, int targetSlot = -1) { SkillId = skillId; TargetSlot = targetSlot; }
        public string SkillId { get; }
        public int TargetSlot { get; }
        public bool Equals(BattleChoice o) => SkillId == o.SkillId && TargetSlot == o.TargetSlot;
        public override bool Equals(object obj) => obj is BattleChoice o && Equals(o);
        public override int GetHashCode() => (SkillId?.GetHashCode() ?? 0) * 31 + TargetSlot;
        public override string ToString() => TargetSlot >= 0 ? SkillId + "@" + TargetSlot : SkillId;
    }

    /// <summary>Kết quả trên một rồng.</summary>
    public sealed class BattleHit
    {
        internal BattleHit(BattleSide side, int slot) { Side = side; Slot = slot; }
        public BattleSide Side { get; }
        public int Slot { get; }
        /// <summary>Sức bền thực mất.</summary>
        public int Damage { get; internal set; }
        /// <summary>Phần khiên đã hấp thụ.</summary>
        public int Absorbed { get; internal set; }
        public int Healed { get; internal set; }
        /// <summary>Khiên mới tạo (0 = không).</summary>
        public int ShieldGranted { get; internal set; }
        /// <summary>-1 bị khắc, 0 trung tính, +1 khắc.</summary>
        public int Effectiveness { get; internal set; }
        /// <summary>Hiệu ứng vừa được gắn.</summary>
        public StatusEffectType? StatusApplied { get; internal set; }
        /// <summary>Debuff vừa bị Thanh Lọc xóa.</summary>
        public StatusEffectType? Cleansed { get; internal set; }
        /// <summary>Vừa hết sức bền ("mệt, rời sân").</summary>
        public bool Fainted { get; internal set; }
    }

    /// <summary>Một hành động hoặc một lần Cháy Nhẹ đốt đầu lượt (SkillId = "warm_burn", <see cref="IsStatusTick"/>).</summary>
    public sealed class BattleLogEntry
    {
        internal BattleLogEntry(int round, BattleSide side, int slot, string skillId, bool statusTick, IReadOnlyList<BattleHit> hits)
        {
            Round = round; ActorSide = side; ActorSlot = slot; SkillId = skillId; IsStatusTick = statusTick; Hits = hits;
        }
        public int Round { get; }
        public BattleSide ActorSide { get; }
        public int ActorSlot { get; }
        public string SkillId { get; }
        public bool IsStatusTick { get; }
        public IReadOnlyList<BattleHit> Hits { get; }
    }

    /// <summary>Hằng số 6 hiệu ứng trạng thái (spec §2.2).</summary>
    public static class StatusRules
    {
        public const int DefaultDuration = 2;
        public const int WarmBurnAttackPercent = 15;
        public const int WarmBurnMaxStacks = 2;
        public const int CrystalShieldMaxHpPercent = 35;
        public const int TailwindSpeedPercent = 25, TailwindDefensePercent = 15;
        public const int UndertowSpeedPercent = 20;
        public const int EmberFocusAttackPercent = 20;

        public static bool IsDebuff(StatusEffectType t) => t == StatusEffectType.WarmBurn || t == StatusEffectType.Undertow;
    }

    /// <summary>
    /// Một trận theo lượt, tất định theo seed (U7.1, kỹ năng theo DRAVIO_DRAGON_SKILLS_SPEC ở U7.2). Mỗi vòng, mọi rồng còn sức đi một lần theo Tốc
    /// hiện tại giảm dần (bằng nhau: đội người chơi trước, rồi ô nhỏ trước). Đầu lượt: Cháy Nhẹ đốt. Cuối lượt: hiệu ứng của rồng vừa đi giảm 1 lượt.
    /// Session luôn dừng ở lượt của người chơi hoặc khi trận kết thúc. Domain thuần: không thời gian thật, không Unity.
    /// </summary>
    public sealed class BattleSession
    {
        public const int MaxTeamSize = 3;
        public const int DefaultMaxRounds = 30;
        /// <summary>Ô 1: 95–105 % (spec §1).</summary>
        public const int VarianceMinPercent = 95, VarianceMaxPercent = 105;
        public const string WarmBurnTickId = "warm_burn";

        private readonly BattleUnit[] _player;
        private readonly BattleUnit[] _enemy;
        private readonly IRng _rng;
        private readonly List<BattleUnit> _order = new List<BattleUnit>();
        private int _orderIndex;
        private int _statusSeq;
        private readonly List<BattleLogEntry> _log = new List<BattleLogEntry>();
        private readonly List<BattleChoice> _playerChoices = new List<BattleChoice>();

        public BattleSession(IReadOnlyList<BattleUnitSpec> player, IReadOnlyList<BattleUnitSpec> enemy, uint seed, BattleAiLevel enemyAi, int maxRounds = DefaultMaxRounds)
        {
            if (player == null || player.Count < 1 || player.Count > MaxTeamSize) throw new ArgumentException("player team must have 1.." + MaxTeamSize + " dragons", nameof(player));
            if (enemy == null || enemy.Count < 1 || enemy.Count > MaxTeamSize) throw new ArgumentException("enemy team must have 1.." + MaxTeamSize + " dragons", nameof(enemy));
            if (maxRounds < 1) throw new ArgumentOutOfRangeException(nameof(maxRounds));
            _player = Build(BattleSide.Player, player);
            _enemy = Build(BattleSide.Enemy, enemy);
            _rng = Rng.Create(seed);
            Seed = seed; EnemyAi = enemyAi; MaxRounds = maxRounds;
            StartRound();
            AdvanceEnemies();
        }

        private static BattleUnit[] Build(BattleSide side, IReadOnlyList<BattleUnitSpec> specs)
        {
            var a = new BattleUnit[specs.Count];
            for (int i = 0; i < a.Length; i++) a[i] = new BattleUnit(side, i, specs[i] ?? throw new ArgumentNullException(nameof(specs)));
            return a;
        }

        public uint Seed { get; }
        public BattleAiLevel EnemyAi { get; }
        public int MaxRounds { get; }
        public int Round { get; private set; }
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;
        public bool IsOver => Outcome != BattleOutcome.Ongoing;
        public IReadOnlyList<BattleUnit> PlayerTeam => _player;
        public IReadOnlyList<BattleUnit> EnemyTeam => _enemy;
        public IReadOnlyList<BattleLogEntry> Log => _log;
        /// <summary>Lựa chọn người chơi đã gửi, theo thứ tự (đủ để phát lại trận với cùng seed).</summary>
        public IReadOnlyList<BattleChoice> PlayerChoices => _playerChoices;
        /// <summary>Rồng tới lượt; null khi trận đã kết thúc.</summary>
        public BattleUnit Active => IsOver ? null : _order[_orderIndex];
        public bool AwaitingPlayer => !IsOver && Active.Side == BattleSide.Player;
        /// <summary>Thứ tự lượt của vòng hiện tại (kể cả rồng đã rời sân giữa vòng).</summary>
        public IReadOnlyList<BattleUnit> TurnOrder => _order;

        public IReadOnlyList<BattleUnit> Team(BattleSide side) => side == BattleSide.Player ? _player : _enemy;
        public IReadOnlyList<BattleUnit> Opponents(BattleUnit u) => Team(u.Side == BattleSide.Player ? BattleSide.Enemy : BattleSide.Player);
        public IReadOnlyList<BattleUnit> Allies(BattleUnit u) => Team(u.Side);

        public int StandingCount(BattleSide side)
        {
            int n = 0;
            foreach (BattleUnit u in Team(side)) if (u.IsStanding) n++;
            return n;
        }

        /// <summary>Mọi lựa chọn hợp lệ của rồng đang tới lượt (rỗng khi trận kết thúc).</summary>
        public IReadOnlyList<BattleChoice> LegalChoices() => IsOver ? Array.Empty<BattleChoice>() : LegalChoices(Active);

        internal List<BattleChoice> LegalChoices(BattleUnit u)
        {
            var o = new List<BattleChoice>();
            foreach (DragonSkillInstance s in u.Spec.Skills)
            {
                if (u.CooldownOf(s.SkillId) > 0) continue;
                switch (s.Definition.TargetMode)
                {
                    case SkillTargetMode.SingleEnemy:
                        foreach (BattleUnit t in Opponents(u)) if (t.IsStanding) o.Add(new BattleChoice(s.SkillId, t.Slot));
                        break;
                    case SkillTargetMode.SingleAlly:
                        foreach (BattleUnit t in Allies(u)) if (t.IsStanding) o.Add(new BattleChoice(s.SkillId, t.Slot));
                        break;
                    default:
                        o.Add(new BattleChoice(s.SkillId));
                        break;
                }
            }
            return o;
        }

        public bool IsLegal(BattleChoice c)
        {
            if (IsOver) return false;
            foreach (BattleChoice x in LegalChoices(Active)) if (x.Equals(c)) return true;
            return false;
        }

        /// <summary>Gửi lựa chọn cho rồng của người chơi đang tới lượt, rồi chạy các lượt AI tới lượt người chơi kế tiếp hoặc hết trận.</summary>
        public void Submit(BattleChoice c)
        {
            if (!AwaitingPlayer) throw new InvalidOperationException("not the player's turn");
            if (!IsLegal(c)) throw new ArgumentException("illegal choice " + c, nameof(c));
            _playerChoices.Add(c);
            Act(Active, c);
            AdvanceEnemies();
        }

        // ---------------- Sát thương ----------------

        /// <summary>
        /// Sát thương dự kiến trước khiên (không dao động) khi <paramref name="actor"/> dùng <paramref name="skill"/> lên <paramref name="target"/>.
        /// Cho AI và UI xem trước.
        /// </summary>
        public static int ExpectedDamage(BattleUnit actor, DragonSkillInstance skill, BattleUnit target) => Damage(actor, skill, target, 100);

        /// <summary>
        /// Spec §2.1: Raw = ATK × Power / 100 × RankMult / 100 (× dao động Ô 1, × thưởng nhanh hơn); × hệ / 100 (từng hệ);
        /// Final = Max(1, Raw × 100 / (100 + Thủ hiệu lực)).
        /// </summary>
        private static int Damage(BattleUnit actor, DragonSkillInstance skill, BattleUnit target, int variancePercent)
        {
            DragonSkillDefinition d = skill.Definition;
            if (d.PowerPercent <= 0) return 0;
            long raw = (long)actor.Attack * d.PowerPercent / 100 * skill.RankMultPercent / 100;
            raw = raw * variancePercent / 100;
            if (d.FasterBonusPercent > 0 && actor.Speed > target.Speed) raw = raw * (100 + d.FasterBonusPercent) / 100;
            raw = ElementChart.Apply(raw, d.Element, target.Spec.Elements);
            long def = (long)target.Defense * (100 - d.DefenseIgnorePercent) / 100;
            return (int)Math.Max(1, raw * 100 / (100 + def));
        }

        /// <summary>Trừ sức bền sau khi khiên hấp thụ. Trả hit đã điền.</summary>
        private static void DealDamage(BattleUnit t, int dmg, BattleHit hit)
        {
            ActiveStatus shield = t.Find(StatusEffectType.CrystalShield);
            int absorbed = 0;
            if (shield != null)
            {
                absorbed = Math.Min(shield.Value, dmg);
                shield.Value -= absorbed;
                if (shield.Value == 0) t.MutableStatuses.Remove(shield);
            }
            int lost = Math.Min(t.Stamina, dmg - absorbed);
            t.Stamina -= lost;
            hit.Damage += lost;
            hit.Absorbed += absorbed;
            if (!t.IsStanding) hit.Fainted = true;
        }

        // ---------------- Hiệu ứng ----------------

        private void ApplyStatus(BattleUnit target, StatusEffectType type, BattleUnit caster, BattleHit hit)
        {
            if (!target.IsStanding) return;
            if (type == StatusEffectType.Cleanse) { Cleanse(target, hit); return; }
            bool ownTurn = ReferenceEquals(target, Active);
            ActiveStatus cur = target.Find(type);
            int value = 0;
            switch (type)
            {
                case StatusEffectType.WarmBurn: value = caster.Attack * StatusRules.WarmBurnAttackPercent / 100; break;
                case StatusEffectType.CrystalShield: value = caster.MaxStamina * StatusRules.CrystalShieldMaxHpPercent / 100; break;
            }
            if (cur == null)
            {
                target.MutableStatuses.Add(new ActiveStatus(type, StatusRules.DefaultDuration, value, 1) { AppliedThisTurn = ownTurn, Sequence = ++_statusSeq });
            }
            else
            {
                if (type == StatusEffectType.CrystalShield)
                {
                    // Thay thế khi khiên mới cao hơn; thấp hơn thì giữ khiên cũ.
                    if (value <= cur.Value) { hit.StatusApplied = null; return; }
                    cur.Value = value;
                }
                else if (type == StatusEffectType.WarmBurn)
                {
                    cur.Stacks = Math.Min(StatusRules.WarmBurnMaxStacks, cur.Stacks + 1);
                    cur.Value = Math.Max(cur.Value, value);
                }
                cur.Remaining = StatusRules.DefaultDuration;
                cur.AppliedThisTurn = ownTurn;
                cur.Sequence = ++_statusSeq;
            }
            hit.StatusApplied = type;
            if (type == StatusEffectType.CrystalShield) hit.ShieldGranted = value;
        }

        /// <summary>Thanh Lọc: xóa 1 debuff được gắn gần nhất.</summary>
        private static void Cleanse(BattleUnit target, BattleHit hit)
        {
            ActiveStatus latest = null;
            foreach (ActiveStatus s in target.MutableStatuses)
                if (StatusRules.IsDebuff(s.Type) && (latest == null || s.Sequence > latest.Sequence)) latest = s;
            if (latest == null) return;
            target.MutableStatuses.Remove(latest);
            hit.Cleansed = latest.Type;
        }

        private static void Heal(BattleUnit t, int percent, BattleHit hit)
        {
            int heal = Math.Min(t.MaxStamina - t.Stamina, (int)((long)t.MaxStamina * percent / 100));
            t.Stamina += heal;
            hit.Healed += heal;
        }

        // ---------------- Hành động ----------------

        private static BattleHit HitFor(Dictionary<BattleUnit, BattleHit> hits, List<BattleHit> order, BattleUnit u)
        {
            if (!hits.TryGetValue(u, out BattleHit h)) { h = new BattleHit(u.Side, u.Slot); hits.Add(u, h); order.Add(h); }
            return h;
        }

        private void Act(BattleUnit actor, BattleChoice c)
        {
            actor.Spec.TryGetSkill(c.SkillId, out DragonSkillInstance skill);
            DragonSkillDefinition d = skill.Definition;
            var map = new Dictionary<BattleUnit, BattleHit>();
            var hits = new List<BattleHit>();

            if (d.PowerPercent > 0)
            {
                foreach (BattleUnit t in Opponents(actor))
                {
                    if (!t.IsStanding) continue;
                    if (d.TargetMode == SkillTargetMode.SingleEnemy && t.Slot != c.TargetSlot) continue;
                    int variance = d.Varies ? VarianceMinPercent + _rng.RandomInt(VarianceMaxPercent - VarianceMinPercent + 1) : 100;
                    BattleHit h = HitFor(map, hits, t);
                    h.Effectiveness = ElementChart.Effectiveness(d.Element, t.Spec.Elements);
                    DealDamage(t, Damage(actor, skill, t, variance), h);
                    if (d.EnemyStatus.HasValue) ApplyStatus(t, d.EnemyStatus.Value, actor, h);
                }
            }
            if (d.TargetMode == SkillTargetMode.SingleAlly)
            {
                BattleUnit t = Allies(actor)[c.TargetSlot];
                BattleHit h = HitFor(map, hits, t);
                // Thanh Lọc áp dụng trước khi hồi (spec §2.2).
                if (d.TargetCleanse) Cleanse(t, h);
                if (d.TargetHealPercent > 0) Heal(t, d.TargetHealPercent, h);
                if (d.TargetShieldPercent > 0) ApplyStatus(t, StatusEffectType.CrystalShield, actor, h);
            }
            if (d.AllAlliesHealPercent > 0 || d.AllAlliesStatus.HasValue || d.AlliesCooldownReduce > 0)
            {
                foreach (BattleUnit a in Allies(actor))
                {
                    if (!a.IsStanding) continue;
                    BattleHit h = HitFor(map, hits, a);
                    if (d.AllAlliesHealPercent > 0) Heal(a, d.AllAlliesHealPercent, h);
                    if (d.AllAlliesStatus.HasValue) ApplyStatus(a, d.AllAlliesStatus.Value, actor, h);
                    if (d.AlliesCooldownReduce > 0 && !ReferenceEquals(a, actor)) a.TickCooldowns(null, d.AlliesCooldownReduce);
                }
            }
            if (d.SelfStatus.HasValue) ApplyStatus(actor, d.SelfStatus.Value, actor, HitFor(map, hits, actor));

            actor.TickCooldowns(d.SkillId);
            actor.SetCooldown(d.SkillId, d.CooldownTurns);
            _log.Add(new BattleLogEntry(Round, actor.Side, actor.Slot, d.SkillId, false, hits.AsReadOnly()));
            EndTurn(actor);
        }

        private void EndTurn(BattleUnit actor)
        {
            var expired = new List<ActiveStatus>();
            foreach (ActiveStatus s in actor.MutableStatuses)
            {
                if (s.AppliedThisTurn) { s.AppliedThisTurn = false; continue; }
                if (--s.Remaining <= 0) expired.Add(s);
            }
            foreach (ActiveStatus s in expired) actor.MutableStatuses.Remove(s);
            if (CheckOutcome()) return;
            NextActor();
        }

        private bool CheckOutcome()
        {
            if (StandingCount(BattleSide.Enemy) == 0) Outcome = BattleOutcome.PlayerWon;
            else if (StandingCount(BattleSide.Player) == 0) Outcome = BattleOutcome.PlayerLost;
            return IsOver;
        }

        private void StartRound()
        {
            if (Round >= MaxRounds) { Outcome = BattleOutcome.TimedOut; return; }
            Round++;
            _order.Clear();
            foreach (BattleUnit u in _player) if (u.IsStanding) _order.Add(u);
            foreach (BattleUnit u in _enemy) if (u.IsStanding) _order.Add(u);
            // Sắp xếp ổn định: Tốc hiện tại giảm dần, rồi người chơi trước, rồi ô nhỏ trước.
            _order.Sort((a, b) =>
            {
                int c = b.Speed.CompareTo(a.Speed);
                if (c != 0) return c;
                c = a.Side.CompareTo(b.Side);
                return c != 0 ? c : a.Slot.CompareTo(b.Slot);
            });
            _orderIndex = 0;
            BeginTurn();
        }

        private void NextActor()
        {
            _orderIndex++;
            while (_orderIndex < _order.Count && !_order[_orderIndex].IsStanding) _orderIndex++;
            if (_orderIndex >= _order.Count) StartRound();
            else BeginTurn();
        }

        /// <summary>Đầu lượt: Cháy Nhẹ đốt (bỏ qua khiên). Rồng gục vì cháy mất lượt.</summary>
        private void BeginTurn()
        {
            if (IsOver) return;
            BattleUnit u = _order[_orderIndex];
            ActiveStatus burn = u.Find(StatusEffectType.WarmBurn);
            if (burn == null) return;
            var hit = new BattleHit(u.Side, u.Slot);
            int dmg = Math.Min(u.Stamina, Math.Max(1, burn.Value * burn.Stacks));
            u.Stamina -= dmg;
            hit.Damage = dmg;
            hit.Fainted = !u.IsStanding;
            _log.Add(new BattleLogEntry(Round, u.Side, u.Slot, WarmBurnTickId, true, new[] { hit }));
            if (u.IsStanding) return;
            if (CheckOutcome()) return;
            NextActor();
        }

        private void AdvanceEnemies()
        {
            while (!IsOver && Active.Side == BattleSide.Enemy)
                Act(Active, BattleAi.Choose(this, Active, EnemyAi, _rng));
        }

        /// <summary>
        /// Phát lại một trận từ đầu với cùng đội, seed, AI và chuỗi lựa chọn của người chơi. Trả null và <paramref name="error"/> nếu chuỗi lựa chọn
        /// không hợp lệ, thiếu (trận chưa xong) hoặc thừa.
        /// </summary>
        public static BattleSession Replay(IReadOnlyList<BattleUnitSpec> player, IReadOnlyList<BattleUnitSpec> enemy, uint seed, BattleAiLevel enemyAi,
            IReadOnlyList<BattleChoice> choices, out string error, int maxRounds = DefaultMaxRounds)
        {
            error = null;
            var s = new BattleSession(player, enemy, seed, enemyAi, maxRounds);
            int i = 0;
            while (!s.IsOver)
            {
                if (choices == null || i >= choices.Count) { error = "incomplete"; return null; }
                if (!s.IsLegal(choices[i])) { error = "illegal-choice-" + i; return null; }
                s.Submit(choices[i++]);
            }
            if (choices != null && i < choices.Count) { error = "extra-choices"; return null; }
            return s;
        }
    }
}
