using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static GhostExpress.EditorTools.PixelCanvas;

namespace GhostExpress.EditorTools
{
    /// <summary>
    /// Draws the first-pass art and the neutral UI shapes. Writes only to Art/Placeholder, with the same canvas sizes
    /// and padding the art contract asks for.
    /// </summary>
    static class PlaceholderPainter
    {
        static readonly Color Ink = Rgb(0x2A1238), Gold = Rgb(0xF2B45A), GoldDark = Rgb(0xA9632F), GoldLight = Rgb(0xFFE3A1);

        [MenuItem(Paths.Menu + "Rebuild Placeholders")]
        public static void RebuildAll()
        {
            Build(true);
            ArtRefresher.Refresh();
        }

        /// <summary>Returns true when a file was written.</summary>
        public static bool Build(bool overwrite)
        {
            Directory.CreateDirectory(Paths.Placeholder);
            var wrote = false;
            foreach (var pair in Painters())
            {
                var path = $"{Paths.Placeholder}/{pair.Key}.png";
                if (!overwrite && File.Exists(path)) continue;
                pair.Value().Save(path);
                wrote = true;
            }

            if (wrote) AssetDatabase.Refresh();
            return wrote;
        }

        static Dictionary<string, System.Func<PixelCanvas>> Painters() => new Dictionary<string, System.Func<PixelCanvas>>
        {
            ["village"] = Village,
            ["ghost_red"] = () => Ghost(Rgb(0xFF5265), Rgb(0xA81437), (x, y, s) => Heart(x, y, s)),
            ["ghost_blue"] = () => Ghost(Rgb(0x53B6FF), Rgb(0x1456B8), (x, y, s) => Diamond(x, y, s * 1.15f)),
            ["ghost_yellow"] = () => Ghost(Rgb(0xFFD338), Rgb(0xB26400), (x, y, s) => Star(x, y, s * 1.15f)),
            ["ghost_green"] = () => Ghost(Rgb(0x8DDB35), Rgb(0x2F7A14), (x, y, s) => Leaf(x, y, s * 1.05f)),
            ["roof"] = Roof,
            ["lantern"] = Lantern,
            ["pumpkin"] = Pumpkin,
            ["lock"] = Padlock,
            ["gem_red"] = () => Gem(Rgb(0xFF3B5C), Heart(256, 262, 118)),
            ["gem_blue"] = () => Gem(Rgb(0x3E8BFF), Diamond(256, 256, 138)),
            ["plaque"] = Plaque,
            ["button"] = RoundButton,
            ["ui_round"] = () => Shape(192, Box(96, 96, 95, 95, 64)),
            ["ui_disc"] = () => Shape(256, Circle(128, 128, 126)),
            ["ui_ring"] = () => Shape(256, Rim(Circle(128, 128, 112), 10)),
            ["ui_glow"] = Glow,
            ["ui_chevron"] = () => Shape(128, Join(Line(26, 26, 58, 64, 9), Line(58, 64, 26, 102, 9), Line(66, 26, 98, 64, 9), Line(98, 64, 66, 102, 9))),
            ["ui_check"] = () => Shape(128, Join(Line(28, 68, 54, 94, 12), Line(54, 94, 102, 38, 12))),
            ["ui_spark"] = () => Shape(128, Star(64, 64, 58, 4, 0.3f), 3f),
            ["ui_pause"] = () => Shape(128, Join(Box(42, 64, 14, 44, 9), Box(86, 64, 14, 44, 9))),
            ["ui_restart"] = Restart,
            ["ui_link"] = () => Shape(128, 96, Rim(Box(64, 48, 48, 32, 32), 13)),
            ["ui_moon"] = () => Shape(256, Join(Cut(Circle(122, 132, 92), Circle(162, 102, 82)), Star(196, 84, 26, 4, 0.34f), Star(214, 158, 17, 4, 0.34f), Star(38, 52, 18, 4, 0.34f))),
            ["ui_ghost"] = () =>
            {
                var canvas = new PixelCanvas(256, 256);
                PixelCanvas.Shape body = (x, y) => GhostBody(x * 2f, y * 2f) * 0.5f;
                canvas.Fill(Cut(body, Join(Ellipse(97, 115, 13, 18), Ellipse(159, 115, 13, 18), Smile(128, 140, 15))), Color.white);
                return canvas;
            }
        };

        static PixelCanvas Shape(int size, PixelCanvas.Shape shape, float soft = 1f) => Shape(size, size, shape, soft);

