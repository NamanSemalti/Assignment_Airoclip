using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostExpress
{
    enum Cue { Press, Denied, Release, Arrive, Complete, BellLow, BellHigh, Unlock, Warning, Win, Lose }

    /// <summary>Short tones synthesized once at startup. No audio files, no loops.</summary>
    sealed class Sfx
    {
        const int Rate = 24000;
        readonly AudioSource source;
        readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();

        public Sfx(AudioSource source)
        {
            this.source = source;
            Add(Cue.Press, 0.05f, b => Tone(b, 0f, 0.05f, 660f, 520f, 0.25f, 60f));
            Add(Cue.Denied, 0.16f, b => Tone(b, 0f, 0.16f, 150f, 95f, 0.6f, 20f));
            Add(Cue.Release, 0.42f, b =>
            {
                Tone(b, 0f, 0.2f, 700f, 1250f, 0.22f, 9f);
                for (var i = 0; i < 4; i++) Tone(b, 0.16f + i * 0.055f, 0.05f, 420f + i * 60f, 300f, 0.2f, 55f);
            });
            Add(Cue.Arrive, 0.34f, b =>
            {
                for (var i = 0; i < 4; i++) Tone(b, i * 0.035f, 0.18f, 523f + i * 66f, 523f + i * 66f, 0.2f, 18f);
            });
            Add(Cue.Complete, 1.0f, b => Chord(b, 0.11f, 0.7f, 523.25f, 659.25f, 783.99f));
            Add(Cue.BellLow, 1.1f, b => Bell(b, 0f, 587.33f));
            Add(Cue.BellHigh, 1.1f, b => Bell(b, 0f, 880f));
            Add(Cue.Unlock, 0.7f, b =>
            {
                Tone(b, 0f, 0.05f, 1800f, 900f, 0.4f, 60f);
                Tone(b, 0.09f, 0.09f, 240f, 130f, 0.6f, 30f);
                Bell(b, 0.12f, 1174.66f);
            });
            Add(Cue.Warning, 0.4f, b =>
            {
                Tone(b, 0f, 0.18f, 392f, 392f, 0.3f, 12f);
                Tone(b, 0.18f, 0.2f, 330f, 330f, 0.3f, 12f);
            });
            Add(Cue.Win, 1.9f, b => Chord(b, 0.13f, 1.2f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f));
            Add(Cue.Lose, 1.0f, b =>
            {
                Tone(b, 0f, 0.35f, 392f, 370f, 0.35f, 6f);
                Tone(b, 0.28f, 0.6f, 311f, 277f, 0.35f, 5f);
            });
        }

        public void Play(Cue cue, float volume = 1f) => source.PlayOneShot(clips[cue], volume);

        public void Stop() => source.Stop();

        void Add(Cue cue, float seconds, Action<float[]> paint)
        {
            var buffer = new float[Mathf.CeilToInt(seconds * Rate)];
            paint(buffer);
            var fade = Mathf.Min(240, buffer.Length);
            for (var i = 0; i < fade; i++) buffer[buffer.Length - 1 - i] *= i / (float)fade;
            for (var i = 0; i < buffer.Length; i++) buffer[i] = Mathf.Clamp(buffer[i], -0.95f, 0.95f);
            var clip = AudioClip.Create(cue.ToString(), buffer.Length, 1, Rate, false);
            clip.SetData(buffer, 0);
            clips[cue] = clip;
        }

        static void Tone(float[] buffer, float start, float length, float from, float to, float volume, float decay)
        {
            var phase = 0.0;
            int first = (int)(start * Rate), count = (int)(length * Rate);
            for (var i = 0; i < count && first + i < buffer.Length; i++)
            {
                var t = i / (float)Rate;
                phase += Mathf.Lerp(from, to, i / (float)count) / Rate * Math.PI * 2.0;
                var envelope = Mathf.Min(1f, t * 250f) * Mathf.Exp(-t * decay) * Mathf.Min(1f, (count - i) / 120f);
                buffer[first + i] += (float)(Math.Sin(phase) + 0.25 * Math.Sin(phase * 2.0)) * volume * envelope;
            }
        }

        static void Bell(float[] buffer, float start, float pitch)
        {
            Tone(buffer, start, 1f, pitch, pitch, 0.35f, 5f);
            Tone(buffer, start, 0.7f, pitch * 2.76f, pitch * 2.76f, 0.12f, 9f);
        }

        static void Chord(float[] buffer, float gap, float length, params float[] notes)
        {
            for (var i = 0; i < notes.Length; i++) Tone(buffer, i * gap, length, notes[i], notes[i], 0.24f, 4.5f);
        }
    }
}
