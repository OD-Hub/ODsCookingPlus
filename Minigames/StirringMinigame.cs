using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;

namespace ODsCookingPlus.Minigames
{
    public class StirringMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 12f;

        private Vector2 _potCenter;
        private const float PotRadius = 100f;

        private float _lastAngle = 0f;
        private float _totalRotation = 0f;
        private float _stirMeter = 0f;
        private float _targetRotations;
        private bool _firstFrame = true;

        private float _arrowAngle = 0f;

        // Animation
        private float _bubbleTimer = 0f;
        private float _liquidSlosh = 0f;

        public StirringMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            _targetRotations = 3f + difficulty * 1.5f;
        }

        protected override string GetTitle() => $"Stirring: {FoodName}";

        protected override void OnUpdate(float delta)
        {
            var mouse = Game1.input.GetMouseState();
            float mx = mouse.X;
            float my = mouse.Y;

            if (_firstFrame)
            {
                _prevMouseX = mx;
                _prevMouseY = my;
                _firstFrame = false;
                return;
            }

            if (_potCenter == Vector2.Zero)
                _potCenter = new Vector2(Game1.viewport.Width / 2f, Game1.viewport.Height / 2f);

            float dx = mx - _potCenter.X;
            float dy = my - _potCenter.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);

            _bubbleTimer += delta;
            _liquidSlosh += delta * 2f;

            if (dist < PotRadius && dist > 10f)
            {
                float angle = MathF.Atan2(dy, dx);
                float angleDiff = angle - _lastAngle;

                while (angleDiff > MathF.PI) angleDiff -= 2 * MathF.PI;
                while (angleDiff < -MathF.PI) angleDiff += 2 * MathF.PI;

                _totalRotation += MathF.Abs(angleDiff);
                _stirMeter = Math.Min(1f, _totalRotation / (_targetRotations * 2 * MathF.PI));
                _lastAngle = angle;
                _arrowAngle += angleDiff;

                CurrentScore = (int)(_stirMeter * 100);

                if (_stirMeter >= 1f)
                {
                    if (ModEntry.Instance.Config.PlaySounds) Game1.playSound("crystal");
                    Complete(100);
                    return;
                }
            }
            else
            {
                _stirMeter = Math.Max(0, _stirMeter - 0.008f * delta * 60f);
            }

            _prevMouseX = mx;
            _prevMouseY = my;
        }

        private float _prevMouseX, _prevMouseY;

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            _potCenter = new Vector2(panel.X + panel.Width / 2f, panel.Y + 230);

            int cx = (int)_potCenter.X;
            int cy = (int)_potCenter.Y;
            int pr = (int)PotRadius;

            // ── Pot ──────────────────────────────────────────────────────────
            SpriteDrawHelper.DrawPot(b, new Rectangle(cx - pr, cy - pr / 2, pr * 2, pr),
                new Color(160, 90, 30));

            // ── Liquid surface wave ──────────────────────────────────────────
            float slosh = MathF.Sin(_liquidSlosh) * 6f;
            int liquidY = cy - 10 + (int)slosh;
            for (int i = 0; i < pr * 2; i += 4)
            {
                float wave = MathF.Sin((float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 300f
                    + i * 0.05f) * 5f;
                int wY = liquidY + (int)wave;
                int alpha = 80 + 40 * (int)(MathF.Sin(i * 0.1f) * 0.5f + 0.5f);
                b.Draw(Game1.staminaRect,
                    new Rectangle(cx - pr + i, wY, 4, 2),
                    new Color(200, 140, 60) * 0.5f);
            }

            // ── Bubbles ─────────────────────────────────────────────────────
            float bt = (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 400f;
            for (int i = 0; i < 5; i++)
            {
                float bx = cx + MathF.Cos(bt + i * 1.3f) * (pr * 0.5f);
                float by = cy + MathF.Sin(bt * 0.7f + i * 2f) * (pr * 0.3f) - 10;
                float br = 3 + MathF.Sin(bt + i) * 2;
                float ba = 0.3f + 0.3f * MathF.Sin(bt * 1.5f + i);
                SpriteDrawHelper.DrawCircle(b, (int)bx, (int)by, (int)br,
                    new Color(220, 180, 100) * ba);
            }

            // ── Stir direction arrow ─────────────────────────────────────────
            float arrowX = cx + (pr - 15) * MathF.Cos(_arrowAngle);
            float arrowY = cy + (pr - 15) * MathF.Sin(_arrowAngle);
            float arrowPulse = 0.7f + 0.3f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 200f);

            b.Draw(Game1.staminaRect,
                new Rectangle((int)arrowX - 4, (int)arrowY - 4, 8, 8),
                new Color(255, 255, 0) * arrowPulse);
            // Arrow trail
            for (int i = 1; i <= 3; i++)
            {
                float ta = _arrowAngle - i * 0.3f;
                float tx = cx + (pr - 15) * MathF.Cos(ta);
                float ty = cy + (pr - 15) * MathF.Sin(ta);
                b.Draw(Game1.staminaRect,
                    new Rectangle((int)tx - 3, (int)ty - 3, 6, 6),
                    new Color(255, 200, 0) * (0.3f - i * 0.08f));
            }

            // ── Stir meter ──────────────────────────────────────────────────
            int meterX = panel.X + 60;
            int meterY = panel.Y + 380;
            int meterW = panel.Width - 120;
            int meterH = 22;
            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, meterW, meterH), new Color(40, 40, 40));
            b.Draw(Game1.staminaRect, new Rectangle(meterX, meterY, (int)(_stirMeter * meterW), meterH),
                new Color(80, 180, 255));
            b.DrawString(Game1.smallFont, $"Stir progress: {(int)(_stirMeter * 100)}%",
                new Vector2(meterX, meterY - 24), Game1.textColor);

            b.DrawString(Game1.smallFont, "Move your mouse in circles inside the pot to stir!",
                new Vector2(panel.X + 30, panel.Y + 420), Game1.textColor);
        }
    }
}
