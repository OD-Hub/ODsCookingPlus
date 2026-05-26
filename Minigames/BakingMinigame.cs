using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;

namespace ODsCookingPlus.Minigames
{
    public class BakingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 20f;

        private float _bakingProgress = 0f;
        private float _bakeSpeed;

        private readonly float _perfectMin;
        private readonly float _perfectMax;
        private readonly float _goodMin;
        private readonly float _goodMax;

        private bool _ovenOpened = false;
        private float _resultScore = 0f;
        private string _resultText = "";
        private Color _resultColor = Color.White;

        // Animation
        private float _heatGlow = 0f;

        public BakingMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            float windowSize = Math.Max(0.08f, 0.15f - difficulty * 0.01f);
            float center = 0.75f + (float)(new Random().NextDouble() * 0.08f - 0.04f);
            _perfectMin = (float)(center - windowSize / 2);
            _perfectMax = (float)(center + windowSize / 2);
            _goodMin = _perfectMin - 0.1f;
            _goodMax = _perfectMax + 0.1f;

            _bakeSpeed = 0.045f * difficulty;
        }

        protected override string GetTitle() => $"Baking: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            if (_ovenOpened) return;

            _bakingProgress += _bakeSpeed * delta;
            _bakingProgress = Math.Min(_bakingProgress, 1f);
            _heatGlow += delta * 2f;

            bool pressed = IsKeyJustPressed(Keys.Space) || IsMouseJustClicked();
            if (pressed || _bakingProgress >= 1f)
            {
                _ovenOpened = true;

                if (_bakingProgress >= _perfectMin && _bakingProgress <= _perfectMax)
                {
                    _resultScore = 100;
                    _resultText = "PERFECT BAKE!";
                    _resultColor = Color.Gold;
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("achievement");
                }
                else if (_bakingProgress >= _goodMin && _bakingProgress <= _goodMax)
                {
                    _resultScore = 65;
                    _resultText = "Good bake!";
                    _resultColor = Color.LimeGreen;
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("crystal");
                }
                else if (_bakingProgress < _goodMin)
                {
                    _resultScore = 30;
                    _resultText = "Under-baked...";
                    _resultColor = Color.LightBlue;
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("cancel");
                }
                else
                {
                    _resultScore = 0;
                    _resultText = "BURNT!";
                    _resultColor = Color.OrangeRed;
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("breakingGlass");
                }

                CurrentScore = (int)_resultScore;
                Complete(CurrentScore);
            }
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            int ovenW = 220, ovenH = 180;
            int ovenX = panel.X + (panel.Width - ovenW) / 2;
            int ovenY = panel.Y + 80;

            // ── Oven body ──────────────────────────────────────────────────────
            SpriteDrawHelper.DrawOven(b, new Rectangle(ovenX, ovenY, ovenW, ovenH));

            // ── Oven glow (heat inside) ────────────────────────────────────────
            if (!_ovenOpened)
            {
                float glowAlpha = Math.Min(1f, _bakingProgress * 3f) * 0.5f;
                float pulse = 0.8f + 0.2f * MathF.Sin(_heatGlow);
                b.Draw(Game1.staminaRect,
                    new Rectangle(ovenX + 30, ovenY + 45, ovenW - 60, ovenH - 90),
                    new Color(255, 120, 0) * glowAlpha * pulse);

                // Heat waves
                if (_bakingProgress > 0.3f)
                {
                    float t = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 300f;
                    for (int i = 0; i < 3; i++)
                    {
                        float wy = ovenY + 55 + i * 20 + MathF.Sin(t + i * 1.5f) * 5f;
                        float waveAlpha = 0.15f * _bakingProgress * (0.5f + 0.5f * MathF.Sin(t * 2f + i));
                        b.Draw(Game1.staminaRect,
                            new Rectangle(ovenX + 40, (int)wy, ovenW - 80, 3),
                            new Color(255, 200, 100) * waveAlpha);
                    }
                }
            }

            // ── Food inside oven (visible through glass) ─────────────────────
            if (!_ovenOpened)
            {
                int foodSize = 32;
                int fx = ovenX + (ovenW - foodSize) / 2;
                int fy = ovenY + 55 + (ovenH - 90 - foodSize) / 2;

                Color foodColor = _bakingProgress > _goodMax
                    ? Color.Lerp(Color.White, new Color(80, 40, 20), Math.Min(1, (_bakingProgress - _goodMax) * 5))
                    : Color.Lerp(new Color(220, 200, 160), new Color(200, 160, 100), _bakingProgress);

                SpriteDrawHelper.DrawIngredient(b, FoodName, new Vector2(fx, fy), 1.8f);
            }
            else
            {
                // Show result inside the oven
                b.DrawString(Game1.smallFont, _resultText,
                    new Vector2(ovenX + (ovenW - Game1.smallFont.MeasureString(_resultText).X) / 2f,
                               ovenY + ovenH / 2 - 10),
                    _resultColor);
            }

            // ── Baking bar ─────────────────────────────────────────────────────
            int barX = panel.X + 60;
            int barY = panel.Y + 290;
            int barW = panel.Width - 120;
            int barH = 40;

            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, barW, barH), new Color(40, 40, 40));

            // Under-baked zone
            b.Draw(Game1.staminaRect, new Rectangle(barX, barY, (int)(_goodMin * barW), barH),
                new Color(100, 140, 200) * 0.5f);

            // Good zone
            int goodX = barX + (int)(_goodMin * barW);
            int goodW = (int)((_goodMax - _goodMin) * barW);
            b.Draw(Game1.staminaRect, new Rectangle(goodX, barY, goodW, barH),
                new Color(80, 200, 80) * 0.5f);

            // Perfect zone (pulsing)
            int perfX = barX + (int)(_perfectMin * barW);
            int perfW = (int)((_perfectMax - _perfectMin) * barW);
            float perfPulse = 0.6f + 0.4f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 250f);
            b.Draw(Game1.staminaRect, new Rectangle(perfX, barY, perfW, barH),
                new Color(255, 220, 0) * perfPulse);

            // Burnt zone
            int burntX = barX + (int)(_goodMax * barW);
            int burntW = barW - (int)(_goodMax * barW);
            b.Draw(Game1.staminaRect, new Rectangle(burntX, barY, burntW, barH),
                new Color(200, 60, 0) * 0.5f);

            // Progress needle
            if (!_ovenOpened)
            {
                int needleX = barX + (int)(_bakingProgress * barW) - 3;
                b.Draw(Game1.staminaRect, new Rectangle(needleX, barY - 10, 6, barH + 20), Color.White);
                // Needle glow
                b.Draw(Game1.staminaRect, new Rectangle(needleX - 2, barY - 12, 10, barH + 24),
                    Color.White * 0.2f);
            }

            // Labels
            b.DrawString(Game1.tinyFont, "RAW", new Vector2(barX + 4, barY + 12), Color.LightBlue);
            b.DrawString(Game1.tinyFont, "PERFECT", new Vector2(perfX + 2, barY + 12), Color.Yellow);
            b.DrawString(Game1.tinyFont, "BURNT", new Vector2(burntX + 4, barY + 12), Color.OrangeRed);

            // Instruction
            if (!_ovenOpened)
            {
                string instr = "Press SPACE when the needle is in the glowing PERFECT zone!";
                b.DrawString(Game1.smallFont, instr,
                    new Vector2(panel.X + 30, barY + barH + 16), Game1.textColor);
            }
        }
    }
}
