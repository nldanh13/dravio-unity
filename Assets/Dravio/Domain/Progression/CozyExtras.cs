using System;
using System.Collections.Generic;
using Dravio.Domain.Battle;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;

namespace Dravio.Domain.Progression
{
    /// <summary>
    /// Cozy extras 1 (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): rồng Ánh Sắc. Tung một lần lúc nở (lai tạo hoặc gói trứng),
    /// bằng băm tất định của (save, uid): không dùng RNG của lệnh nên không đổi kết quả golden của bản TS.
    /// </summary>
    public static class RadiantRules
    {
        /// <summary>Tỷ lệ phần nghìn: 3% mặc định.</summary>
        public const int BasePermille = 30;
        /// <summary>+2% khi có bố/mẹ Elder (Lv 20+) hoặc Bond ≥ 80.</summary>
        public const int CherishedParentPermille = 20;
        /// <summary>+2% khi có rồng dòng Sky_Astral đã mở nội tại Phước Lành Tinh Tú.</summary>
        public const int AstralBlessingPermille = 20;
        /// <summary>HARVEST × 110%. Không đổi HP/ATK/DEF/SPD.</summary>
        public const int HarvestPercent = 110;

        /// <summary>0..999, chỉ phụ thuộc save và uid.</summary>
        public static int RollValue(string saveId, string uid) => (int)(Rng.HashSeed("radiant", saveId ?? "", uid ?? "") % 1000u);

        public static bool Roll(string saveId, string uid, int permille) => RollValue(saveId, uid) < permille;

        static bool Cherished(GameState s, DragonState d) =>
            d.Bond >= DragonStatRules.BondBonusThreshold || (s.PlayerProgress?.DragonOf(d.Uid)?.Level ?? 1) >= DragonLevels.ElderLevel;

        static bool Blessing(GameState s, DragonState d) =>
            SpeciesCatalog.TryGet(d.SpeciesId, out DragonSpecies sp) && DragonStatRules.ProfileOf(sp).Id == DragonStatRules.SkyAstral.Id
            && (s.PlayerProgress?.DragonOf(d.Uid)?.Level ?? 1) >= DragonSkillCatalog.UnlockLevel(DragonSkillSlot.SanctuaryPassive);

        /// <summary>
        /// Tỷ lệ cho rồng <paramref name="hatchling"/>. Rồng lai xét bố mẹ; trứng gói không có bố mẹ nên
        /// chỉ nhận Phước Lành Tinh Tú từ một rồng Tinh Tú đang ở khu bảo tồn.
        /// </summary>
        public static int ChancePermille(GameState s, DragonState hatchling)
        {
            int p = BasePermille;
            var parents = new List<DragonState>();
            if (hatchling?.ParentIds != null)
                foreach (string id in hatchling.ParentIds) { DragonState x = id == null ? null : s.FindDragon(id); if (x != null) parents.Add(x); }
            bool cherished = false, blessed = false;
            foreach (DragonState x in parents) { cherished |= Cherished(s, x); blessed |= Blessing(s, x); }
            if (parents.Count == 0)
                foreach (DragonState x in s.Dragons)
                    if (x != hatchling && x.Location.Kind != LocationKind.Released && Blessing(s, x)) { blessed = true; break; }
            if (cherished) p += CherishedParentPermille;
            if (blessed) p += AstralBlessingPermille;
            return p;
        }

        internal static void OnHatched(GameState s, DragonState d, bool tutorial, List<DomainEvent> events)
        {
            if (d == null || tutorial || (d.Origin != DragonOrigin.Breed && d.Origin != DragonOrigin.Pack)) return;
            List<string> list = s.PlayerProgress.Radiant;
            int at = list.BinarySearch(d.Uid, StringComparer.Ordinal);
            if (at >= 0) return;
            int permille = ChancePermille(s, d);
            if (!Roll(s.SaveId, d.Uid, permille)) return;
            list.Insert(~at, d.Uid);
            events.Add(new RadiantDragonHatched(d.Uid, permille));
        }

        public static bool IsRadiant(GameState s, string uid) => s?.PlayerProgress != null && s.PlayerProgress.IsRadiant(uid);
    }

