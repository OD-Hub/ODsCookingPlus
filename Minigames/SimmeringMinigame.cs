using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;
using System.Collections.Generic;

namespace ODsCookingPlus.Minigames
{
    public class SimmeringMinigame : BaseMinigameMenu
    {
        public override int MaxScore => _rounds * 20;
        private const float BaseTime = 18f;

        private readonly int _rounds;
        private int _currentRound;
        private float _temperature;
        private float _phase;
        private readonly float _phaseSpeed;
        private float _zoneMin;
        private float _zoneMax;
        private bool _roundCompleted;
        private float _flashTimer;
        private bool _lastClickSuccess;
        private int _accumulatedScore;
        private readonly List<SteamParticle> _steamParticles;
        private readonly List<SplashParticle> _splashParticles;
        private readonly Random _rng;

        private Vector2 _potCenter;
        private bool _layoutReady;

        public SimmeringMinigame(IModHelper helper, float difficulty, string foodName, int ingredientCount)
            : base(helper, difficulty, foodName, BaseTime / Math.Max(0.5f, difficulty))
        {
            _rng = new Random();
            _steamParticles = new List<SteamParticle>();
            _splashParticles = new List<SplashParticle>();

            _rounds = Math.Clamp(ingredientCount, 4, 6);
            _currentRound = 0;
            _accumulatedScore = 0;

            _phase = 0f;
            _phaseSpeed = 1.2f + difficulty * 0.3f;

            GenerateRound();
        }

        protected override string GetTitle() => "Simmer to Perfection";

        private void GenerateRound()
        {
            float zoneSize = Math.Max(0.10f, 0.22f - _currentRound * 0.02f - Difficulty * 0.015f);
            float center = 0.3f + (float)_rng.NextDouble() * 0.4f;
            _zoneMin = Math.Clamp(center - zoneSize / 2f, 0.05f, 0.6f);
            _zoneMax = Math.Clamp(center + zoneSize / 2f, 0.30f, 0.95f);
            _roundCompleted = false;
            _flashTimer = 0f;
        }

        private void SpawnSteamParticle()
        {
            var p = new SteamParticle();
            p.X = _potCenter.X + (float)(_rng.NextDouble() - 0.5) * 80f;
            p.Y = _potCenter.Y - 30;
            p.VY = -(30f + (float)_rng.NextDouble() * 40f);
            p.Alpha = 0.25f + (float)_rng.NextDouble() * 0.35f;
            p.Life = 0.8f + (float)_rng.NextDouble() * 0.6f;
            p.MaxLife = p.Life;
            p.Size = 4 + (int)(_rng.NextDouble() * 8);
            _steamParticles.Add(p);
        }

        private void SpawnSplashParticles()
        {
            for (int i = 0; i < 6; i++)
            {
                var p = new SplashParticle();
                p.X = _potCenter.X + (float)(_rng.NextDouble() - 0.5) * 60f;
                p.Y = _potCenter.Y - 20;
                p.VX = (float)(_rng.NextDouble() - 0.5) * 120f;
                p.VY = -(float)(_rng.NextDouble() * 80f + 40f);
                p.Alpha = 0.8f;
                p.Life = 0.3f + (float)_rng.NextDouble() * 0.2f;
                p.MaxLife = p.Life;
                p.Size = 3 + (int)(_rng.NextDouble() * 3);
                _splashParticles.Add(p);
            }
        }

