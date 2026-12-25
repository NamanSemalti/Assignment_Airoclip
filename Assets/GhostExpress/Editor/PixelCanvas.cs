using System;
using System.IO;
using UnityEngine;

namespace GhostExpress.EditorTools
{
    /// <summary>Signed-distance painting in top-left pixel coordinates. Negative distance is inside a shape.</summary>
    sealed class PixelCanvas
    {
        public delegate float Shape(float x, float y);
        public delegate Color Paint(float x, float y);

        readonly Color[] pixels;
        RectInt region;

        public PixelCanvas(int width, int height, Color background = default)
        {
            Width = width;
            Height = height;
            pixels = new Color[width * height];
            region = new RectInt(0, 0, width, height);
            for (var i = 0; i < pixels.Length; i++) pixels[i] = background;
        }

        public int Width { get; }
        public int Height { get; }

        /// <summary>Limits later fills to a square, which keeps small shapes on a large canvas cheap.</summary>
        public void Within(float cx, float cy, float reach) =>
            region = new RectInt(Mathf.FloorToInt(cx - reach), Mathf.FloorToInt(cy - reach), Mathf.CeilToInt(reach * 2f), Mathf.CeilToInt(reach * 2f));

        public void Fill(Shape shape, Color color, float soft = 1f) => Fill(shape, (x, y) => color, soft);

        public void Fill(Shape shape, Paint paint, float soft = 1f)
        {
            // Shapes are pure math and every pixel is written once, so rows can run side by side.
            System.Threading.Tasks.Parallel.For(Mathf.Max(0, region.yMin), Mathf.Min(Height, region.yMax), y =>
            {
                for (var x = Mathf.Max(0, region.xMin); x < Mathf.Min(Width, region.xMax); x++)
                {
                    var coverage = Mathf.Clamp01(0.5f - shape(x + 0.5f, y + 0.5f) / soft);
                    if (coverage <= 0f) continue;
                    var source = paint(x + 0.5f, y + 0.5f);
                    Blend(ref pixels[(Height - 1 - y) * Width + x], source, source.a * coverage);
                }
            });
        }

        static void Blend(ref Color target, Color source, float alpha)
        {
            if (alpha <= 0f) return;
            var total = alpha + target.a * (1f - alpha);
            var mix = alpha / total;
            target = new Color(Mathf.Lerp(target.r, source.r, mix), Mathf.Lerp(target.g, source.g, mix), Mathf.Lerp(target.b, source.b, mix), total);
        }

        public void Save(string path)
        {
            // Transparent texels keep a near color, so bilinear edges do not darken.
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        public static Shape Circle(float cx, float cy, float r) => (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        public static Shape Ellipse(float cx, float cy, float rx, float ry) => (x, y) =>
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        };

        public static Shape Box(float cx, float cy, float hw, float hh, float r) => (x, y) =>
        {
            float dx = Mathf.Abs(x - cx) - hw + r, dy = Mathf.Abs(y - cy) - hh + r;
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        };

        public static Shape Line(float ax, float ay, float bx, float by, float r) => (x, y) =>
        {
            float px = x - ax, py = y - ay, vx = bx - ax, vy = by - ay;
            var t = Mathf.Clamp01((px * vx + py * vy) / (vx * vx + vy * vy));
            float dx = px - vx * t, dy = py - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        };

        public static Shape Polygon(params Vector2[] v) => (x, y) =>
        {
            var p = new Vector2(x, y);
            var d = (p - v[0]).sqrMagnitude;
            var sign = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude);
                d = Mathf.Min(d, b.sqrMagnitude);
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if (c1 && c2 && c3 || !c1 && !c2 && !c3) sign = -sign;
            }

            return sign * Mathf.Sqrt(d);
        };

        public static Shape Heart(float cx, float cy, float s) => Join(
            Circle(cx - s * 0.46f, cy - s * 0.3f, s * 0.52f), Circle(cx + s * 0.46f, cy - s * 0.3f, s * 0.52f),
            Polygon(new Vector2(cx - s * 0.9f, cy - s * 0.02f), new Vector2(cx, cy - s * 0.45f), new Vector2(cx + s * 0.9f, cy - s * 0.02f), new Vector2(cx, cy + s)));

        public static Shape Diamond(float cx, float cy, float s) => Polygon(new Vector2(cx, cy - s), new Vector2(cx + s * 0.78f, cy),
            new Vector2(cx, cy + s), new Vector2(cx - s * 0.78f, cy));

        public static Shape Star(float cx, float cy, float s, int points = 5, float inner = 0.48f)
        {
            var v = new Vector2[points * 2];
            for (var i = 0; i < v.Length; i++)
            {
                var a = Mathf.PI * i / points - Mathf.PI * 0.5f;
                v[i] = new Vector2(cx + Mathf.Cos(a) * s * (i % 2 == 0 ? 1f : inner), cy + Mathf.Sin(a) * s * (i % 2 == 0 ? 1f : inner));
            }

            return Polygon(v);
        }

        /// <summary>Two overlapping circles make a pointed leaf, tilted 45 degrees.</summary>
        public static Shape Leaf(float cx, float cy, float s)
        {
            const float k = 0.7071f;
            var o = s * 0.62f;
            return Both(Circle(cx - o * k, cy - o * k, s * 1.12f), Circle(cx + o * k, cy + o * k, s * 1.12f));
        }

        public static Shape Join(params Shape[] shapes) => (x, y) =>
        {
            var d = float.MaxValue;
            foreach (var shape in shapes) d = Mathf.Min(d, shape(x, y));
            return d;
        };

        public static Shape Both(Shape a, Shape b) => (x, y) => Mathf.Max(a(x, y), b(x, y));
        public static Shape Cut(Shape a, Shape b) => (x, y) => Mathf.Max(a(x, y), -b(x, y));
        public static Shape Grow(Shape a, float by) => (x, y) => a(x, y) - by;
        public static Shape Rim(Shape a, float half) => (x, y) => Mathf.Abs(a(x, y)) - half;
    }
}
