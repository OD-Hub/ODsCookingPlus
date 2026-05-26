using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ODsCookingPlus.UI;
using StardewModdingAPI;
using StardewValley;
using System;

namespace ODsCookingPlus.Minigames
{
    public class KneadingMinigame : BaseMinigameMenu
    {
        public override int MaxScore => 100;
        private const float DefaultTime = 15f;

        private float _progress = 0f;
        private float _markerPhase = 0f;
        private float _markerPos = 0.5f;
        private float _markerSpeed;
        private float _sweetSpotHalfWidth;
        private float _successFlash = 0f;
        private bool _lastSuccess = false;
        private int _successCount = 0;

        public KneadingMinigame(IModHelper helper, float difficulty, string foodName)
            : base(helper, difficulty, foodName, DefaultTime / Math.Max(0.5f, difficulty))
        {
            _markerSpeed = 2.0f + difficulty * 0.4f;
            _sweetSpotHalfWidth = Math.Max(0.06f, 0.14f - difficulty * 0.012f);
        }

        protected override string GetTitle() => "Knead the Dough";

        protected override void OnUpdate(float delta)
        {
            if (_progress >= 1f) return;

            _markerPhase += _markerSpeed * delta;
            _markerPos = 0.5f + 0.35f * MathF.Sin(_markerPhase);

            if (_successFlash > 0)
                _successFlash -= delta;

            if (!IsKeyJustPressed(Keys.Space))
                return;

            float dist = Math.Abs(_markerPos - 0.5f);

            if (dist <= _sweetSpotHalfWidth)
            {
                float gain = 0.10f + 0.05f * (float)new Random().NextDouble();
                _progress = Math.Min(1f, _progress + gain);
                _sweetSpotHalfWidth = Math.Max(0.03f, _sweetSpotHalfWidth - 0.005f);
                _successFlash = 0.3f;
                _lastSuccess = true;
                _successCount++;
                CurrentScore = (int)(_progress * 100);
                if (ModEntry.Instance.Config.PlaySounds)
                    Game1.playSound("coin");

                if (_progress >= 1f)
                {
                    Complete(CurrentScore);
                }
            }
            else
            {
                _progress = Math.Max(0f, _progress - 0.05f);
                _successFlash = 0.3f;
                _lastSuccess = false;
                CurrentScore = (int)(_progress * 100);
                if (ModEntry.Instance.Config.PlaySounds)
                    Game1.playSound("cancel");
            }
        }

