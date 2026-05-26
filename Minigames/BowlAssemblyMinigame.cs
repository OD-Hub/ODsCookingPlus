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
    public class BowlAssemblyMinigame : BaseMinigameMenu
    {
        public override int MaxScore => _ingredientCount * 15;
        private const float DefaultTime = 20f;

        private readonly int _ingredientCount;
        private readonly List<FallingIngredient> _falling = new();
        private readonly List<string> _recipe;
        private int _nextExpected = 0;

        private float _spawnTimer = 0f;
        private float _spawnInterval;
        private int _added = 0;
        private int _errors = 0;

        // Animation
        private float _bowlBob = 0f;

        public BowlAssemblyMinigame(IModHelper helper, float difficulty, string foodName, int ingredientCount)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            _ingredientCount = ingredientCount;
            _spawnInterval = Math.Max(0.7f, 2.0f - difficulty * 0.25f);
            _recipe = IngredientHelper.GetRecipeIngredients(foodName, ingredientCount);
        }

        protected override string GetTitle() => $"Add Ingredients: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            _bowlBob += delta;

            _spawnTimer += delta;
            if (_spawnTimer >= _spawnInterval && _falling.Count < 5)
            {
                _spawnTimer = 0;
                SpawnIngredient();
            }

            float fallSpeed = 120f + Difficulty * 30f;
            foreach (var ing in _falling)
                ing.Y += fallSpeed * delta;

            _falling.RemoveAll(i => i.Y > PanelRect.Y + PanelRect.Height - 50);

            if (IsMouseJustClicked())
            {
                var mouse = Game1.getMousePosition();
                var hit = _falling.FirstOrDefault(i => i.HitBox.Contains(mouse));
                if (hit is not null)
                {
                    _falling.Remove(hit);
                    ProcessIngredient(hit.Name);
                }
            }
        }

        private void SpawnIngredient()
        {
            var panel = PanelRect;
            var rng = new Random();

            string name;
            if (_nextExpected < _recipe.Count && rng.NextDouble() < 0.65)
                name = _recipe[_nextExpected];
            else
                name = IngredientHelper.GetRandomIngredient();

            float x = panel.X + 80 + (float)rng.NextDouble() * (panel.Width - 160);
            _falling.Add(new FallingIngredient(name, x, panel.Y + 80));
        }

        private void ProcessIngredient(string name)
        {
            if (_nextExpected < _recipe.Count && name == _recipe[_nextExpected])
            {
                _nextExpected++;
                _added++;
                CurrentScore += 15;
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("coin");
                if (_added >= _ingredientCount) Complete(CurrentScore);
            }
            else
            {
                _errors++;
                CurrentScore = Math.Max(0, CurrentScore - 5);
                if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("cancel");
            }
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            int titleY = panel.Y + 60;

            // ── Recipe order display ───────────────────────────────────────────
            b.DrawString(Game1.smallFont, "Add in order →",
                new Vector2(panel.X + 20, titleY), Game1.textColor);

            int rx = panel.X + 160;
            for (int i = 0; i < _recipe.Count; i++)
            {
                Color col = i < _nextExpected ? Color.Gray
                          : i == _nextExpected ? Color.LimeGreen
                          : Game1.textColor;

                // Draw ingredient sprite next to name
                var nameSize = Game1.smallFont.MeasureString(_recipe[i]);
                SpriteDrawHelper.DrawIngredient(b, _recipe[i],
                    new Vector2(rx, titleY - 2), 1f);
                b.DrawString(Game1.smallFont, _recipe[i],
                    new Vector2(rx + 20, titleY), col);
                rx += 20 + (int)nameSize.X + 16;

                if (rx > panel.X + panel.Width - 80)
                { rx = panel.X + 160; }
            }

            // ── Bowl ─────────────────────────────────────────────────────────
            int bowlCx = panel.X + panel.Width / 2;
            int bowlCy = panel.Y + panel.Height - 130;
            int bowlW = 140, bowlH = 30;

            // Bowl bobbing animation
            float bob = MathF.Sin(_bowlBob * 3f) * 3f;
            int bb = (int)bob;

            SpriteDrawHelper.DrawBowlSide(b,
                new Rectangle(bowlCx - bowlW / 2, bowlCy + bb - bowlH / 2, bowlW, bowlH));

            // Added ingredients inside bowl
            float t = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 200f;
            for (int i = 0; i < _added && i < _recipe.Count; i++)
            {
                float ix = bowlCx - 30 + i * 25 + MathF.Sin(t + i) * 5f;
                float iy = bowlCy - 10 + bb + MathF.Cos(t + i * 1.3f) * 3f;
                SpriteDrawHelper.DrawIngredient(b, _recipe[i],
                    new Vector2(ix, iy), 0.8f);
            }

            b.DrawString(Game1.smallFont, $"{_added}/{_ingredientCount} added",
                new Vector2(bowlCx - 40, bowlCy + bowlH / 2 + 8), Game1.textColor);

            // ── Falling ingredients ──────────────────────────────────────────
            float pulse = 0.2f + 0.1f * MathF.Sin((float)Game1.currentGameTime.TotalGameTime.TotalSeconds * 4f);
            foreach (var ing in _falling)
            {
                var box = ing.HitBox;

                // Pulsing square background behind the hitbox
                b.Draw(Game1.staminaRect,
                    new Rectangle(box.X - 8, box.Y - 8, box.Width + 16, box.Height + 16),
                    new Color(220, 200, 140) * pulse);

                // Lighter inner square
                b.Draw(Game1.staminaRect,
                    new Rectangle(box.X - 3, box.Y - 3, box.Width + 6, box.Height + 6),
                    new Color(255, 255, 220) * (pulse * 0.5f));

                // Draw ingredient sprite
                SpriteDrawHelper.DrawIngredientSize(b, ing.Name,
                    new Rectangle(box.X, box.Y, box.Width, box.Height));
                // Name label
                b.DrawString(Game1.tinyFont, ing.Name,
                    new Vector2(box.X + 4, box.Y + box.Height + 2),
                    new Color(60, 40, 10));
            }

            b.DrawString(Game1.smallFont, "Click ingredients as they fall – add them in the right order!",
                new Vector2(panel.X + 20, panel.Y + panel.Height - 190), Game1.textColor);
        }
    }

    internal class FallingIngredient
    {
        public string Name { get; }
        public float X { get; }
        public float Y { get; set; }
        public Rectangle HitBox => new((int)X - 48, (int)Y - 24, 100, 52);

        public FallingIngredient(string name, float x, float y)
        { Name = name; X = x; Y = y; }
    }

    internal static class IngredientHelper
    {
        private static readonly Dictionary<string, string[]> _recipes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Fried Egg"] = new[] { "Egg" },
            ["Omelet"] = new[] { "Egg", "Milk", "Cheese" },
            ["Salad"] = new[] { "Leek", "Dandelion", "Vinegar" },
            ["Parsnip Soup"] = new[] { "Parsnip", "Milk", "Oil" },
            ["Tom Kha Soup"] = new[] { "Coconut", "Shrimp", "Common Mushroom", "Oil" },
            ["Trout Soup"] = new[] { "Rainbow Trout", "Green Algae" },
            ["Bean Hotpot"] = new[] { "Green Bean", "Green Bean" },
            ["Stir Fry"] = new[] { "Cave Carrot", "Common Mushroom", "Kale", "Oil" },
            ["Fried Mushroom"] = new[] { "Common Mushroom", "Oil" },
            ["Fried Calamari"] = new[] { "Squid", "Oil", "Wheat Flour" },
            ["Hashbrowns"] = new[] { "Potato", "Oil" },
            ["Fish Taco"] = new[] { "Tuna", "Tortilla", "Red Cabbage", "Mayo" },
            ["Pepper Poppers"] = new[] { "Hot Pepper", "Cheese", "Oil" },
            ["Crispy Bass"] = new[] { "Largemouth Bass", "Oil" },
            ["Bread"] = new[] { "Wheat Flour", "Yeast" },
            ["Cookies"] = new[] { "Wheat Flour", "Egg", "Sugar", "Butter" },
            ["Chocolate Cake"] = new[] { "Wheat Flour", "Egg", "Sugar", "Butter", "Cocoa" },
            ["Pink Cake"] = new[] { "Wheat Flour", "Egg", "Sugar", "Melon", "Fairy Rose" },
            ["Pumpkin Pie"] = new[] { "Pumpkin", "Wheat Flour", "Butter", "Milk", "Sugar" },
            ["Blueberry Tart"] = new[] { "Blueberry", "Wheat Flour", "Butter", "Sugar" },
            ["Maple Bar"] = new[] { "Maple Syrup", "Sugar", "Wheat Flour", "Oil" },
            ["Complete Breakfast"] = new[] { "Egg", "Potato", "Milk", "Pancakes", "Hashbrowns" },
            ["Maki Roll"] = new[] { "Fish", "Seaweed", "Rice" },
            ["Sashimi"] = new[] { "Fish" },
        };

        private static readonly string[] _generic = { "Egg", "Milk", "Butter", "Oil", "Sugar", "Salt", "Flour" };

        public static List<string> GetRecipeIngredients(string foodName, int count)
        {
            if (_recipes.TryGetValue(foodName, out var arr))
                return arr.Take(count).ToList();
            return _generic.Take(count).ToList();
        }

        public static string GetRandomIngredient()
        {
            var rng = new Random();
            return _generic[rng.Next(_generic.Length)];
        }
    }
}
