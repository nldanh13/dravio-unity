using System;
using System.Collections.Generic;

namespace Dravio.Audio
{
    public enum SfxGroup { Dragon, Island, Combat, Ui }

    public sealed class SfxSpec
    {
        public readonly string Id;
        public readonly SfxGroup Group;
        public readonly AudioBus Bus;
        /// <summary>Short variant files wanted for sounds the player triggers again and again (spec §2.2: 3–4).</summary>
        public readonly int Variants;
        /// <summary>Big moment: also ducks the music (spec §1.1).</summary>
        public readonly bool Ducks;
        /// <summary>Pitch rises along a quick chain (harvest pops).</summary>
        public readonly bool ChainPitch;
        public readonly string WhenVi, ToneVi;
        public SfxSpec(string id, SfxGroup g, int variants, bool ducks, bool chain, string when, string tone)
        {
            Id = id; Group = g; Variants = variants; Ducks = ducks; ChainPitch = chain; WhenVi = when; ToneVi = tone;
            Bus = g == SfxGroup.Dragon ? AudioBus.SfxDragons : g == SfxGroup.Ui ? AudioBus.SfxUi : AudioBus.SfxGameplay;
        }
        public string VariantClipName(int i) => Variants <= 1 ? Id : Id + "_" + (char)('A' + i);
    }

    /// <summary>The 24 core SFX of spec §2.2, in the spec's order. Ids are the file names of the clips.</summary>
    public static class SanctuarySfxCatalog
    {
        public const float PitchMin = .94f, PitchMax = 1.06f;
        public const float CooldownSeconds = .08f;

        public const string EggWiggle = "SFX_Egg_Wiggle", EggHatch = "SFX_Egg_Hatch", PetPurr = "SFX_Dragon_PetPurr",
            Eat = "SFX_Dragon_Eat", DragonLevelUp = "SFX_Dragon_LevelUp", EmberPuff = "SFX_Dragon_EmberPuff",
            Splash = "SFX_Dragon_Splash", Greet = "SFX_Dragon_Greet",
            PlotSelect = "SFX_Plot_Select", HabitatBuild = "SFX_Habitat_Build", HabitatUpgrade = "SFX_Habitat_Upgrade",
            HarvestPop = "SFX_Harvest_Pop", VeilDissolve = "SFX_Veil_Dissolve", SunGateAwaken = "SFX_SunGate_Awaken",
            SkillBasic = "SFX_Skill_Basic", SkillShield = "SFX_Skill_Shield", SkillHeal = "SFX_Skill_Heal", SkillAstral = "SFX_Skill_Astral",
            UiWoodClick = "SFX_UI_WoodClick", UiPageFlip = "SFX_UI_PageFlip", UiModalOpen = "SFX_UI_ModalOpen",
            UiQuestClaim = "SFX_UI_QuestClaim", UiPlayerLevelUp = "SFX_UI_PlayerLevelUp", UiLockedTap = "SFX_UI_LockedTap";

