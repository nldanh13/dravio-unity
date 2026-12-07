using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;

namespace Dravio.Domain.Battle
{
    public enum BattleSide { Player, Enemy }
    public enum BattleRow { Frontline, Backline }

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
            SpeciesId = speciesId; Uid = uid; Stats = stats; Elements = BattleElements.Of(sp); Affinities=BattleElements.Affinities(sp,skills); Level = level;
            var active = new List<DragonSkillInstance>();
            foreach (DragonSkillInstance? s in DragonSkillCatalog.Loadout(sp, level, skills))
                if (s.HasValue && s.Value.Definition.IsActive) active.Add(s.Value);
            if (active.Count == 0) throw new DomainInvariantException("battle unit without an active skill");
            Skills = active.AsReadOnly();
        }

        private BattleUnitSpec(BattleUnitSpec original,IReadOnlyList<DragonSkillInstance> skills)
        {
            SpeciesId=original.SpeciesId;Uid=original.Uid;Stats=original.Stats;Elements=original.Elements;
            Affinities=original.Affinities;Level=original.Level;Skills=skills;
        }

        internal BattleUnitSpec WithAffinityAttacks()
        {
            if(Level<DragonSkillCatalog.UnlockLevel(DragonSkillSlot.Elemental))return this;
            var expanded=new List<DragonSkillInstance>(Skills);
            foreach(var element in Affinities)
            {
                var basic=DragonSkillCatalog.Of(element,DragonSkillSlot.Basic);
                if(!TryGetSkill(basic.SkillId,out _))expanded.Add(new DragonSkillInstance(basic,DragonSkillCatalog.MinRank,false));
            }
            return expanded.Count==Skills.Count?this:new BattleUnitSpec(this,expanded.AsReadOnly());
        }

        public string SpeciesId { get; }
        public string Uid { get; }
        public BattleStats Stats { get; }
        public IReadOnlyList<ElementType> Elements { get; }
        public IReadOnlyList<ElementType> Affinities {get;}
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
        internal int SourceSlot {get;set;}=-1;
        internal BattleSide SourceSide {get;set;}
        internal ElementType SourceElement {get;set;}
    }

    /// <summary>Trạng thái một rồng trong trận. Chỉ session đổi được.</summary>
    public sealed class BattleUnit
    {
        private readonly Dictionary<string, int> _cooldowns = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<ActiveStatus> _statuses = new List<ActiveStatus>();

        internal BattleUnit(BattleSide side, int slot, BattleUnitSpec spec)
        {
            Side = side; Slot = slot; Spec = spec; Stamina = spec.Stats.Stamina; Row=slot==0?BattleRow.Frontline:BattleRow.Backline;
        }

        public BattleSide Side { get; }
        public int Slot { get; }
        public BattleUnitSpec Spec { get; }
        public BattleRow Row {get;internal set;}
        public bool Tactical {get;internal set;}
        public bool Broken {get;internal set;}
        public BattleChoice? Charging {get;internal set;}
        public IReadOnlyList<ElementType> Weaknesses {get;internal set;}=Array.Empty<ElementType>();
        internal readonly HashSet<ElementType> BreakHits=new HashSet<ElementType>();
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
        public int Attack
        {
            get
            {
                int attack=Has(StatusEffectType.EmberFocus)?Spec.Stats.Attack*(100+StatusRules.EmberFocusAttackPercent)/100:Spec.Stats.Attack;
                return Has(StatusEffectType.SteamWeakness)?attack*80/100:attack;
            }
        }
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
        public string Combo {get;internal set;}
        public bool BrokeCharge {get;internal set;}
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

        public static bool IsDebuff(StatusEffectType t) => t == StatusEffectType.WarmBurn || t == StatusEffectType.Undertow || t==StatusEffectType.SteamWeakness;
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

        public BattleSession(IReadOnlyList<BattleUnitSpec> player, IReadOnlyList<BattleUnitSpec> enemy, uint seed, BattleAiLevel enemyAi, int maxRounds = DefaultMaxRounds, bool tactical=false, bool boss=false, bool multiElement=false)
        {
            if (player == null || player.Count < 1 || player.Count > MaxTeamSize) throw new ArgumentException("player team must have 1.." + MaxTeamSize + " dragons", nameof(player));
            if (enemy == null || enemy.Count < 1 || enemy.Count > MaxTeamSize) throw new ArgumentException("enemy team must have 1.." + MaxTeamSize + " dragons", nameof(enemy));
            if (maxRounds < 1) throw new ArgumentOutOfRangeException(nameof(maxRounds));
            MultiElement=multiElement;
            _player = Build(BattleSide.Player, player,multiElement);
            _enemy = Build(BattleSide.Enemy, enemy,multiElement);
            _rng = Rng.Create(seed);
            Seed = seed; EnemyAi = enemyAi; MaxRounds = maxRounds; Tactical=tactical; Boss=boss&&tactical;
            foreach(var u in _player)u.Tactical=tactical;
            foreach(var u in _enemy)u.Tactical=tactical;
            StartRound();
            AdvanceEnemies();
        }

        private static BattleUnit[] Build(BattleSide side, IReadOnlyList<BattleUnitSpec> specs,bool multiElement)
        {
            var a = new BattleUnit[specs.Count];
            for (int i = 0; i < a.Length; i++)
            {
                var spec=specs[i]??throw new ArgumentNullException(nameof(specs));
                a[i]=new BattleUnit(side,i,multiElement?spec.WithAffinityAttacks():spec);
            }
            return a;
        }

        public bool Tactical {get;}
        public bool Boss {get;}
        public bool MultiElement {get;}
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
            return TacticalDamage(target,(int)Math.Max(1, raw * 100 / (100 + def)));
        }

        public static int TacticalDamage(BattleUnit target,int damage)
        {
            if(damage<=0||!target.Tactical)return damage;
            long value=damage;
            if(target.Broken)value=value*135/100;
            if(target.Row==BattleRow.Frontline)value=value*85/100;
            return (int)Math.Max(1,value);
        }

        // Keep replay target slots stable; row promotion is a separate presentation/combat role.
        private void Promote(BattleSide side)
        {
            if(!Tactical)return;
            BattleUnit best=null;
            foreach(var u in Team(side))
            {
                if(u.IsStanding&&u.Row==BattleRow.Frontline)return;
                if(u.IsStanding&&(best==null||u.Stamina>best.Stamina))best=u;
            }
            if(best==null)return;
            foreach(var u in Team(side))u.Row=BattleRow.Backline;
            best.Row=BattleRow.Frontline;
            _log.Add(new BattleLogEntry(Round,side,best.Slot,"promote",false,Array.Empty<BattleHit>()));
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

        private void ApplyStatus(BattleUnit target, StatusEffectType type, BattleUnit caster, BattleHit hit, ElementType? element=null)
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
            var applied=target.Find(type);
            if(applied!=null&&element.HasValue){applied.SourceSlot=caster.Slot;applied.SourceSide=caster.Side;applied.SourceElement=element.Value;}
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

        private static bool FromAlly(ActiveStatus status,BattleUnit actor,ElementType element)
            =>status!=null&&status.SourceSide==actor.Side&&status.SourceSlot>=0&&status.SourceSlot!=actor.Slot&&status.SourceElement==element;

        private void RegisterBreak(BattleUnit target,ElementType element,BattleHit hit,int previousDamage)
        {
            if(!Boss||!target.Charging.HasValue||!target.IsStanding||hit.Damage<=previousDamage)return;
            bool weak=false;foreach(var e in target.Weaknesses)if(e==element){weak=true;break;}
            if(!weak)return;
            target.BreakHits.Add(element);
            if(target.BreakHits.Count<2)return;
            target.Charging=null;target.Broken=true;target.BreakHits.Clear();hit.BrokeCharge=true;
        }

        private void Act(BattleUnit actor, BattleChoice c)
        {
            actor.Spec.TryGetSkill(c.SkillId, out DragonSkillInstance skill);
            DragonSkillDefinition d = skill.Definition;
            var map = new Dictionary<BattleUnit, BattleHit>();
            var hits = new List<BattleHit>();
            var spread=new List<ActiveStatus>();

            if (d.PowerPercent > 0)
            {
                foreach (BattleUnit t in Opponents(actor))
                {
                    if (!t.IsStanding) continue;
                    if (d.TargetMode == SkillTargetMode.SingleEnemy && t.Slot != c.TargetSlot) continue;
                    int variance = d.Varies ? VarianceMinPercent + _rng.RandomInt(VarianceMaxPercent - VarianceMinPercent + 1) : 100;
                    BattleHit h = HitFor(map, hits, t);
                    h.Effectiveness = ElementChart.Effectiveness(d.Element, t.Spec.Elements);
                    var burn=t.Find(StatusEffectType.WarmBurn);
                    var tide=t.Find(StatusEffectType.Undertow);
                    bool firestorm=Tactical&&d.Slot!=DragonSkillSlot.Basic&&d.Element==ElementType.Sky&&FromAlly(burn,actor,ElementType.Fire);
                    bool steam=Tactical&&d.Slot!=DragonSkillSlot.Basic&&d.Element==ElementType.Fire&&FromAlly(tide,actor,ElementType.Water);
                    int before=h.Damage;
                    DealDamage(t, Damage(actor, skill, t, variance), h);
                    if(h.Damage>before||h.Absorbed>0)
                    {
                        if(firestorm)
                        {
                            h.Combo="firestorm";spread.Add(burn);
                            if(t.IsStanding)DealDamage(t,TacticalDamage(t,Math.Max(1,actor.Attack*25/100)),h);
                        }
                        else if(steam)
                        {
                            h.Combo="steam";t.MutableStatuses.Remove(tide);
                            if(t.IsStanding)
                            {
                                DealDamage(t,TacticalDamage(t,Math.Max(1,actor.Attack*20/100)),h);
                                if(t.IsStanding)
                                {
                                    var old=t.Find(StatusEffectType.SteamWeakness);if(old!=null)t.MutableStatuses.Remove(old);
                                    t.MutableStatuses.Add(new ActiveStatus(StatusEffectType.SteamWeakness,1,0,1){Sequence=++_statusSeq});
                                }
                            }
                        }
                    }
                    RegisterBreak(t,d.Element,h,before);
                    if (d.EnemyStatus.HasValue) ApplyStatus(t, d.EnemyStatus.Value, actor, h,d.Element);
                }
            }
            // Apply spread after every primary target is resolved; cannot chain within the same action.
            if(spread.Count>0)
            {
                var source=spread[0];foreach(var b in spread)if(b.Value>source.Value)source=b;
                foreach(var t in Opponents(actor))
                {
                    if(!t.IsStanding||(map.TryGetValue(t,out var own)&&own.Combo=="firestorm"))continue;
                    var burn=t.Find(StatusEffectType.WarmBurn);
                    if(burn==null){burn=new ActiveStatus(StatusEffectType.WarmBurn,StatusRules.DefaultDuration,source.Value,1);t.MutableStatuses.Add(burn);}
                    else{burn.Stacks=Math.Min(StatusRules.WarmBurnMaxStacks,burn.Stacks+1);burn.Value=Math.Max(burn.Value,source.Value);burn.Remaining=StatusRules.DefaultDuration;}
                    burn.SourceSide=source.SourceSide;burn.SourceSlot=source.SourceSlot;burn.SourceElement=source.SourceElement;burn.Sequence=++_statusSeq;
                    HitFor(map,hits,t).StatusApplied=StatusEffectType.WarmBurn;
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
            Promote(BattleSide.Player);Promote(BattleSide.Enemy);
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
            Promote(u.Side);
            if (CheckOutcome()) return;
            NextActor();
        }

        private void AdvanceEnemies()
        {
            while (!IsOver && Active.Side == BattleSide.Enemy)
            {
                var actor=Active;
                if(Boss&&actor.Broken)
                {
                    actor.Broken=false;actor.Weaknesses=Array.Empty<ElementType>();actor.TickCooldowns(null);
                    _log.Add(new BattleLogEntry(Round,actor.Side,actor.Slot,"break_skip",false,Array.Empty<BattleHit>()));
                    EndTurn(actor);continue;
                }
                if(Boss&&actor.Charging.HasValue)
                {
                    var choice=actor.Charging.Value;actor.Charging=null;actor.Weaknesses=Array.Empty<ElementType>();actor.BreakHits.Clear();
                    if(!IsLegal(choice))foreach(var legal in LegalChoices(actor))if(legal.SkillId==choice.SkillId){choice=legal;break;}
                    if(IsLegal(choice)){Act(actor,choice);continue;}
                }
                var picked=BattleAi.Choose(this,actor,EnemyAi,_rng);
                if(Boss&&actor.Spec.TryGetSkill(picked.SkillId,out var skill)&&
                   (skill.Definition.Slot==DragonSkillSlot.Signature||(skill.Definition.PowerPercent>0&&skill.Definition.TargetMode==SkillTargetMode.AllEnemies)))
                {
                    actor.Charging=picked;actor.BreakHits.Clear();
                    actor.Weaknesses=BreakWeaknesses(actor.Spec.Elements[0]);
                    actor.TickCooldowns(null);
                    _log.Add(new BattleLogEntry(Round,actor.Side,actor.Slot,"charge",false,Array.Empty<BattleHit>()));
                    EndTurn(actor);continue;
                }
                Act(actor,picked);
            }
        }

        public static IReadOnlyList<ElementType> BreakWeaknesses(ElementType primary)
        {
            var list=new List<ElementType>();
            foreach(ElementType e in new[]{ElementType.Fire,ElementType.Nature,ElementType.Water,ElementType.Sky,ElementType.Astral})
                if(ElementChart.IsStrong(e,primary))list.Add(e);
            if(list.Count<2&&!list.Contains(ElementType.Astral))list.Add(ElementType.Astral);
            // Astral has no ordinary elemental counter; deterministic Water is second fallback.
            if(list.Count<2)list.Add(ElementType.Water);
            return list.GetRange(0,2).AsReadOnly();
        }

        /// <summary>
        /// Phát lại một trận từ đầu với cùng đội, seed, AI và chuỗi lựa chọn của người chơi. Trả null và <paramref name="error"/> nếu chuỗi lựa chọn
        /// không hợp lệ, thiếu (trận chưa xong) hoặc thừa.
        /// </summary>
        public static BattleSession Replay(IReadOnlyList<BattleUnitSpec> player, IReadOnlyList<BattleUnitSpec> enemy, uint seed, BattleAiLevel enemyAi,
            IReadOnlyList<BattleChoice> choices, out string error, int maxRounds = DefaultMaxRounds, bool tactical=false, bool boss=false,bool multiElement=false)
        {
            error = null;
            var s = new BattleSession(player, enemy, seed, enemyAi, maxRounds,tactical,boss,multiElement);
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
