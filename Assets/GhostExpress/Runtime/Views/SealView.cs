using System.Collections.Generic;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Crystals, chain and padlock across a sealed doorway. Purely a picture of the simulation's lit set.</summary>
    sealed class SealView
    {
        sealed class Gem
        {
            public GhostColor Color;
            public Vector2 Position;
            public UnityEngine.UI.Image Stone, Glow, Check;
            public bool Lit;
            public float Pulse;
        }

        readonly List<Gem> gems = new List<Gem>();
        readonly List<(UnityEngine.UI.Image image, Vector2 at, float angle)> chain = new List<(UnityEngine.UI.Image, Vector2, float)>();
        readonly UnityEngine.UI.Image padlock, doorGlow;
        readonly Vector2 lockAt;
        readonly Tweens tweens;
        readonly Particles particles;
        float time, shake;
        bool open;

        public SealView(Ui ui, Tweens tweens, Particles particles, HouseView house, LockDefinition definition, RectTransform layer)
        {
            this.tweens = tweens;
            this.particles = particles;
            var outward = house.Definition.DoorSide == DoorSide.Bottom ? 1f : -1f;
            lockAt = house.Door + new Vector2(0f, 27f * outward);
            var side = house.Door.x >= house.Center.x ? -1f : 1f;
            var count = definition.Requires.Count;
            var last = lockAt + new Vector2(side * (128f + (count - 1) * 122f), 0f);

            doorGlow = ui.BoardImage("DoorGlow", layer, "ui_glow", house.Door, new Vector2(230f, 190f), Palette.Warm.Alpha(0f));
            var length = Mathf.Abs(last.x - lockAt.x) + 60f;
            var links = Mathf.RoundToInt(length / 25f);
            for (var i = 0; i <= links; i++)
            {
                var t = i / (float)links;
                var at = Vector2.Lerp(lockAt - new Vector2(side * 30f, 0f), last + new Vector2(side * 30f, 0f), t) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 7f);
                var link = ui.BoardImage("Link", layer, "ui_link", at, new Vector2(38f, i % 2 == 0 ? 25f : 13f), Palette.Gold);
                chain.Add((link, at, 0f));
            }

            for (var i = 0; i < count; i++)
            {
                // Requirement order reads left to right on either side of the lock.
                var slot = side < 0f ? count - 1 - i : i;
                var at = lockAt + new Vector2(side * (128f + slot * 122f), 0f);
                var color = definition.Requires[i];
                var gem = new Gem { Color = color, Position = at };
                gem.Glow = ui.BoardImage("GemGlow", layer, "ui_glow", at, Vector2.one * 170f, Palette.Of(color).Alpha(0f));
                var key = $"gem_{Palette.Key(color)}";
                gem.Stone = ui.BoardImage($"Gem {color}", layer, ui.Sprite(key) != null ? key : "ui_disc", at, Vector2.one * 104f, Color.white);
                gem.Check = ui.Image("Check", gem.Stone.transform, "ui_check", Vector2.zero, Color.white);
                gems.Add(gem);
            }

            padlock = ui.BoardImage("Padlock", layer, "lock", lockAt, Vector2.one * 122f, Color.white);
        }

        public void Light(GhostColor color, Vector2 from)
        {
            var gem = gems.Find(g => g.Color == color);
            if (gem == null) return;
            tweens.Run(this, 0f, 0.2f, t =>
            {
                var at = Vector2.Lerp(from, gem.Position, Tweens.Smooth(t)) + new Vector2(0f, -70f * Mathf.Sin(t * Mathf.PI));
                particles.Emit(at, Vector2.zero, Palette.Of(color), 0.32f, 40f);
            }, () =>
            {
                gem.Lit = true;
                particles.Burst(gem.Position, Palette.Of(color), 12, 300f, 0.5f, 34f);
                tweens.Run(this, 0f, 0.25f, t => gem.Check.rectTransform.sizeDelta = Vector2.one * 58f * Tweens.OutBack(t));
            });
        }

        public void Unlock()
        {
            open = true;
            tweens.Run(this, 0.2f, 0.4f, t =>
            {
                var fall = t * t * 130f;
                for (var i = 0; i < chain.Count; i++)
                {
                    var (image, at, _) = chain[i];
                    Ui.At(image.rectTransform, at + new Vector2((i - chain.Count * 0.5f) * 5f * t, fall * (0.7f + 0.3f * Mathf.Sin(i * 1.7f))));
                    image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * (i % 2 == 0 ? 90f : -120f));
                    image.color = Palette.Gold.Alpha(1f - t);
                }

                Ui.At(padlock.rectTransform, lockAt + new Vector2(0f, fall * 0.6f));
                padlock.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -35f * t);
                padlock.color = Color.white.Alpha(1f - t);
                doorGlow.color = Palette.Warm.Alpha(0.9f * t);
            }, () => tweens.Run(this, 0.5f, 0.6f, t => doorGlow.color = Palette.Warm.Alpha(Mathf.Lerp(0.9f, 0.25f, t))));
        }

        public void Refuse()
        {
            if (!open) tweens.Run(this, 0f, 0.3f, t => shake = Mathf.Sin(t * Mathf.PI * 6f) * 12f * (1f - t));
        }

        /// <summary>A repeated color only glints.</summary>
        public void Glint(GhostColor color)
        {
            var gem = gems.Find(g => g.Color == color && g.Lit);
            if (gem != null) particles.Burst(gem.Position, Color.white, 3, 90f, 0.35f, 22f);
        }

        public void Warn(GhostColor color, float seconds)
        {
            var gem = gems.Find(g => g.Color == color);
            if (gem != null) tweens.Run(this, 0f, seconds, t => gem.Pulse = 1f - t);
        }

        public void Tick(float dt)
        {
            time += dt;
            foreach (var gem in gems)
            {
                var throb = 0.5f + 0.5f * Mathf.Sin(time * (gem.Pulse > 0.01f ? 16f : 3.2f));
                gem.Stone.color = gem.Lit ? Color.white : Color.Lerp(new Color(0.42f, 0.38f, 0.52f), Color.white, gem.Pulse * throb);
                gem.Glow.color = Palette.Of(gem.Color).Alpha(gem.Lit ? 0.75f : Mathf.Max(0.12f + 0.16f * throb, gem.Pulse * (0.5f + 0.5f * throb)));
                gem.Stone.rectTransform.localScale = Vector3.one * (1f + gem.Pulse * throb * 0.14f);
            }

            if (open) return;
            Ui.At(padlock.rectTransform, lockAt + new Vector2(shake, 0f));
        }
    }
}
