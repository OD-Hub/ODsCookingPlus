using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;

namespace ODsCookingPlus.Minigames
{
    public class SeasoningMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 10f;

        private float _seasoningLevel = 0f;
        private float _fillPerTap;

        private readonly float _zoneMin;
        private readonly float _zoneMax;

        private float _shakerWobble = 0f;
        private float _tapFlash = 0f;
        private int _tapCount = 0;

        private bool _committed = false;

        // Animation
        private readonly Particle[] _particles = new Particle[20];
        private int _nextParticle = 0;
        private float _shakeAnim = 0f;

        public SeasoningMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            float zoneW = Math.Max(0.12f, 0.25f - difficulty * 0.02f);
            float center = 0.50f + (float)(new Random().NextDouble() * 0.20 - 0.10);
            _zoneMin = Math.Clamp(center - zoneW / 2, 0.15f, 0.65f);
            _zoneMax = Math.Clamp(center + zoneW / 2, 0.30f, 0.85f);
            _fillPerTap = Math.Max(0.03f, 0.07f - difficulty * 0.005f);

            for (int i = 0; i < _particles.Length; i++)
                _particles[i] = new Particle();
        }

        protected override string GetTitle() => $"Seasoning: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            if (_committed) return;

            _shakerWobble = Math.Max(0, _shakerWobble - delta * 6f);
            _tapFlash = Math.Max(0, _tapFlash - delta * 4f);
            _shakeAnim += delta;

            // Update particles
            foreach (var p in _particles)
            {
                if (p.Active)
                {
                    p.X += p.VX * delta;
                    p.Y += p.VY * delta;
                    p.VY += 120f * delta;
                    p.Life -= delta;
                    if (p.Life <= 0) p.Active = false;
                }
            }

            bool pressed = IsKeyJustPressed(Keys.Space) || IsMouseJustClicked();
            if (pressed)
            {
                _tapCount++;
                _seasoningLevel += _fillPerTap;
                _seasoningLevel = Math.Min(_seasoningLevel, 1f);
                _shakerWobble = 0.3f;
                _tapFlash = 1f;
                _shakeAnim += 0.5f;

                // Emit seasoning particles
                EmitParticles();

                if (ModEntry.Instance.Config.PlaySounds)
                    Game1.playSound("shiny4");

                if (_seasoningLevel >= 1f)
                {
                    CommitSeasoning();
                    return;
                }
            }

            bool commit = IsKeyJustPressed(Keys.E) || IsKeyJustPressed(Keys.Enter);
            if (commit) CommitSeasoning();
        }

        private void EmitParticles()
        {
            var rng = new Random();
            for (int i = 0; i < 3; i++)
            {
                var p = _particles[_nextParticle % _particles.Length];
                _nextParticle++;
                p.Active = true;
                p.X = PanelRect.X + PanelRect.Width / 2f + (float)(rng.NextDouble() - 0.5) * 40f;
                p.Y = PanelRect.Y + 100;
                p.VX = (float)(rng.NextDouble() - 0.5) * 100f;
                p.VY = (float)(-rng.NextDouble() * 80f - 20f);
                p.Life = 0.6f + (float)rng.NextDouble() * 0.4f;
            }
        }

        private void CommitSeasoning()
        {
            if (_committed) return;
            _committed = true;

            int score;
            if (_seasoningLevel >= _zoneMin && _seasoningLevel <= _zoneMax)
            {
                score = 100;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("achievement");
            }
            else if (_seasoningLevel < _zoneMin)
            {
                float pct = _seasoningLevel / _zoneMin;
                score = (int)(pct * 60);
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("cancel");
            }
            else
            {
                float over = (_seasoningLevel - _zoneMax) / (1f - _zoneMax);
                score = (int)(Math.Max(0, 50 - over * 50));
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("cancel");
            }

            Complete(score);
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            int cx = panel.X + panel.Width / 2;

            // ── Shaker ───────────────────────────────────────────────────────
            float wobble = _shakerWobble * 20 * MathF.Sin(_shakeAnim * 30f);
            int shakerX = cx - 20 + (int)wobble;
            int shakerY = panel.Y + 80;

            // Shaker body
            b.Draw(Game1.staminaRect, new Rectangle(shakerX, shakerY, 40, 90),
                new Color(240, 240, 220));
            // Shaker cap
            b.Draw(Game1.staminaRect, new Rectangle(shakerX - 2, shakerY - 12, 44, 16),
                new Color(200, 60, 60));
            // Shaker label
            b.DrawString(Game1.tinyFont, "SALT",
                new Vector2(shakerX + 6, shakerY + 35), new Color(150, 120, 80));

            // Shaker holes (top)
            for (int i = 0; i < 4; i++)
            {
                b.Draw(Game1.staminaRect,
                    new Rectangle(shakerX + 10 + i * 7, shakerY - 6, 3, 3),
                    new Color(100, 60, 60));
            }

            // ── Seasoning particles ──────────────────────────────────────────
            foreach (var p in _particles)
            {
                if (p.Active)
                {
                    float alpha = Math.Min(1, p.Life * 2);
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)p.X - 2, (int)p.Y - 2, 4, 4),
                        Color.White * alpha);
                }
            }

            // ── Dish ──────────────────────────────────────────────────────────
            int dishX = panel.X + (panel.Width - 180) / 2;
            int dishY = panel.Y + 200;
            SpriteDrawHelper.DrawBowlSide(b,
                new Rectangle(dishX, dishY, 180, 40));

            // Draw food on dish
            SpriteDrawHelper.DrawIngredient(b, FoodName,
                new Vector2(dishX + 70, dishY - 10), 1.4f);

            // ── Seasoning meter ────────────────────────────────────────────────
            int meterX = panel.X + 60;
            int meterY = panel.Y + 280;
            int meterW = panel.Width - 120;
            int meterH = 40;

            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, meterW, meterH), new Color(40, 40, 40));

            // Zone highlight with pulse
            int zoneXc = meterX + (int)(_zoneMin * meterW);
            int zoneWc = (int)((_zoneMax - _zoneMin) * meterW);
            float pulse = 0.6f + 0.4f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 300f);
            b.Draw(Game1.staminaRect, new Rectangle(zoneXc, meterY, zoneWc, meterH),
                new Color(80, 220, 80) * pulse);

            // Fill
            Color fillCol = _seasoningLevel > _zoneMax ? Color.OrangeRed
                          : _seasoningLevel >= _zoneMin ? Color.LimeGreen
                          : new Color(200, 220, 255);
            b.Draw(Game1.staminaRect,
                new Rectangle(meterX, meterY, (int)(_seasoningLevel * meterW), meterH),
                fillCol * 0.85f);

            // Labels
            b.DrawString(Game1.tinyFont, "BLAND", new Vector2(meterX + 4, meterY + 12), Color.LightBlue);
            b.DrawString(Game1.tinyFont, "JUST RIGHT", new Vector2(zoneXc + 4, meterY + 12), Color.LimeGreen);
            b.DrawString(Game1.tinyFont, "TOO SALTY", new Vector2(meterX + meterW - 80, meterY + 12), Color.OrangeRed);

            b.DrawString(Game1.smallFont, $"Taps: {_tapCount}",
                new Vector2(meterX, meterY + 50), Game1.textColor);

            b.DrawString(Game1.smallFont,
                "Press SPACE to shake seasoning. Press E/Enter when it looks right!",
                new Vector2(panel.X + 20, meterY + 80), Game1.textColor);
        }

        private class Particle
        {
            public bool Active;
            public float X, Y, VX, VY, Life;
        }
    }
}
