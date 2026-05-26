using ODsCookingPlus.Minigames;
using StardewModdingAPI;
using StardewValley.Menus;
using System.Collections.Generic;

namespace ODsCookingPlus.Minigames
{
    public class CookingMinigameQueue
    {
        private readonly Queue<BaseMinigameMenu> _queue;
        public int TotalScore { get; private set; }
        public int MaxPossibleScore { get; private set; }
        public bool IsComplete => _queue.Count == 0;

        private CookingMinigameQueue(IEnumerable<BaseMinigameMenu> games)
        {
            _queue = new Queue<BaseMinigameMenu>(games);
            foreach (var g in _queue)
            {
                MaxPossibleScore += g.MaxScore;
                g.OnMinigameComplete += score => TotalScore += score;
            }
        }

        public BaseMinigameMenu? Dequeue() =>
            _queue.Count > 0 ? _queue.Dequeue() : null;

        public static CookingMinigameQueue BuildForRecipe(string foodName, ModEntry mod)
        {
            var helper = mod.Helper;
            float diff = mod.Config.DifficultyMultiplier;
            var games = new List<BaseMinigameMenu>();

            var style = RecipeStyler.GetStyle(foodName);

            if (style.NeedsChopping)
                games.Add(new ChoppingMinigame(helper, diff, foodName));
            if (style.NeedsGrinding)
                games.Add(new GrindingMinigame(helper, diff, foodName));
            if (style.NeedsRolling)
                games.Add(new RollingMinigame(helper, diff, foodName));
            if (style.NeedsKneading)
                games.Add(new KneadingMinigame(helper, diff, foodName));
            if (style.NeedsCatching)
                games.Add(new CatchingMinigame(helper, diff, foodName, style.IngredientCount));
            if (style.NeedsSimmering)
                games.Add(new SimmeringMinigame(helper, diff, foodName, style.IngredientCount));
            if (style.NeedsBowlAssembly)
                games.Add(new BowlAssemblyMinigame(helper, diff, foodName, style.IngredientCount));
            if (style.NeedsStirring)
                games.Add(new StirringMinigame(helper, diff, foodName));
            if (style.NeedsFrying)
                games.Add(new FryingMinigame(helper, diff, foodName));
            if (style.NeedsBaking)
                games.Add(new BakingMinigame(helper, diff, foodName));
            if (style.NeedsSeasoning)
                games.Add(new SeasoningMinigame(helper, diff, foodName));
            if (style.NeedsPlating)
                games.Add(new PlatingMinigame(helper, diff, foodName, style.IngredientCount));

            if (games.Count == 0)
                games.Add(new CatchingMinigame(helper, diff, foodName, 2));

            return new CookingMinigameQueue(games);
        }
    }

    public class RecipeStyle
    {
        public bool NeedsChopping { get; init; }
        public bool NeedsGrinding { get; init; }
        public bool NeedsRolling { get; init; }
        public bool NeedsKneading { get; init; }
        public bool NeedsCatching { get; init; }
        public bool NeedsSimmering { get; init; }
        public bool NeedsBowlAssembly { get; init; }
        public bool NeedsStirring { get; init; }
        public bool NeedsFrying { get; init; }
        public bool NeedsBaking { get; init; }
        public bool NeedsSeasoning { get; init; }
        public bool NeedsPlating { get; init; }
        public int IngredientCount { get; init; } = 3;
    }