    /// <summary>Điều kiện mở một món trang trí.</summary>
    public enum IslandPropUnlock { Starter, PlayerLevel, Star, Research, OceanRealm, SkyRealm }

    public sealed class IslandPropDef
    {
        internal IslandPropDef(string id, string nameVi, string nameEn, string regionVi, string regionEn, bool aquatic, IslandPropUnlock unlock, string unlockId, int unlockValue, string hintVi, string hintEn)
        {
            Id = id; NameVi = nameVi; NameEn = nameEn; RegionVi = regionVi; RegionEn = regionEn; Aquatic = aquatic;
            Unlock = unlock; UnlockId = unlockId; UnlockValue = unlockValue; HintVi = hintVi; HintEn = hintEn;
        }
        public string Id { get; }
        public string NameVi { get; }
        public string NameEn { get; }
        /// <summary>Vùng gợi ý (chỉ để hiển thị).</summary>
        public string RegionVi { get; }
        public string RegionEn { get; }
        /// <summary>Đồ thủy sinh: được đặt trên mặt nước.</summary>
        public bool Aquatic { get; }
        public IslandPropUnlock Unlock { get; }
        public string UnlockId { get; }
        public int UnlockValue { get; }
        public string HintVi { get; }
        public string HintEn { get; }
    }

    /// <summary>8 món trang trí khởi đầu. Miễn phí, không cộng chỉ số; chỉ khóa theo tiến trình.</summary>
    public static class IslandPropCatalog
    {
        public static IReadOnlyList<IslandPropDef> All { get; } = Array.AsReadOnly(new[]
        {
            new IslandPropDef("DEC_StoneLantern", "Đèn lồng đá rêu", "Mossy stone lantern", "Đảo Chính", "Main isle", false, IslandPropUnlock.Starter, null, 0, "Có sẵn ở sạp vải chợ", "Market stall"),
            new IslandPropDef("DEC_WoodSignpost", "Biển gỗ chỉ đường", "Wooden signpost", "Mọi vùng", "Anywhere", false, IslandPropUnlock.Starter, null, 0, "Có sẵn ở sạp vải chợ", "Market stall"),
            new IslandPropDef("DEC_CozyBench", "Băng ghế gỗ", "Cozy wooden bench", "Đảo Chính / Đảo Gió", "Main / Wind isle", false, IslandPropUnlock.PlayerLevel, null, 3, "Mở ở cấp 3", "Opens at level 3"),
            new IslandPropDef("DEC_FlowerSwing", "Xích đu dây hoa", "Flower swing", "Đảo Chính", "Main isle", false, IslandPropUnlock.Star, "STAR_EGG_KEEPER", 1, "Thành tựu Người Gác Trứng ★", "Egg Keeper ★"),
            new IslandPropDef("DEC_DragonStatue", "Tượng rồng đá cổ", "Ancient dragon statue", "Đảo Chính / Phế Tích", "Main isle / Ruins", false, IslandPropUnlock.Star, "STAR_ISLAND_ARCHITECT", 2, "Thành tựu Kiến Trúc Sư Đảo ★★", "Island Architect ★★"),
            new IslandPropDef("DEC_SakuraBush", "Bụi hoa anh đào", "Mini sakura bush", "Đảo Chính", "Main isle", false, IslandPropUnlock.Research, "R_ANCIENT_STREAM", 0, "Nghiên cứu nhánh Đồng Cỏ", "Meadow research"),
            new IslandPropDef("DEC_AbyssLamp", "Cọc đèn pha lê", "Crystal abyss lamp", "Thủy Vực / Vực Sâu", "Aquatic / Abyss", true, IslandPropUnlock.OceanRealm, null, 0, "Mở vùng Thủy Vực", "Open the ocean realm"),
            new IslandPropDef("DEC_SkyWindChime", "Chuông gió cánh buồm", "Sail wind chime", "Đảo Gió / Tinh Tú", "Wind isle / Astral", false, IslandPropUnlock.SkyRealm, null, 0, "Mở vùng Trời", "Open the sky realm"),
        });

        public static bool TryGet(string id, out IslandPropDef def)
        {
            foreach (IslandPropDef d in All) if (d.Id == id) { def = d; return true; }
            def = null;
            return false;
        }

