using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Presentation-only animations advanced by the board's own clock, so pausing freezes them and restart drops them.</summary>
    sealed class Tweens
    {
        sealed class Tween
        {
            public object Owner;
            public float Delay, Duration, Time;
            public Action<float> Update;
            public Action Done;
            public bool Cancelled;
        }

        readonly List<Tween> active = new List<Tween>();

        public void Run(object owner, float delay, float duration, Action<float> update, Action done = null)
        {
            active.Add(new Tween { Owner = owner, Delay = delay, Duration = Mathf.Max(0.0001f, duration), Update = update, Done = done });
        }

        public void After(object owner, float delay, Action done) => Run(owner, delay, 0f, null, done);

        public void Cancel(object owner)
        {
            foreach (var tween in active)
                if (ReferenceEquals(tween.Owner, owner)) tween.Cancelled = true;
        }

        public void Clear()
        {
            foreach (var tween in active) tween.Cancelled = true;
            active.Clear();
        }

        public void Tick(float dt)
        {
            // Callbacks may add tweens; those start on the next frame.
            var count = active.Count;
            for (var i = 0; i < count && i < active.Count; i++)
            {
                var tween = active[i];
                if (tween.Cancelled) continue;
                tween.Time += dt;
                if (tween.Time < tween.Delay) continue;
                var progress = Mathf.Clamp01((tween.Time - tween.Delay) / tween.Duration);
                tween.Update?.Invoke(progress);
                if (progress < 1f || tween.Cancelled) continue;
                tween.Cancelled = true;
                tween.Done?.Invoke();
            }

            active.RemoveAll(t => t.Cancelled);
        }

        public static float Smooth(float t) => t * t * (3f - 2f * t);

        public static float OutBack(float t)
        {
            const float s = 1.9f;
            t -= 1f;
            return 1f + t * t * ((s + 1f) * t + s);
        }
    }
}
