using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostExpress.Tests
{
    public sealed class ArtTests
    {
        static SpriteCatalog Catalog => Resources.Load<SpriteCatalog>(SpriteCatalog.ResourcePath);

        [Test]
        public void EveryContractFileAndShape_HasAPlaceholder()
        {
            foreach (var key in ArtContract.Entries.Select(e => e.Key).Concat(ArtContract.Shapes))
                Assert.That(Catalog.Entries.Single(e => e.key == key).placeholder != null, Is.True, key);
            Assert.That(Catalog.Font != null && Catalog.TextMaterial != null, Is.True);
        }

        [Test]
        public void Placeholders_FollowTheContractCanvasAndImportRules()
        {
            foreach (var entry in ArtContract.Entries)
            {
                var sprite = Catalog.Entries.Single(e => e.key == entry.Key).placeholder;
                Assert.That((sprite.rect.width, sprite.rect.height), Is.EqualTo(((float)entry.Width, (float)entry.Height)), entry.FileName);
                Assert.That(sprite.pivot, Is.EqualTo(sprite.rect.size * 0.5f), entry.FileName);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
                Assert.That(importer.alphaIsTransparency, Is.EqualTo(!entry.Opaque));
            }
        }

        [Test]
        public void ArtistDocument_ListsExactlyTheContractFiles()
        {
            var text = File.ReadAllText("Assets/GhostExpress/Art/ArtContract.md");
            var listed = text.Split('\n').Where(l => l.StartsWith("| ") && l.Contains(".png")).Select(l => l.Split('|').Select(c => c.Trim()).ToArray());
            Assert.That(listed.Select(c => (c[1], c[2])), Is.EqualTo(ArtContract.Entries.Select(e => (e.FileName, $"{e.Width} × {e.Height}"))));
        }

        [Test]
        public void MissingOrUnknownSprites_NeverThrow()
        {
            var empty = ScriptableObject.CreateInstance<SpriteCatalog>();
            Assert.That(empty.Get("ghost_red") == null && empty.Get(null) == null, Is.True);
            Object.DestroyImmediate(empty);
        }
    }
}