        static bool RealmOpen(GameState s, Realm realm)
        {
            foreach (var z in s.Zones) if (z != null && z.Realm == realm && z.Unlocked) return true;
            return false;
        }

        public static bool IsUnlocked(GameState s, IslandPropDef def)
        {
            switch (def.Unlock)
            {
                case IslandPropUnlock.Starter: return true;
                case IslandPropUnlock.PlayerLevel: return PlayerLevels.LevelOf(s) >= def.UnlockValue;
                case IslandPropUnlock.Star: return StarAchievements.StarsOf(s, def.UnlockId) >= def.UnlockValue;
                case IslandPropUnlock.Research: return s.PlayerProgress != null && s.PlayerProgress.ResearchDone.Contains(def.UnlockId);
                case IslandPropUnlock.OceanRealm: return RealmOpen(s, Realm.Ocean);
                default: return RealmOpen(s, Realm.Sky);
            }
        }
    }

    /// <summary>Đặt / gỡ đồ trang trí. Vị trí so với ô habitat, đường chính và mặt nước do lớp hiển thị kiểm (IslandPropPlacementPolicy).</summary>
    public static class IslandPropRules
    {
        /// <summary>Lưới 0,5 m.</summary>
        public const int GridMm = 500;
        public const int RotStep = 45;
        /// <summary>Giới hạn tọa độ |x|, |z| (m × 1000): rộng hơn toàn bộ diorama.</summary>
        public const int MaxAbsMm = 80000;
        public const int MaxAbsYMm = 40000;
        public const int MaxProps = 48;

        public static DomainErrorCode? CheckPlace(GameState s, IslandPropPlacement p)
        {
            if (!IslandPropCatalog.TryGet(p.PropId, out IslandPropDef def)) return DomainErrorCode.UnknownIslandProp;
            if (!IslandPropCatalog.IsUnlocked(s, def)) return DomainErrorCode.IslandPropLocked;
            if (p.XMm % GridMm != 0 || p.ZMm % GridMm != 0 || Math.Abs(p.XMm) > MaxAbsMm || Math.Abs(p.ZMm) > MaxAbsMm || Math.Abs(p.YMm) > MaxAbsYMm
                || p.RotY < 0 || p.RotY >= 360 || p.RotY % RotStep != 0) return DomainErrorCode.IslandPropBadPosition;
            List<IslandPropPlacement> list = s.PlayerProgress?.IslandProps;
            if (list != null)
            {
                if (list.Count >= MaxProps) return DomainErrorCode.IslandPropLimit;
                foreach (IslandPropPlacement o in list) if (o.XMm == p.XMm && o.ZMm == p.ZMm) return DomainErrorCode.IslandPropCellTaken;
            }
            return null;
        }

        internal static DomainErrorCode? Place(GameState s, IslandPropPlacement p, List<DomainEvent> events)
        {
            DomainErrorCode? err = CheckPlace(s, p);
            if (err != null) return err;
            if (s.PlayerProgress == null) s.PlayerProgress = new PlayerProgress();
            s.PlayerProgress.IslandProps.Add(p);
            events.Add(new IslandPropPlaced(p.PropId, p.XMm, p.YMm, p.ZMm, p.RotY, s.PlayerProgress.IslandProps.Count - 1));
            return null;
        }

        internal static DomainErrorCode? Remove(GameState s, int index, List<DomainEvent> events)
        {
            List<IslandPropPlacement> list = s.PlayerProgress?.IslandProps;
            if (list == null || index < 0 || index >= list.Count) return DomainErrorCode.IslandPropMissing;
            IslandPropPlacement p = list[index];
            list.RemoveAt(index);
            events.Add(new IslandPropRemoved(p.PropId, index));
            return null;
        }
    }

    /// <summary>Zen Mode: phiên tập trung 25 phút tặng giỏ +30 thức ăn (tối đa 8 giỏ mỗi ngày UTC). Thoát sớm không phạt.</summary>
    public static class FocusRules
    {
        public const long SessionMs = 25L * 60 * 1000;
        public const long BreakMs = 5L * 60 * 1000;
        public const long RewardFood = 30;
        public const int DailyRewardCap = 8;

