using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using System;
using System.Collections.Generic;

namespace ODsCookingPlus.UI
{
    internal static class SpriteDrawHelper
    {
        private const int ObjectTile = 16;
        private const int Cols = 24;

        public static Rectangle ObjectSrc(int parentSheetIndex) => new(
            parentSheetIndex % Cols * ObjectTile,
            parentSheetIndex / Cols * ObjectTile,
            ObjectTile, ObjectTile);

        public static int SpriteForIngredient(string name) => name.ToLowerInvariant() switch
        {
            "egg" => 176,
            "milk" => 184,
            "cheese" => 186,
            "butter" => 182,
            "oil" => 247,
            "sugar" => 245,
            "salt" => 241,
            "wheat flour" or "flour" => 246,
            "yeast" => 308,
            "vinegar" => 248,
            "parsnip" => 20,
            "potato" => 194,
            "hot pepper" => 258,
            "cave carrot" => 78,
            "leek" => 24,
            "dandelion" => 21,
            "common mushroom" => 80,
            "kale" => 250,
            "tomato" => 256,
            "pumpkin" => 276,
            "corn" => 270,
            "eggplant" => 272,
            "artichoke" => 278,
            "rhubarb" => 200,
            "melon" => 262,
            "blueberry" => 260,
            "cranberry" => 282,
            "fairy rose" => 286,
            "coconut" => 88,
            "shrimp" => 294,
            "rainbow trout" or "trout" => 140,
            "tuna" => 132,
            "sardine" => 128,
            "bream" => 130,
            "largemouth bass" or "bass" => 136,
            "salmon" => 138,
            "walleye" => 142,
            "perch" => 144,
            "carp" => 134,
            "catfish" => 146,
            "pike" => 148,
            "squid" => 150,
            "tortilla" => 244,
            "red cabbage" => 252,
            "seaweed" => 152,
            "rice" => 262,
            "green bean" => 266,
            "pancakes" => 211,
            "hashbrowns" => 214,
            "mayonnaise" or "mayo" => 192,
            "maple syrup" => 204,
            "cocoa" => 308,
            _ => 20,
        };

