using System;
using TMPro;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>The one modal card: pause, restart question and results. Its shade blocks the board.</summary>
    sealed class PanelView
    {
        readonly UnityEngine.UI.Image shade;
        readonly RectTransform card;
        readonly TextMeshProUGUI title, body, primaryLabel, secondaryLabel;
        readonly UnityEngine.UI.Button primary, secondary;
        readonly UnityEngine.UI.Image emblem;
        readonly Ui ui;
        Action onPrimary, onSecondary;
        float age;

        public PanelView(Ui ui, RectTransform parent)
        {
            this.ui = ui;
            shade = ui.Image("PanelShade", parent, null, Vector2.zero, new Color(0.06f, 0.02f, 0.12f, 0.72f));
            Ui.Fill(shade.rectTransform);
            shade.raycastTarget = true;
            card = ui.Box("Card", shade.transform, new Vector2(840f, 760f), 60f, Palette.Gold).rectTransform;
            ui.Box("CardFace", card, new Vector2(822f, 742f), 52f, Palette.Plum);
            ui.Box("CardInner", card, new Vector2(790f, 710f), 42f, Palette.PlumDark.Alpha(0.45f));
            emblem = ui.Image("Emblem", card, "ghost_red", new Vector2(250f, 250f), Color.white);
            emblem.rectTransform.anchoredPosition = new Vector2(0f, 400f);
            title = ui.Text("PanelTitle", card, string.Empty, 82f, Palette.Cream, new Vector2(740f, 120f));
            title.rectTransform.anchoredPosition = new Vector2(0f, 215f);
            body = ui.Text("PanelBody", card, string.Empty, 40f, Palette.Rail, new Vector2(730f, 140f));
            body.rectTransform.anchoredPosition = new Vector2(0f, 88f);
            primary = ui.TextButton("PrimaryButton", card, string.Empty, new Vector2(560f, 128f), true, () => Fire(onPrimary));
            ((RectTransform)primary.transform).anchoredPosition = new Vector2(0f, -72f);
            secondary = ui.TextButton("SecondaryButton", card, string.Empty, new Vector2(560f, 128f), false, () => Fire(onSecondary));
            ((RectTransform)secondary.transform).anchoredPosition = new Vector2(0f, -226f);
            primaryLabel = primary.GetComponentInChildren<TextMeshProUGUI>();
            secondaryLabel = secondary.GetComponentInChildren<TextMeshProUGUI>();
            Hide();
        }

        public bool IsOpen => shade.gameObject.activeSelf;
        public string Title => title.text;
        public string Body => body.text;
        public string PrimaryText => primaryLabel.text;
        public string SecondaryText => secondary.gameObject.activeSelf ? secondaryLabel.text : null;

        public void Show(string heading, string message, string emblemSprite, string first, Action firstAction, string second = null, Action secondAction = null)
        {
            title.text = heading;
            body.text = message;
            emblem.sprite = ui.Sprite(emblemSprite);
            emblem.preserveAspect = true;
            primaryLabel.text = first;
            onPrimary = firstAction;
            secondary.gameObject.SetActive(second != null);
            ((RectTransform)primary.transform).anchoredPosition = new Vector2(0f, second != null ? -72f : -140f);
            secondaryLabel.text = second ?? string.Empty;
            onSecondary = secondAction;
            age = 0f;
            shade.gameObject.SetActive(true);
            Tick(0f);
        }

        public void Hide()
        {
            onPrimary = onSecondary = null;
            shade.gameObject.SetActive(false);
        }

        void Fire(Action action)
        {
            if (IsOpen) action?.Invoke();
        }

        public void Tick(float dt)
        {
            if (!IsOpen) return;
            age += dt;
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.82f, 1f, Tweens.OutBack(Mathf.Clamp01(age / 0.22f)));
        }
    }
}
