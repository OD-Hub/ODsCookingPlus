using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;

namespace ODsCookingPlus.Minigames
{
    /// <summary>
    /// Grinding Minigame
    /// ─────────────────
    /// A mortar and pestle. Ingredients inside need to be ground to a target consistency.
    /// Click/hold to grind – the pestle rotates and the ingredient gradually breaks down.
    /// The goal is to stop in the "perfect grind" zone (fine powder, not too coarse).
    /// </summary>
    public class GrindingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 14f;

        private float _grindProgress = 0f;
        private float _grindSpeed;

        private readonly float _perfectMin;
        private readonly float _perfectMax;
        private readonly float _goodMin;
        private readonly float _goodMax;

        private bool _grinding = false;
        private bool _committed = false;

        // Animation
        private float _pestleAngle = 0f;
        private float _pestleBounce = 0f;
        private float _particleTimer = 0f;
        private int _grindCount = 0;

        public GrindingMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            float zoneSize = Math.Max(0.12f, 0.20f - difficulty * 0.02f);
            float center = 0.60f;
            _perfectMin = Math.Clamp(center - zoneSize / 2, 0.2f, 0.7f);
            _perfectMax = Math.Clamp(center + zoneSize / 2, 0.3f, 0.85f);
            _goodMin = _perfectMin - 0.12f;
            _goodMax = _perfectMax + 0.12f;

