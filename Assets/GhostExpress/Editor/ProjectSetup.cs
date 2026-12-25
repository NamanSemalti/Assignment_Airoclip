using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace GhostExpress.EditorTools
{
    /// <summary>Rebuilds anything generated that is missing. Safe to run repeatedly, also with -executeMethod.</summary>
    public static class ProjectSetup
    {
        const string TmpSettings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem(Paths.Menu + "Setup Project")]
        public static void Run()
        {
            if (!File.Exists(TmpSettings))
            {
                // Text needs TextMesh Pro's own resources, which ship inside the installed UI package.
                // That import finishes later, so setup resumes from its callback.
                AssetDatabase.importPackageCompleted += ResumeAfterImport;
                AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
                return;
            }

            foreach (var folder in new[] { Paths.Final, Paths.Placeholder, Path.GetDirectoryName(Paths.Scene) }) Directory.CreateDirectory(folder);
            PlaceholderPainter.Build(false);
            CreateTextMaterial();
            ArtRefresher.Refresh();
            CreateScene();
            RegisterScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
        }

        static void ResumeAfterImport(string package)
        {
            AssetDatabase.importPackageCompleted -= ResumeAfterImport;
            if (File.Exists(TmpSettings)) Run();
            else Debug.LogError("TextMesh Pro resources did not import, so Ghost Express setup stopped.");
        }

        static void CreateTextMaterial()
        {
            if (File.Exists(Paths.TextMaterial)) return;
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null)
            {
                Debug.LogError("The TextMesh Pro default font is missing, so labels will use plain text.");
                return;
            }

            // Thickened and outlined, the default font reads as rounded lettering.
            var material = new Material(font.material) { name = "GhostExpressText" };
            material.SetFloat("_FaceDilate", 0.18f);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.14f);
            material.SetColor("_OutlineColor", new Color(0.15f, 0.06f, 0.19f, 1f));
            AssetDatabase.CreateAsset(material, Paths.TextMaterial);
        }

        static void CreateScene()
        {
            if (File.Exists(Paths.Scene)) return;
            var previous = EditorSceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.075f, 0.04f, 0.17f, 1f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var game = new GameObject("Ghost Express", typeof(AudioSource), typeof(GameController));
            game.GetComponent<AudioSource>().playOnAwake = false;
            var serialized = new SerializedObject(game.GetComponent<GameController>());
            serialized.FindProperty("boardCamera").objectReferenceValue = camera;
            serialized.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpriteCatalog>(Paths.Catalog);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, Paths.Scene);
            if (previous.IsValid()) EditorSceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }

        static void RegisterScene()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Count > 0 && scenes[0].path == Paths.Scene && scenes[0].enabled) return;
            scenes.RemoveAll(s => s.path == Paths.Scene);
            scenes.Insert(0, new EditorBuildSettingsScene(Paths.Scene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            // Only fill in names that are still the template's.
            if (PlayerSettings.productName == "Assignment") PlayerSettings.productName = "Ghost Express";
        }
    }
}
