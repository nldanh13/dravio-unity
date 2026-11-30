using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;

namespace Dravio.Domain.Battle
{
    /// <summary>Đọc / dọn dữ liệu kỹ năng theo rồng trong <see cref="GameState.DragonSkills"/>.</summary>
    public static class DragonSkillProgress
    {
        /// <summary>Dữ liệu kỹ năng của rồng; null = mặc định (bậc 1, không thừa kế).</summary>
        public static DragonSkillState Of(GameState s, string uid) =>
            s.DragonSkills != null && uid != null && s.DragonSkills.TryGetValue(uid, out DragonSkillState st) ? st : null;

        /// <summary>Bốn ô của một rồng trong kho ở cấp hiện tại (ô chưa mở là null). Cho Hộ chiếu Rồng.</summary>
        public static DragonSkillInstance?[] LoadoutOf(GameState s, DragonState d) =>
            DragonSkillCatalog.Loadout(SpeciesCatalog.Get(d.SpeciesId), BattleLevels.LevelOf(s, d), Of(s, d.Uid));

        /// <summary>Chỉ giữ mục của rồng còn trong kho và khác mặc định.</summary>
        internal static void Prune(GameState s)
        {
            if (s.DragonSkills == null || s.DragonSkills.Count == 0) return;
            var drop = new List<string>();
            foreach (var kv in s.DragonSkills)
                if (s.FindDragon(kv.Key) == null || kv.Value == null || kv.Value.IsDefault) drop.Add(kv.Key);
            foreach (string k in drop) s.DragonSkills.Remove(k);
        }

        /// <summary>Lỗi kiểm tra (rỗng = hợp lệ).</summary>
        internal static void Validate(GameState s, List<string> errors)
        {
            if (s.DragonSkills == null) { errors.Add("dragonSkills: not an object"); return; }
            foreach (var kv in s.DragonSkills)
            {
                DragonState d = s.FindDragon(kv.Key);
                DragonSkillState st = kv.Value;
                if (d == null || st == null || st.Ranks == null || st.Ranks.Length != 4) { errors.Add("dragonSkills: invalid"); return; }
                foreach (int r in st.Ranks)
                    if (r < DragonSkillCatalog.MinRank || r > DragonSkillCatalog.MaxRank) { errors.Add("dragonSkills.ranks: invalid"); return; }
                if (st.InheritedElemental != null)
                {
                    if (!DragonSkillCatalog.TryGet(st.InheritedElemental, out DragonSkillDefinition def) || def.Slot != DragonSkillSlot.Elemental ||
                        def == DragonSkillCatalog.NativeSkill(SpeciesCatalog.Get(d.SpeciesId), DragonSkillSlot.Elemental))
                    { errors.Add("dragonSkills.inheritedElemental: invalid"); return; }
                }
            }
        }
    }

    /// <summary>
    /// Thừa kế Ô 2 khi lai (spec §4.2): bố mẹ khác loài; rồng con giữ Ô 1, 3, 4 của loài mình và có 35 % (50 % nếu bố hoặc mẹ là Elder
    /// hoặc gắn bó ≥ 80) nhận kỹ năng Ô 2 của bố hoặc mẹ khác hệ với Ô 2 gốc của nó. RNG riêng <c>hashSeed("skill-inherit", eggId)</c>:
    /// tất định theo trứng, không chạm luồng RNG lai tạo cũ (genotype, đột biến, loài giữ nguyên).
    /// </summary>
    public static class SkillInheritance
    {
        public const int BaseChancePercent = 35;
        public const int BoostedChancePercent = 50;
        public const int BoostBond = 80;

