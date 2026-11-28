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

    /// <summary>Một rồng ra sân (bất biến): chỉ số dẫn xuất + hệ + dáng. Uid null với rồng đối thủ PvE.</summary>
    public sealed class BattleUnitSpec
    {
        public BattleUnitSpec(string speciesId, string uid, BattleStats stats)
        {
            DragonSpecies sp = SpeciesCatalog.Get(speciesId);
            SpeciesId = speciesId; Uid = uid; Stats = stats; Elements = sp.Elements; Body = sp.BodyStyle;
            Skills = BattleSkills.Loadout(sp.BodyStyle);
        }

        public string SpeciesId { get; }
        public string Uid { get; }
        public BattleStats Stats { get; }
        public IReadOnlyList<ElementType> Elements { get; }
        public BodyStyle Body { get; }
        /// <summary>Đòn thường, Tuyệt kỹ hệ, kỹ năng dáng, Phòng thủ.</summary>
        public IReadOnlyList<BattleSkill> Skills { get; }

        public ElementType ElementOf(BattleSkill s) => s.Element == SkillElementSlot.Secondary ? Elements[Elements.Count - 1] : Elements[0];

        public static BattleUnitSpec FromDragon(DragonState d) => new BattleUnitSpec(d.SpeciesId, d.Uid, BattleStatRules.Compute(d));
    }

    /// <summary>Trạng thái một rồng trong trận. Chỉ session đổi được.</summary>
    public sealed class BattleUnit
    {
        private readonly Dictionary<string, int> _cooldowns = new Dictionary<string, int>(StringComparer.Ordinal);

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
        /// <summary>Đang được che chắn (Phòng thủ / Tường sừng) tới lượt kế tiếp của chính rồng này.</summary>
        public bool Protected { get; internal set; }

        /// <summary>Số lượt của rồng này còn phải chờ trước khi dùng lại kỹ năng (0 = sẵn sàng).</summary>
        public int CooldownOf(string skillId) => _cooldowns.TryGetValue(skillId, out int n) ? n : 0;

        internal void SetCooldown(string skillId, int n) { if (n > 0) _cooldowns[skillId] = n; else _cooldowns.Remove(skillId); }

        internal void TickCooldowns(string except)
        {
            var keys = new List<string>(_cooldowns.Keys);
            foreach (string k in keys) if (k != except) SetCooldown(k, _cooldowns[k] - 1);
        }
    }

    /// <summary>Lựa chọn của một lượt. TargetSlot = ô đối thủ với kỹ năng một mục tiêu, -1 với kỹ năng khác.</summary>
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

    /// <summary>Kết quả trên một mục tiêu.</summary>
    public readonly struct BattleHit
    {
        public BattleHit(BattleSide side, int slot, int damage, int healed, int effectiveness, bool protectedHit, bool fainted)
        {
            Side = side; Slot = slot; Damage = damage; Healed = healed; Effectiveness = effectiveness; ProtectedHit = protectedHit; Fainted = fainted;
        }
        public BattleSide Side { get; }
        public int Slot { get; }
        public int Damage { get; }
        public int Healed { get; }
        /// <summary>-1 bị khắc, 0 trung tính, +1 khắc.</summary>
        public int Effectiveness { get; }
        public bool ProtectedHit { get; }
        /// <summary>Mục tiêu vừa hết sức bền ("mệt, rời sân").</summary>
        public bool Fainted { get; }
    }

    /// <summary>Một hành động đã diễn ra (để UI diễn hoạt và để test).</summary>
    public sealed class BattleLogEntry
    {
        internal BattleLogEntry(int round, BattleSide side, int slot, string skillId, IReadOnlyList<BattleHit> hits)
        {
            Round = round; ActorSide = side; ActorSlot = slot; SkillId = skillId; Hits = hits;
        }
        public int Round { get; }
        public BattleSide ActorSide { get; }
        public int ActorSlot { get; }
        public string SkillId { get; }
        public IReadOnlyList<BattleHit> Hits { get; }
    }

    /// <summary>
    /// Một trận theo lượt, tất định theo seed. Mỗi vòng, mọi rồng còn sức đi một lần theo Tốc giảm dần (bằng nhau: đội người chơi trước, rồi ô nhỏ trước).
    /// Session luôn dừng ở lượt của người chơi hoặc khi trận kết thúc: lượt đối thủ do AI chạy ngay trong constructor và sau mỗi <see cref="Submit"/>.
    /// Domain thuần: không thời gian thật, không Unity.
    /// </summary>
    public sealed class BattleSession
    {
        public const int MaxTeamSize = 3;
        public const int DefaultMaxRounds = 30;
        public const int VarianceMinPercent = 90, VarianceMaxPercent = 110;

        private readonly BattleUnit[] _player;
        private readonly BattleUnit[] _enemy;
        private readonly IRng _rng;
        private readonly List<BattleUnit> _order = new List<BattleUnit>();
        private int _orderIndex;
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
            foreach (BattleSkill s in u.Spec.Skills)
            {
                if (u.CooldownOf(s.Id) > 0) continue;
                if (s.Target == SkillTarget.OneEnemy)
                {
                    foreach (BattleUnit t in Opponents(u)) if (t.IsStanding) o.Add(new BattleChoice(s.Id, t.Slot));
                }
                else o.Add(new BattleChoice(s.Id));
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

        /// <summary>
        /// Sát thương dự kiến (không dao động) nếu <paramref name="actor"/> dùng <paramref name="skill"/> lên <paramref name="target"/>. Cho AI và UI xem trước.
        /// </summary>
        public static int ExpectedDamage(BattleUnit actor, BattleSkill skill, BattleUnit target) => Damage(actor, skill, target, 100);

        private static int Damage(BattleUnit actor, BattleSkill skill, BattleUnit target, int variancePercent)
        {
            if (skill.Effect != SkillEffect.Damage) return 0;
            long def = (long)target.Spec.Stats.Defense * (100 - skill.DefenseIgnorePercent) / 100;
            (int num, int den) = ElementChart.Multiplier(actor.Spec.ElementOf(skill), target.Spec.Elements);
            long v = (long)actor.Spec.Stats.Attack * skill.Power * num * variancePercent / ((100 + def) * den * 100);
            if (target.Protected) v = v * BattleSkills.ProtectedNum / BattleSkills.ProtectedDen;
            return (int)Math.Max(1, v);
        }

        private void Act(BattleUnit actor, BattleChoice c)
        {
            BattleSkills.TryGet(c.SkillId, out BattleSkill skill);
            var hits = new List<BattleHit>();
            switch (skill.Effect)
            {
                case SkillEffect.Damage:
                    foreach (BattleUnit t in Opponents(actor))
                    {
                        if (!t.IsStanding) continue;
                        if (skill.Target == SkillTarget.OneEnemy && t.Slot != c.TargetSlot) continue;
                        int variance = VarianceMinPercent + _rng.RandomInt(VarianceMaxPercent - VarianceMinPercent + 1);
                        int dmg = Math.Min(t.Stamina, Damage(actor, skill, t, variance));
                        bool wasProtected = t.Protected;
                        t.Stamina -= dmg;
                        hits.Add(new BattleHit(t.Side, t.Slot, dmg, 0, ElementChart.Effectiveness(actor.Spec.ElementOf(skill), t.Spec.Elements), wasProtected, !t.IsStanding));
                    }
                    break;
                case SkillEffect.Heal:
                {
                    int heal = Math.Min(actor.MaxStamina - actor.Stamina, (int)((long)actor.MaxStamina * skill.Power / 100));
                    actor.Stamina += heal;
                    hits.Add(new BattleHit(actor.Side, actor.Slot, 0, heal, 0, actor.Protected, false));
                    break;
                }
                case SkillEffect.Guard:
                    actor.Protected = true;
                    hits.Add(new BattleHit(actor.Side, actor.Slot, 0, 0, 0, true, false));
                    break;
                default: // TeamShield
                    foreach (BattleUnit a in Team(actor.Side))
                    {
                        if (!a.IsStanding) continue;
                        a.Protected = true;
                        hits.Add(new BattleHit(a.Side, a.Slot, 0, 0, 0, true, false));
                    }
                    break;
            }
            actor.TickCooldowns(skill.Id);
            actor.SetCooldown(skill.Id, skill.Cooldown);
            _log.Add(new BattleLogEntry(Round, actor.Side, actor.Slot, skill.Id, hits.AsReadOnly()));
            if (StandingCount(BattleSide.Enemy) == 0) Outcome = BattleOutcome.PlayerWon;
            else if (StandingCount(BattleSide.Player) == 0) Outcome = BattleOutcome.PlayerLost;
            if (!IsOver) NextActor();
        }

        private void StartRound()
        {
            if (Round >= MaxRounds) { Outcome = BattleOutcome.TimedOut; return; }
            Round++;
            _order.Clear();
            foreach (BattleUnit u in _player) if (u.IsStanding) _order.Add(u);
            foreach (BattleUnit u in _enemy) if (u.IsStanding) _order.Add(u);
            // Sắp xếp ổn định: Tốc giảm dần, rồi người chơi trước, rồi ô nhỏ trước.
            _order.Sort((a, b) =>
            {
                int c = b.Spec.Stats.Speed.CompareTo(a.Spec.Stats.Speed);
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

        /// <summary>Che chắn hết hạn khi chính rồng đó tới lượt.</summary>
        private void BeginTurn()
        {
            if (!IsOver) _order[_orderIndex].Protected = false;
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
