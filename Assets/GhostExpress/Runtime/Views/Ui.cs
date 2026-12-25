using System;
using TMPro;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Builds uGUI objects. Nothing receives raycasts unless a caller turns them on.</summary>
    sealed class Ui
    {
        readonly SpriteCatalog catalog;

        public Ui(SpriteCatalog catalog)
        {
            this.catalog = catalog;
        }

        public Sprite Sprite(string key) => catalog != null ? catalog.Get(key) : null;

        public RectTransform Node(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            return rect;
        }

        public RectTransform Stretch(string name, Transform parent)
        {
            var rect = Node(name, parent);
            Fill(rect);
            return rect;
        }

        public static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>A layer in board pixels: origin top left, y down through <see cref="At"/>.</summary>
        public RectTransform BoardLayer(string name, Transform parent, bool ownCanvas = false)
        {
            var rect = Node(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(BoardLayout.Width, BoardLayout.Height);
            // Static art keeps its own batch, so moving ghosts do not rebuild it.
            if (ownCanvas) rect.gameObject.AddComponent<Canvas>();
            return rect;
        }

        public UnityEngine.UI.Image Image(string name, Transform parent, string sprite, Vector2 size, Color color, bool sliced = false)
        {
            var image = Node(name, parent).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = Sprite(sprite);
            image.color = color;
            image.raycastTarget = false;
            if (sliced) image.type = UnityEngine.UI.Image.Type.Sliced;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        /// <summary>Rounded box with a chosen corner radius. The source sprite has a 64 px corner.</summary>
        public UnityEngine.UI.Image Box(string name, Transform parent, Vector2 size, float radius, Color color)
        {
            var image = Image(name, parent, "ui_round", size, color, true);
            image.pixelsPerUnitMultiplier = 64f / Mathf.Max(1f, radius);
            return image;
        }

        public UnityEngine.UI.Image BoardImage(string name, Transform layer, string sprite, Vector2 at, Vector2 size, Color color)
        {
            var image = Image(name, layer, sprite, size, color);
            At(image.rectTransform, at);
            return image;
        }

        public static void At(RectTransform rect, Vector2 board)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(board.x, -board.y);
        }

        public TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color, Vector2 box)
        {
            var text = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (catalog != null && catalog.Font != null) text.font = catalog.Font;
            if (catalog != null && catalog.TextMaterial != null) text.fontSharedMaterial = catalog.TextMaterial;
            text.text = value;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = 20f;
            text.enableAutoSizing = true;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = box;
            return text;
        }

        public UnityEngine.UI.Button Button(UnityEngine.UI.Image target, Action onClick)
        {
            target.raycastTarget = true;
            var button = target.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = target;
            var colors = button.colors;
            colors.pressedColor = new Color(0.78f, 0.72f, 0.85f, 1f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            return button;
        }

        public UnityEngine.UI.Button RoundButton(string name, Transform parent, string icon, float size, Action onClick)
        {
            var image = Image(name, parent, "button", new Vector2(size, size), Color.white);
            Image("Icon", image.transform, icon, Vector2.one * size * 0.46f, Palette.Cream);
            return Button(image, onClick);
        }

        public UnityEngine.UI.Button TextButton(string name, Transform parent, string label, Vector2 size, bool primary, Action onClick)
        {
            var rim = Box(name, parent, size, size.y * 0.5f, primary ? Palette.Cream : Palette.Gold);
            Box("Face", rim.transform, size - Vector2.one * 10f, size.y * 0.5f - 5f, primary ? Palette.Gold : Palette.Plum);
            Text("Label", rim.transform, label, 46f, primary ? Palette.PlumDark : Palette.Cream, size - new Vector2(60f, 16f));
            return Button(rim, onClick);
        }
    }
}
