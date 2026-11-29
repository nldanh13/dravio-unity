using Dravio.Domain.Biology;

namespace Dravio.Domain.Battle
{
    /// <summary>Cấp rồng dùng cho ô kỹ năng và chỉ số trận: cấp 1–30 của U8.1 (<see cref="DragonLevels.LevelOf(GameState, string)"/>).</summary>
    public static class BattleLevels
    {
        public static int LevelOf(GameState s, DragonState d) => DragonLevels.LevelOf(s, d.Uid);
    }
}
