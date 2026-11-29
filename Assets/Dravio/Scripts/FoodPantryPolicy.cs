using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;

namespace Dravio
{
    /// <summary>
    /// U8.2: text and state for the food pantry on the Care page (<see cref="FoodPantryPanel"/>). Plain C#, read-only:
    /// every number comes from the Domain (<see cref="FoodRules"/>, <see cref="DragonLevels"/>); the panel only sends <see cref="BuyFoodCommand"/>.
    /// </summary>
    public static class FoodPantryPolicy
    {
        /// <summary>Food one level step of this dragon costs now; null when the dragon is unknown or at its level cap (no food is spent).</summary>
        public static int? NextStepCost(GameState s, string uid)
        {
            if (s == null || uid == null || s.FindDragon(uid) == null) return null;
            DragonLevelState d = s.PlayerProgress?.DragonOf(uid) ?? new DragonLevelState();
            if (!DragonLevels.CanTakeStep(d, DragonLevels.CapOf(s))) return null;
            return DragonLevels.FoodPerStep(d.Level);
        }

        /// <summary>The selected dragon, or the first dragon in a habitat when nothing is selected.</summary>
        public static string FocusUid(GameState s, string selectedUid)
        {
            if (s == null) return null;
            if (selectedUid != null && s.FindDragon(selectedUid) != null) return selectedUid;
            foreach (DragonState d in s.Dragons) if (d.Location.Kind == LocationKind.Zone) return d.Uid;
            return null;
        }

        /// <summary>True when the next meal of this dragon will not give a level step for lack of food.</summary>
        public static bool IsShort(GameState s, string uid)
        {
            int? cost = NextStepCost(s, uid);
            return cost.HasValue && FoodRules.FoodOf(s) < cost.Value;
        }

        public static bool CanBuy(GameState s, int packs = 1) => s != null && FoodRules.CheckBuy(s, packs) == null;

        public static string Status(GameState s, string uid, bool vi)
        {
            long food = FoodRules.FoodOf(s);
            string head = (vi ? "Kho thức ăn: " : "Food: ") + food;
            DragonState d = uid != null ? s?.FindDragon(uid) : null;
            if (d == null) return head;
            string name = string.IsNullOrEmpty(d.Nickname) ? d.SpeciesId : d.Nickname;
            int? cost = NextStepCost(s, uid);
            if (!cost.HasValue)
                return head + (vi ? " · " + name + " đã đạt trần cấp (lên cấp người chơi để mở)" : " · " + name + " is at the level cap (raise your level)");
            string level = (vi ? " · " + name + " Lv " : " · " + name + " Lv ") + DragonLevels.LevelOf(s, uid) + " (" + DragonLevels.FeedStepOf(s, uid) + "/" + DragonLevels.FeedStepsPerLevel + ")";
            string next = vi ? ", nấc tiếp tốn " + cost.Value : ", next step costs " + cost.Value;
            return head + level + next;
        }

        public static string BuyLabel(bool vi) =>
            vi ? "Sạp chợ: mua " + FoodRules.PackFood + " thức ăn · " + FoodRules.PackPriceG + " G"
               : "Market: buy " + FoodRules.PackFood + " food · " + FoodRules.PackPriceG + " G";

        public static string OutOfFoodNotice(bool vi) =>
            vi ? "Hết thức ăn: rồng vẫn ăn nhưng chưa lên nấc. Mua thêm ở Sạp chợ (trang Chăm sóc)."
               : "Out of food: the dragon still eats but gains no level step. Buy more at the Market (Care page).";

        public static string LowFoodHint(bool vi) =>
            vi ? "Không đủ thức ăn cho nấc tiếp theo." : "Not enough food for the next step.";

        public static string BoughtNotice(FoodPurchased e, bool vi) =>
            vi ? "Đã mua " + e.Food + " thức ăn (còn " + e.FoodTotal + ")." : "Bought " + e.Food + " food (" + e.FoodTotal + " in stock).";

        public static string NotEnoughGoldNotice(bool vi) =>
            vi ? "Chưa đủ vàng: cần " + FoodRules.PackPriceG + " G." : "Not enough gold: " + FoodRules.PackPriceG + " G needed.";

        /// <summary>The first feed step in a batch that found the pantry empty (null when none).</summary>
        public static DragonFeedStep OutOfFood(IReadOnlyList<DomainEvent> events)
        {
            if (events == null) return null;
            foreach (DomainEvent e in events) if (e is DragonFeedStep f && f.OutOfFood) return f;
            return null;
        }

        public static FoodPurchased Purchase(IReadOnlyList<DomainEvent> events)
        {
            if (events == null) return null;
            foreach (DomainEvent e in events) if (e is FoodPurchased p) return p;
            return null;
        }
    }
}
