using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.Models;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using System;

namespace ODsCookingPlus.UI
{
    /// <summary>
    /// Full-screen results card shown after completing all cooking minigames.
    /// Displays grade, score, energy bonus, and the finished dish.
    /// </summary>
    public class CookingResultsMenu : IClickableMenu
    {
        private readonly Item           _item;
        private readonly int            _score;
        private readonly int            _maxScore;
        private readonly Models.ScoreGrade _grade;
        private readonly IModHelper     _helper;

        private float _animTimer = 0f;
        private const float DisplayTime = 4.0f;  // auto-close after 4 s

        private readonly ClickableTextureComponent _okButton;

        public CookingResultsMenu(Item item, int score, int maxScore, Models.ScoreGrade grade, IModHelper helper)
            : base(0, 0, Game1.viewport.Width, Game1.viewport.Height)
        {
            _item     = item;
            _score    = score;
            _maxScore = maxScore;
            _grade    = grade;
            _helper   = helper;

            int panelWbutton = 560;
            int panelHbutton = 420;
            int pxb = (Game1.viewport.Width  - panelWbutton) / 2;
            int pyb = (Game1.viewport.Height - panelHbutton) / 2;
            _okButton = new ClickableTextureComponent(
                new Rectangle(pxb + panelWbutton / 2 - 50, pyb + panelHbutton - 60, 100, 44),
                Game1.mouseCursors,
                new Rectangle(128, 256, 64, 20),
                1.5f);
        }

        public override void update(GameTime gameTime)
        {
            _animTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_animTimer >= DisplayTime)
                exitThisMenu();
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (_okButton.containsPoint(x, y))
                exitThisMenu();
            else
                exitThisMenu();   // click anywhere to dismiss
        }

        public override void receiveKeyPress(Keys key)
        {
            if (key == Keys.Escape || key == Keys.Space || key == Keys.Enter)
                exitThisMenu();
        }

        public override void draw(SpriteBatch b)
        {
            // Dim
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds,
                   Color.Black * 0.75f);

            int panelW = 560;
            int panelH = 420;
            int px = (Game1.viewport.Width  - panelW) / 2;
            int py = (Game1.viewport.Height - panelH) / 2;

            IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                px, py, panelW, panelH, Color.White, 1f);

            // ── Grade heading ──────────────────────────────────────────────────
            string gradeText = _grade.DisplayName();
            Color  gradeCol  = _grade switch
            {
                Models.ScoreGrade.Perfect => Color.Gold,
                Models.ScoreGrade.Great   => Color.LimeGreen,
                Models.ScoreGrade.Good    => Color.CornflowerBlue,
                Models.ScoreGrade.Okay    => Color.White,
                Models.ScoreGrade.Poor    => Color.Orange,
                _                         => Color.OrangeRed
            };

            var bigFont = Game1.dialogueFont;
            Vector2 gradeSize = bigFont.MeasureString(gradeText);
            b.DrawString(bigFont, gradeText,
                new Vector2(px + (panelW - gradeSize.X) / 2f, py + 30),
                gradeCol);

            // ── Item sprite ────────────────────────────────────────────────────
            // Draw item icon using the game's built-in item draw
            if (_item is StardewValley.Object obj)
            {
                obj.drawInMenu(b,
                    new Vector2(px + (panelW - 64) / 2f, py + 100),
                    1.5f);
            }

            // ── Item name ──────────────────────────────────────────────────────
            string name = _item.DisplayName;
            Vector2 nameSize = bigFont.MeasureString(name);
            b.DrawString(bigFont, name,
                new Vector2(px + (panelW - nameSize.X) / 2f, py + 185),
                Game1.textColor);

            // ── Score bar ──────────────────────────────────────────────────────
            int bx = px + 60;
            int by = py + 255;
            int bw = panelW - 120;
            int bh = 24;
            b.Draw(Game1.staminaRect, new Rectangle(bx, by, bw, bh), new Color(40, 40, 40));
            float pct = _maxScore > 0 ? (float)_score / _maxScore : 0;
            b.Draw(Game1.staminaRect, new Rectangle(bx, by, (int)(bw * pct), bh), Color.Gold);
            b.DrawString(Game1.smallFont, $"Score: {_score} / {_maxScore}",
                new Vector2(bx, by - 24), Game1.textColor);

            // ── Energy info ────────────────────────────────────────────────────
            int energyY = by + 40;
            if (_item is StardewValley.Object food)
            {
                int energy = food.Edibility;
                int health = (int)(energy / 2.5f);
                b.DrawString(Game1.smallFont,
                    $"Restores: +{energy} Energy  /  +{health} Health",
                    new Vector2(bx, energyY), new Color(80, 200, 80));
            }

            // Perfect bonus note
            if (_grade == Models.ScoreGrade.Perfect && ModEntry.Instance.Config.PerfectGrantsMaxEnergy)
            {
                b.DrawString(Game1.smallFont,
                    $"⭐ Perfect Bonus: +{ModEntry.Instance.Config.PerfectMaxEnergyBonus} Max Energy!",
                    new Vector2(bx, energyY + 28), Color.Gold);
            }

            // ── OK button ──────────────────────────────────────────────────────
            _okButton.draw(b);
            b.DrawString(Game1.smallFont, "OK",
                new Vector2(_okButton.bounds.X + 38, _okButton.bounds.Y + 10),
                Game1.textColor);

            // Auto-dismiss countdown dot
            float remaining = Math.Max(0, DisplayTime - _animTimer);
            b.DrawString(Game1.tinyFont, $"(closes in {(int)Math.Ceiling(remaining)}s)",
                new Vector2(px + panelW - 130, py + panelH - 22),
                Game1.textColor * 0.5f);

            drawMouse(b);
        }

        private void exitThisMenu()
        {
            if (Game1.activeClickableMenu == this)
                Game1.activeClickableMenu = null;
        }
    }
}
