using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;

namespace ODsCookingPlus.Minigames
{
    public class FryingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 15f;

        private float _temp = 0.3f;
        private bool _heatOn = false;

        private float _zoneMin;
        private float _zoneMax;

        private float _scoreAccum = 0f;

        private Rectangle _gaugeRect;

        private readonly string _foodSpriteLabel;

        private float _inputCooldown = 0f;

        // Animation
        private float _sizzleTimer = 0f;
        private float _steamOffset = 0f;

        public FryingMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            float zoneSize = Math.Max(0.18f, 0.30f - difficulty * 0.04f);
            float center = 0.52f + (float)(new Random().NextDouble() * 0.12 - 0.06);
            _zoneMin = Math.Clamp(center - zoneSize / 2, 0.05f, 0.7f);
            _zoneMax = Math.Clamp(center + zoneSize / 2, 0.2f, 0.95f);

            _foodSpriteLabel = FoodSpriteHelper.GetLabel(foodName);
        }

        protected override string GetTitle() => $"Frying: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            _inputCooldown -= delta;
            bool space = Game1.isOneOfTheseKeysDown(Game1.oldKBState,
                new[] { new InputButton(Keys.Space) });
            bool click = Game1.input.GetMouseState().LeftButton == ButtonState.Pressed;

            if ((space || click) && _inputCooldown <= 0)
            {
                _heatOn = !_heatOn;
                _inputCooldown = 0.15f;
                if (ModEntry.Instance.Config.PlaySounds)
                    Game1.playSound(_heatOn ? "furnace" : "coin");
            }

            float heatRate = 0.18f * Difficulty;
            float coolRate = 0.12f * Difficulty;
            _temp += (_heatOn ? heatRate : -coolRate) * delta;
            _temp = Math.Clamp(_temp, 0f, 1f);

            bool inZone = _temp >= _zoneMin && _temp <= _zoneMax;
            if (inZone)
                _scoreAccum += 100f / TotalTime * delta;
            else if (_temp > _zoneMax + 0.15f)
                _scoreAccum -= 60f / TotalTime * delta;
            _scoreAccum = Math.Clamp(_scoreAccum, 0, 100);

            CurrentScore = (int)_scoreAccum;

            // Animation
            _sizzleTimer += delta;
            _steamOffset += delta * 0.5f;

            if (_temp >= 1.0f)
            {
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("breakingGlass");
                Complete(0);
            }
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            int panW = 200, panH = 80;
            int panX = panel.X + (panel.Width - panW) / 2;
            int panY = panel.Y + 120;
            var panRect = new Rectangle(panX, panY, panW, panH);

            // ── Steam particles ──────────────────────────────────────────────────
            if (_heatOn && _temp > 0.3f)
            {
                float steamIntensity = _temp * 0.6f;
                float t = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 200f;
                for (int i = 0; i < 3; i++)
                {
                    float sx = panX + 40 + i * 60 + MathF.Sin(t + i * 2f) * 15f;
                    float sy = panY - 10 + MathF.Sin(t * 0.7f + i * 3f) * 20f - 10f;
                    float alpha = steamIntensity * (0.3f + 0.3f * MathF.Sin(t + i));
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)sx, (int)sy, 16, 16),
                        new Color(200, 200, 200) * alpha);
                }
            }

            // ── Frying pan using SpriteDrawHelper ───────────────────────────────
            SpriteDrawHelper.DrawFryingPan(b, panRect, _heatOn ? new Color(70, 60, 60) : new Color(50, 50, 50));

            // ── Food ingredient drawn from object sprites ───────────────────────
            int foodSize = 48;
            int foodX = panX + (panW - foodSize) / 2;
            int foodY = panY + (panH - foodSize) / 2;

            // Food tint changes with heat
            Color foodTint = _heatOn
                ? Color.Lerp(Color.White, new Color(255, 160, 80), _temp * 0.6f)
                : Color.White;

            // Draw the food sprite
            SpriteDrawHelper.DrawIngredient(b, FoodName,
                new Vector2(foodX, foodY), 2.5f);

            // Sizzle spark particles on heat
            if (_heatOn && _temp > 0.4f)
            {
                float s = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 50f;
                for (int i = 0; i < 4; i++)
                {
                    float angle = s + i * MathF.PI / 2;
                    float dist = 20f + 10f * MathF.Sin(s * 1.3f + i);
                    int px = foodX + foodSize / 2 + (int)(MathF.Cos(angle) * dist);
                    int py = foodY + foodSize / 2 + (int)(MathF.Sin(angle) * dist);
                    float sparkAlpha = 0.5f + 0.5f * MathF.Sin(s * 2f + i);
                    b.Draw(Game1.staminaRect,
                        new Rectangle(px - 2, py - 2, 4, 4),
                        new Color(255, 200, 50) * sparkAlpha);
                }
            }

            // ── Heat indicator flame ───────────────────────────────────────────
            if (_heatOn)
            {
                float flicker = 0.8f + 0.2f * MathF.Sin(
                    (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 80f);
                b.DrawString(Game1.smallFont, "🔥",
                    new Vector2(panX + 50 + 8 * MathF.Sin(_steamOffset * 3f),
                                panY + panH + 4),
                    Color.White * flicker);
            }
            else
            {
                b.DrawString(Game1.smallFont, "🔥 OFF",
                    new Vector2(panX + 50, panY + panH + 4), new Color(100, 100, 100));
            }

            // ── Temperature gauge ─────────────────────────────────────────────
            int gaugeX = panel.X + 60;
            int gaugeY = panel.Y + 260;
            int gaugeW = panel.Width - 120;
            int gaugeH = 36;
            _gaugeRect = new Rectangle(gaugeX, gaugeY, gaugeW, gaugeH);

            b.Draw(Game1.staminaRect, _gaugeRect, new Color(30, 30, 30));

            // Cold → Hot gradient
            int mid = gaugeW / 2;
            for (int i = 0; i < gaugeW; i++)
            {
                float p = (float)i / gaugeW;
                var gradColor = Color.Lerp(new Color(100, 160, 255), new Color(255, 60, 30), p);
                b.Draw(Game1.staminaRect, new Rectangle(gaugeX + i, gaugeY, 1, gaugeH), gradColor * 0.3f);
            }

            // Sweet spot
            int zoneX = gaugeX + (int)(_zoneMin * gaugeW);
            int zoneW = (int)((_zoneMax - _zoneMin) * gaugeW);
            float pulse = 0.6f + 0.3f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 300f);
            b.Draw(Game1.staminaRect, new Rectangle(zoneX, gaugeY, zoneW, gaugeH),
                new Color(80, 220, 80) * pulse);

            // Needle
            int needleX = gaugeX + (int)(_temp * gaugeW) - 3;
            b.Draw(Game1.staminaRect, new Rectangle(needleX, gaugeY - 8, 6, gaugeH + 16),
                new Color(255, 255, 0));

            // Labels
            b.DrawString(Game1.smallFont, "COLD", new Vector2(gaugeX + 4, gaugeY + 8), Color.LightBlue);
            b.DrawString(Game1.smallFont, "HOT", new Vector2(gaugeX + gaugeW - 50, gaugeY + 8), Color.OrangeRed);
            b.DrawString(Game1.smallFont, "✓ SWEET SPOT",
                new Vector2(zoneX + 4, gaugeY - 22), new Color(80, 220, 80));

            // Score
            b.DrawString(Game1.smallFont, $"Score: {CurrentScore}",
                new Vector2(panel.X + 30, gaugeY + gaugeH + 16), Game1.textColor);

            b.DrawString(Game1.smallFont, "Press SPACE / Click to toggle heat",
                new Vector2(panel.X + 30, panel.Y + 340), Game1.textColor);
        }
    }

    internal static class FoodSpriteHelper
    {
        public static string GetLabel(string foodName) => foodName switch
        {
            "Fried Egg" => "Egg",
            "Omelet" => "Omelet",
            "Hashbrowns" => "Potato",
            "Crispy Bass" => "Largemouth Bass",
            "Fried Eel" => "Eel",
            "Spicy Eel" => "Eel",
            "Fried Mushroom" => "Common Mushroom",
            "Stir Fry" => "Kale",
            "Fish Taco" => "Tuna",
            "Pepper Poppers" => "Hot Pepper",
            "Fried Calamari" => "Squid",
            _ => foodName
        };
    }
}