        /// <summary>Kỹ năng Ô 2 mà một rồng truyền lại: kỹ năng đã thừa kế nếu có, không thì kỹ năng gốc.</summary>
        public static DragonSkillDefinition ElementalOf(GameState s, DragonState d)
        {
            DragonSkillState st = DragonSkillProgress.Of(s, d.Uid);
            if (st?.InheritedElemental != null && DragonSkillCatalog.TryGet(st.InheritedElemental, out DragonSkillDefinition inh)) return inh;
            return DragonSkillCatalog.NativeSkill(SpeciesCatalog.Get(d.SpeciesId), DragonSkillSlot.Elemental);
        }

        public static int ChancePercent(GameState s, IReadOnlyList<DragonState> parents)
        {
            foreach (DragonState p in parents)
                if (p.Bond >= BoostBond || BattleLevels.LevelOf(s, p) >= DragonSkillCatalog.ElderLevel) return BoostedChancePercent;
            return BaseChancePercent;
        }

        /// <summary>Kết quả tung cho rồng con loài <paramref name="childSpeciesId"/> từ trứng <paramref name="eggId"/>; null = không thừa kế.</summary>
        public static (DragonSkillDefinition skill, string fromParent)? Roll(GameState s, string eggId, string childSpeciesId, IReadOnlyList<string> parentIds)
        {
            var parents = new List<DragonState>();
            foreach (string id in parentIds) { DragonState p = s.FindDragon(id); if (p != null) parents.Add(p); }
            if (parents.Count < 2 || parents[0].SpeciesId == parents[1].SpeciesId) return null;
            DragonSkillDefinition native = DragonSkillCatalog.NativeSkill(SpeciesCatalog.Get(childSpeciesId), DragonSkillSlot.Elemental);
            var candidates = new List<(DragonSkillDefinition, string)>();
            foreach (DragonState p in parents)
            {
                DragonSkillDefinition e = ElementalOf(s, p);
                if (e.Element == native.Element) continue;
                bool dup = false;
                foreach (var c in candidates) if (c.Item1 == e) dup = true;
                if (!dup) candidates.Add((e, p.Uid));
            }
            // Celestial offspring already have three native combat elements. Parents may
            // transmit an elemental skill of a biological affinity missing from the child,
            // even when their usual elemental slot is Astral. One existing roll, not a new
            // independent chance; other species retain the original inheritance pool.
            var childNative=BattleElements.Of(SpeciesCatalog.Get(childSpeciesId));
            if(childNative.Count==3)
            {
                var nativeSet=new HashSet<ElementType>(childNative);
                foreach(var parent in parents)
                    foreach(var element in SpeciesCatalog.Get(parent.SpeciesId).Elements)
                    {
                        if(nativeSet.Contains(element))continue;
                        var skill=DragonSkillCatalog.Of(element,DragonSkillSlot.Elemental);
                        bool duplicate=false;
                        foreach(var candidate in candidates)if(candidate.Item1==skill){duplicate=true;break;}
                        if(!duplicate)candidates.Add((skill,parent.Uid));
                    }
            }
            if (candidates.Count == 0) return null;
            IRng rng = Rng.Create(Rng.HashSeed("skill-inherit", eggId));
            if (rng.RandomInt(100) >= ChancePercent(s, parents)) return null;
            return rng.PickUniform(candidates);
        }

        /// <summary>Gọi khi rồng con nở từ tổ (trước khi xóa trứng). Ghi dữ liệu kỹ năng và event nếu thừa kế.</summary>
        internal static void OnHatched(GameState s, BreedingEgg egg, DragonState child, List<DomainEvent> events)
        {
            var r = Roll(s, egg.Id, child.SpeciesId, egg.ParentIds);
            if (r == null) return;
            if (s.DragonSkills == null) s.DragonSkills = new SortedDictionary<string, DragonSkillState>(StringComparer.Ordinal);
            s.DragonSkills[child.Uid] = new DragonSkillState { InheritedElemental = r.Value.skill.SkillId };
            events.Add(new ElementalSkillInherited(child.Uid, r.Value.skill.SkillId, r.Value.fromParent));
        }
    }
}
