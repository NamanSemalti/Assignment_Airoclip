using System.Collections.Generic;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Ties, twin rails and chevrons, all sampled from the same path that moves the ghosts.</summary>
    sealed class RailView
    {
        const float Gauge = 21f;
        readonly List<UnityEngine.UI.Image> chevrons = new List<UnityEngine.UI.Image>();
        float time;

        public RailView(Ui ui, RectTransform layer, RectTransform chevronLayer, BoardLayout layout, LevelDefinition level)
        {
            var points = new List<Vector2>();
            const int samples = 288;
            for (var i = 0; i <= samples; i++) points.Add(layout.PointAt(layout.Length * i / samples));

            var mesh = ui.Stretch("Rail", layer).gameObject.AddComponent<PathMesh>();
            mesh.rectTransform.pivot = new Vector2(0f, 1f);
            mesh.raycastTarget = false;
            mesh.AddRibbon(points, true, 0f, 58f, 26f, Palette.Shadow, false);
            var ties = Mathf.RoundToInt(layout.Length / 58f);
            for (var i = 0; i < ties; i++)
            {
                var distance = layout.Length * (i + 0.5f) / ties;
                var across = layout.TangentAt(distance);
                across = new Vector2(-across.y, across.x);
                var center = layout.PointAt(distance);
                mesh.AddPlank(center + new Vector2(0f, 4f), across, new Vector2(80f, 21f), Palette.TieDark);
                mesh.AddPlank(center, across, new Vector2(78f, 17f), Palette.Tie);
            }

            foreach (var side in new[] { -Gauge, Gauge })
            {
                mesh.AddRibbon(points, true, side, 8f, 14f, Palette.RailGlow.Alpha(0.5f));
                mesh.AddRibbon(points, true, side, 8f, 1.5f, Palette.Rail);
                mesh.AddRibbon(points, true, side, 2.5f, 1.5f, Palette.RailShine);
            }

            var ports = new HashSet<int>();
            foreach (var house in level.Houses) ports.Add(house.Port);
            for (var step = 0; step < level.Path.Steps; step++)
            {
                // Between stops, so an arrow never hides under a doorway.
                if (step % 2 == 1 && !ports.Contains(step) && !ports.Contains(step + 1)) continue;
                var distance = layout.PortDistance(step + 0.5f);
                var tangent = layout.TangentAt(distance);
                var chevron = ui.BoardImage("Chevron", chevronLayer, "ui_chevron", layout.PointAt(distance), new Vector2(34f, 34f), Palette.RailShine);
                chevron.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-tangent.y, tangent.x) * Mathf.Rad2Deg);
                chevrons.Add(chevron);
            }
        }

        public void Tick(float dt)
        {
            time += dt;
            for (var i = 0; i < chevrons.Count; i++)
            {
                var wave = Mathf.Repeat(i / (float)chevrons.Count - time * 0.35f, 1f);
                chevrons[i].color = Palette.RailShine.Alpha(0.5f + 0.5f * wave * wave);
            }
        }
    }
}
