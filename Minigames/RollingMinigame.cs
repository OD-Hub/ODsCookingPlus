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
    /// Rolling Minigame
    /// ────────────────
    /// Roll out dough/batter with a rolling pin.
    /// Move the mouse left and right across the dough to flatten it.
    /// A thickness meter shows progress – stop in the "just right" zone.
    /// </summary>
    public class RollingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 12f;

        private float _rollProgress = 0f;
        private float _rollSpeed;
        private float _pinX = 0.5f;
        private int _pinDir = 1;
        private float _pinSpeed;

        private readonly float _perfectMin;
        private readonly float _perfectMax;
        private readonly float _goodMin;
        private readonly float _goodMax;

        private bool _committed = false;
        private int _rollCount = 0;

        // Animation
        private float _dustParticle = 0f;

        public RollingMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            float zoneSize = Math.Max(0.12f, 0.20f - difficulty * 0.02f);
            float center = 0.55f;
            _perfectMin = Math.Clamp(center - zoneSize / 2, 0.2f, 0.7f);
            _perfectMax = Math.Clamp(center + zoneSize / 2, 0.3f, 0.85f);
            _goodMin = _perfectMin - 0.15f;
            _goodMax = _perfectMax + 0.15f;

            _rollSpeed = 0.20f + difficulty * 0.05f;
            _pinSpeed = 0.6f + difficulty * 0.1f;
        }

        protected override string GetTitle() => $"Rolling: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            if (_committed) return;

            bool moving = Game1.isOneOfTheseKeysDown(Game1.oldKBState,
                new[] { new InputButton(Keys.Space) })
                || Game1.input.GetMouseState().LeftButton == ButtonState.Pressed;

            if (moving)
            {
                _pinX += _pinDir * _pinSpeed * delta;
                if (_pinX >= 0.9f) { _pinX = 0.9f; _pinDir = -1; _rollCount++; }
                if (_pinX <= 0.1f) { _pinX = 0.1f; _pinDir = 1; _rollCount++; }

                _rollProgress += _rollSpeed * delta * (1f + 0.3f * MathF.Sin(_pinX * MathF.PI));
                _rollProgress = Math.Min(_rollProgress, 1f);
                _dustParticle += delta;
            }

            if (_dustParticle > 0) _dustParticle -= delta * 0.5f;

            bool commit = IsKeyJustPressed(Keys.E) || IsKeyJustPressed(Keys.Enter);
            if (commit || _rollProgress >= 1f)
                CommitRoll();
        }

        private void CommitRoll()
        {
            if (_committed) return;
            _committed = true;

            int score;
            if (_rollProgress >= _perfectMin && _rollProgress <= _perfectMax)
            {
                score = 100;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("achievement");
            }
            else if (_rollProgress >= _goodMin && _rollProgress <= _goodMax)
            {
                score = 65;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("crystal");
            }
            else if (_rollProgress < _goodMin)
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

            // ── Dough on board ────────────────────────────────────────────────
            int doughW = 260;
            int doughH = 40 + (int)((1f - _rollProgress) * 60f);
            int doughX = cx - doughW / 2;
            int doughY = panel.Y + 150;

            // Board
            b.Draw(Game1.staminaRect, new Rectangle(doughX - 20, doughY - 10,
                doughW + 40, doughH + 60), new Color(180, 130, 80));

            // Dough
            Color doughColor = Color.Lerp(new Color(220, 200, 160), new Color(200, 180, 140),
                _rollProgress);
            b.Draw(Game1.staminaRect, new Rectangle(doughX, doughY + 40 - doughH / 2,
                doughW, Math.Max(12, doughH)), doughColor);

            // Dough texture dots
            float t = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 200f;
            for (int i = 0; i < 8; i++)
            {
                float dx = doughX + 20 + i * 30 + MathF.Sin(t + i) * 8f;
                float dy = doughY + MathF.Cos(t * 0.7f + i * 2f) * 5f + 15;
                b.Draw(Game1.staminaRect,
                    new Rectangle((int)dx, (int)dy, 4, 4),
                    new Color(190, 170, 140) * 0.5f);
            }

            // ── Rolling pin ──────────────────────────────────────────────────
            int pinX = doughX + (int)(_pinX * doughW);
            int pinY = doughY - 12;

            // Pin body
            b.Draw(Game1.staminaRect, new Rectangle(pinX - 40, pinY, 80, 16),
                new Color(180, 140, 100));
            b.Draw(Game1.staminaRect, new Rectangle(pinX - 38, pinY + 2, 76, 12),
                new Color(200, 170, 130));

            // Pin handles
            b.Draw(Game1.staminaRect, new Rectangle(pinX - 48, pinY + 2, 10, 12),
                new Color(120, 90, 60));
            b.Draw(Game1.staminaRect, new Rectangle(pinX + 38, pinY + 2, 10, 12),
                new Color(120, 90, 60));

            // ── Flour dust particles ─────────────────────────────────────────
            if (_dustParticle > 0)
            {
                float dt = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 100f;
                for (int i = 0; i < 5; i++)
                {
                    float dx2 = pinX + MathF.Cos(dt + i * 1.8f) * 30f;
                    float dy2 = doughY + doughH + MathF.Sin(dt * 0.5f + i) * 15f;
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)dx2, (int)dy2, 3, 3),
                        Color.White * 0.6f);
                }
            }

            // ── Thickness meter ──────────────────────────────────────────────
            int meterX = panel.X + 60;
            int meterY = panel.Y + 280;
            int meterW = panel.Width - 120;
            int meterH = 36;

            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, meterW, meterH),
                new Color(40, 40, 40));

            // Zones
            b.Draw(Game1.staminaRect,
                new Rectangle(meterX, meterY, (int)(_goodMin * meterW), meterH),
                new Color(100, 140, 200) * 0.5f);
            int goodX = meterX + (int)(_goodMin * meterW);
            int goodW = (int)((_goodMax - _goodMin) * meterW);
            b.Draw(Game1.staminaRect, new Rectangle(goodX, meterY, goodW, meterH),
                new Color(80, 200, 80) * 0.5f);
            int perfX = meterX + (int)(_perfectMin * meterW);
            int perfW = (int)((_perfectMax - _perfectMin) * meterW);
            float pulse = 0.6f + 0.4f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 250f);
            b.Draw(Game1.staminaRect, new Rectangle(perfX, meterY, perfW, meterH),
                new Color(255, 220, 0) * pulse);
            int overX = meterX + (int)(_goodMax * meterW);
            int overW = meterW - (int)(_goodMax * meterW);
            b.Draw(Game1.staminaRect, new Rectangle(overX, meterY, overW, meterH),
                new Color(200, 60, 0) * 0.5f);

            // Fill
            int fillW = (int)(_rollProgress * meterW);
            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, fillW, meterH),
                Color.White * 0.2f);

            // Needle
            int needleX = meterX + (int)(_rollProgress * meterW) - 3;
            b.Draw(Game1.staminaRect, new Rectangle(needleX, meterY - 8, 6, meterH + 16),
                Color.White);

            b.DrawString(Game1.tinyFont, "THICK",
                new Vector2(meterX + 4, meterY + 10), Color.LightBlue);
            b.DrawString(Game1.tinyFont, "✓ PERFECT",
                new Vector2(perfX + 4, meterY + 10), Color.Yellow);
            b.DrawString(Game1.tinyFont, "THIN",
                new Vector2(overX + 4, meterY + 10), Color.OrangeRed);

            b.DrawString(Game1.smallFont,
                "Hold SPACE/Click to roll. Press E/Enter when thickness is just right!",
                new Vector2(panel.X + 30, meterY + 50), Game1.textColor);

            b.DrawString(Game1.smallFont, $"Rolls: {_rollCount}",
                new Vector2(panel.X + 30, meterY + 80), Game1.textColor);
        }
    }
}
