using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using System;

namespace ODsCookingPlus.UI
{
    public class QuantitySelectMenu : IClickableMenu
    {
        private readonly Item _foodItem;
        private readonly Action<int> _onConfirm;
        private readonly int _minQty = 1;
        private readonly int _maxQty;
        private int _quantity = 1;
        private string _inputBuffer = "";

        private readonly ClickableTextureComponent _minusBtn;
        private readonly ClickableTextureComponent _plusBtn;
        private readonly ClickableTextureComponent _startBtn;

        private float _pulseTimer = 0f;

        public QuantitySelectMenu(Item foodItem, int maxQty, Action<int> onConfirm)
            : base(0, 0, Game1.viewport.Width, Game1.viewport.Height)
        {
            _foodItem = foodItem;
            _maxQty = Math.Max(1, maxQty);
            _onConfirm = onConfirm;
            _quantity = 1;

            int cx = Game1.viewport.Width / 2;
            int cy = Game1.viewport.Height / 2;

            _minusBtn = new ClickableTextureComponent(
                new Rectangle(cx - 80, cy + 20, 40, 40),
                Game1.mouseCursors, new Rectangle(256, 256, 10, 10), 4f);

            _plusBtn = new ClickableTextureComponent(
                new Rectangle(cx + 40, cy + 20, 40, 40),
                Game1.mouseCursors, new Rectangle(256, 256, 10, 10), 4f);

            _startBtn = new ClickableTextureComponent(
                new Rectangle(cx - 60, cy + 80, 120, 44),
                Game1.mouseCursors, new Rectangle(128, 256, 64, 20), 1.8f);
        }

        public override void update(GameTime gameTime)
        {
            base.update(gameTime);
            _pulseTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (_minusBtn.containsPoint(x, y) && _quantity > _minQty)
            {
                _quantity--;
                _inputBuffer = _quantity.ToString();
                if (playSound) Game1.playSound("tool");
            }
            else if (_plusBtn.containsPoint(x, y) && _quantity < _maxQty)
            {
                _quantity++;
                _inputBuffer = _quantity.ToString();
                if (playSound) Game1.playSound("tool");
            }
            else if (_startBtn.containsPoint(x, y))
            {
                if (playSound) Game1.playSound("bigSelect");
                _onConfirm(_quantity);
            }
        }

        public override void receiveKeyPress(Keys key)
        {
            if (key == Keys.Escape)
            {
                _onConfirm(1);
                return;
            }

            if (key == Keys.Enter)
            {
                _onConfirm(_quantity);
                return;
            }

            if (key == Keys.Back && _inputBuffer.Length > 0)
            {
                _inputBuffer = _inputBuffer.Substring(0, _inputBuffer.Length - 1);
                _quantity = _inputBuffer.Length > 0
                    ? Math.Clamp(int.Parse(_inputBuffer), _minQty, _maxQty)
                    : _minQty;
                return;
            }

            // Number keys
            int digit = -1;
            if (key >= Keys.D0 && key <= Keys.D9)
                digit = key - Keys.D0;
            else if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                digit = key - Keys.NumPad0;

            if (digit >= 0)
            {
                string test = _inputBuffer + digit.ToString();
                if (int.TryParse(test, out int val) && val <= _maxQty)
                {
                    _inputBuffer = test;
                    _quantity = val;
                }
            }
        }

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds,
                   Color.Black * 0.75f);

            int panelW = 360;
            int panelH = 320;
            int px = (Game1.viewport.Width - panelW) / 2;
            int py = (Game1.viewport.Height - panelH) / 2;

            IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                px, py, panelW, panelH, Color.White, 1f);

            var bigFont = Game1.dialogueFont;
            var smallFont = Game1.smallFont;

            // Title
            string title = "How many to cook?";
            Vector2 titleSize = bigFont.MeasureString(title);
            b.DrawString(bigFont, title,
                new Vector2(px + (panelW - titleSize.X) / 2f, py + 20),
                Game1.textColor);

            // Food sprite
            if (_foodItem is StardewValley.Object obj)
            {
                obj.drawInMenu(b,
                    new Vector2(px + (panelW - 64) / 2f, py + 60), 1.2f);
            }

            // Food name
            string fname = _foodItem.DisplayName;
            Vector2 fsize = Game1.smallFont.MeasureString(fname);
            b.DrawString(Game1.smallFont, fname,
                new Vector2(px + (panelW - fsize.X) / 2f, py + 120),
                Game1.textColor);

            // Quantity display
            int cx = Game1.viewport.Width / 2;
            int qy = py + 160;
            string qtyText = $"x {_quantity}";
            Vector2 qtySize = bigFont.MeasureString(qtyText);
            b.DrawString(bigFont, qtyText,
                new Vector2(cx - qtySize.X / 2f, qy),
                Color.Gold);

            // Hint to type
            string hint = "(or type a number)";
            Vector2 hintSize = smallFont.MeasureString(hint);
            b.DrawString(smallFont, hint,
                new Vector2(cx - hintSize.X / 2f, qy + 30),
                Color.Gray * 0.7f);

            // - button
            b.Draw(Game1.mouseCursors, _minusBtn.bounds,
                new Rectangle(256, 256, 10, 10), Color.White);
            b.DrawString(smallFont, "-",
                new Vector2(_minusBtn.bounds.X + 14, _minusBtn.bounds.Y + 8),
                Color.Black);

            // + button
            b.Draw(Game1.mouseCursors, _plusBtn.bounds,
                new Rectangle(256, 256, 10, 10), Color.White);
            b.DrawString(smallFont, "+",
                new Vector2(_plusBtn.bounds.X + 12, _plusBtn.bounds.Y + 8),
                Color.Black);

            // Start button
            float pulse = 0.85f + 0.15f * MathF.Sin(_pulseTimer * 3f);
            IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                _startBtn.bounds.X, _startBtn.bounds.Y,
                _startBtn.bounds.Width, _startBtn.bounds.Height,
                Color.White * pulse, 1f);
            string startText = "Let's Cook!";
            Vector2 stSize = smallFont.MeasureString(startText);
            b.DrawString(smallFont, startText,
                new Vector2(_startBtn.bounds.X + (_startBtn.bounds.Width - stSize.X) / 2f,
                            _startBtn.bounds.Y + 12),
                Game1.textColor);

            // Available info
            string avail = $"Max: {_maxQty}";
            Vector2 avSize = smallFont.MeasureString(avail);
            b.DrawString(smallFont, avail,
                new Vector2(px + (panelW - avSize.X) / 2f, py + panelH - 30),
                Color.Gray);

            b.DrawString(Game1.tinyFont, "Enter to confirm, Esc to cancel",
                new Vector2(px + panelW - 180, py + panelH - 22),
                Color.Gray * 0.5f);

            drawMouse(b);
        }
    }
}
