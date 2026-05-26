namespace ODsCookingPlus
{
    /// <summary>Player-configurable settings for OD's Cooking Plus.</summary>
    public class ModConfig
    {
        /// <summary>Master switch – set false to disable all minigames.</summary>
        public bool EnableMinigames { get; set; } = true;

        /// <summary>Scale the minigame difficulty (0.5 = easier, 2.0 = harder).</summary>
        public float DifficultyMultiplier { get; set; } = 1.0f;

        /// <summary>If true, perfect scores permanently add +10 Max Energy.</summary>
        public bool PerfectGrantsMaxEnergy { get; set; } = true;

        /// <summary>Max Energy bonus per perfect cook (game units, default = 10).</summary>
        public int PerfectMaxEnergyBonus { get; set; } = 10;

        /// <summary>Show a HUD overlay with score progress during minigames.</summary>
        public bool ShowScoreOverlay { get; set; } = true;

        /// <summary>Play sound effects during minigames.</summary>
        public bool PlaySounds { get; set; } = true;
    }
}