        public static void DrawIngredient(SpriteBatch b, string name, Vector2 position, float scale = 1f)
        {
            int idx = SpriteForIngredient(name);
            var src = ObjectSrc(idx);
            b.Draw(Game1.objectSpriteSheet, position, src, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        public static void DrawIngredientSize(SpriteBatch b, string name, Rectangle dest)
        {
            int idx = SpriteForIngredient(name);
            var src = ObjectSrc(idx);
            float scale = Math.Min((float)dest.Width / ObjectTile, (float)dest.Height / ObjectTile);
            int drawW = (int)(ObjectTile * scale);
            int drawH = (int)(ObjectTile * scale);
            int dx = dest.X + (dest.Width - drawW) / 2;
            int dy = dest.Y + (dest.Height - drawH) / 2;
            b.Draw(Game1.objectSpriteSheet, new Rectangle(dx, dy, drawW, drawH), src, Color.White);
        }

        public static void DrawCircle(SpriteBatch b, int cx, int cy, int r, Color color, bool filled = true)
        {
            if (!filled)
            {
                for (int a = 0; a < 360; a += 4)
                {
                    float rad = a * MathF.PI / 180f;
                    int px = cx + (int)(r * MathF.Cos(rad));
                    int py = cy + (int)(r * MathF.Sin(rad));
                    b.Draw(Game1.staminaRect, new Rectangle(px - 1, py - 1, 3, 3), color);
                }
                return;
            }
            for (int dy = -r; dy <= r; dy++)
            {
                int span = (int)MathF.Sqrt(r * r - dy * dy);
                b.Draw(Game1.staminaRect, new Rectangle(cx - span, cy + dy, span * 2, 1), color);
            }
        }

        // ── Bowl ─────────────────────────────────────────────────
        public static void DrawBowl(SpriteBatch b, int cx, int cy, int w, int h)
        {
            var rimColor = new Color(210, 190, 150);
            var innerColor = new Color(240, 225, 190);
            b.Draw(Game1.staminaRect, new Rectangle(cx - w / 2, cy - h / 2, w, h), rimColor);
            b.Draw(Game1.staminaRect, new Rectangle(cx - w / 2 + 4, cy - h / 2 + 4, w - 8, h - 8), innerColor);
        }

        public static void DrawBowlSide(SpriteBatch b, Rectangle rect)
        {
            b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y + 4, rect.Width, rect.Height - 4),
                new Color(200, 180, 140));
            b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, rect.Width, 6),
                new Color(220, 200, 160));
            b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y + rect.Height - 4, rect.Width, 4),
                new Color(160, 140, 100));
        }

        // ── Frying pan ────────────────────────────────────────────
        public static void DrawFryingPan(SpriteBatch b, Rectangle rect, Color? tint = null)
        {
            Color t = tint ?? new Color(50, 50, 50);
            b.Draw(Game1.staminaRect, new Rectangle(rect.X + 4, rect.Y, rect.Width - 8, rect.Height), t);
            b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y + 4, rect.Width, rect.Height - 8), t * 0.9f);
            int hx = rect.X + rect.Width;
            int hy = rect.Y + rect.Height / 2 - 4;
            b.Draw(Game1.staminaRect, new Rectangle(hx, hy, 40, 8), new Color(120, 80, 40));
            b.Draw(Game1.staminaRect, new Rectangle(hx, hy + 2, 40, 4), new Color(150, 110, 60));
        }

        // ── Oven ──────────────────────────────────────────────────
        public static void DrawOven(SpriteBatch b, Rectangle rect)
        {
            b.Draw(Game1.staminaRect, rect, new Color(70, 70, 70));
            b.Draw(Game1.staminaRect,
                new Rectangle(rect.X + 20, rect.Y + 30, rect.Width - 40, rect.Height - 60),
                new Color(50, 50, 50));
            b.Draw(Game1.staminaRect,
                new Rectangle(rect.X + 30, rect.Y + 45, rect.Width - 60, rect.Height - 90),
                new Color(100, 60, 30));
            for (int i = 0; i < 2; i++)
            {
                int bx = rect.X + 20 + i * (rect.Width / 2 - 20);
                b.Draw(Game1.staminaRect, new Rectangle(bx, rect.Y + 8, 40, 12), new Color(40, 40, 40));
                b.Draw(Game1.staminaRect, new Rectangle(bx + 2, rect.Y + 10, 36, 8), new Color(60, 60, 60));
            }
        }

        // ── Pot ───────────────────────────────────────────────────
        public static void DrawPot(SpriteBatch b, Rectangle rect, Color? liquidColor = null)
        {
            Color lc = liquidColor ?? new Color(180, 100, 40);
            b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y + 10, rect.Width, rect.Height - 10),
                new Color(80, 80, 80));
            b.Draw(Game1.staminaRect, new Rectangle(rect.X - 4, rect.Y, rect.Width + 8, 10),
                new Color(110, 110, 110));
            int liqH = (rect.Height - 30) / 2;
            b.Draw(Game1.staminaRect, new Rectangle(rect.X + 4, rect.Y + rect.Height - liqH - 10,
                rect.Width - 8, liqH), lc);
            b.Draw(Game1.staminaRect, new Rectangle(rect.X - 12, rect.Y + 16, 12, 8), new Color(60, 60, 60));
            b.Draw(Game1.staminaRect, new Rectangle(rect.X + rect.Width, rect.Y + 16, 12, 8), new Color(60, 60, 60));
        }

        // ── Fire particles ────────────────────────────────────────
        public static void DrawFireParticle(SpriteBatch b, int x, int y, float size, float intensity)
        {
            Color col = intensity > 0.7f ? new Color(255, 200, 50)
                      : intensity > 0.4f ? new Color(255, 120, 20)
                      : new Color(200, 50, 10);
            b.Draw(Game1.staminaRect, new Rectangle(x, y, (int)(size * 4), (int)(size * 6)), col * intensity);
            if (intensity > 0.5f)
                b.Draw(Game1.staminaRect, new Rectangle(x + 1, y + 1, (int)(size * 2), (int)(size * 3)),
                    new Color(255, 255, 200) * (intensity * 0.4f));
        }

        // ── Ice particles ─────────────────────────────────────────
        public static void DrawIceParticle(SpriteBatch b, int x, int y, float size)
        {
            b.Draw(Game1.staminaRect, new Rectangle(x, y, (int)(size * 3), (int)(size * 3)),
                new Color(200, 220, 255) * 0.7f);
            b.Draw(Game1.staminaRect, new Rectangle(x + 1, y + 1, (int)(size), (int)(size)),
                new Color(255, 255, 255) * 0.5f);
        }

        // ── Steam particles ───────────────────────────────────────
        public static void DrawSteamParticle(SpriteBatch b, int x, int y, float size, float alpha)
        {
            b.Draw(Game1.staminaRect, new Rectangle(x, y, (int)(size * 5), (int)(size * 3)),
                new Color(220, 220, 230) * alpha);
        }

        // ── Sizzle spark ──────────────────────────────────────────
        public static void DrawSizzleSpark(SpriteBatch b, int x, int y, float intensity)
        {
            b.Draw(Game1.staminaRect, new Rectangle(x, y, 2, 2), Color.Yellow * intensity);
            b.Draw(Game1.staminaRect, new Rectangle(x - 1, y - 1, 4, 4), Color.Orange * (intensity * 0.5f));
        }

        // ── Bubble ────────────────────────────────────────────────
        public static void DrawBubble(SpriteBatch b, int x, int y, float size, float alpha)
        {
            b.Draw(Game1.staminaRect, new Rectangle(x, y, (int)(size * 4), (int)(size * 4)),
                new Color(200, 220, 240) * (alpha * 0.3f));
            b.Draw(Game1.staminaRect, new Rectangle(x + 1, y + 1, (int)(size * 2), (int)(size * 2)),
                new Color(255, 255, 255) * (alpha * 0.2f));
        }

        // ── Ice cube shape (small rectangle with highlight) ───────
        public static void DrawIceCube(SpriteBatch b, int x, int y, float size)
        {
            int s = (int)(size * 6);
            b.Draw(Game1.staminaRect, new Rectangle(x, y, s, s), new Color(180, 210, 240) * 0.8f);
            b.Draw(Game1.staminaRect, new Rectangle(x + 1, y + 1, s / 2, s / 2), new Color(220, 240, 255) * 0.6f);
            b.Draw(Game1.staminaRect, new Rectangle(x + s / 2, y + s / 2, s / 2, s / 2), new Color(160, 190, 220) * 0.4f);
        }

        // ── Flame (larger fire decoration) ────────────────────────
        public static void DrawFlame(SpriteBatch b, int x, int y, float height, float flicker)
        {
            float h = height * (0.85f + 0.15f * flicker);
            int w = (int)(h * 0.5f);
            // Outer flame (red/orange)
            for (int row = 0; row < (int)h; row++)
            {
                float t = row / h;
                int rowW = (int)(w * (1 - t * t));
                int alpha = (int)(255 * (1 - t));
                b.Draw(Game1.staminaRect,
                    new Rectangle(x - rowW / 2, y - (int)h + row, rowW, 1),
                    new Color(255, (int)(120 + 100 * (1 - t)), (int)(30 * (1 - t)), alpha));
            }
            // Inner flame (yellow/white)
            float innerH = h * 0.6f;
            int innerW = (int)(w * 0.4f);
            for (int row = 0; row < (int)innerH; row++)
            {
                float t = row / innerH;
                int rowW = (int)(innerW * (1 - t * t));
                int alpha = (int)(200 * (1 - t));
                b.Draw(Game1.staminaRect,
                    new Rectangle(x - rowW / 2, y - (int)innerH + row, rowW, 1),
                    new Color(255, 255, (int)(200 * (1 - t)), alpha));
            }
        }
    }
}
