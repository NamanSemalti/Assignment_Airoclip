using System.Collections.Generic;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Draws smooth-edged ribbons and rounded planks in board pixels.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PathMesh : UnityEngine.UI.MaskableGraphic
    {
        struct Ribbon
        {
            public IReadOnlyList<Vector2> Points;
            public bool Closed;
            public float Offset, HalfWidth, Feather;
            public Color Color;
        }

        struct Plank
        {
            public Vector2 Center, Along;
            public Vector2 HalfSize;
            public Color Color;
        }

        readonly List<Ribbon> under = new List<Ribbon>();
        readonly List<Plank> planks = new List<Plank>();
        readonly List<Ribbon> over = new List<Ribbon>();

        PathMesh()
        {
            useLegacyMeshGeneration = false;
        }

        public void AddRibbon(IReadOnlyList<Vector2> points, bool closed, float offset, float width, float feather, Color tint, bool onTop = true)
        {
            (onTop ? over : under).Add(new Ribbon
                { Points = points, Closed = closed, Offset = offset, HalfWidth = width * 0.5f, Feather = feather, Color = tint });
            SetVerticesDirty();
        }

        public void AddPlank(Vector2 center, Vector2 along, Vector2 size, Color tint)
        {
            planks.Add(new Plank { Center = center, Along = along, HalfSize = size * 0.5f, Color = tint });
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
            foreach (var ribbon in under) Draw(vh, ribbon);
            foreach (var plank in planks) Draw(vh, plank);
            foreach (var ribbon in over) Draw(vh, ribbon);
        }

        void Draw(UnityEngine.UI.VertexHelper vh, Ribbon ribbon)
        {
            var count = ribbon.Points.Count;
            var solid = ribbon.Color * color;
            var clear = solid.Alpha(0f);
            var start = vh.currentVertCount;
            for (var i = 0; i < count; i++)
            {
                // A closed path repeats its first point at the end, so skip that twin when looking for neighbors.
                var previous = ribbon.Points[i > 0 ? i - 1 : ribbon.Closed ? count - 2 : 0];
                var next = ribbon.Points[i < count - 1 ? i + 1 : ribbon.Closed ? 1 : count - 1];
                var tangent = (next - previous).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                var center = ribbon.Points[i] + normal * ribbon.Offset;
                Add(vh, center + normal * (ribbon.HalfWidth + ribbon.Feather), clear);
                Add(vh, center + normal * ribbon.HalfWidth, solid);
                Add(vh, center - normal * ribbon.HalfWidth, solid);
                Add(vh, center - normal * (ribbon.HalfWidth + ribbon.Feather), clear);
                if (i == 0) continue;
                var b = start + i * 4;
                for (var lane = 0; lane < 3; lane++)
                {
                    vh.AddTriangle(b - 4 + lane, b + lane, b + lane + 1);
                    vh.AddTriangle(b - 4 + lane, b + lane + 1, b - 3 + lane);
                }
            }
        }

        void Draw(UnityEngine.UI.VertexHelper vh, Plank plank)
        {
            var across = new Vector2(-plank.Along.y, plank.Along.x);
            var solid = plank.Color * color;
            const float cut = 4f;
            var h = plank.HalfSize;
            var start = vh.currentVertCount;
            Add(vh, plank.Center, solid);
            foreach (var corner in new[]
                     {
                         new Vector2(h.x - cut, h.y), new Vector2(h.x, h.y - cut), new Vector2(h.x, -h.y + cut), new Vector2(h.x - cut, -h.y),
                         new Vector2(-h.x + cut, -h.y), new Vector2(-h.x, -h.y + cut), new Vector2(-h.x, h.y - cut), new Vector2(-h.x + cut, h.y)
                     })
                Add(vh, plank.Center + plank.Along * corner.x + across * corner.y, solid);
            for (var i = 0; i < 8; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 8);
        }

        static void Add(UnityEngine.UI.VertexHelper vh, Vector2 board, Color tint) =>
            vh.AddVert(new Vector3(board.x, -board.y), tint, Vector4.zero);
    }
}
