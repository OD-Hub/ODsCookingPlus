using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using System;

namespace ODsCookingPlus.Minigames
{
    /// <summary>
    /// Abstract base for all cooking minigame screens.
    /// Provides shared drawing utilities, score tracking, and the completion callback.
    /// </summary>
    public abstract class BaseMinigameMenu : IClickableMenu
    {
        // ── Shared layout ────────────────────────────────────────────────────
        protected const int PanelWidth  = 800;
        protected const int PanelHeight = 600;

        // Centred on screen
        protected static Rectangle PanelRect =>
            new((Game1.viewport.Width  - PanelWidth)  / 2,
                (Game1.viewport.Height - PanelHeight) / 2,
                PanelWidth, PanelHeight);

        // ── Score ────────────────────────────────────────────────────────────
        public abstract int MaxScore { get; }
        protected int CurrentScore { get; set; }

        // ── Input tracking ───────────────────────────────────────────────────
        private ButtonState _prevLeftButton = ButtonState.Released;

        protected bool IsMouseJustClicked()
        {
            var current = Game1.input.GetMouseState();
            bool clicked = current.LeftButton == ButtonState.Pressed && _prevLeftButton == ButtonState.Released;
            _prevLeftButton = current.LeftButton;
            return clicked;
        }

        protected bool IsKeyJustPressed(Keys key) =>
            Game1.isOneOfTheseKeysDown(Game1.GetKeyboardState(), new[] { new InputButton(key) })
         && !Game1.isOneOfTheseKeysDown(Game1.oldKBState, new[] { new InputButton(key) });

        // ── Metadata ─────────────────────────────────────────────────────────
        protected string FoodName { get; }
        protected IModHelper Helper { get; }
        protected float Difficulty { get; }

        // ── Events ───────────────────────────────────────────────────────────
        public event Action<int>? OnMinigameComplete;

        // ── Timer ────────────────────────────────────────────────────────────
        protected float TimeRemaining;
        protected float TotalTime;

        protected bool IsFinished { get; private set; }

        protected BaseMinigameMenu(IModHelper helper, float difficulty, string foodName, float totalTime)
            : base(0, 0, Game1.viewport.Width, Game1.viewport.Height)
        {
            Helper      = helper;
            Difficulty  = difficulty;
            FoodName    = foodName;
            TotalTime   = totalTime;
            TimeRemaining = totalTime;
        }

        // ── Game loop ────────────────────────────────────────────────────────
        public override void update(GameTime gameTime)
        {
            base.update(gameTime);
            if (IsFinished) return;

            float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            TimeRemaining -= delta;

            OnUpdate(delta);

            if (TimeRemaining <= 0)
                Complete(CurrentScore);
        }

        /// <summary>Override to run per-frame minigame logic.</summary>
        protected abstract void OnUpdate(float delta);

        /// <summary>Call when the minigame phase ends (success or timeout).</summary>
        protected void Complete(int finalScore)
        {
            if (IsFinished) return;
            IsFinished = true;
            CurrentScore = Math.Clamp(finalScore, 0, MaxScore);

            if (ModEntry.Instance.Config.PlaySounds)
                Game1.playSound("crystal");

            OnMinigameComplete?.Invoke(CurrentScore);

            // Small pause then close
            Game1.delayedActions.Add(new DelayedAction(400, () =>
            {
                if (Game1.activeClickableMenu == this)
                    Game1.activeClickableMenu = null;
            }));
        }

        // ── Drawing helpers ──────────────────────────────────────────────────
        public override void draw(SpriteBatch b)
        {
            // Dim the background
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds,
                   Color.Black * 0.6f);

            var panel = PanelRect;

            // Panel background
            IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                panel.X, panel.Y, panel.Width, panel.Height, Color.White, 1f);

            // Title bar
            DrawTitle(b, panel);

            // Timer bar
            DrawTimerBar(b, panel);

            // Score display
            if (ModEntry.Instance.Config.ShowScoreOverlay)
                DrawScoreBar(b, panel);

            // Subclass draws its content
            DrawContent(b, panel);

            // Always draw cursor on top
            drawMouse(b);
        }

        protected abstract void DrawContent(SpriteBatch b, Rectangle panel);

        private void DrawTitle(SpriteBatch b, Rectangle panel)
        {
            string title = GetTitle();
            var font = Game1.dialogueFont;
            Vector2 size = font.MeasureString(title);
            b.DrawString(font, title,
                new Vector2(panel.X + (panel.Width - size.X) / 2f, panel.Y + 16),
                Game1.textColor);
        }

        protected abstract string GetTitle();

        private void DrawTimerBar(SpriteBatch b, Rectangle panel)
        {
            int barW = panel.Width - 80;
            int barH = 18;
            int barX = panel.X + 40;
            int barY = panel.Y + panel.Height - 40;

            // Background
            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, barW, barH), Color.DimGray);

            // Fill
            float pct = Math.Max(0, TimeRemaining / TotalTime);
            Color fillColor = pct > 0.5f ? Color.LimeGreen
                            : pct > 0.25f ? Color.Orange
                            : Color.Red;
            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, (int)(barW * pct), barH), fillColor);

            // Border
            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, barW, 2),   Color.Black);
            b.Draw(Game1.staminaRect, new Rectangle(barX, barY+barH-2, barW, 2), Color.Black);
        }

        private void DrawScoreBar(SpriteBatch b, Rectangle panel)
        {
            int barW = panel.Width - 80;
            int barH = 14;
            int barX = panel.X + 40;
            int barY = panel.Y + panel.Height - 66;

            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, barW, barH), Color.DimGray);

            float pct = MaxScore > 0 ? (float)CurrentScore / MaxScore : 0;
            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, (int)(barW * pct), barH), Color.Gold);

            b.DrawString(Game1.smallFont, $"Score: {CurrentScore}/{MaxScore}",
                new Vector2(barX, barY - 20), Game1.textColor);
        }

        // Shared utility: draw a filled rounded rectangle
        protected static void DrawFilledRect(SpriteBatch b, Rectangle rect, Color color)
            => b.Draw(Game1.staminaRect, rect, color);
    }
}
