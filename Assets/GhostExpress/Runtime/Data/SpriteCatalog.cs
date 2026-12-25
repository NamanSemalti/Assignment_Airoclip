using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>
    /// Sprites by contract name. Each entry falls back on its own from final art to the generated placeholder,
    /// so any mix of delivered files works. Rebuilt by Tools/Ghost Express/Refresh Art.
    /// </summary>
    public sealed class SpriteCatalog : ScriptableObject
    {
        public const string ResourcePath = "GhostExpress/SpriteCatalog";

        [Serializable]
        public sealed class Entry
        {
            public string key;
            public Sprite final;
            public Sprite placeholder;
        }

        [SerializeField] List<Entry> entries = new List<Entry>();
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Material textMaterial;

        Dictionary<string, Entry> lookup;

        public TMP_FontAsset Font => font;
        public Material TextMaterial => textMaterial;
        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Never throws. A null result still draws as a flat rectangle in uGUI, so play continues.</summary>
        public Sprite Get(string key)
        {
            if (key == null) return null;
            if (lookup == null)
            {
                lookup = new Dictionary<string, Entry>();
                foreach (var entry in entries) lookup[entry.key] = entry;
            }

            if (!lookup.TryGetValue(key, out var found)) return null;
            return found.final != null ? found.final : found.placeholder;
        }

        /// <summary>Editor hook. Returns true when anything actually changed.</summary>
        public bool Replace(List<Entry> next, TMP_FontAsset nextFont, Material nextMaterial)
        {
            var same = font == nextFont && textMaterial == nextMaterial && entries.Count == next.Count;
            for (var i = 0; same && i < next.Count; i++)
                same = entries[i].key == next[i].key && entries[i].final == next[i].final && entries[i].placeholder == next[i].placeholder;
            if (same) return false;
            entries = next;
            font = nextFont;
            textMaterial = nextMaterial;
            lookup = null;
            return true;
        }

        void OnValidate() => lookup = null;
    }
}