        public static readonly SfxSpec[] All =
        {
            new SfxSpec(EggWiggle, SfxGroup.Dragon, 3, false, false, "Trứng rung trong tổ", "Tiếng gõ vỏ gốm rỗng ấm, ngắn"),
            new SfxSpec(EggHatch, SfxGroup.Dragon, 1, true, false, "Trứng nứt nở rồng", "Vỏ nứt giòn + hợp âm chuông vui tươi"),
            new SfxSpec(PetPurr, SfxGroup.Dragon, 4, false, false, "Vuốt ve rồng", "Tiếng gừ ấm dễ thương kiểu rồng con"),
            new SfxSpec(Eat, SfxGroup.Dragon, 4, false, false, "Cho rồng ăn (0/4..3/4)", "Nhai giòn nhẹ + tiếng nuốt vui tai"),
            new SfxSpec(DragonLevelUp, SfxGroup.Dragon, 1, true, false, "Đủ 4/4 lên cấp", "Chuỗi harp đi lên + lấp lánh"),
            new SfxSpec(EmberPuff, SfxGroup.Dragon, 3, false, false, "Emberling phun tia lửa", "Tiếng phụt lửa nhỏ ấm, không gắt"),
            new SfxSpec(Splash, SfxGroup.Dragon, 3, false, false, "Rồng nước nhảy/bơi", "Tiếng tõm nước trong và bọt nhỏ"),
            new SfxSpec(Greet, SfxGroup.Dragon, 3, false, false, "Hai rồng chào nhau", "Hai tiếng kêu nhỏ đối đáp cao–thấp"),
            new SfxSpec(PlotSelect, SfxGroup.Island, 3, false, false, "Chạm HabitatPlot", "Tiếng gõ gỗ rỗng êm"),
            new SfxSpec(HabitatBuild, SfxGroup.Island, 1, false, false, "Xác nhận xây Habitat", "Bụp đặt nền chắc + lá xào xạc"),
            new SfxSpec(HabitatUpgrade, SfxGroup.Island, 1, false, false, "Nâng cấp Tier 2/3", "Búa gỗ nhịp nhàng + hợp âm hoàn thành"),
            new SfxSpec(HarvestPop, SfxGroup.Island, 4, false, true, "Thu hoạch tài nguyên", "Pop giòn, pitch tăng dần theo chuỗi"),
            new SfxSpec(VeilDissolve, SfxGroup.Island, 1, true, false, "Bấm Vén mây mở vùng", "Gió thổi mượt + hợp âm đàn hạc mở rộng"),
            new SfxSpec(SunGateAwaken, SfxGroup.Island, 1, true, false, "Kích hoạt Cổng Mặt Trời", "Đá cổ ngân vang + chuông vàng"),
            new SfxSpec(SkillBasic, SfxGroup.Combat, 4, false, false, "Đòn đánh Ô 1", "Vút gió/va chạm nhẹ, rõ nhịp"),
            new SfxSpec(SkillShield, SfxGroup.Combat, 1, false, false, "Khiên Pha Lê (Water_Abyss)", "Pha lê kết tinh ngân trong"),
            new SfxSpec(SkillHeal, SfxGroup.Combat, 1, false, false, "Làn Gió Dịu (Azure_Baby)", "Chuông gió dịu + hơi thở gió ấm"),
            new SfxSpec(SkillAstral, SfxGroup.Combat, 1, false, false, "Mưa Sao Trời (Sky_Astral)", "Chuỗi sao băng rơi lấp lánh"),
            new SfxSpec(UiWoodClick, SfxGroup.Ui, 4, false, false, "Bấm nút gỗ/ngọc", "Click gỗ mềm, tròn tiếng"),
            new SfxSpec(UiPageFlip, SfxGroup.Ui, 3, false, false, "Lật Hộ chiếu & Biên niên sử", "Lật trang giấy da"),
            new SfxSpec(UiModalOpen, SfxGroup.Ui, 1, false, false, "Mở Nhà kính / Tổ trứng", "Trượt nhẹ + mở khóa gỗ"),
            new SfxSpec(UiQuestClaim, SfxGroup.Ui, 3, false, false, "Nhận thưởng ★/★★/★★★", "Đồng xu/tinh chất rơi + nốt sáng"),
            new SfxSpec(UiPlayerLevelUp, SfxGroup.Ui, 1, true, false, "Người chơi lên cấp", "Fanfare 2 giây ấm áp"),
            new SfxSpec(UiLockedTap, SfxGroup.Ui, 3, false, false, "Chạm ô/vùng chưa đủ điều kiện", "Gỗ trầm nhẹ, không còi báo lỗi"),
        };

        static Dictionary<string, SfxSpec> byId;
        public static SfxSpec Find(string id)
        {
            if (id == null) return null;
            if (byId == null)
            {
                var d = new Dictionary<string, SfxSpec>(StringComparer.Ordinal);
                foreach (var s in All) d[s.Id] = s;
                byId = d;
            }
            return byId.TryGetValue(id, out var r) ? r : null;
        }
    }

    /// <summary>
    /// Spec §2.2 anti-fatigue rules for one-shots: 0.08 s cooldown per id, never the same variant twice in a row,
    /// random pitch in [0.94, 1.06]; harvest pops climb in pitch while the chain keeps going.
    /// </summary>
    public sealed class SfxVariationPicker
    {
        public const float ChainWindowSeconds = .6f;
        public const float ChainStep = .03f;
        public const int ChainMaxSteps = 6;
        readonly Random rng;
        readonly Dictionary<string, double> last = new Dictionary<string, double>(StringComparer.Ordinal);
        readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, int> chain = new Dictionary<string, int>(StringComparer.Ordinal);
        public SfxVariationPicker(int seed = 2402) { rng = new Random(seed); }

        public bool TryPick(SfxSpec spec, int variantsAvailable, double now, out int variant, out float pitch)
        {
            variant = 0; pitch = 1f;
            if (spec == null || variantsAvailable <= 0 || double.IsNaN(now)) return false;
            bool seen = last.TryGetValue(spec.Id, out double prev);
            if (seen && now >= prev && now - prev < SanctuarySfxCatalog.CooldownSeconds) return false;
            int steps = 0;
            if (spec.ChainPitch)
            {
                steps = seen && now - prev <= ChainWindowSeconds && chain.TryGetValue(spec.Id, out int c) ? Math.Min(ChainMaxSteps, c + 1) : 0;
                chain[spec.Id] = steps;
            }
            last[spec.Id] = now;
            if (variantsAvailable == 1) variant = 0;
            else
            {
                int before = lastVariant.TryGetValue(spec.Id, out int lv) ? lv : -1;
                variant = rng.Next(variantsAvailable - (before >= 0 ? 1 : 0));
                if (before >= 0 && variant >= before) variant++;
            }
            lastVariant[spec.Id] = variant;
            float spread = SanctuarySfxCatalog.PitchMax - SanctuarySfxCatalog.PitchMin;
            pitch = SanctuarySfxCatalog.PitchMin + (float)rng.NextDouble() * spread;
            if (spec.ChainPitch) pitch = Math.Min(1.25f, pitch + steps * ChainStep);
            return true;
        }
    }
}
