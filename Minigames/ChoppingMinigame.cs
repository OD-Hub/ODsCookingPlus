using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ODsCookingPlus.Minigames
{
    public class ChoppingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => _totalChops * 10;
        private const float DefaultTime = 18f;

        private float _knifeX = 0f;
        private int _direction = 1;
        private float _knifeSpeed;

        private int _totalChops;
        private int _chopsLanded = 0;
        private int _misses = 0;
        private const int MaxMisses = 5;

        private readonly List<(float min, float max)> _zones = new();
        private float _zoneTimer = 0f;
        private float _zoneLifetime;
        private bool _zoneVisible = false;
        private float _activeZoneMin, _activeZoneMax;

        private float _flashTimer = 0f;
        private bool _lastHit = false;

        // Animation
        private float _boardShake = 0f;
        private float _chopParticle = 0f;

        public ChoppingMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            _knifeSpeed = 0.55f + difficulty * 0.12f;
            _totalChops = 4 + (int)(difficulty * 2);
            _zoneLifetime = Math.Max(0.6f, 1.4f - difficulty * 0.15f);
            SpawnZone();
        }

        protected override string GetTitle() => $"Chopping: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            _knifeX += _direction * _knifeSpeed * delta;
            if (_knifeX >= 1f) { _knifeX = 1f; _direction = -1; }
            if (_knifeX <= 0f) { _knifeX = 0f; _direction = 1; }

            _zoneTimer -= delta;
            if (_zoneTimer <= 0)
                SpawnZone();

            if (_flashTimer > 0) _flashTimer -= delta;
            if (_boardShake > 0) _boardShake -= delta;
            if (_chopParticle > 0) _chopParticle -= delta;

            bool pressed = IsKeyJustPressed(Keys.Space) || IsMouseJustClicked();
            if (pressed)
            {
                if (_zoneVisible && _knifeX >= _activeZoneMin && _knifeX <= _activeZoneMax)
                {
                    _chopsLanded++;
                    CurrentScore += 10;
                    _flashTimer = 0.25f;
                    _lastHit = true;
                    _boardShake = 0.15f;
                    _chopParticle = 0.3f;
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("axe");
                    SpawnZone();
                    if (_chopsLanded >= _totalChops) Complete(CurrentScore);
                }
                else
                {
                    _misses++;
                    _flashTimer = 0.25f;
                    _lastHit = false;
                    CurrentScore = Math.Max(0, CurrentScore - 3);
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("cancel");
                    if (_misses >= MaxMisses) Complete(CurrentScore);
                }
            }
        }

        private void SpawnZone()
        {
            var rng = new Random();
            float zoneW = Math.Max(0.12f, 0.22f - Difficulty * 0.02f);
            float center = 0.15f + (float)rng.NextDouble() * 0.70f;
            _activeZoneMin = Math.Max(0.02f, center - zoneW / 2);
            _activeZoneMax = Math.Min(0.98f, center + zoneW / 2);
            _zoneVisible = true;
            _zoneTimer = _zoneLifetime;
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            float shakeOff = _boardShake > 0 ? MathF.Sin(_boardShake * 100f) * 4f : 0f;
            int shake = (int)shakeOff;

            // ── Cutting board ──────────────────────────────────────────────────
            int boardX = panel.X + 40 + shake;
            int boardY = panel.Y + 160;
            int boardW = panel.Width - 80;
            int boardH = 90;

            // Board body
            b.Draw(Game1.staminaRect, new Rectangle(boardX, boardY, boardW, boardH),
                new Color(180, 130, 80));

            // Board grain lines
            for (int i = 0; i < 10; i++)
            {
                int gy = boardY + 5 + i * 8;
                float grainAlpha = 0.3f + 0.3f * MathF.Sin(i * 3.7f);
                b.Draw(Game1.staminaRect,
                    new Rectangle(boardX + 5, gy, boardW - 10, 1),
                    new Color(160, 110, 60) * grainAlpha);
            }

            // ── Chop zone highlight ──────────────────────────────────────────
            if (_zoneVisible)
            {
                int zX = boardX + (int)(_activeZoneMin * boardW);
                int zW = (int)((_activeZoneMax - _activeZoneMin) * boardW);
                float pulse = 0.5f + 0.5f * MathF.Sin(
                    (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 200f);
                b.Draw(Game1.staminaRect, new Rectangle(zX, boardY, zW, boardH),
                    new Color(80, 220, 80) * (0.4f + 0.3f * pulse));
            }

            // ── Ingredient pieces on board ─────────────────────────────────────
            int foodPieces = Math.Max(1, _totalChops - _chopsLanded);
            int pieceW = Math.Min(40, boardW / (_totalChops + 1) - 4);

            for (int i = 0; i < foodPieces; i++)
            {
                int px = boardX + 20 + i * (pieceW + 6);
                SpriteDrawHelper.DrawIngredientSize(b, FoodName,
                    new Rectangle(px, boardY + 20, pieceW, 50));
            }

            // ── Knife ────────────────────────────────────────────────────────
            int knifeXPx = boardX + (int)(_knifeX * boardW) - 6;
            Color knifeColor = _flashTimer > 0
                ? (_lastHit ? Color.LimeGreen : Color.Red)
                : Color.Silver;

            // Knife handle
            b.Draw(Game1.staminaRect, new Rectangle(knifeXPx, boardY - 60 + shake, 14, 45),
                new Color(80, 50, 20));
            // Knife blade
            b.Draw(Game1.staminaRect, new Rectangle(knifeXPx - 2, boardY - 22 + shake, 18, 30),
                knifeColor);
            // Blade edge highlight
            b.Draw(Game1.staminaRect, new Rectangle(knifeXPx, boardY - 20 + shake, 4, 26),
                Color.White * 0.5f);

            // ── Chop particles ──────────────────────────────────────────────────
            if (_chopParticle > 0)
            {
                float t = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 100f;
                for (int i = 0; i < 3; i++)
                {
                    float px2 = knifeXPx + MathF.Cos(t + i * 2f) * 20f;
                    float py2 = boardY + MathF.Sin(t + i * 2f) * 15f;
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)px2, (int)py2, 4, 4),
                        new Color(180, 140, 80) * _chopParticle);
                }
            }

            // ── Stats ──────────────────────────────────────────────────────────
            int statsY = boardY + boardH + 16;
            b.DrawString(Game1.smallFont,
                $"Chops: {_chopsLanded}/{_totalChops}   Misses: {_misses}/{MaxMisses}",
                new Vector2(panel.X + 40, statsY), Game1.textColor);

            b.DrawString(Game1.smallFont,
                "Press SPACE when the knife is over the green zone!",
                new Vector2(panel.X + 40, statsY + 24), Game1.textColor);
        }
    }
}
