using Dravio.Domain.Catalog;
using Dravio.Domain.Economy;

namespace Dravio.Domain.Battle
{
    /// <summary>
    /// Cấp rồng dùng để mở ô kỹ năng. TẠM THỜI: cấp rồng 1–30 (Elder) đang được xây ở luồng "cấp người chơi & chỉ số rồng"
    /// (<c>DragonLevels.LevelOf</c>). Tới khi luồng đó merge, cấp được quy đổi từ giai đoạn theo thời gian: Baby = 1, Juvenile = 5, Adult = 10,
    /// khớp mốc mở ô của spec (Ô 1 Baby, Ô 2 Juvenile, Ô 3 Adult). Chỉ cần đổi hàm này khi nối.
    /// </summary>
    public static class BattleLevels
    {
        public static int FromStage(GrowthStage stage) => stage == GrowthStage.Adult ? 10 : stage == GrowthStage.Juvenile ? 5 : 1;

        public static int LevelOf(GameState s, DragonState d) => FromStage(EconomyRates.GrowthStageOf(d.XpSec, SpeciesCatalog.Get(d.SpeciesId)));
    }
}