    public static class RecipeStyler
    {
        private static readonly Dictionary<string, RecipeStyle> _styles = new(System.StringComparer.OrdinalIgnoreCase)
        {
            // Each recipe gets a unique combination for variety

            // ── Fried / pan foods ─────────────────────────────────
            ["Fried Egg"]       = new() { NeedsCatching = true, NeedsFrying = true, NeedsSeasoning = true, IngredientCount = 1 },
            ["Omelet"]          = new() { NeedsChopping = true, NeedsCatching = true, NeedsStirring = true, NeedsFrying = true, IngredientCount = 3 },
            ["Fried Calamari"]  = new() { NeedsChopping = true, NeedsCatching = true, NeedsFrying = true, NeedsSeasoning = true, IngredientCount = 2 },
            ["Fried Mushroom"]  = new() { NeedsChopping = true, NeedsCatching = true, NeedsFrying = true, IngredientCount = 2 },
            ["Crispy Bass"]     = new() { NeedsCatching = true, NeedsFrying = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 2 },
            ["Fried Eel"]       = new() { NeedsChopping = true, NeedsFrying = true, NeedsSeasoning = true, IngredientCount = 2 },
            ["Spicy Eel"]       = new() { NeedsGrinding = true, NeedsCatching = true, NeedsFrying = true, NeedsSeasoning = true, IngredientCount = 3 },
            ["Hashbrowns"]      = new() { NeedsChopping = true, NeedsCatching = true, NeedsFrying = true, NeedsPlating = true, IngredientCount = 2 },
            ["Fish Taco"]       = new() { NeedsChopping = true, NeedsFrying = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 4 },
            ["Pepper Poppers"]  = new() { NeedsChopping = true, NeedsFrying = true, NeedsCatching = true, NeedsPlating = true, IngredientCount = 3 },
            ["Pancakes"]        = new() { NeedsBowlAssembly = true, NeedsStirring = true, NeedsFrying = true, NeedsPlating = true, IngredientCount = 3 },
            ["Salmon Dinner"]   = new() { NeedsChopping = true, NeedsSeasoning = true, NeedsFrying = true, NeedsPlating = true, IngredientCount = 3 },
            ["Survival Burger"]  = new() { NeedsChopping = true, NeedsCatching = true, NeedsFrying = true, NeedsPlating = true, IngredientCount = 3 },
            ["Red Plate"]       = new() { NeedsChopping = true, NeedsCatching = true, NeedsFrying = true, NeedsPlating = true, IngredientCount = 3 },

            // ── Soups / stews ──────────────────────────────────────
            ["Parsnip Soup"]        = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, IngredientCount = 3 },
            ["Tom Kha Soup"]        = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, NeedsSeasoning = true, IngredientCount = 4 },
            ["Trout Soup"]          = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, IngredientCount = 3 },
            ["Bean Hotpot"]         = new() { NeedsCatching = true, NeedsSimmering = true, NeedsSeasoning = true, IngredientCount = 3 },
            ["Cream of Mushroom Soup"] = new() { NeedsChopping = true, NeedsSimmering = true, NeedsStirring = true, IngredientCount = 3 },
            ["Pumpkin Soup"]        = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, NeedsSeasoning = true, IngredientCount = 3 },
            ["Algae Soup"]          = new() { NeedsSimmering = true, NeedsStirring = true, IngredientCount = 2 },
            ["Pale Broth"]          = new() { NeedsChopping = true, NeedsSimmering = true, NeedsSeasoning = true, IngredientCount = 2 },
            ["Lobster Bisque"]      = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, NeedsSeasoning = true, IngredientCount = 4 },
            ["Fish Stew"]           = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, NeedsSeasoning = true, IngredientCount = 5 },
            ["Spaghetti"]           = new() { NeedsChopping = true, NeedsSimmering = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 4 },

            // ── Baked goods ─────────────────────────────────────────
            ["Bread"]               = new() { NeedsKneading = true, NeedsBaking = true, NeedsRolling = true, IngredientCount = 2 },
            ["Cookies"]             = new() { NeedsGrinding = true, NeedsKneading = true, NeedsBaking = true, NeedsRolling = true, IngredientCount = 4 },
            ["Chocolate Cake"]      = new() { NeedsGrinding = true, NeedsBowlAssembly = true, NeedsStirring = true, NeedsBaking = true, IngredientCount = 5 },
            ["Pink Cake"]           = new() { NeedsBowlAssembly = true, NeedsStirring = true, NeedsBaking = true, NeedsPlating = true, IngredientCount = 5 },
            ["Pumpkin Pie"]         = new() { NeedsChopping = true, NeedsGrinding = true, NeedsKneading = true, NeedsBaking = true, NeedsRolling = true, IngredientCount = 5 },
            ["Blueberry Tart"]      = new() { NeedsKneading = true, NeedsBaking = true, NeedsPlating = true, IngredientCount = 4 },
            ["Maple Bar"]           = new() { NeedsKneading = true, NeedsFrying = true, NeedsSeasoning = true, IngredientCount = 4 },
            ["Pizza"]               = new() { NeedsChopping = true, NeedsKneading = true, NeedsBaking = true, NeedsSeasoning = true, NeedsRolling = true, NeedsPlating = true, IngredientCount = 4 },
            ["Cheese Cauliflower"]  = new() { NeedsChopping = true, NeedsCatching = true, NeedsBaking = true, IngredientCount = 2 },
            ["Baked Fish"]          = new() { NeedsSeasoning = true, NeedsBaking = true, IngredientCount = 1 },
            ["Eggplant Parmesan"]   = new() { NeedsChopping = true, NeedsCatching = true, NeedsBaking = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 4 },
            ["Stuffing"]            = new() { NeedsChopping = true, NeedsBowlAssembly = true, NeedsBaking = true, IngredientCount = 4 },
            ["Miner's Treat"]       = new() { NeedsGrinding = true, NeedsBowlAssembly = true, NeedsBaking = true, IngredientCount = 3 },
            ["Roasted Hazelnuts"]   = new() { NeedsBaking = true, NeedsSeasoning = true, IngredientCount = 1 },
            ["Glazed Yams"]         = new() { NeedsChopping = true, NeedsBaking = true, NeedsPlating = true, IngredientCount = 2 },
            ["Strange Bun"]         = new() { NeedsGrinding = true, NeedsKneading = true, NeedsBaking = true, NeedsSeasoning = true, IngredientCount = 3 },
            ["Escargot"]            = new() { NeedsCatching = true, NeedsBaking = true, NeedsSeasoning = true, IngredientCount = 2 },

            // ── Salads / assembled plates ───────────────────────────
            ["Salad"]               = new() { NeedsChopping = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 3 },
            ["Fruit Salad"]         = new() { NeedsChopping = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 4 },
            ["Radish Salad"]        = new() { NeedsChopping = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 3 },
            ["Maki Roll"]           = new() { NeedsChopping = true, NeedsCatching = true, NeedsRolling = true, NeedsPlating = true, IngredientCount = 3 },
            ["Sashimi"]             = new() { NeedsChopping = true, NeedsPlating = true, IngredientCount = 1 },
            ["Complete Breakfast"]  = new() { NeedsChopping = true, NeedsFrying = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 5 },

            // ── Stir fry ────────────────────────────────────────────
            ["Stir Fry"]            = new() { NeedsChopping = true, NeedsFrying = true, NeedsStirring = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 4 },

            // ── Desserts / sweets ───────────────────────────────────
            ["Ice Cream"]           = new() { NeedsStirring = true, NeedsCatching = true, IngredientCount = 3 },
            ["Rice Pudding"]        = new() { NeedsSimmering = true, NeedsStirring = true, NeedsSeasoning = true, IngredientCount = 3 },
            ["Plum Pudding"]        = new() { NeedsChopping = true, NeedsSimmering = true, NeedsStirring = true, NeedsSeasoning = true, IngredientCount = 4 },

            // ── Mixed ──────────────────────────────────────────────
            ["Vegetable Medley"]    = new() { NeedsChopping = true, NeedsStirring = true, NeedsCatching = true, NeedsPlating = true, IngredientCount = 4 },
            ["Carp Surprise"]       = new() { NeedsChopping = true, NeedsSimmering = true, NeedsCatching = true, NeedsSeasoning = true, IngredientCount = 3 },
            ["Autumn's Bounty"]     = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 4 },
            ["Farmer's Lunch"]      = new() { NeedsChopping = true, NeedsCatching = true, NeedsPlating = true, IngredientCount = 3 },
            ["Dish O' The Sea"]     = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, NeedsPlating = true, IngredientCount = 3 },
            ["Roots Platter"]       = new() { NeedsChopping = true, NeedsCatching = true, NeedsPlating = true, IngredientCount = 3 },
            ["Triple Shot Espresso"] = new() { NeedsGrinding = true, NeedsSimmering = true, NeedsStirring = true, IngredientCount = 3 },
            ["Seafoam Pudding"]     = new() { NeedsChopping = true, NeedsBowlAssembly = true, NeedsStirring = true, NeedsPlating = true, IngredientCount = 3 },
            ["Squid Ink Ravioli"]   = new() { NeedsChopping = true, NeedsKneading = true, NeedsSimmering = true, NeedsSeasoning = true, NeedsRolling = true, NeedsPlating = true, IngredientCount = 4 },
            ["Super Meal"]          = new() { NeedsChopping = true, NeedsCatching = true, NeedsStirring = true, NeedsPlating = true, IngredientCount = 4 },
            ["Artichoke Dip"]       = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, IngredientCount = 3 },
            ["Lucky Lunch"]         = new() { NeedsChopping = true, NeedsCatching = true, NeedsSeasoning = true, NeedsPlating = true, IngredientCount = 3 },
            ["Winter Root"]         = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, IngredientCount = 3 },
            ["Cranberry Sauce"]     = new() { NeedsChopping = true, NeedsCatching = true, NeedsSimmering = true, IngredientCount = 2 },
        };

        private static readonly RecipeStyle _default = new()
        {
            NeedsCatching = true,
            NeedsFrying = true,
            NeedsSeasoning = true,
            NeedsPlating = true,
            IngredientCount = 3
        };

        public static RecipeStyle GetStyle(string foodName) =>
            _styles.TryGetValue(foodName, out var s) ? s : _default;
    }
}
