using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>
    /// One visible ghost. It is told every frame where it belongs, so a new destination replaces the old
    /// one immediately and no stale movement can finish later.
    /// </summary>
    sealed class GhostView
    {
        readonly UnityEngine.UI.Image body;
        readonly UnityEngine.UI.Image halo;
        Vector2 from, via;
        float fromSize, time, delay, duration;
        bool moving;

        public GhostView(Ui ui, RectTransform layer, GhostColor color, int index)
        {
            Index = index;
            halo = ui.BoardImage("Halo", layer, "ui_glow", Vector2.zero, Vector2.one, Palette.Of(color).Alpha(0f));
            body = ui.BoardImage($"Ghost {color}", layer, $"ghost_{Palette.Key(color)}", Vector2.zero, Vector2.one, Color.white);
            body.preserveAspect = true;
        }

        public int Index { get; }
        public Vector2 Position { get; private set; }
        public float Size { get; private set; }
        public bool Visible { get => body.enabled; set => body.enabled = halo.enabled = value; }

        /// <summary>Starts a hop from wherever the ghost is drawn now, bending past a doorway.</summary>
        public void Hop(Vector2 past, float wait, float seconds)
        {
            from = Position;
            fromSize = Size;
            via = past;
            delay = wait;
            duration = seconds;
            time = 0f;
            moving = true;
        }

        public void Place(Vector2 target, float size, float dt, float haloAlpha = 0f)
        {
            if (moving)
            {
                time += dt;
                var t = Tweens.Smooth(Mathf.Clamp01((time - delay) / duration));
                moving = time < delay + duration;
                target = (1f - t) * (1f - t) * from + 2f * (1f - t) * t * via + t * t * target;
                size = Mathf.Lerp(fromSize, size, t) * (1f + 0.14f * Mathf.Sin(t * Mathf.PI));
            }

            Draw(target, size, haloAlpha);
        }

        public void Draw(Vector2 position, float size, float haloAlpha)
        {
            Position = position;
            Size = size;
            Ui.At(body.rectTransform, position);
            body.rectTransform.sizeDelta = new Vector2(size, size);
            var shown = haloAlpha > 0.005f && body.enabled;
            if (halo.enabled != shown) halo.enabled = shown;
            if (!shown) return;
            Ui.At(halo.rectTransform, position);
            halo.rectTransform.sizeDelta = Vector2.one * size * 1.7f;
            halo.color = halo.color.Alpha(haloAlpha);
        }

        public void ToFront()
        {
            halo.transform.SetAsLastSibling();
            body.transform.SetAsLastSibling();
        }
    }
}