        public static bool IsRunning(GameState s) => s?.PlayerProgress?.Focus?.StartedAtMs != null;

        /// <summary>Thời gian còn lại của phiên đang chạy (0 khi xong hoặc không có phiên).</summary>
        public static long RemainingMs(GameState s, long nowMs)
        {
            long? start = s?.PlayerProgress?.Focus?.StartedAtMs;
            return start == null ? 0 : Math.Max(0, start.Value + SessionMs - nowMs);
        }

        public static int RewardsLeftToday(GameState s, long nowMs)
        {
            FocusState f = s?.PlayerProgress?.Focus;
            if (f == null || f.Day != JsCompat.UtcDay(nowMs)) return DailyRewardCap;
            return Math.Max(0, DailyRewardCap - f.RewardedToday);
        }

        static FocusState Ensure(GameState s)
        {
            if (s.PlayerProgress == null) s.PlayerProgress = new PlayerProgress();
            return s.PlayerProgress.Focus ??= new FocusState();
        }

        internal static DomainErrorCode? Start(GameState s, long nowMs, List<DomainEvent> events)
        {
            FocusState f = Ensure(s);
            if (f.StartedAtMs != null) return DomainErrorCode.FocusRunning;
            f.StartedAtMs = nowMs;
            events.Add(new FocusSessionStarted(nowMs, nowMs + SessionMs));
            return null;
        }

        internal static DomainErrorCode? Cancel(GameState s, List<DomainEvent> events)
        {
            FocusState f = Ensure(s);
            if (f.StartedAtMs == null) return DomainErrorCode.FocusNotRunning;
            f.StartedAtMs = null;
            events.Add(new FocusSessionCancelled());
            return null;
        }

        public static DomainErrorCode? CheckClaim(GameState s, long nowMs)
        {
            long? start = s?.PlayerProgress?.Focus?.StartedAtMs;
            if (start == null) return DomainErrorCode.FocusNotRunning;
            if (nowMs - start.Value < SessionMs) return DomainErrorCode.FocusNotFinished;
            return null;
        }

        internal static DomainErrorCode? Claim(GameState s, long nowMs, List<DomainEvent> events)
        {
            DomainErrorCode? err = CheckClaim(s, nowMs);
            if (err != null) return err;
            FocusState f = Ensure(s);
            string day = JsCompat.UtcDay(nowMs);
            if (f.Day != day) { f.Day = day; f.RewardedToday = 0; }
            long food = f.RewardedToday < DailyRewardCap ? RewardFood : 0;
            if (food > 0) { f.RewardedToday++; s.PlayerProgress.Food = checked(s.PlayerProgress.Food + food); }
            f.StartedAtMs = null;
            f.Completed++;
            events.Add(new FocusSessionCompleted(food, s.PlayerProgress.Food, f.Completed));
            return null;
        }
    }

    /// <summary>Cloud-veil gates (SanctuaryStageEvaluator.GateId): cleared once, remembered in the save.</summary>
    public static class VeilGateRules
    {
        public const int MaxGates = 32;

        public static bool IsGateId(string id) => id != null && id.StartsWith("gate_", StringComparison.Ordinal) && id.Length <= 64;

        public static bool IsCleared(GameState s, string gateId) =>
            s?.PlayerProgress != null && s.PlayerProgress.ClearedVeils.BinarySearch(gateId ?? "", StringComparer.Ordinal) >= 0;

        internal static DomainErrorCode? Clear(GameState s, string gateId, List<DomainEvent> events)
        {
            if (!IsGateId(gateId)) return DomainErrorCode.InvalidCommand;
            if (s.PlayerProgress == null) s.PlayerProgress = new PlayerProgress();
            var list = s.PlayerProgress.ClearedVeils;
            int at = list.BinarySearch(gateId, StringComparer.Ordinal);
            if (at >= 0) return DomainErrorCode.VeilGateCleared;
            if (list.Count >= MaxGates) return DomainErrorCode.InvalidCommand;
            list.Insert(~at, gateId);
            events.Add(new VeilGateCleared(gateId));
            return null;
        }
    }
}
