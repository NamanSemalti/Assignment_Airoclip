using System;
using TMPro;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Pause, level plaque and restart above; seats and hint line below.</summary>
    sealed class HudView
    {
        readonly TextMeshProUGUI title, count, hint;
        readonly UnityEngine.UI.Image countPlate, hintPlate, icon;
        readonly RectTransform counter;
        string baseHint = string.Empty;
        float flashLeft, pulse, hintAlpha;
        bool full;

        public HudView(Ui ui, RectTransform top, RectTransform bottom, RectTransform board, Action onPause, Action onRestart)
        {
            var pause = ui.RoundButton("PauseButton", top, "ui_pause", 132f, onPause);
            Anchor((RectTransform)pause.transform, new Vector2(0f, 0.5f), new Vector2(96f, 0f));
            var restart = ui.RoundButton("RestartButton", top, "ui_restart", 132f, onRestart);
            Anchor((RectTransform)restart.transform, new Vector2(1f, 0.5f), new Vector2(-96f, 0f));
            var plaque = ui.Image("Plaque", top, "plaque", new Vector2(600f, 150f), Color.white);
            title = ui.Text("LevelTitle", plaque.transform, string.Empty, 62f, Palette.Cream, new Vector2(440f, 90f));

            countPlate = ui.Box("CounterRim", bottom, new Vector2(330f, 100f), 50f, Palette.Gold);
            counter = countPlate.rectTransform;
            ui.Box("CounterFace", counter, new Vector2(318f, 88f), 44f, Palette.Plum);
            icon = ui.Image("CounterGhost", counter, "ui_ghost", new Vector2(74f, 74f), Palette.Cream);
            icon.rectTransform.anchoredPosition = new Vector2(-98f, 0f);
            count = ui.Text("CounterText", counter, string.Empty, 56f, Palette.Cream, new Vector2(200f, 80f));
            count.rectTransform.anchoredPosition = new Vector2(38f, 0f);

            hintPlate = ui.Box("Hint", board, new Vector2(1000f, 78f), 39f, Palette.PlumDark.Alpha(0.88f));
            Ui.At(hintPlate.rectTransform, new Vector2(BoardLayout.Width * 0.5f, 1520f));
            hint = ui.Text("HintText", hintPlate.transform, string.Empty, 36f, Palette.Cream, new Vector2(940f, 70f));
            hintPlate.color = hint.color = Color.clear;
        }

        public string Title => title.text;
        public string Count => count.text;
        public string Hint => hint.text;

        static void Anchor(RectTransform rect, Vector2 anchor, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
        }

        public void SetLevel(int number) => title.text = $"LEVEL {number}";

        public void SetCount(int occupied, int capacity)
        {
            full = occupied >= capacity;
            count.text = $"{occupied}/{capacity}";
        }

        public void PulseCount() => pulse = 1f;

        /// <summary>The standing hint. Empty hides the line.</summary>
        public void SetHint(string text)
        {
            if (baseHint == text) return;
            baseHint = text;
            if (flashLeft <= 0f && text.Length > 0) Show(text, Palette.Cream);
        }

        /// <summary>A short message that replaces the standing hint for a moment.</summary>
        public void Flash(string text, float seconds, bool alert)
        {
            flashLeft = seconds;
            Show(text, alert ? Palette.Alert : Palette.Cream);
        }

        public void ClearFlash()
        {
            flashLeft = 0f;
            pulse = 0f;
            baseHint = string.Empty;
            hintAlpha = 0f;
            hint.text = string.Empty;
        }

        void Show(string text, Color color)
        {
            hint.text = text;
            hint.color = color.Alpha(hintAlpha);
        }

        public void Tick(float dt)
        {
            if (flashLeft > 0f)
            {
                flashLeft -= dt;
                if (flashLeft <= 0f && baseHint.Length > 0) Show(baseHint, Palette.Cream);
            }

            hintAlpha = Mathf.MoveTowards(hintAlpha, flashLeft > 0f || baseHint.Length > 0 ? 1f : 0f, dt * 6f);
            hint.color = hint.color.Alpha(hintAlpha);
            hintPlate.color = Palette.PlumDark.Alpha(0.88f * hintAlpha);

            pulse = Mathf.MoveTowards(pulse, 0f, dt * 3f);
            counter.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(pulse * Mathf.PI));
            var tint = full ? Palette.Alert : Palette.Cream;
            count.color = icon.color = tint;
            countPlate.color = full ? Palette.Alert : Palette.Gold;
        }
    }
}
