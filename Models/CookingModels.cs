using StardewModdingAPI;
using StardewValley;

namespace ODsCookingPlus.Models
{
    // ── Grade ────────────────────────────────────────────────────────────────
    public enum ScoreGrade { Burnt, Poor, Okay, Good, Great, Perfect }

    public static class ScoreGradeHelper
    {
        // score is 0-100 (percentage of maxScore)
        public static Models.ScoreGrade FromScore(int score, int maxScore)
        {
            if (maxScore <= 0) return Models.ScoreGrade.Okay;
            float pct = (float)score / maxScore * 100f;
            return pct switch
            {
                >= 100f => Models.ScoreGrade.Perfect,
                >= 85f  => Models.ScoreGrade.Great,
                >= 65f  => Models.ScoreGrade.Good,
                >= 45f  => Models.ScoreGrade.Okay,
                >= 25f  => Models.ScoreGrade.Poor,
                _       => Models.ScoreGrade.Burnt
            };
        }

        public static string DisplayName(this Models.ScoreGrade grade) => grade switch
        {
            Models.ScoreGrade.Perfect => "⭐ Perfect!",
            Models.ScoreGrade.Great   => "Great",
            Models.ScoreGrade.Good    => "Good",
            Models.ScoreGrade.Okay    => "Okay",
            Models.ScoreGrade.Poor    => "Poor",
            _                         => "Burnt..."
        };
    }

    // ── Bonus applier ────────────────────────────────────────────────────────
    public static class CookingBonusApplier
    {
        public static void Apply(Item item, Models.ScoreGrade grade, IMonitor monitor)
        {
            if (item is not StardewValley.Object obj) return;

            float multiplier = grade switch
            {
                Models.ScoreGrade.Perfect => 1.50f,
                Models.ScoreGrade.Great   => 1.25f,
                Models.ScoreGrade.Good    => 1.10f,
                Models.ScoreGrade.Okay    => 1.00f,
                Models.ScoreGrade.Poor    => 0.75f,
                _                         => 0.40f   // Burnt
            };

            // SDV 1.6 uses staminaRecoveredOnConsumption when eating.
            // We set the underlying 'edibility' field AND the property to cover both.
            int baseVal = obj.Edibility;
            int newVal  = (int)(baseVal * multiplier);
            obj.Edibility = newVal;

            // Also write backing field via reflection (SDV 1.6 reads from field in some paths)
            try
            {
                var edField = ModEntry.Instance.Helper.Reflection.GetField<int>(obj, "edibility");
                edField.SetValue(newVal);
            }
            catch { /* best effort */ }

            // Set quality as visual indicator that the food was enhanced
            obj.Quality = grade switch
            {
                Models.ScoreGrade.Perfect => 3,  // Iridium
                Models.ScoreGrade.Great   => 2,  // Gold
                Models.ScoreGrade.Good    => 1,  // Silver
                _                         => 0,  // Normal
            };

            monitor.Log($"[CookingBonus] {obj.Name}: edibility {baseVal} → {newVal}, quality → {obj.Quality} ({grade})", LogLevel.Info);

            // Perfect cook: permanent Max Energy boost
            if (grade == Models.ScoreGrade.Perfect && ModEntry.Instance.Config.PerfectGrantsMaxEnergy)
            {
                int bonus = ModEntry.Instance.Config.PerfectMaxEnergyBonus;
                var staminaField = ModEntry.Instance.Helper.Reflection.GetField<int>(Game1.player, "maxStamina");
                staminaField.SetValue(staminaField.GetValue() + bonus);
                Game1.player.Stamina    = System.Math.Min(Game1.player.Stamina + bonus, Game1.player.MaxStamina);
                Game1.addHUDMessage(new HUDMessage($"Perfect cook! +{bonus} Max Energy!", HUDMessage.achievement_type));
                monitor.Log($"[CookingBonus] Perfect! +{bonus} Max Stamina (now {Game1.player.MaxStamina})", LogLevel.Debug);
            }
        }
    }

    // ── Recipe → minigame mapping ────────────────────────────────────────────
    public static class CookingRecipeData
    {
        // All vanilla cooked food names (subset – minigames work for any food)
        private static readonly HashSet<string> _cookedFoods = new(System.StringComparer.OrdinalIgnoreCase)
        {
            "Fried Egg","Omelet","Salad","Cheese Cauliflower","Baked Fish","Parsnip Soup",
            "Vegetable Medley","Complete Breakfast","Fried Calamari","Strange Bun","Lucky Lunch",
            "Fried Mushroom","Pizza","Bean Hotpot","Glazed Yams","Carp Surprise","Hashbrowns",
            "Pancakes","Salmon Dinner","Fish Taco","Crispy Bass","Pepper Poppers","Bread",
            "Tom Kha Soup","Trout Soup","Chocolate Cake","Pink Cake","Artichoke Dip",
            "Stir Fry","Roasted Hazelnuts","Pumpkin Soup","Super Meal","Cranberry Sauce",
            "Stuffing","Farmer's Lunch","Survival Burger","Dish O' The Sea","Miner's Treat",
            "Roots Platter","Triple Shot Espresso","Seafoam Pudding","Algae Soup",
            "Pale Broth","Plum Pudding","Ancient Fruit Wine","Maple Bar","Cookies",
            "Cream of Mushroom Soup","Fish Stew","Escargot","Lobster Bisque","Maple Bar",
            "Fried Eel","Spicy Eel","Sashimi","Maki Roll","Tortilla","Red Plate",
            "Eggplant Parmesan","Rice Pudding","Ice Cream","Blueberry Tart","Autumn's Bounty",
            "Pumpkin Pie","Radish Salad","Fried Calamari","Winter Root","Fruit Salad","Squid Ink Ravioli"
        };

        public static bool IsKnownCookedFood(string name) => _cookedFoods.Contains(name);
    }
}
