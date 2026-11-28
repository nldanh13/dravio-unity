using System;
using System.Collections.Generic;

namespace Dravio.Domain.Progression
{
    /// <summary>
    /// U8.1: cấp người chơi (= SanctuaryLevel của kịch bản Act 0 → Act 6). Bảng XP Lv 1 → 15 lấy đúng spec,
    /// từ Lv 15 trở đi mỗi cấp cần thêm 700 XP so với cấp trước. Toàn bộ là số nguyên.
    /// </summary>
    public static class PlayerLevels
    {
        public const int MaxLevel = 99;

        /// <summary>XP cần để từ Lv i+1 lên Lv i+2 (chỉ số 0 = Lv 1 → 2).</summary>
        private static readonly int[] XpToNextTable = { 100, 180, 280, 420, 580, 760, 960, 1200, 1480, 1800, 2150, 2550, 3000, 3500, 4100 };
        public const int LateGameStep = 700;

        /// <summary>XP cần để từ <paramref name="level"/> lên cấp kế. 0 ở <see cref="MaxLevel"/>.</summary>
        public static long XpToNext(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            if (level >= MaxLevel) return 0;
            if (level <= XpToNextTable.Length) return XpToNextTable[level - 1];
            return XpToNextTable[XpToNextTable.Length - 1] + (long)(level - XpToNextTable.Length) * LateGameStep;
        }

        /// <summary>Tổng XP tích lũy để đạt <paramref name="level"/> (Lv 1 = 0, Lv 16 = 23 060).</summary>
        public static long TotalXpForLevel(int level)
        {
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            long t = 0;
            for (int l = 1; l < level; l++) t += XpToNext(l);
            return t;
        }

        public static int LevelForXp(long totalXp)
        {
            int level = 1;
            long need = 0;
            while (level < MaxLevel)
            {
                need += XpToNext(level);
                if (totalXp < need) break;
                level++;
            }
            return level;
        }

        public static int LevelOf(GameState s) => LevelForXp(s?.PlayerProgress?.TotalXp ?? 0);

        /// <summary>XP đã có trong cấp hiện tại (cho thanh vòng cung HUD).</summary>
        public static long XpIntoLevel(long totalXp) => totalXp - TotalXpForLevel(LevelForXp(totalXp));

        /// <summary>Trần cấp rồng: Min(30, PlayerLevel × 2 + 2).</summary>
        public static int MaxDragonLevel(int playerLevel) => Math.Min(Biology.DragonLevels.MaxLevel, playerLevel * 2 + 2);

        // ---- Mốc mở khóa (bảng 2.1) ----
        public const int BreedingUnlockLevel = 4;
        public const int HabitatTier2Level = 5;
        public const int ElderUnlockLevel = 9;
        public const int HabitatTier3Level = 10;

        /// <summary>Cấp người chơi tối thiểu của từng màn kịch bản (ID như SanctuaryStage của diorama, không có tiền tố "Act").</summary>
        public static readonly IReadOnlyDictionary<string, int> ActRequiredLevel = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            { "0", 1 }, { "1A", 2 }, { "1B", 3 }, { "2A", 4 }, { "2B", 5 }, { "3", 7 }, { "4A", 9 }, { "4B", 11 }, { "5", 13 }, { "6", 15 },
        };

        /// <summary>Cấp tối thiểu cho màn "0", "1A", … "6" (chấp nhận cả "Act1A"). -1 nếu không biết.</summary>
        public static int RequiredLevelForAct(string act)
        {
            if (string.IsNullOrEmpty(act)) return -1;
            string key = act.StartsWith("Act", StringComparison.Ordinal) ? act.Substring(3) : act;
            int cut = key.IndexOf('_');
            if (cut >= 0) key = key.Substring(0, cut);
            return ActRequiredLevel.TryGetValue(key, out int l) ? l : -1;
        }
    }

    /// <summary>Bảng XP thưởng (bảng 2.2). Các nguồn tự động được cộng trong <see cref="PlayerProgression"/>.</summary>
    public static class PlayerXpRewards
    {
        /// <summary>Mở mới một habitat, theo vùng: Đồng Cỏ 40, Thủy 70, Gió 100 (Tinh Tú 120 khi có vùng đó).</summary>
        public static int HabitatBuilt(Realm realm)
        {
            switch (realm)
            {
                case Realm.Ocean: return 70;
                case Realm.Sky: return 100;
                default: return 40;
            }
        }
        public const int AstralHabitatBuilt = 120;
        public const int HatchNewSpecies = 60;
        public const int HatchKnownSpecies = 25;
        /// <summary>Mỗi phát hiện nghiên cứu (spec: 100–300 theo bậc nhánh; bậc nhánh chưa có nên dùng mức thấp nhất).</summary>
        public const int ResearchFinding = 100;
        public const int DailyTask = 40;
        public const int DailyChest = 60;

        public static int HabitatTierUpgrade(int toTier) => toTier == 2 ? 80 : toTier == 3 ? 180 : 0;
    }

    /// <summary>Nguồn XP (event playerXpGained). Chuỗi wire ổn định.</summary>
    public static class PlayerXpSource
    {
        public const string Habitat = "habitat";
        public const string HabitatTier = "habitatTier";
        public const string Hatch = "hatch";
        public const string Research = "research";
        public const string Story = "story";
        public const string Achievement = "achievement";
        public const string Daily = "daily";
        public const string DailyChest = "dailyChest";
    }
}