        static PixelCanvas Shape(int width, int height, PixelCanvas.Shape shape, float soft = 1f)
        {
            var canvas = new PixelCanvas(width, height, new Color(1, 1, 1, 0));
            canvas.Fill(shape, Color.white, soft);
            return canvas;
        }

        static PixelCanvas Glow()
        {
            var canvas = new PixelCanvas(256, 256, new Color(1, 1, 1, 0));
            canvas.Fill(Circle(128, 128, 126), (x, y) =>
            {
                var d = Mathf.Clamp01(1f - Mathf.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)) / 126f);
                return new Color(1, 1, 1, d * d * (3f - 2f * d));
            });
            return canvas;
        }

        static PixelCanvas Restart()
        {
            var ring = Rim(Circle(64, 66, 36), 9);
            // Leave a gap at the upper right for the arrow head.
            PixelCanvas.Shape gap = Polygon(new Vector2(64, 66), new Vector2(84, 0), new Vector2(128, 0), new Vector2(128, 58));
            return Shape(128, Join(Cut(ring, gap), Polygon(new Vector2(76, 8), new Vector2(110, 32), new Vector2(72, 54))));
        }

        // Shared by every color, so eyes and feet line up: eyes at 45%, lowest skirt point at 92%.
        static float GhostBody(float x, float y)
        {
            var head = Circle(256, 216, 164)(x, y);
            var hem = 440f + 30f * Mathf.Cos((x - 256f) / 164f * Mathf.PI * 3f);
            var skirt = Mathf.Max(Mathf.Abs(x - 256f) - 164f - Mathf.Max(0f, y - 216f) * 0.05f, Mathf.Max(216f - y, (y - hem) * 0.8f));
            var arms = Mathf.Min(Ellipse(92, 300, 46, 32)(x, y), Ellipse(420, 300, 46, 32)(x, y));
            return Mathf.Min(head, Mathf.Min(skirt, arms));
        }

        static PixelCanvas.Shape Smile(float cx, float cy, float r) => Both(Circle(cx, cy, r), (x, y) => cy - y);

        static PixelCanvas Ghost(Color main, Color deep, System.Func<float, float, float, PixelCanvas.Shape> badge)
        {
            var canvas = new PixelCanvas(512, 512, Clear(deep));
            PixelCanvas.Shape body = GhostBody;
            canvas.Fill(body, Color.Lerp(deep, Ink, 0.25f), 2f);
            var inner = Grow(body, -9f);
            canvas.Fill(inner, (x, y) =>
            {
                var shade = Mathf.Clamp01((y - 150f) / 330f) * 0.42f + Mathf.Clamp01((x - 330f) / 130f) * 0.22f;
                var edge = Mathf.Clamp01(1f + inner(x, y) / 34f) * 0.3f;
                return Color.Lerp(main, deep, Mathf.Clamp01(shade + edge));
            }, 3f);
            canvas.Fill(Both(inner, Ellipse(192, 128, 92, 60)), Color.white.WithAlpha(0.32f), 34f);
            canvas.Fill(Both(inner, Ellipse(160, 118, 30, 17)), Color.white.WithAlpha(0.8f), 7f);

            canvas.Fill(Grow(badge(256, 130, 50), 9f), deep, 2f);
            canvas.Fill(badge(256, 130, 50), Color.Lerp(main, Color.white, 0.82f), 2f);

            foreach (var eye in new[] { 194f, 318f })
            {
                canvas.Fill(Ellipse(eye, 236, 27, 37), Ink, 2f);
                canvas.Fill(Circle(eye + 9, 221, 11), Color.white, 2f);
                canvas.Fill(Circle(eye - 8, 252, 5), Color.white.WithAlpha(0.8f), 2f);
                canvas.Fill(Ellipse(eye < 256 ? 150 : 362, 286, 26, 15), Rgb(0xFF7FA0).WithAlpha(0.75f), 10f);
            }

            canvas.Fill(Smile(256, 280, 31), Ink, 2f);
            canvas.Fill(Both(Smile(256, 280, 31), Ellipse(256, 312, 20, 13)), Rgb(0xFF6F86), 2f);
            return canvas;
        }

        static PixelCanvas Roof()
        {
            var canvas = new PixelCanvas(1024, 384, Clear(Rgb(0x4B2482)));
            Color violet = Rgb(0x8B4FE0), dark = Rgb(0x4B2482), light = Rgb(0xC08BFF), brick = Rgb(0xB56A72);
            const float baseline = 353f;
            // Chimney first, so the slope overlaps it.
            canvas.Fill(Box(742, 128, 46, 96, 8), Color.Lerp(brick, dark, 0.35f), 2f);
            canvas.Fill(Box(740, 128, 38, 90, 6), (x, y) => Mathf.Repeat(y, 28f) < 4f ? Color.Lerp(brick, dark, 0.5f) : brick, 2f);
            canvas.Fill(Box(742, 44, 60, 17, 10), light, 2f);

            var slope = Polygon(new Vector2(74, baseline), new Vector2(102, 280), new Vector2(330, 176), new Vector2(486, 30), new Vector2(530, 34),
                new Vector2(690, 182), new Vector2(918, 276), new Vector2(950, baseline));
            canvas.Fill(slope, dark, 2f);
            var tiles = Grow(slope, -11f);
            canvas.Fill(tiles, (x, y) =>
            {
                var row = Mathf.Floor(y / 44f);
                var u = Mathf.Repeat(x + row * 32f, 64f) - 32f;
                var v = Mathf.Repeat(y, 44f);
                var lip = v - 28f - Mathf.Sqrt(Mathf.Max(0f, 1f - u * u / 1100f)) * 14f;
                var tone = Color.Lerp(light, violet, Mathf.Clamp01(v / 26f));
                tone = Color.Lerp(tone, dark, Mathf.Clamp01(lip * 0.35f + 0.1f));
                return Color.Lerp(tone, dark, Mathf.Clamp01((y - 230f) / 420f));
            }, 2f);

            var gable = Polygon(new Vector2(384, baseline - 10), new Vector2(384, 226), new Vector2(508, 106), new Vector2(632, 226), new Vector2(632, baseline - 10));
            canvas.Fill(Grow(gable, 13f), light, 2f);
            canvas.Fill(gable, (x, y) => Mathf.Repeat(y, 26f) < 3f || Mathf.Repeat(x + Mathf.Floor(y / 26f) * 26f, 52f) < 3f ? Rgb(0x4A2145) : Rgb(0x71355C), 2f);
            var window = Join(Circle(508, 238, 52), Box(508, 278, 52, 42, 5));
            canvas.Fill(Grow(window, 11f), GoldDark, 2f);
            canvas.Fill(window, (x, y) => Color.Lerp(Rgb(0xFFF3B0), Rgb(0xFFA62E), Mathf.Clamp01((y - 190f) / 130f)), 2f);
            canvas.Fill(Join(Box(508, 254, 5, 66, 2), Box(508, 262, 50, 5, 2)), GoldDark, 2f);
            canvas.Fill(Box(512, 343, 438, 10, 9), light, 2f);
            return canvas;
        }

        static PixelCanvas Lantern()
        {
            var canvas = new PixelCanvas(256, 512, Clear(Ink));
            Color iron = Rgb(0x47295E), edge = Rgb(0x7B53A0);
            canvas.Fill(Box(128, 340, 12, 132, 5), iron, 2f);
            canvas.Fill(Box(124, 340, 3, 126, 2), edge, 2f);
            canvas.Fill(Box(128, 462, 48, 14, 9), iron, 2f);
            canvas.Fill(Box(128, 440, 29, 14, 8), edge, 2f);
            canvas.Fill(Box(128, 222, 40, 9, 5), iron, 2f);
            var glass = Polygon(new Vector2(64, 104), new Vector2(192, 104), new Vector2(170, 214), new Vector2(86, 214));
            canvas.Fill(Grow(glass, 9f), iron, 2f);
            canvas.Fill(glass, (x, y) => Color.Lerp(Rgb(0xFFF6BE), Rgb(0xFF9E2C), Mathf.Clamp01(new Vector2(x - 128, y - 170).magnitude / 82f)), 2f);
            canvas.Fill(Box(128, 158, 4, 58, 2), iron, 2f);
            canvas.Fill(Polygon(new Vector2(46, 104), new Vector2(108, 52), new Vector2(148, 52), new Vector2(210, 104)), iron, 2f);
            canvas.Fill(Line(72, 96, 112, 62, 4), edge, 2f);
            canvas.Fill(Circle(128, 47, 11), edge, 2f);
            return canvas;
        }

        static PixelCanvas Pumpkin()
        {
            var canvas = new PixelCanvas(512, 512, Clear(Rgb(0x8C3207)));
            Color orange = Rgb(0xFF8A2B), deep = Rgb(0xA83E0B);
            canvas.Fill(Line(262, 128, 292, 52, 21), Rgb(0x47702A), 2f);
            var body = Join(Ellipse(140, 300, 102, 142), Ellipse(372, 300, 102, 142), Ellipse(200, 300, 104, 164), Ellipse(312, 300, 104, 164), Ellipse(256, 300, 100, 172));
            canvas.Fill(body, deep, 2f);
            canvas.Fill(Grow(body, -10f), (x, y) =>
            {
                var rib = Mathf.Abs(Mathf.Sin((x - 256f) / 232f * Mathf.PI * 2.5f + Mathf.PI * 0.5f));
                return Color.Lerp(orange, deep, Mathf.Clamp01((1f - rib) * 0.4f + (y - 250f) / 520f));
            }, 3f);
            canvas.Fill(Ellipse(180, 206, 58, 28), Color.white.WithAlpha(0.35f), 22f);
            var smile = Cut(Ellipse(256, 326, 122, 76), Ellipse(256, 288, 140, 66));
            var face = Join(Ellipse(182, 268, 30, 38), Ellipse(330, 268, 30, 38), smile);
            canvas.Fill(Grow(face, 8f), deep, 3f);
            canvas.Fill(face, (x, y) => Color.Lerp(Rgb(0xFFF2A0), Rgb(0xFFB52E), Mathf.Clamp01((y - 230f) / 170f)), 2f);
            return canvas;
        }

        static PixelCanvas Padlock()
        {
            var canvas = new PixelCanvas(512, 512, Clear(GoldDark));
            var arch = Both(Rim(Join(Circle(256, 172, 98), Box(256, 238, 98, 66, 2)), 25), (x, y) => y - 258f);
            canvas.Fill(Grow(arch, 7f), Rgb(0x6D3B1E), 2f);
            canvas.Fill(arch, (x, y) => Color.Lerp(GoldLight, Gold, Mathf.Clamp01((x - 150f) / 160f)), 2f);
            var body = Box(256, 350, 170, 122, 46);
            canvas.Fill(body, Rgb(0x6D3B1E), 2f);
            canvas.Fill(Grow(body, -9f), (x, y) => Color.Lerp(GoldLight, GoldDark, Mathf.Clamp01((y - 215f) / 330f + (x - 200f) / 900f)), 3f);
            canvas.Fill(Grow(body, -30f), (x, y) => Color.Lerp(Gold, GoldDark, Mathf.Clamp01((y - 250f) / 420f)), 4f);
            canvas.Fill(Ellipse(190, 268, 74, 13), Color.white.WithAlpha(0.5f), 14f);
            canvas.Fill(Join(Circle(256, 334, 31), Polygon(new Vector2(243, 344), new Vector2(269, 344), new Vector2(284, 410), new Vector2(228, 410))), Rgb(0x3A1A1E), 2f);
            return canvas;
        }

        static PixelCanvas Gem(Color color, PixelCanvas.Shape stone)
        {
            var canvas = new PixelCanvas(512, 512, Clear(GoldDark));
            canvas.Fill(Circle(256, 256, 218), Rgb(0x6D3B1E), 2f);
            canvas.Fill(Circle(256, 256, 209), (x, y) => Color.Lerp(GoldLight, GoldDark, Mathf.Clamp01((x + y - 230f) / 620f)), 2f);
            canvas.Fill(Circle(256, 256, 176), Rgb(0x35163F), 3f);
            canvas.Fill(Grow(stone, 7f), Color.Lerp(color, Ink, 0.55f), 2f);
            canvas.Fill(stone, (x, y) =>
            {
                // Flat facets around the center read as a cut stone.
                var facet = Mathf.Floor((Mathf.Atan2(y - 256f, x - 256f) + Mathf.PI) / (Mathf.PI / 4f));
                var inner = stone(x, y) < -52f;
                var tone = inner ? 0.25f : Mathf.Repeat(facet * 0.37f, 0.7f);
                return Color.Lerp(Color.Lerp(color, Color.white, inner ? 0.24f : 0.12f), Color.Lerp(color, Ink, 0.5f), tone);
            }, 2f);
            canvas.Fill(Both(stone, Ellipse(214, 196, 40, 22)), Color.white.WithAlpha(0.75f), 12f);
            return canvas;
        }

        static PixelCanvas Plaque()
        {
            var canvas = new PixelCanvas(1024, 256, Clear(GoldDark));
            var plate = Join(Box(512, 128, 396, 98, 46), Box(512, 128, 440, 56, 50));
            canvas.Fill(plate, Rgb(0x6D3B1E), 2f);
            canvas.Fill(Grow(plate, -4f), (x, y) => Color.Lerp(GoldLight, GoldDark, Mathf.Clamp01((y - 30f) / 200f)), 2f);
            canvas.Fill(Grow(plate, -15f), (x, y) => Color.Lerp(Rgb(0x6D2A72), Rgb(0x3A1546), Mathf.Clamp01((y - 40f) / 160f)), 2f);
            canvas.Fill(Rim(Grow(plate, -25f), 1.5f), Gold.WithAlpha(0.6f), 2f);
            return canvas;
        }

        static PixelCanvas RoundButton()
        {
            var canvas = new PixelCanvas(512, 512, Clear(GoldDark));
            canvas.Fill(Circle(256, 256, 219), Rgb(0x6D3B1E), 2f);
            canvas.Fill(Circle(256, 256, 211), (x, y) => Color.Lerp(GoldLight, GoldDark, Mathf.Clamp01((y - 60f) / 390f)), 2f);
            canvas.Fill(Circle(256, 256, 180), (x, y) => Color.Lerp(Rgb(0x7A3280), Rgb(0x37133F), Mathf.Clamp01((y - 90f) / 330f)), 3f);
            canvas.Fill(Ellipse(256, 140, 104, 34), Color.white.WithAlpha(0.13f), 24f);
            return canvas;
        }

        static PixelCanvas Village()
        {
            const int width = 1080, height = 1920;
            var canvas = new PixelCanvas(width, height, Rgb(0x2C1B55));
            const float cell = 92f;
            canvas.Fill((x, y) => -1000f, (x, y) =>
            {
                float gx = x / cell, gy = y / (cell * 0.78f);
                float first = 9f, second = 9f, id = 0f;
                for (var j = -1; j <= 1; j++)
                for (var i = -1; i <= 1; i++)
                {
                    float cx = Mathf.Floor(gx) + i, cy = Mathf.Floor(gy) + j;
                    float px = cx + 0.5f + (Hash(cx, cy) - 0.5f) * 0.62f, py = cy + 0.5f + (Hash(cy + 31f, cx) - 0.5f) * 0.62f;
                    var d = Mathf.Sqrt((gx - px) * (gx - px) + (gy - py) * (gy - py));
                    if (d < first)
                    {
                        second = first;
                        first = d;
                        id = Hash(cx + 7f, cy + 3f);
                    }
                    else if (d < second) second = d;
                }

                var groove = Mathf.Clamp01((second - first) * 9f);
                var stone = Color.Lerp(Rgb(0x34225F), Rgb(0x43307A), id);
                stone = Color.Lerp(stone, Rgb(0x55409A), Mathf.Clamp01((second - first) * 0.7f - 0.12f) * 0.5f);
                var tone = Color.Lerp(Rgb(0x271850), stone, groove);
                float ex = (x - 540f) / 760f, ey = (y - 900f) / 1250f;
                return Color.Lerp(tone, Rgb(0x130A2C), Mathf.Clamp01(ex * ex + ey * ey - 0.12f) * 0.85f);
            });

            // Bushes hug the very edge, outside every board shape.
            foreach (var bush in new[]
                     {
                         new Vector3(-20, 250, 74), new Vector3(1100, 230, 80), new Vector3(-24, 900, 58), new Vector3(1104, 960, 60),
                         new Vector3(-10, 1800, 128), new Vector3(1094, 1790, 134), new Vector3(110, 1910, 74), new Vector3(970, 1912, 78)
                     })
                for (var leaf = 0; leaf < 9; leaf++)
                {
                    var angle = leaf * 2.4f;
                    var reach = bush.z * 0.62f * Mathf.Sqrt(leaf / 9f);
                    float cx = bush.x + Mathf.Cos(angle) * reach, cy = bush.y + Mathf.Sin(angle) * reach, r = bush.z * 0.42f;
                    canvas.Within(cx, cy, r + 14f);
                    canvas.Fill(Circle(cx, cy + 5f, r + 4f), Rgb(0x1D0E3A), 3f);
                    canvas.Fill(Circle(cx, cy, r), (x, y) => Color.Lerp(Rgb(0x8A57D6), Rgb(0x472487), Mathf.Clamp01((y - cy + r) / (r * 2f))), 3f);
                }

            return canvas;
        }

        static float Hash(float a, float b) => Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f, 1f);
        static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        static Color Clear(Color color) => color.WithAlpha(0f);
        static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