        protected override void OnUpdate(float delta)
        {
            if (!_layoutReady)
            {
                var panel = PanelRect;
                _potCenter = new Vector2(panel.X + panel.Width / 2f - 60, panel.Y + 220);
                _layoutReady = true;
            }

            if (_flashTimer > 0f)
                _flashTimer -= delta;

            if (_roundCompleted)
            {
                if (_flashTimer <= 0f)
                {
                    _currentRound++;
                    if (_currentRound >= _rounds)
                    {
                        Complete(_accumulatedScore);
                        return;
                    }
                    GenerateRound();
                }
            }
            else
            {
                _phase += _phaseSpeed * delta;
                float noise = (float)(_rng.NextDouble() - 0.5) * 0.08f;
                _temperature = 0.5f + 0.45f * MathF.Sin(_phase) + noise;
                _temperature = Math.Clamp(_temperature, 0f, 1f);

                if (IsMouseJustClicked())
                {
                    bool inZone = _temperature >= _zoneMin && _temperature <= _zoneMax;
                    if (inZone)
                    {
                        _accumulatedScore += 20;
                        _lastClickSuccess = true;
                        _flashTimer = 0.5f;
                        _roundCompleted = true;
                        if (ModEntry.Instance.Config.PlaySounds)
                            Game1.playSound("coin");
                    }
                    else
                    {
                        _accumulatedScore = Math.Max(0, _accumulatedScore - 5);
                        _lastClickSuccess = false;
                        _flashTimer = 0.4f;
                        SpawnSplashParticles();
                        if (ModEntry.Instance.Config.PlaySounds)
                            Game1.playSound("cancel");
                    }
                }
            }

            // Steam
            float intensity = 0.2f + _temperature * 1.2f;
            for (int i = _steamParticles.Count - 1; i >= 0; i--)
            {
                var p = _steamParticles[i];
                p.Y += p.VY * delta;
                p.Life -= delta;
                p.Alpha = Math.Max(0f, (p.Life / p.MaxLife) * 0.5f);
                if (p.Life <= 0f)
                    _steamParticles.RemoveAt(i);
            }

            float spawnRate = intensity * delta * 10f;
            int spawnCount = (int)spawnRate;
            if (_rng.NextDouble() < spawnRate - spawnCount)
                spawnCount++;
            for (int i = 0; i < spawnCount; i++)
                SpawnSteamParticle();

            // Splashes
            for (int i = _splashParticles.Count - 1; i >= 0; i--)
            {
                var p = _splashParticles[i];
                p.X += p.VX * delta;
                p.Y += p.VY * delta;
                p.VY += 200f * delta;
                p.Life -= delta;
                p.Alpha = Math.Max(0f, p.Life / p.MaxLife);
                if (p.Life <= 0f)
                    _splashParticles.RemoveAt(i);
            }

            CurrentScore = _accumulatedScore;
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            _potCenter = new Vector2(panel.X + panel.Width / 2f - 60, panel.Y + 220);
            int potWidth = 180;
            int potHeight = 120;
            var potRect = new Rectangle(
                (int)_potCenter.X - potWidth / 2,
                (int)_potCenter.Y - potHeight / 2,
                potWidth,
                potHeight);

            Color liquidColor = GetLiquidColor(_temperature);

            // Steam behind pot
            DrawSteam(b);

            // Pot
            SpriteDrawHelper.DrawPot(b, potRect, liquidColor);

            // Splashes
            DrawSplashes(b);

            // Flash overlay
            if (_flashTimer > 0f)
            {
                float flashAlpha = Math.Min(1f, _flashTimer / 0.4f);
                Color flashColor = _lastClickSuccess
                    ? Color.Gold * flashAlpha * 0.5f
                    : Color.Red * flashAlpha * 0.4f;
                b.Draw(Game1.staminaRect, potRect, flashColor);
            }

            // Temperature gauge (vertical right side)
            int gaugeX = panel.X + panel.Width - 75;
            int gaugeY = panel.Y + 100;
            int gaugeW = 40;
            int gaugeH = panel.Height - 220;
            var gaugeBg = new Rectangle(gaugeX, gaugeY, gaugeW, gaugeH);

            b.Draw(Game1.staminaRect, gaugeBg, new Color(30, 30, 30));

            for (int i = 0; i < gaugeH; i++)
            {
                float t = 1f - (float)i / gaugeH;
                Color gradColor = GetLiquidColor(t) * 0.2f;
                b.Draw(Game1.staminaRect,
                    new Rectangle(gaugeX, gaugeY + i, gaugeW, 1),
                    gradColor);
            }

            int zoneTop = gaugeY + (int)((1f - _zoneMax) * gaugeH);
            int zoneBot = gaugeY + (int)((1f - _zoneMin) * gaugeH);
            float pulse = 0.5f + 0.4f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 300f);
            b.Draw(Game1.staminaRect,
                new Rectangle(gaugeX, zoneTop, gaugeW, zoneBot - zoneTop),
                new Color(80, 220, 80) * pulse);

            b.DrawString(Game1.tinyFont, "IDEAL",
                new Vector2(gaugeX - 12, zoneTop - 16),
                new Color(80, 220, 80));

            int needleY = gaugeY + (int)((1f - _temperature) * gaugeH);
            b.Draw(Game1.staminaRect,
                new Rectangle(gaugeX - 6, needleY - 2, gaugeW + 12, 4),
                Color.Yellow);

            b.DrawString(Game1.tinyFont, "HOT",
                new Vector2(gaugeX, gaugeY + 4), Color.OrangeRed * 0.7f);
            b.DrawString(Game1.tinyFont, "COLD",
                new Vector2(gaugeX, gaugeY + gaugeH - 20), Color.LightBlue * 0.7f);

            // Round info
            b.DrawString(Game1.smallFont,
                $"Round {_currentRound + 1} / {_rounds}",
                new Vector2(panel.X + 30, panel.Y + 30),
                Game1.textColor);

            // Instructions
            string instr = _roundCompleted
                ? (_lastClickSuccess ? "Ingredient added!" : "Too early or too late!")
                : "Click when the needle is in the green zone!";
            Color instrColor = _lastClickSuccess ? Color.Gold : Game1.textColor;
            b.DrawString(Game1.smallFont, instr,
                new Vector2(panel.X + 30, panel.Y + panel.Height - 80),
                instrColor);
        }

        private Color GetLiquidColor(float temp)
        {
            if (temp < 0.25f)
            {
                float t = temp / 0.25f;
                return Color.Lerp(new Color(100, 140, 255), new Color(120, 200, 140), t);
            }
            if (temp < 0.50f)
            {
                float t = (temp - 0.25f) / 0.25f;
                return Color.Lerp(new Color(120, 200, 140), new Color(220, 180, 60), t);
            }
            if (temp < 0.75f)
            {
                float t = (temp - 0.50f) / 0.25f;
                return Color.Lerp(new Color(220, 180, 60), new Color(240, 120, 40), t);
            }
            float s = (temp - 0.75f) / 0.25f;
            return Color.Lerp(new Color(240, 120, 40), new Color(200, 40, 40), s);
        }

        private void DrawSteam(SpriteBatch b)
        {
            foreach (var p in _steamParticles)
            {
                if (p.Alpha > 0f)
                {
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)p.X, (int)p.Y, p.Size, p.Size),
                        new Color(220, 220, 220) * p.Alpha);
                }
            }
        }

        private void DrawSplashes(SpriteBatch b)
        {
            foreach (var p in _splashParticles)
            {
                if (p.Alpha > 0f)
                {
                    b.Draw(Game1.staminaRect,
                        new Rectangle((int)p.X, (int)p.Y, p.Size, p.Size),
                        new Color(100, 180, 255) * p.Alpha);
                }
            }
        }

        private class SteamParticle
        {
            public float X, Y, VY, Alpha, Life, MaxLife;
            public int Size;
        }

        private class SplashParticle
        {
            public float X, Y, VX, VY, Alpha, Life, MaxLife;
            public int Size;
        }
    }
}
