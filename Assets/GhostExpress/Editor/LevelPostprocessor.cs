using System;
using System.Linq;
using GhostExpress.Domain;
using UnityEditor;
using UnityEngine;

namespace GhostExpress.EditorTools
{
    /// <summary>Checks a level file as soon as it is saved, and shows a valid edit straight away during play.</summary>
    sealed class LevelPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            var changed = imported.Where(p => p.StartsWith(Paths.Levels + "/") && p.EndsWith(".json")).ToList();
            if (changed.Count == 0) return;
            var valid = true;
            foreach (var path in changed)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                try
                {
                    var problem = LevelValidator.ReplaySolution(LevelJson.Parse(asset.text, asset.name));
                    if (problem != null) Debug.LogError($"{path}: {problem}", asset);
                }
                catch (FormatException e)
                {
                    valid = false;
                    Debug.LogError(e.Message, asset);
                }
            }

            if (!valid || !Application.isPlaying) return;
            var game = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (game != null) game.ReloadLevels();
        }
    }
}