        protected override void DrawContent(SpriteBatch b, Rectangle panel)
        {
            int cx = panel.X + panel.Width / 2;

            int boardW = 320;
            int boardH = 180;
            int boardX = cx - boardW / 2;
            int boardY = panel.Y + 70;

            b.Draw(Game1.staminaRect, new Rectangle(boardX + 4, boardY + 4, boardW, boardH),
                new Color(0, 0, 0) * 0.15f);
            b.Draw(Game1.staminaRect, new Rectangle(boardX, boardY, boardW, boardH),
                new Color(220, 190, 150));

            for (int i = 0; i < 20; i++)
            {
                float fx = boardX + 10 + (i % 10) * 30 + MathF.Sin(i * 2.3f) * 8f;
                float fy = boardY + 10 + (i / 10) * 80 + MathF.Cos(i * 1.7f) * 8f;
                b.Draw(Game1.staminaRect,
                    new Rectangle((int)fx, (int)fy, 4, 4),
                    Color.White * 0.25f);
            }

            float progFactor = 1f + _progress * 0.35f;
            int doughR = (int)(48 * progFactor);
            int doughX = cx;
            int doughY = boardY + boardH / 2 + (int)(_progress * 12f);

            Color doughBase = Color.Lerp(
                new Color(235, 205, 165),
                new Color(215, 185, 135),
                _progress);
            SpriteDrawHelper.DrawCircle(b, doughX, doughY, doughR, doughBase);

            int highlightR = doughR * 2 / 5;
            SpriteDrawHelper.DrawCircle(b,
                doughX - doughR / 3, doughY - doughR / 3,
                highlightR,
                new Color(250, 230, 200) * 0.5f);

            int progBarY = boardY + boardH + 24;
            int progBarW = 260;
            int progBarH = 16;
            int progBarX = cx - progBarW / 2;

            b.Draw(Game1.staminaRect, new Rectangle(progBarX, progBarY, progBarW, progBarH),
                new Color(50, 50, 50));
            b.Draw(Game1.staminaRect, new Rectangle(progBarX + 1, progBarY + 1,
                (int)((progBarW - 2) * _progress), progBarH - 2),
                Color.Lerp(Color.OrangeRed, Color.LimeGreen, _progress));
            b.DrawString(Game1.smallFont, $"{(int)(_progress * 100)}%",
                new Vector2(cx - 12, progBarY - 22), Game1.textColor);

            int gaugeY = progBarY + 50;
            int gaugeW = 420;
            int gaugeH = 30;
            int gaugeX = cx - gaugeW / 2;

            b.Draw(Game1.staminaRect, new Rectangle(gaugeX, gaugeY, gaugeW, gaugeH),
                new Color(35, 35, 35));
            b.Draw(Game1.staminaRect, new Rectangle(gaugeX, gaugeY, gaugeW, 1),
                Color.Gray * 0.3f);
            b.Draw(Game1.staminaRect, new Rectangle(gaugeX, gaugeY + gaugeH - 1, gaugeW, 1),
                Color.Gray * 0.3f);

            int sweetLeft = gaugeX + (int)((0.5f - _sweetSpotHalfWidth) * gaugeW);
            int sweetW = (int)(_sweetSpotHalfWidth * 2 * gaugeW);

            bool markerInZone = Math.Abs(_markerPos - 0.5f) <= _sweetSpotHalfWidth;
            Color zoneColor = markerInZone ? new Color(60, 210, 60) : new Color(210, 60, 60);
            float zonePulse = markerInZone ? 0.7f + 0.3f * MathF.Sin(
                (float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 200f) : 1f;

            b.Draw(Game1.staminaRect,
                new Rectangle(sweetLeft, gaugeY + 2, sweetW, gaugeH - 4),
                zoneColor * zonePulse);

            int markerX = gaugeX + (int)(_markerPos * gaugeW);
            int markerY = gaugeY - 14;

            if (_successFlash > 0)
            {
                Color flashColor = _lastSuccess ? Color.LimeGreen : Color.Red;
                b.Draw(Game1.staminaRect,
                    new Rectangle(markerX - 6, markerY - 6, 12, 12),
                    flashColor * (_successFlash * 0.5f));
            }

            Color markerColor = markerInZone ? Color.Gold : Color.White;
            for (int i = 0; i < 6; i++)
            {
                int rowW = 1 + i * 2;
                int rowX = markerX - rowW / 2;
                b.Draw(Game1.staminaRect,
                    new Rectangle(rowX, markerY + i, rowW, 1),
                    markerColor);
            }
            b.Draw(Game1.staminaRect,
                new Rectangle(markerX - 1, markerY + 6, 2, 6),
                markerColor);

            b.DrawString(Game1.tinyFont, "SWEET SPOT",
                new Vector2(sweetLeft + sweetW / 2 - 24, gaugeY + 6),
                Color.White * 0.7f);

            int instrY = gaugeY + gaugeH + 24;
            b.DrawString(Game1.smallFont,
                "Press SPACE when the marker is in the highlighted zone!",
                new Vector2(panel.X + 40, instrY), Game1.textColor);

            b.DrawString(Game1.smallFont,
                $"Kneads: {_successCount}",
                new Vector2(panel.X + 40, instrY + 24), Game1.textColor);
        }
    }
}
