using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GhostExpress.EditorTools
{
    /// <summary>
    /// Imports exactly the files named in the art contract and points the catalog at them. Never writes to Art/Final.
    /// </summary>
    static class ArtRefresher
    {
        [MenuItem(Paths.Menu + "Refresh Art")]
        public static void Refresh()
        {
            AssetDatabase.Refresh();
            foreach (var entry in ArtContract.Entries)
            {
                var path = $"{Paths.Final}/{entry.FileName}";
                if (!File.Exists(path)) continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                // Files imported before these rules existed, or changed by hand, are brought back in line once.
                if (importer != null && ApplySettings(importer, path, !entry.Opaque)) importer.SaveAndReimport();
            }

            RebuildCatalog();
            var found = ArtContract.Entries.Where(e => File.Exists($"{Paths.Final}/{e.FileName}")).Select(e => e.FileName).ToList();
            Debug.Log($"Ghost Express art: {found.Count} of {ArtContract.Entries.Count} final files in use"
                      + (found.Count > 0 ? $" ({string.Join(", ", found)})." : ". Placeholders cover the rest."));
        }

        public static void RebuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SpriteCatalog>(Paths.Catalog);
            if (catalog == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Paths.Catalog));
                catalog = ScriptableObject.CreateInstance<SpriteCatalog>();
                AssetDatabase.CreateAsset(catalog, Paths.Catalog);
            }

            var entries = ArtContract.Entries.Select(e => new SpriteCatalog.Entry
            {
                key = e.Key,
                final = AssetDatabase.LoadAssetAtPath<Sprite>($"{Paths.Final}/{e.FileName}"),
                placeholder = AssetDatabase.LoadAssetAtPath<Sprite>($"{Paths.Placeholder}/{e.FileName}")
            }).Concat(ArtContract.Shapes.Select(key => new SpriteCatalog.Entry
            {
                key = key,
                placeholder = AssetDatabase.LoadAssetAtPath<Sprite>($"{Paths.Placeholder}/{key}.png")
            })).ToList();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Paths.TextMaterial);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (!catalog.Replace(entries, font, material)) return;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        public static bool IsContractFile(string path, out ArtContract.Entry match)
        {
            match = default;
            if (Path.GetDirectoryName(path)?.Replace('\\', '/') != Paths.Final) return false;
            var name = Path.GetFileName(path);
            foreach (var entry in ArtContract.Entries)
                if (entry.FileName == name)
                {
                    match = entry;
                    return true;
                }

            return false;
        }

        /// <summary>Returns true when a setting had to change.</summary>
        public static bool ApplySettings(TextureImporter importer, string path, bool transparent, Vector4 border = default)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var size = ReadPngSize(path);
            var maxSize = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.Max(size.x, size.y)), 256, 8192);
            var same = importer.textureType == TextureImporterType.Sprite && settings.spriteMode == (int)SpriteImportMode.Single
                       && settings.spriteMeshType == SpriteMeshType.FullRect && settings.spriteAlignment == (int)SpriteAlignment.Center
                       && settings.sRGBTexture && settings.alphaIsTransparency == transparent && settings.filterMode == FilterMode.Bilinear
                       && settings.wrapMode == TextureWrapMode.Clamp && !settings.mipmapEnabled && settings.npotScale == TextureImporterNPOTScale.None
                       && settings.spriteBorder == border && importer.maxTextureSize == maxSize
                       && importer.textureCompression == TextureImporterCompression.CompressedHQ;
            if (same) return false;
            importer.textureType = TextureImporterType.Sprite;
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settings.spritePixelsPerUnit = 100f;
            settings.spriteBorder = border;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.sRGBTexture = true;
            settings.alphaSource = transparent ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            settings.alphaIsTransparency = transparent;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.mipmapEnabled = false;
            settings.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            return true;
        }

        public static Vector2Int ReadPngSize(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                var header = new byte[24];
                if (stream.Read(header, 0, 24) < 24 || header[1] != 'P' || header[2] != 'N' || header[3] != 'G') return Vector2Int.zero;
                int Read(int at) => header[at] << 24 | header[at + 1] << 16 | header[at + 2] << 8 | header[at + 3];
                return new Vector2Int(Read(16), Read(20));
            }
        }
    }

    /// <summary>Applies import rules during the import itself, so a dropped file never needs a second import.</summary>
    sealed class ArtPostprocessor : AssetPostprocessor
    {
        static bool pending;

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (ArtRefresher.IsContractFile(assetPath, out var entry))
            {
                ArtRefresher.ApplySettings(importer, assetPath, !entry.Opaque);
                var size = ArtRefresher.ReadPngSize(assetPath);
                if (size.y > 0 && Mathf.Abs(size.x / (float)size.y - entry.Width / (float)entry.Height) > 0.01f)
                    Debug.LogWarning($"{entry.FileName} is {size.x} x {size.y}. The contract asks for the shape of {entry.Width} x {entry.Height}.", importer);
            }
            else if (assetPath.StartsWith(Paths.Placeholder + "/"))
            {
                var name = Path.GetFileNameWithoutExtension(assetPath);
                ArtRefresher.ApplySettings(importer, assetPath, name != "village", name == "ui_round" ? Vector4.one * 66f : Vector4.zero);
            }
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (pending || !imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => ArtRefresher.IsContractFile(p, out _))) return;
            pending = true;
            // Deferred so the catalog is written after the import batch. It only touches the catalog, never a texture.
            EditorApplication.delayCall += () =>
            {
                pending = false;
                ArtRefresher.RebuildCatalog();
            };
        }
    }
}