            _grindSpeed = 0.25f + difficulty * 0.06f;
        }

        protected override string GetTitle() => $"Grinding: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            if (_committed) return;

            bool holding = Game1.isOneOfTheseKeysDown(Game1.oldKBState,
                new[] { new InputButton(Keys.Space) })
                || Game1.input.GetMouseState().LeftButton == ButtonState.Pressed;

            if (holding)
            {
                _grinding = true;
                _grindProgress += _grindSpeed * delta;
                _grindProgress = Math.Min(_grindProgress, 1f);
                _pestleAngle += delta * 8f;
                _pestleBounce = 0.15f;
                _particleTimer += delta;
                _grindCount++;

                if (_particleTimer > 0.1f)
                {
                    _particleTimer = 0;
                }
            }
            else
            {
                _grinding = false;
                if (_pestleBounce > 0)
                    _pestleBounce -= delta * 4f;
            }

            // Commit on key release or click
            bool commit = IsKeyJustPressed(Keys.E) || IsKeyJustPressed(Keys.Enter);
            if (commit || _grindProgress >= 1f)
                CommitGrind();
        }

        private void CommitGrind()
        {
            if (_committed) return;
            _committed = true;

            int score;
            if (_grindProgress >= _perfectMin && _grindProgress <= _perfectMax)
            {
                score = 100;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("achievement");
            }
            else if (_grindProgress >= _goodMin && _grindProgress <= _goodMax)
            {
                score = 65;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("crystal");
            }
            else if (_grindProgress < _goodMin)
            {
                score = 30;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("cancel");
            }
            else
            {
                score = 0;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("breakingGlass");
            }

            CurrentScore = score;
            Complete(score);
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            int cx = panel.X + panel.Width / 2;
            int cy = panel.Y + 160;

            // ── Mortar (bowl shape) ──────────────────────────────────────────
            int mortarW = 160, mortarH = 100;
            // Outer mortar
            b.Draw(Game1.staminaRect, new Rectangle(cx - mortarW / 2, cy, mortarW, mortarH),
                new Color(140, 120, 100));
            b.Draw(Game1.staminaRect, new Rectangle(cx - mortarW / 2 + 8, cy + 10,
                mortarW - 16, mortarH - 10), new Color(160, 140, 120));
            // Inner bowl
            b.Draw(Game1.staminaRect, new Rectangle(cx - mortarW / 2 + 20, cy + 20,
                mortarW - 40, mortarH - 30), new Color(120, 100, 80));

            // ── Ingredient inside mortar ─────────────────────────────────────
            float ingredientScale = 1.8f - _grindProgress * 0.8f;
            int ingSize = (int)(40 * ingredientScale);
            if (ingSize > 8)
            {
                Color ingColor = Color.Lerp(Color.White, new Color(200, 180, 150), _grindProgress);
                SpriteDrawHelper.DrawIngredient(b, FoodName,
                    new Vector2(cx - ingSize / 2, cy + 30),
                    ingredientScale);
            }
            else
            {
                // Fine powder
                b.Draw(Game1.staminaRect,
                    new Rectangle(cx - 20, cy + 35, 40, 10),
                    new Color(200, 180, 150));
            }

            // ── Ground particles ────────────────────────────────────────────
            if (_grinding)
            {
                float t = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 100f;
                for (int i = 0; i < 4; i++)
                {
                    float px = cx + MathF.Cos(t + i * 1.5f) * 30f;
                    float py = cy + 20 + MathF.Sin(t * 1.3f + i * 2f) * 15f;
                    float alpha = _grindProgress > 0.2f ? 0.5f : 0.2f;
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)px, (int)py, 3, 3),
                        new Color(200, 180, 150) * alpha);
                }
            }

            // ── Pestle ──────────────────────────────────────────────────────
            float pestleAngleRad = _pestleAngle;
            float pestleLen = 70f;
            float pestleX = cx + MathF.Cos(pestleAngleRad) * pestleLen;
            float pestleY = cy + MathF.Sin(pestleAngleRad) * pestleLen - 60f;

            // Pestle handle
            b.Draw(Game1.staminaRect,
                new Rectangle(cx - 4, cy - 80, 8, 60),
                new Color(130, 100, 70));
            // Pestle tip (rounded)
            int tipOff = _grinding ? (int)(MathF.Sin(_pestleAngle * 4f) * 4f) : 0;
            SpriteDrawHelper.DrawCircle(b, cx, cy - 20 + tipOff, 12, new Color(180, 160, 140));

            // ── Grind meter ──────────────────────────────────────────────────
            int meterX = panel.X + 60;
            int meterY = panel.Y + 290;
            int meterW = panel.Width - 120;
            int meterH = 36;

            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, meterW, meterH),
                new Color(40, 40, 40));

            // Zones
            // Under-ground
            b.Draw(Game1.staminaRect,
                new Rectangle(meterX, meterY, (int)(_goodMin * meterW), meterH),
                new Color(100, 140, 200) * 0.5f);
            // Good zone
            int goodX = meterX + (int)(_goodMin * meterW);
            int goodW = (int)((_goodMax - _goodMin) * meterW);
            b.Draw(Game1.staminaRect, new Rectangle(goodX, meterY, goodW, meterH),
                new Color(80, 200, 80) * 0.5f);
            // Perfect zone (pulsing)
            int perfX = meterX + (int)(_perfectMin * meterW);
            int perfW = (int)((_perfectMax - _perfectMin) * meterW);
            float pulse = 0.6f + 0.4f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 250f);
            b.Draw(Game1.staminaRect, new Rectangle(perfX, meterY, perfW, meterH),
                new Color(255, 220, 0) * pulse);
            // Over-ground
            int overX = meterX + (int)(_goodMax * meterW);
            int overW = meterW - (int)(_goodMax * meterW);
            b.Draw(Game1.staminaRect, new Rectangle(overX, meterY, overW, meterH),
                new Color(200, 60, 0) * 0.5f);

            // Progress fill
            int fillW = (int)(_grindProgress * meterW);
            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, fillW, meterH),
                Color.White * 0.2f);

            // Needle
            int needleX = meterX + (int)(_grindProgress * meterW) - 3;
            b.Draw(Game1.staminaRect, new Rectangle(needleX, meterY - 8, 6, meterH + 16),
                Color.White);

            // Labels
            b.DrawString(Game1.tinyFont, "COARSE",
                new Vector2(meterX + 4, meterY + 10), Color.LightBlue);
            b.DrawString(Game1.tinyFont, "PERFECT",
                new Vector2(perfX + 4, meterY + 10), Color.Yellow);
            b.DrawString(Game1.tinyFont, "PASTE",
                new Vector2(overX + 4, meterY + 10), Color.OrangeRed);

            b.DrawString(Game1.smallFont, "Hold SPACE/Click to grind. Press E/Enter when it's just right!",
                new Vector2(panel.X + 30, meterY + 50), Game1.textColor);

            b.DrawString(Game1.smallFont, $"Grinds: {_grindCount}",
                new Vector2(panel.X + 30, meterY + 80), Game1.textColor);
        }
    }
}
