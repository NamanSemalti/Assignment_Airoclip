using System.Collections.Generic;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Small pooled sprite bursts drawn on the board.</summary>
    sealed class Particles
    {
        sealed class Particle
        {
            public UnityEngine.UI.Image Image;
            public Vector2 Position, Velocity;
            public float Age, Life, Size, Spin;
            public Color Color;
        }

        readonly Ui ui;
        readonly RectTransform layer;
        readonly List<Particle> live = new List<Particle>();
        readonly Stack<Particle> spare = new Stack<Particle>();

        public Particles(Ui ui, RectTransform layer)
        {
            this.ui = ui;
            this.layer = layer;
        }

        public void Burst(Vector2 at, Color color, int count, float speed, float life, float size)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = (i + Random.value * 0.7f) / count * Mathf.PI * 2f;
                Emit(at, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * Random.Range(0.5f, 1f), color,
                    life * Random.Range(0.7f, 1f), size * Random.Range(0.6f, 1.1f));
            }
        }

        public void Emit(Vector2 at, Vector2 velocity, Color color, float life, float size)
        {
            var particle = spare.Count > 0 ? spare.Pop() : new Particle { Image = ui.BoardImage("Spark", layer, "ui_spark", at, Vector2.one, color) };
            particle.Position = at;
            particle.Velocity = velocity;
            particle.Color = color;
            particle.Life = life;
            particle.Size = size;
            particle.Age = 0f;
            particle.Spin = Random.Range(-180f, 180f);
            particle.Image.enabled = true;
            live.Add(particle);
            Draw(particle);
        }

        public void Tick(float dt)
        {
            for (var i = live.Count - 1; i >= 0; i--)
            {
                var particle = live[i];
                particle.Age += dt;
                if (particle.Age >= particle.Life)
                {
                    particle.Image.enabled = false;
                    spare.Push(particle);
                    live.RemoveAt(i);
                    continue;
                }

                particle.Velocity += new Vector2(0f, 220f) * dt;
                particle.Position += particle.Velocity * dt;
                Draw(particle);
            }
        }

        static void Draw(Particle particle)
        {
            var fade = 1f - particle.Age / particle.Life;
            var rect = particle.Image.rectTransform;
            Ui.At(rect, particle.Position);
            rect.sizeDelta = Vector2.one * particle.Size * (0.35f + 0.65f * fade);
            rect.localRotation = Quaternion.Euler(0f, 0f, particle.Spin * particle.Age);
            particle.Image.color = particle.Color.Alpha(fade);
        }
    }
}
