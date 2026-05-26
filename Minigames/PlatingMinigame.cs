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
    public class PlatingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => _components.Count * 20;

        private const float DefaultTime = 25f;
        private const int BoxSize = 64;

        private readonly List<PlatingComponent> _components = new();
        private readonly List<TargetZone> _targetZones = new();
        private readonly int _componentCount;

        private int _draggingIndex = -1;
        private int _placedCount = 0;
        private bool _targetsInitialized = false;

        // Pre-computed layout (set during DrawContent)
        private int _plateCx, _plateCy;
        private const int PlateW = 280;
        private const int PlateH = 180;

        public PlatingMinigame(IModHelper helper, float difficulty, string foodName, int componentCount)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            _componentCount = Math.Clamp(componentCount, 3, 5);
            var recipe = IngredientHelper.GetRecipeIngredients(foodName, _componentCount);

            for (int i = 0; i < recipe.Count; i++)
                _components.Add(new PlatingComponent(recipe[i]));
        }

        protected override string GetTitle() => "Plate the Dish";

        protected override void OnUpdate(float delta)
        {
            var mouse = Game1.getMousePosition();

            if (IsMouseJustClicked())
            {
                _draggingIndex = -1;
                for (int i = 0; i < _components.Count; i++)
                {
                    if (_components[i].Placed) continue;
                    if (_components[i].StartRect.Contains(mouse))
                    {
                        _draggingIndex = i;
                        _components[i].CurrentPos = new Vector2(
                            _components[i].StartRect.Center.X,
                            _components[i].StartRect.Center.Y);
                        break;
                    }
                }
            }

            if (_draggingIndex >= 0)
            {
                var state = Game1.input.GetMouseState();
                if (state.LeftButton == ButtonState.Pressed)
                {
                    _components[_draggingIndex].CurrentPos = new Vector2(mouse.X, mouse.Y);
                }
                else
                {
                    var comp = _components[_draggingIndex];
                    bool hitTarget = false;

                    for (int t = 0; t < _targetZones.Count; t++)
                    {
                        if (_targetZones[t].AssignedComponent != _draggingIndex)
                            continue;

                        float dist = Vector2.Distance(comp.CurrentPos,
                            new Vector2(_targetZones[t].Center.X, _targetZones[t].Center.Y));

                        if (dist <= _targetZones[t].Radius)
                        {
                            hitTarget = true;
                            comp.Placed = true;
                            comp.CurrentPos = new Vector2(_targetZones[t].Center.X,
                                                          _targetZones[t].Center.Y);
                            _placedCount++;
                            CurrentScore += 20;

                            if (ModEntry.Instance.Config.PlaySounds)
                                Game1.playSound("coin");

                            if (_placedCount >= _componentCount)
                                Complete(CurrentScore);
                            break;
                        }
                    }

                    if (!hitTarget)
                    {
                        CurrentScore = Math.Max(0, CurrentScore - 5);
                        if (ModEntry.Instance.Config.PlaySounds)
                            Game1.playSound("cancel");
                    }

                    _draggingIndex = -1;
                }
            }
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            _plateCx = panel.X + (int)(panel.Width * 0.58f);
            _plateCy = panel.Y + panel.Height / 2 - 10;

            DrawEllipsePlate(b, _plateCx, _plateCy, PlateW, PlateH);

            if (!_targetsInitialized)
            {
                InitializeTargets(_plateCx, _plateCy);
                _targetsInitialized = true;
            }

            foreach (var tz in _targetZones)
            {
                SpriteDrawHelper.DrawCircle(b, tz.Center.X, tz.Center.Y, tz.Radius,
                    new Color(180, 180, 180) * 0.35f, filled: false);
            }

            int startX = panel.X + 16;
            int startY = panel.Y + 80;

            for (int i = 0; i < _components.Count; i++)
            {
                var comp = _components[i];
                int bx = startX;
                int by = startY + i * (BoxSize + 14);

                comp.StartRect = new Rectangle(bx, by, BoxSize, BoxSize);

                if (_draggingIndex == i)
                    continue;

                Color borderColor = comp.Placed ? new Color(60, 60, 60) : new Color(100, 100, 100);
                b.Draw(Game1.staminaRect,
                    new Rectangle(bx - 2, by - 2, BoxSize + 4, BoxSize + 4), borderColor);

                Color bgColor = comp.Placed ? new Color(50, 50, 50) : new Color(35, 35, 35);
                b.Draw(Game1.staminaRect, new Rectangle(bx, by, BoxSize, BoxSize), bgColor);

                SpriteDrawHelper.DrawIngredientSize(b, comp.Name,
                    new Rectangle(bx + 6, by + 6, BoxSize - 12, BoxSize - 12));

                if (comp.Placed)
                {
                    b.Draw(Game1.staminaRect, new Rectangle(bx, by, BoxSize, BoxSize),
                        Color.Black * 0.5f);
                }

                b.DrawString(Game1.tinyFont, comp.Name,
                    new Vector2(bx, by + BoxSize + 2),
                    comp.Placed ? Color.Gray : Game1.textColor);

                if (!comp.Placed && i == _components.FindIndex(c => !c.Placed))
                {
                    b.Draw(Game1.staminaRect,
                        new Rectangle(bx - 2, by - 2, BoxSize + 4, BoxSize + 4),
                        Color.Gold * 0.25f);
                }
            }

            if (_draggingIndex >= 0)
            {
                var comp = _components[_draggingIndex];
                int dx = (int)comp.CurrentPos.X - BoxSize / 2;
                int dy = (int)comp.CurrentPos.Y - BoxSize / 2;

                b.Draw(Game1.staminaRect,
                    new Rectangle(dx - 2, dy - 2, BoxSize + 4, BoxSize + 4),
                    Color.White * 0.3f);
                b.Draw(Game1.staminaRect,
                    new Rectangle(dx, dy, BoxSize, BoxSize),
                    new Color(45, 45, 45));

                SpriteDrawHelper.DrawIngredientSize(b, comp.Name,
                    new Rectangle(dx + 6, dy + 6, BoxSize - 12, BoxSize - 12));
            }

            foreach (var comp in _components)
            {
                if (comp.Placed)
                {
                    int half = 22;
                    SpriteDrawHelper.DrawIngredientSize(b, comp.Name,
                        new Rectangle((int)comp.CurrentPos.X - half,
                                      (int)comp.CurrentPos.Y - half,
                                      half * 2, half * 2));
                }
            }

            b.DrawString(Game1.smallFont,
                "Drag ingredients from the left onto the plate!",
                new Vector2(panel.X + 20, panel.Y + panel.Height - 180), Game1.textColor);
        }

        private void DrawEllipsePlate(SpriteBatch b, int cx, int cy, int w, int h)
        {
            int rx = w / 2;
            int ry = h / 2;
            var plateColor = new Color(230, 220, 210);
            var rimColor = new Color(200, 190, 180);

            for (int y = -ry; y <= ry; y++)
            {
                int halfW = (int)(rx * Math.Sqrt(1.0 - (double)(y * y) / (ry * ry)));
                if (halfW <= 0) continue;

                Color c = (Math.Abs(y) > ry * 0.7) ? rimColor : plateColor;
                b.Draw(Game1.staminaRect,
                    new Rectangle(cx - halfW, cy + y, halfW * 2, 1), c);
            }
        }

        private void InitializeTargets(int cx, int cy)
        {
            _targetZones.Clear();

            int r = 28;
            int count = _componentCount;

            if (count >= 1)
                _targetZones.Add(new TargetZone(new Point(cx - 50, cy - 45), r, 0));
            if (count >= 2)
                _targetZones.Add(new TargetZone(new Point(cx + 50, cy - 45), r, 1));
            if (count >= 3)
                _targetZones.Add(new TargetZone(new Point(cx, cy + 50), r, 2));
            if (count >= 4)
                _targetZones.Add(new TargetZone(new Point(cx - 50, cy + 10), r, 3));
            if (count >= 5)
                _targetZones.Add(new TargetZone(new Point(cx + 50, cy + 10), r, 4));

            for (int i = 0; i < _components.Count && i < _targetZones.Count; i++)
                _targetZones[i].AssignedComponent = i;
        }
    }

    internal class PlatingComponent
    {
        public string Name { get; }
        public Rectangle StartRect { get; set; }
        public Vector2 CurrentPos { get; set; }
        public bool Placed { get; set; }

        public PlatingComponent(string name)
        {
            Name = name;
            CurrentPos = Vector2.Zero;
        }
    }

    internal class TargetZone
    {
        public Point Center { get; }
        public int Radius { get; }
        public int AssignedComponent { get; set; }

        public TargetZone(Point center, int radius, int assignedComponent)
        {
            Center = center;
            Radius = radius;
            AssignedComponent = assignedComponent;
        }
    }
}
