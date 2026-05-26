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
    public class CatchingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => _recipe.Count * 15;

        private const float DefaultTime = 20f;
        private const int PotWidth = 160;
        private const int PotHeight = 30;
        private const int CatchZoneHeight = 44;

        private readonly List<string> _recipe;
        private readonly List<CatchableIngredient> _falling = new();
        private readonly Dictionary<string, int> _needed = new();
        private readonly int _totalWaves;
        private readonly int _spawnsPerWave;
        private readonly float _spawnInterval;
        private readonly float _potSpeed;

        private float _potX;
        private int _currentWave;
        private int _spawnsThisWave;
        private float _spawnTimer;
        private float _flashTimer;
        private bool _lastHitCorrect;
        private Vector2? _flashPosition;
        private float _interWaveTimer;

        private readonly Random _rng = new();

        public CatchingMinigame(IModHelper helper, float difficulty, string foodName, int ingredientCount)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            _recipe = IngredientHelper.GetRecipeIngredients(foodName, ingredientCount);
            foreach (var ing in _recipe)
            {
                _needed.TryGetValue(ing, out int c);
                _needed[ing] = c + 1;
            }

            _totalWaves = Math.Clamp(3 + (int)(difficulty * 1.5f), 3, 5);
            int correctPerWave = (int)Math.Ceiling((float)_recipe.Count / _totalWaves);
            _spawnsPerWave = correctPerWave + 2 + (int)difficulty;
            _spawnInterval = Math.Max(0.5f, 1.2f - difficulty * 0.1f);
            _potSpeed = 300f + difficulty * 80f;
            _potX = PanelWidth / 2f;
        }

        protected override string GetTitle() => $"Catch Ingredients: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            if (_currentWave >= _totalWaves)
            {
                Complete(CurrentScore);
                return;
            }

            if (_interWaveTimer > 0f)
            {
                _interWaveTimer -= delta;
                return;
            }

            var panel = PanelRect;

            HandlePotInput(delta, panel);
            UpdateFalling(delta, panel);
            HandleSpawn(delta, panel);
            HandleFlash(delta);

            if (_caughtAllNeeded)
                Complete(CurrentScore + 30);
        }

        private bool _caughtAllNeeded => _needed.Count == 0;

        private void HandlePotInput(float delta, Rectangle panel)
        {
            var kState = Game1.GetKeyboardState();
            if (kState.IsKeyDown(Keys.A) || kState.IsKeyDown(Keys.Left))
                _potX -= _potSpeed * delta;
            if (kState.IsKeyDown(Keys.D) || kState.IsKeyDown(Keys.Right))
                _potX += _potSpeed * delta;

            float minX = panel.X + 40 + PotWidth / 2f;
            float maxX = panel.X + panel.Width - 40 - PotWidth / 2f;
            _potX = Math.Clamp(_potX, minX, maxX);
        }

        private void HandleSpawn(float delta, Rectangle panel)
        {
            if (_spawnsThisWave >= _spawnsPerWave)
                return;

            _spawnTimer += delta;
            if (_spawnTimer >= _spawnInterval)
            {
                _spawnTimer = 0f;
                SpawnIngredient(panel);
            }
        }

        private void SpawnIngredient(Rectangle panel)
        {
            _spawnsThisWave++;

            string name;
            bool isCorrect;

            if (_needed.Count > 0 && _rng.NextDouble() < 0.6)
            {
                var keys = _needed.Keys.ToList();
                name = keys[_rng.Next(keys.Count)];
                isCorrect = true;
            }
            else
            {
                name = IngredientHelper.GetRandomIngredient();
                if (_needed.ContainsKey(name))
                {
                    for (int i = 0; i < 5; i++)
                    {
                        string alt = IngredientHelper.GetRandomIngredient();
                        if (!_needed.ContainsKey(alt))
                        { name = alt; break; }
                    }
                }
                isCorrect = _needed.ContainsKey(name);
            }

            float x = panel.X + 60 + (float)_rng.NextDouble() * (panel.Width - 120);
            _falling.Add(new CatchableIngredient(name, x, panel.Y + 60, isCorrect));
        }

        private void UpdateFalling(float delta, Rectangle panel)
        {
            float fallSpeed = 100f + _currentWave * 25f + Difficulty * 20f;
            int potCY = panel.Y + panel.Height - 80;
            int potCX = (int)_potX;
            var potRect = new Rectangle(potCX - PotWidth / 2, potCY - PotHeight / 2, PotWidth, PotHeight);
            var catchRect = new Rectangle(potRect.X, potRect.Y - CatchZoneHeight + PotHeight, PotWidth, CatchZoneHeight);

            foreach (var ing in _falling)
                ing.Y += fallSpeed * delta;

            var caught = new List<CatchableIngredient>();
            var missed = new List<CatchableIngredient>();

            foreach (var ing in _falling)
            {
                if (ing.HitBox.Intersects(catchRect))
                    caught.Add(ing);
                else if (ing.Y > panel.Y + panel.Height - 40)
                    missed.Add(ing);
            }

            foreach (var ing in caught)
            {
                _falling.Remove(ing);
                bool isCorrect = _needed.ContainsKey(ing.Name);
                if (isCorrect)
                {
                    _needed[ing.Name]--;
                    if (_needed[ing.Name] <= 0)
                        _needed.Remove(ing.Name);
                    CurrentScore += 15;
                    _lastHitCorrect = true;
                }
                else
                {
                    CurrentScore = Math.Max(0, CurrentScore - 5);
                    _lastHitCorrect = false;
                }
                _flashTimer = 0.3f;
                _flashPosition = new Vector2(ing.X, ing.Y);
                if (ModEntry.Instance.Config.PlaySounds)
                    Game1.playSound(isCorrect ? "coin" : "cancel");
            }

            foreach (var ing in missed)
            {
                _falling.Remove(ing);
                CurrentScore = Math.Max(0, CurrentScore - 5);
                _flashTimer = 0.3f;
                _lastHitCorrect = false;
                _flashPosition = new Vector2(ing.X, panel.Y + panel.Height - 40);
                if (ModEntry.Instance.Config.PlaySounds)
                    Game1.playSound("cancel");
            }

            if (_spawnsThisWave >= _spawnsPerWave && _falling.Count == 0)
            {
                _currentWave++;
                _spawnsThisWave = 0;
                _spawnTimer = 0f;
                _interWaveTimer = 0.8f;
            }
        }

        private void HandleFlash(float delta)
        {
            if (_flashTimer > 0f)
                _flashTimer -= delta;
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            DrawWaveInfo(b, panel);
            DrawNeededList(b, panel);
            DrawCatchableIngredients(b, panel);
            DrawPot(b, panel);
            DrawFlashEffect(b);
            DrawInstructions(b, panel);
        }

        private void DrawWaveInfo(SpriteBatch b, Rectangle panel)
        {
            string waveText = $"Wave {_currentWave + 1}/{_totalWaves}";
            b.DrawString(Game1.smallFont, waveText,
                new Vector2(panel.X + 20, panel.Y + 40), Game1.textColor);
        }

        private void DrawNeededList(SpriteBatch b, Rectangle panel)
        {
            int ry = panel.Y + 68;
            b.DrawString(Game1.smallFont, "Catch:",
                new Vector2(panel.X + 20, ry), Game1.textColor);
            int rx = panel.X + 90;
            foreach (var kvp in _needed)
            {
                if (kvp.Value > 0)
                {
                    SpriteDrawHelper.DrawIngredient(b, kvp.Key, new Vector2(rx, ry - 2), 0.8f);
                    b.DrawString(Game1.tinyFont, $"x{kvp.Value}",
                        new Vector2(rx + 18, ry + 4), Game1.textColor);
                    rx += 52;
                    if (rx > panel.X + panel.Width - 60)
                        break;
                }
            }
        }

        private void DrawCatchableIngredients(SpriteBatch b, Rectangle panel)
        {
            float pulse = 0.2f + 0.1f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalSeconds * 4f);

            foreach (var ing in _falling)
            {
                var box = ing.HitBox;

                // Pulsing square behind the ingredient
                b.Draw(Game1.staminaRect,
                    new Rectangle(box.X - 8, box.Y - 8, box.Width + 16, box.Height + 16),
                    new Color(220, 200, 140) * pulse);

                b.Draw(Game1.staminaRect,
                    new Rectangle(box.X - 3, box.Y - 3, box.Width + 6, box.Height + 6),
                    new Color(255, 255, 220) * (pulse * 0.5f));

                SpriteDrawHelper.DrawIngredientSize(b, ing.Name,
                    new Rectangle(box.X, box.Y, box.Width, box.Height));

                b.DrawString(Game1.tinyFont, ing.Name,
                    new Vector2(box.X + 4, box.Y + box.Height + 2),
                    new Color(60, 40, 10));
            }
        }

        private void DrawPot(SpriteBatch b, Rectangle panel)
        {
            int potCX = (int)_potX;
            int potCY = panel.Y + panel.Height - 80;

            SpriteDrawHelper.DrawBowlSide(b,
                new Rectangle(potCX - PotWidth / 2, potCY - PotHeight / 2, PotWidth, PotHeight));
        }

        private void DrawFlashEffect(SpriteBatch b)
        {
            if (_flashTimer <= 0f || !_flashPosition.HasValue)
                return;

            Color flashColor = _lastHitCorrect ? Color.LimeGreen : Color.Red;
            float alpha = Math.Min(1f, _flashTimer / 0.3f);
            int flashSize = (int)(10 + 50f * (1f - alpha));

            b.Draw(Game1.staminaRect,
                new Rectangle(
                    (int)_flashPosition.Value.X - flashSize / 2,
                    (int)_flashPosition.Value.Y - flashSize / 2,
                    flashSize, flashSize),
                flashColor * alpha * 0.4f);
        }

        private void DrawInstructions(SpriteBatch b, Rectangle panel)
        {
            b.DrawString(Game1.smallFont,
                "A/D or \u2190/\u2192 to move pot   Catch ingredients!",
                new Vector2(panel.X + 20, panel.Y + panel.Height - 190), Game1.textColor);
        }
    }

    internal class CatchableIngredient
    {
        public string Name { get; }
        public float X { get; }
        public float Y { get; set; }
        public bool IsCorrect { get; }
        public Rectangle HitBox => new((int)X - 24, (int)Y - 16, 48, 48);

        public CatchableIngredient(string name, float x, float y, bool isCorrect)
        {
            Name = name;
            X = x;
            Y = y;
            IsCorrect = isCorrect;
        }
    }
}
