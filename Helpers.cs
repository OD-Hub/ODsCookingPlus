using StardewModdingAPI;
using StardewValley.Menus;

namespace ODsCookingPlus
{
    // ── Generic Mod Config Menu API stub ─────────────────────────────────────
    public interface IGMCMApi
    {
        void Register(IManifest mod, System.Action reset, System.Action save);
        void AddBoolOption(IManifest mod, System.Func<bool> getValue, System.Action<bool> setValue, System.Func<string> name, System.Func<string>? tooltip = null);
        void AddNumberOption(IManifest mod, System.Func<float> getValue, System.Action<float> setValue, System.Func<string> name, float? min = null, float? max = null, float? interval = null);
        void AddNumberOption(IManifest mod, System.Func<int> getValue, System.Action<int> setValue, System.Func<string> name, int? min = null, int? max = null);
        void AddSectionTitle(IManifest mod, System.Func<string> text);
    }

    public static class GMCMHelper
    {
        public static void Register(IGMCMApi api, ModConfig cfg, IModHelper helper, IManifest manifest)
        {
            api.Register(manifest,
                reset: () => ModEntry.Instance.Config = new ModConfig(),
                save:  () => helper.WriteConfig(cfg));

            api.AddSectionTitle(manifest, () => "OD's Cooking Plus");

            api.AddBoolOption(manifest,
                getValue: () => cfg.EnableMinigames,
                setValue: v => cfg.EnableMinigames = v,
                name: () => "Enable Minigames",
                tooltip: () => "Toggle the cooking minigame system entirely.");

            api.AddNumberOption(manifest,
                getValue: () => cfg.DifficultyMultiplier,
                setValue: v => cfg.DifficultyMultiplier = v,
                name: () => "Difficulty",
                min: 0.5f, max: 3.0f, interval: 0.25f);

            api.AddBoolOption(manifest,
                getValue: () => cfg.PerfectGrantsMaxEnergy,
                setValue: v => cfg.PerfectGrantsMaxEnergy = v,
                name: () => "Perfect Gives Max Energy",
                tooltip: () => "Perfect cooks permanently increase your max energy.");

            api.AddNumberOption(manifest,
                getValue: () => cfg.PerfectMaxEnergyBonus,
                setValue: v => cfg.PerfectMaxEnergyBonus = v,
                name: () => "Max Energy Bonus (per perfect)",
                min: 1, max: 50);

            api.AddBoolOption(manifest,
                getValue: () => cfg.ShowScoreOverlay,
                setValue: v => cfg.ShowScoreOverlay = v,
                name: () => "Show Score Overlay");

            api.AddBoolOption(manifest,
                getValue: () => cfg.PlaySounds,
                setValue: v => cfg.PlaySounds = v,
                name: () => "Play Sounds");
        }
    }

    // ── Reflection helpers ────────────────────────────────────────────────────
    public static class ReflectionHelper
    {
        /// <summary>
        /// Attempts to read the last crafted item from a CraftingPage via reflection.
        /// Returns null if it can't be found (safe fallback).
        /// </summary>
        public static StardewValley.Item? GetLastCraftedItem(CraftingPage page, IModHelper helper)
        {
            try
            {
                // The crafting page stores the last item in _lastCookingItem (private field)
                var field = helper.Reflection.GetField<StardewValley.Item?>(page, "_lastCookingItem", required: false);
                return field?.GetValue();
            }
            catch
            {
                return null;
            }
        }
    }
}
