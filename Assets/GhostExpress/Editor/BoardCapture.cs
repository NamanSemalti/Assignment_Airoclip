using System.IO;
using UnityEditor;
using UnityEngine;

namespace GhostExpress.EditorTools
{
    /// <summary>Renders the running game at exact portrait sizes, whatever shape the Game view has.</summary>
    public static class BoardCapture
    {
        const string Folder = "Screenshots";

        [MenuItem(Paths.Menu + "Capture Running Board", true)]
        static bool CanCapture() => Application.isPlaying;

        [MenuItem(Paths.Menu + "Capture Running Board")]
        static void CaptureBoth()
        {
            var level = Object.FindFirstObjectByType<GameController>().Level.Id;
            Capture(1080, 1920, $"{Folder}/level_{level}_1080x1920.png",
                () => Capture(1080, 2400, $"{Folder}/level_{level}_1080x2400.png", null));
        }

        /// <summary>The canvas needs a few frames to lay itself out at the new size, so the file appears shortly after.</summary>
        public static void Capture(int width, int height, string path, System.Action done)
        {
            var camera = Camera.main;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            var start = Time.frameCount;
            void Wait()
            {
                if (Application.isPlaying && Time.frameCount < start + 4) return;
                EditorApplication.update -= Wait;
                if (!Application.isPlaying) return;
                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = previous;
                camera.targetTexture = null;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.Destroy(image);
                Object.Destroy(target);
                done?.Invoke();
            }

            EditorApplication.update += Wait;
        }
    }
}
