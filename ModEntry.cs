using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using ODsCookingPlus.UI;
using System.Collections.Generic;

namespace ODsCookingPlus
{
    public class ModEntry : Mod
    {
        internal static ModEntry Instance = null!;
        internal ModConfig Config = null!;

        private Minigames.CookingMinigameQueue? _pendingQueue;
        private Item? _pendingResult;
        private bool _pendingRemoval;

        public override void Entry(IModHelper helper)
        {
            Instance = this;
            Config   = helper.ReadConfig<ModConfig>();

            helper.Events.GameLoop.GameLaunched   += OnGameLaunched;
            helper.Events.Player.InventoryChanged += OnInventoryChanged;
            helper.Events.GameLoop.UpdateTicked   += OnUpdateTicked;

            Monitor.Log("OD's Cooking Plus loaded!", LogLevel.Info);
        }

        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            var gmcm = Helper.ModRegistry.GetApi<IGMCMApi>("spacechase0.GenericModConfigMenu");
            if (gmcm is not null)
                GMCMHelper.Register(gmcm, Config, Helper, ModManifest);
        }

        private void OnInventoryChanged(object? sender, InventoryChangedEventArgs e)
        {
            // Safety: if _pendingQueue is stuck from a previous interrupted session,
            // clear it so the next cook can fire fresh.
            if (_pendingQueue is not null)
            {
                if (!IsCookingMenuActive())
                    return; // non-cooking inventory change while minigame active — ignore
                // Stale queue while cooking menu is open — clear everything
                Monitor.Log("Clearing stale _pendingQueue before capture", LogLevel.Warn);
                _pendingQueue = null;
                _pendingResult = null;
                _pendingRemoval = false;
            }
            if (!IsCookingMenuActive()) return;

            Item? cooked = null;

            foreach (var item in e.Added)
            {
                if (IsCookingResult(item))
                {
                    cooked = item;
                    Game1.player.removeItemFromInventory(item);
                    Monitor.Log($"Captured: {item.Name}", LogLevel.Debug);
                    break;
                }
            }

            if (cooked is null)
            {
                foreach (var change in e.QuantityChanged)
                {
                    int added = change.NewSize - change.OldSize;
                    if (added > 0 && IsCookingResult(change.Item))
                    {
                        cooked = change.Item.getOne();
                        change.Item.Stack -= 1;
                        Monitor.Log($"Captured stacked item: {change.Item.Name} (was +{added})", LogLevel.Debug);
                        break;
                    }
                }
            }

            if (cooked is not null)
            {
                _pendingResult  = cooked;
                _pendingRemoval = true;
                Monitor.Log($"Captured cooking result: {cooked.Name}", LogLevel.Info);
            }
        }

        private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (_pendingQueue is not null && _pendingResult is not null)
            {
                if (Game1.activeClickableMenu is null)
                {
                    if (_pendingQueue.IsComplete)
                        FinishCooking();
                    else
                        StartNextMinigame();
                }
                return;
            }

            if (_pendingRemoval && _pendingResult is not null)
            {
                if (Game1.activeClickableMenu is CraftingPage or GameMenu)
                {
                    Game1.activeClickableMenu.exitThisMenu();
                    Game1.activeClickableMenu = null;
                    Monitor.Log("Closed cooking menu with exitThisMenu", LogLevel.Debug);
                    return;
                }

                _pendingRemoval = false;

                Monitor.Log($"Showing quantity selector for {_pendingResult.Name} (max 99)", LogLevel.Debug);

                Game1.activeClickableMenu = new QuantitySelectMenu(_pendingResult, 99, chosenQty =>
                {
                    Monitor.Log($"User chose quantity {chosenQty} for {_pendingResult.Name}", LogLevel.Debug);
                    _pendingResult.Stack = chosenQty;
                    _pendingQueue = Minigames.CookingMinigameQueue.BuildForRecipe(_pendingResult.Name, this);
                    Game1.activeClickableMenu = null;
                });
            }
        }

        private void ConsumeExtraIngredients(string foodName, int extraBatches)
        {
            try
            {
                var recipe = new CraftingRecipe(foodName, true);
                if (recipe.recipeList is null || recipe.recipeList.Count == 0)
                {
                    Monitor.Log($"Could not read recipe list for {foodName}", LogLevel.Warn);
                    return;
                }

                for (int batch = 0; batch < extraBatches; batch++)
                {
                    foreach (var kvp in recipe.recipeList)
                    {
                        string qualifiedId = kvp.Key;
                        int count = kvp.Value;
                        RemoveFromInventory(qualifiedId, count);
                    }
                }

                Monitor.Log($"Consumed ingredients for {extraBatches} extra batch(es) of {foodName}", LogLevel.Debug);
            }
            catch (System.Exception ex)
            {
                Monitor.Log($"Could not consume extra ingredients: {ex.Message}", LogLevel.Warn);
            }
        }

        private void RemoveFromInventory(string qualifiedId, int count)
        {
            int remaining = count;
            var items = Game1.player.Items;
            for (int i = 0; i < items.Count && remaining > 0; i++)
            {
                if (items[i] is not null && items[i].QualifiedItemId == qualifiedId)
                {
                    if (items[i].Stack <= remaining)
                    {
                        remaining -= items[i].Stack;
                        items[i] = null;
                    }
                    else
                    {
                        items[i].Stack -= remaining;
                        remaining = 0;
                    }
                }
            }
        }

        private void StartNextMinigame()
        {
            if (_pendingQueue is null) return;

            var next = _pendingQueue.Dequeue();
            if (next is null)
            {
                FinishCooking();
                return;
            }

            Monitor.Log($"Starting minigame: {next.GetType().Name}", LogLevel.Debug);
            Game1.activeClickableMenu = next;
        }

        private void FinishCooking()
        {
            if (_pendingResult is null || _pendingQueue is null) return;

            try
            {
                int score    = _pendingQueue.TotalScore;
                int maxScore = _pendingQueue.MaxPossibleScore;
                var grade    = Models.ScoreGradeHelper.FromScore(score, maxScore);

                Models.CookingBonusApplier.Apply(_pendingResult, grade, Monitor);

                Monitor.Log($"Adding {_pendingResult.Name} x{_pendingResult.Stack} to inventory", LogLevel.Info);

                Item? leftover = Game1.player.addItemToInventory(_pendingResult);
                if (leftover is not null)
                {
                    Monitor.Log("Inventory full – dropping excess items!", LogLevel.Warn);
                    Game1.createItemDebris(leftover, Game1.player.Position, -1);
                }

                Game1.activeClickableMenu = new CookingResultsMenu(_pendingResult, score, maxScore, grade, Helper);
            }
            catch (System.Exception ex)
            {
                Monitor.Log($"Error finishing cooking: {ex.Message}", LogLevel.Error);
                try { Game1.player.addItemToInventory(_pendingResult); } catch { }
            }

            _pendingQueue  = null;
            _pendingResult = null;

            Monitor.Log($"Done – cooking finished", LogLevel.Info);
        }

        private static bool IsCookingMenuActive()
        {
            if (Game1.activeClickableMenu is CraftingPage) return true;
            if (Game1.activeClickableMenu is GameMenu gm)
                foreach (var page in gm.pages)
                    if (page is CraftingPage) return true;
            return false;
        }

        private static bool IsCookingResult(Item item)
        {
            if (item is StardewValley.Object obj)
                return obj.Category == StardewValley.Object.CookingCategory
                    || Models.CookingRecipeData.IsKnownCookedFood(obj.Name);
            return false;
        }
    }
}
